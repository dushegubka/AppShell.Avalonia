namespace AppShell.Avalonia.Tests.Overlays.Registration;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;
using Microsoft.Extensions.DependencyInjection;

public sealed class OverlayResolutionTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task MissingOverlayRegistration_IdentifiesTheTargetAndHowToConfigureIt(bool supplyFactory,
        bool sessionOnly)
    {
        var registrations = new ServiceCollection();
        if (sessionOnly)
        {
            registrations.AddAppShellSession();
        }

        await using var container = registrations.BuildServiceProvider(true);
        await using var session = new AppShellSession
        {
            PageScopeFactory = supplyFactory ? container.GetRequiredService<IServiceScopeFactory>() : null
        };
        var host = new AppShellOverlayHost { Session = session };
        var window = new Window { Content = host };
        window.Show();
        try
        {
            var failure = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                session.Dialogs.ShowAsync(AppShellOverlays.NumberPicker, 42).WaitAsync(_timeout));

            Assert.Contains(nameof(NumberPickerView), failure.Message);
            Assert.Contains("AddAppShell()", failure.Message);
            Assert.False(host.HasDialog);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ScopedWindow_GeneratedOverlayResolvesOwnerBeforeAndAfterReattachment(bool customFactory)
    {
        var registrations = new ServiceCollection();
        if (customFactory)
        {
            registrations.AddScoped(_ => new AppShellSession { MaxPendingNavigations = 3 });
        }

        var probe = new OverlayProbe();
        var owners = new Queue<IOverlayServices>();
        await using var services = registrations.AddSingleton(probe)
            .AddScoped(provider =>
            {
                owners.Enqueue(provider.GetRequiredService<IOverlayServices>());
                return new PickerDependency();
            })
            .AddScoped(provider => new ContentPage { DataContext = provider.GetRequiredService<IOverlayServices>() })
            .AddAppShell().BuildServiceProvider(true);
        await using var fixture = new GeneratedOverlayFixture(services, withNavigation: true);
        var shell = Assert.IsType<AppShell>(fixture.Host.Content);
        var page = Assert.IsType<ContentPage>(shell.SelectedSection!.CurrentPage);
        var region = new NavigationRegion();
        var stack = new NavigationPage { PageTransition = null };
        AppShell.SetRegion(stack, region);
        var local = new AppShellOverlayHost { Region = region, Theme = fixture.Host.Theme, Content = stack };
        page.Content = local;
        await fixture.LayoutAsync();
        Assert.NotNull(fixture.Session.PageScopeFactory);
        Assert.Equal(NavigationResult.Completed, await region.PushAsync<ContentPage>().WaitAsync(_timeout));
        Assert.Same(region.Toasts, Assert.IsAssignableFrom<IOverlayServices>(stack.CurrentPage!.DataContext).Toasts);
        for (var pass = 0; pass < 2; pass++)
        {
            if (pass == 1)
            {
                fixture.Window.Content = null;
                fixture.Window.Content = fixture.Host;
                await fixture.LayoutAsync();
            }

            foreach (var owner in new IOverlayServices[] { fixture.Session.Navigation, region })
            {
                var result = owner.Dialogs.ShowAsync(AppShellOverlays.NumberPicker, pass);
                await fixture.LayoutAsync();
                if (result.IsCompleted)
                {
                    Assert.Fail($"Unexpected overlay completion: {await result}");
                }

                var vm = await probe.Opened.Reader.ReadAsync().AsTask().WaitAsync(_timeout);
                Assert.Same(owner, vm.Navigation);
                Assert.Same(owner.Toasts, owners.Dequeue().Toasts);
                Assert.Equal(owner == region, local.HasDialog);
                Assert.Equal(owner != region, fixture.Host.HasDialog);
                vm.Accept();
                Assert.IsType<OverlayResult<string>.Completed>(await result.WaitAsync(_timeout));
                Assert.True(vm.Dependency.IsDisposed);
            }
        }
    }
}
