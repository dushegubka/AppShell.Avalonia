namespace AppShell.Avalonia.Tests.Navigation.Windows;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Tests.Navigation.SessionDisposal.Support;
using global::AppShell.Avalonia.Themes;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Events;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Navigation.Windows;
using global::AppShell.Avalonia.Tests.Navigation.Windows.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class WindowDefaultsTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task Close_FromOwnNavigationHandler_DrainsHandlerBeforeDisposingWindowScope()
    {
        // Arrange
        await using var container = new ServiceCollection().AddScoped<WindowResource>()
            .AddAppShell(shell => shell.ForWindow<ReportWindow>(_ => { }))
            .BuildServiceProvider(validateScopes: true);
        var window = await container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);
        var shell = new AppShell { Session = window.Session };
        shell.Items.Add(new ShellSection { Id = "docs", Content = new ContentPage(), PageTransition = null });
        window.Styles.Add(new ShellTheme());
        shell.Theme = window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
        window.Content = shell;
        window.UpdateLayout();
        var closedInsideHandler = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var allowHandlerToFinish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var subscription = window.Session.NavigationEvents.Subscribe<NavigationRejected>(async (_, _) =>
            {
                window.Close();
                closedInsideHandler.TrySetResult();
                await allowHandlerToFinish.Task.WaitAsync(_timeout);
            }, EventConcurrency.Sequential, EventExecution.UI,
            onError: error => closedInsideHandler.TrySetException(error));
        var whenClosed = window.WhenShellWindowClosedAsync();

        try
        {
            // Act
            await window.Navigator.SelectSectionAsync(new("unknown")).WaitAsync(_timeout);
            await closedInsideHandler.Task.WaitAsync(_timeout);

            // Assert
            whenClosed.IsCompleted.Should().BeFalse();
            window.Resource.Disposals.Should().Be(0);
        }
        finally
        {
            allowHandlerToFinish.TrySetResult();
            if (window.IsVisible)
            {
                window.Close();
            }
        }

        await whenClosed.WaitAsync(_timeout);
        window.Resource.Disposals.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Close_LastWindow_WaitsForScopeDisposalAndReportsFailure(bool fails)
    {
        // Arrange
        var pending = new PendingRelease();
        await using var container = new ServiceCollection()
            .AddScoped<WindowResource>()
            .AddScoped(_ => pending)
            .AddScoped(provider =>
            {
                _ = provider.GetRequiredService<PendingRelease>();
                return new ReportWindow(provider.GetRequiredService<AppShellSession>(),
                    provider.GetRequiredService<INavigator>(), provider.GetRequiredService<WindowResource>());
            })
            .AddAppShell()
            .BuildServiceProvider(validateScopes: true);
        var window = await container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);
        var whenClosed = window.WhenShellWindowClosedAsync();
        var disposalError = new FormatException();

        try
        {
            // Act
            window.Close();
            await pending.Started.Task.WaitAsync(_timeout);

            // Assert
            whenClosed.IsCompleted.Should().BeFalse();
            window.IsVisible.Should().BeFalse();
        }
        finally
        {
            if (fails)
            {
                pending.Finish.TrySetException(disposalError);
            }
            else
            {
                pending.Finish.TrySetResult();
            }
        }

        if (fails)
        {
            Func<Task> wait = () => whenClosed.WaitAsync(_timeout);
            (await wait.Should().ThrowAsync<FormatException>()).Which.Should().BeSameAs(disposalError);
        }
        else
        {
            await whenClosed.WaitAsync(_timeout);
        }

        window.WhenShellWindowClosedAsync().Should().BeSameAs(whenClosed);
        pending.Calls.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task ForWindow_MultipleModules_CombinesOverridesInRegistrationOrder()
    {
        // Arrange
        var services = new ServiceCollection().AddScoped<WindowResource>();
        services.AddAppShell(shell => shell.ForWindow<ReportWindow>(options =>
        {
            options.MaxPendingNavigations = 5;
            options.DefaultToastDuration = TimeSpan.FromSeconds(11);
        }));
        new AppShellBuilder(services).ForWindow<ReportWindow>(options =>
            options.DefaultToastDuration = TimeSpan.FromSeconds(23));
        await using var container = services.BuildServiceProvider(validateScopes: true);

        // Act
        var window = await container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);
        try
        {
            // Assert
            window.InitialLimit.Should().Be(5);
            window.Session.DefaultToastDuration.Should().Be(TimeSpan.FromSeconds(23));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task ForWindow_OverridesModalPresentationWithoutAffectingOtherSessions()
    {
        // Arrange
        var policy = new ModalPresentation.Adaptive(680, ModalPlacement.BottomSheet, ModalPlacement.Dialog);
        var services = new ServiceCollection().AddScoped<WindowResource>().AddAppShell(shell =>
        {
            shell.DefaultModalPresentation = policy;
            shell.ForWindow<ReportWindow>(options => options.DefaultModalPresentation = ModalPresentation.BottomSheet);
        });
        await using var container = services.BuildServiceProvider(validateScopes: true);
        await using var scope = container.CreateAsyncScope();
        var ordinary = scope.ServiceProvider.GetRequiredService<AppShellSession>();

        // Act
        var report = await container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);
        try
        {
            // Assert
            report.Session.Modals.DefaultPresentation.Should().BeSameAs(ModalPresentation.BottomSheet);
            ordinary.Modals.DefaultPresentation.Should().BeSameAs(policy);
        }
        finally
        {
            report.Close();
        }
    }

    [AvaloniaFact]
    public async Task ForWindow_UsesCurrentDefaultsAndOneScopePerInstance()
    {
        // Arrange
        var services = new ServiceCollection().AddScoped<WindowResource>().AddAppShell(shell =>
        {
            shell.ForWindow<ReportWindow>(options => options.MaxPendingNavigations = 8);
            shell.MaxPendingNavigations = 32;
            shell.DefaultToastDuration = TimeSpan.FromSeconds(7);
        });
        await using var container = services.BuildServiceProvider(validateScopes: true);
        await using var scope = container.CreateAsyncScope();
        var ordinary = scope.ServiceProvider.GetRequiredService<AppShellSession>();

        // Act
        var first = await container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);
        ReportWindow? second = null;
        try
        {
            second = await container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);

            // Assert
            ordinary.MaxPendingNavigations.Should().Be(32);
            first.InitialLimit.Should().Be(8);
            first.Session.DefaultToastDuration.Should().Be(TimeSpan.FromSeconds(7));
            first.Navigator.Should().BeSameAs(first.Session.Navigation);
            second.Session.Should().NotBeSameAs(first.Session);
            second.InitialLimit.Should().Be(8);
            first.Close();
            await first.Resource.Released.Task.WaitAsync(_timeout);
            first.Resource.Disposals.Should().Be(1);
            second.Resource.Disposals.Should().Be(0);
            second.IsVisible.Should().BeTrue();
        }
        finally
        {
            if (first.IsVisible)
            {
                first.Close();
            }

            second?.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task OpenFailed_ReleasesOnlyAfterClose(bool veto, bool hide)
    {
        // Arrange
        ReportWindow? created = null;
        var services = new ServiceCollection().AddScoped<WindowResource>()
            .AddScoped(provider =>
            {
                created = new ReportWindow(provider.GetRequiredService<AppShellSession>(),
                    provider.GetRequiredService<INavigator>(), provider.GetRequiredService<WindowResource>());
                created.Opened += (sender, _) =>
                {
                    if (hide)
                    {
                        ((Window)sender!).Hide();
                    }

                    throw new FormatException();
                };
                created.Closing += (_, e) => e.Cancel = veto;
                return created;
            })
            .AddAppShell(shell => shell.ForWindow<ReportWindow>(options =>
                options.DefaultToastDuration = TimeSpan.FromSeconds(12)));
        await using var container = services.BuildServiceProvider(validateScopes: true);
        try
        {
            // Act
            Func<Task> open = () => container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);
            await open.Should().ThrowAsync<FormatException>();

            // Assert
            var window = created.Should().BeOfType<ReportWindow>().Which;
            window.Session.DefaultToastDuration.Should().Be(TimeSpan.FromSeconds(12));
            window.IsVisible.Should().Be(veto && !hide);
            if (veto)
            {
                window.Resource.Disposals.Should().Be(0);
                veto = false;
                window.Close();
            }

            await window.Resource.Released.Task.WaitAsync(_timeout);
            window.Resource.Disposals.Should().Be(1);
        }
        finally
        {
            veto = false;
            if (created is not null && created.Resource.Disposals == 0)
            {
                created.Close();
            }
        }
    }

    [AvaloniaFact]
    public async Task ConstructionFailure_ReleasesDependenciesWithoutShowingAWindow()
    {
        // Arrange
        WindowResource? resource = null;
        var services = new ServiceCollection().AddScoped<WindowResource>()
            .AddScoped<ReportWindow>(provider =>
            {
                resource = provider.GetRequiredService<WindowResource>();
                throw new FormatException();
            }).AddAppShell();
        await using var container = services.BuildServiceProvider(validateScopes: true);

        // Act
        Func<Task> open = () => container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);

        // Assert
        await open.Should().ThrowAsync<FormatException>();
        await resource!.Released.Task.WaitAsync(_timeout);
        resource.Disposals.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task LastWindow_CloseWithoutPendingWork_ReleasesScopeBeforeDispatcherStops()
    {
        // Arrange
        await using var container = new ServiceCollection().AddScoped<WindowResource>()
            .AddAppShell(shell => shell.ForWindow<ReportWindow>(_ => { }))
            .BuildServiceProvider(validateScopes: true);
        var window = await container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);

        // Act
        window.Close();

        // Assert
        // OnLastWindowClose can stop the UI loop without dispatching another callback.
        window.Resource.Disposals.Should().Be(1);
    }

    [AvaloniaFact]
    public async Task Close_DrainsPageLifetimesBeforeWindowDependencies()
    {
        // Arrange
        await using var container = new ServiceCollection().AddScoped<WindowResource>()
            .AddAppShell(shell => shell.ForWindow<ReportWindow>(_ => { }))
            .BuildServiceProvider(validateScopes: true);
        var window = await container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);
        var pending = new PendingRelease();
        try
        {
            var session = window.Session;
            var shell = new AppShell { Session = session };
            shell.Items.Add(new ShellSection { Id = "docs", Content = new ContentPage(), PageTransition = null });
            window.Styles.Add(new ShellTheme());
            shell.Theme = window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
            window.Content = shell;
            window.UpdateLayout();
            var step = new ShellPageContent("owned", Lifetime: pending);
            (await window.Navigator.PushAsync(step).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);

            // Act
            window.Close();
            await pending.Started.Task.WaitAsync(_timeout);

            // Assert
            window.Resource.Disposals.Should().Be(0);
        }
        finally
        {
            pending.Finish.TrySetResult();
            if (window.IsVisible)
            {
                window.Close();
            }
        }

        await window.Resource.Released.Task.WaitAsync(_timeout);
        window.Resource.Disposals.Should().Be(1);
    }

    [Fact]
    public void ForWindow_RejectsSingletonsBeforeTheyCaptureTheRootScope()
    {
        // Arrange
        var services = new ServiceCollection().AddSingleton<ReportWindow>();

        // Act
        Action register = () => services.AddAppShell(shell => shell.ForWindow<ReportWindow>(_ => { }));

        // Assert
        register.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void InvalidSettings_FailDuringConfiguration()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        Action limit = () => services.AddAppShell(shell => shell.MaxPendingNavigations = -1);
        Action lifetime = () => new ServiceCollection().AddAppShell(shell =>
            shell.ForWindow<ReportWindow>(options => options.DefaultToastDuration = TimeSpan.Zero));

        // Assert
        limit.Should().Throw<ArgumentOutOfRangeException>();
        lifetime.Should().Throw<ArgumentOutOfRangeException>();
    }

    [AvaloniaFact]
    public async Task HiddenWindow_CannotReceiveAnotherScopeFromAFactory()
    {
        // Arrange
        ReportWindow? shared = null;
        var services = new ServiceCollection().AddScoped<WindowResource>()
            .AddScoped(provider => shared ??= new ReportWindow(provider.GetRequiredService<AppShellSession>(),
                provider.GetRequiredService<INavigator>(), provider.GetRequiredService<WindowResource>()))
            .AddAppShell();
        await using var container = services.BuildServiceProvider(validateScopes: true);
        var first = await container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);
        try
        {
            first.Hide();

            // Act
            Func<Task> open = () => container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);

            // Assert
            await open.Should().ThrowAsync<InvalidOperationException>();
            first.Resource.Disposals.Should().Be(0);
        }
        finally
        {
            first.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Open_DetectsSingletonRegardlessOfRegistrationOrder(bool configured)
    {
        // Arrange
        var services = new ServiceCollection().AddScoped<WindowResource>();
        if (configured)
        {
            services.AddAppShell(shell => shell.ForWindow<ReportWindow>(_ => { }));
        }
        else
        {
            services.AddAppShell();
        }

        ReportWindow? created = null;
        services.AddSingleton(provider => created = new ReportWindow(provider.GetRequiredService<AppShellSession>(),
            provider.GetRequiredService<INavigator>(), provider.GetRequiredService<WindowResource>()));
        await using var container = services.BuildServiceProvider();
        try
        {
            // Act
            Func<Task> open = () => container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);

            // Assert
            await open.Should().ThrowAsync<InvalidOperationException>();
            created.Should().BeNull();
        }
        finally
        {
            created?.Close();
        }
    }

    [AvaloniaFact]
    public async Task Open_AdditionalScopedRegistration_DoesNotMakeExistingSingletonSafe()
    {
        // Arrange
        var services = new ServiceCollection().AddScoped<WindowResource>().AddSingleton<ReportWindow>().AddAppShell();
        await using var container = services.BuildServiceProvider();
        services.AddScoped<ReportWindow>();
        ReportWindow? window = null;
        try
        {
            // Act
            Func<Task> open = async () =>
            {
                window = await container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);
            };

            // Assert
            await open.Should().ThrowAsync<InvalidOperationException>();
            window.Should().BeNull();
        }
        finally
        {
            window?.Close();
        }
    }

    [AvaloniaFact]
    public async Task Open_AlreadyClosedWindow_ReleasesTheNewScope()
    {
        // Arrange
        WindowResource? resource = null;
        var services = new ServiceCollection().AddScoped<WindowResource>().AddAppShell()
            .AddScoped(provider =>
            {
                resource = provider.GetRequiredService<WindowResource>();
                var window = new ReportWindow(provider.GetRequiredService<AppShellSession>(),
                    provider.GetRequiredService<INavigator>(), resource);
                window.Show();
                window.Close();
                return window;
            });
        await using var container = services.BuildServiceProvider(validateScopes: true);

        // Act
        Func<Task> open = () => container.OpenShellWindowAsync<ReportWindow>().WaitAsync(_timeout);

        // Assert
        await open.Should().ThrowAsync<InvalidOperationException>();
        await resource!.Released.Task.WaitAsync(_timeout);
        resource.Disposals.Should().Be(1);
    }
}
