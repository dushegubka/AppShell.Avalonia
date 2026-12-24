namespace AppShell.Avalonia.Tests.Navigation.Registration;

using AwesomeAssertions;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Registration;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Tests.Navigation.Pages.Support;
using Support;
using State;
using global::AppShell.Avalonia.Tests.Navigation.ViewModels.Support;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;

public sealed class PageAddressTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    [InlineData(null)]
    public async Task Push_PageTypeViewModelTypeOrAddress_PreservesRestoreKeyDraftAndForward(bool? byPageType)
    {
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        window.Section.ForwardLimit = 1;
        var codec = new IdentityCodec();

        var opened = byPageType switch
        {
            true => await window.Navigation.PushAsync<RestorableEditorPage>().WaitAsync(_timeout),
            false => await window.Navigation.PushViewModelAsync<RestorableEditorViewModel>().WaitAsync(_timeout),
            null => await window.Navigation.PushAsync(AppShellPages.RestorableEditor).WaitAsync(_timeout)
        };

        opened.Should().Be(NavigationResult.Completed);
        var viewModel = (RestorableEditorViewModel)window.Section.CurrentPage!.DataContext!;
        viewModel.Draft = "notes";
        var saved = await window.Session.CaptureAsync(codec).WaitAsync(_timeout);
        saved.Sections["main"].Should().HaveCount(2);
        var page = saved.Sections["main"][1];
        page.RestoreKey.Should().Be("editor");
        page.State!.Value.Value.Should().Be("notes");

        (await window.Navigation.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        window.Navigation.CanGoForward.Should().BeTrue();
        (await window.Navigation.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        window.Section.CurrentPage!.DataContext.Should().BeOfType<RestorableEditorViewModel>().And.NotBeSameAs(viewModel);

        await using var restored = new ShellWindow(services);
        (await restored.Session.RestoreAsync(saved, codec).WaitAsync(_timeout)).Status.Should()
            .Be(NavigationResult.Completed);
        restored.Section.CurrentPage!.DataContext.Should().BeOfType<RestorableEditorViewModel>().Which.Draft.Should()
            .Be("notes");
    }

    [AvaloniaFact]
    public async Task Push_ExistingViewModel_PreservesExternalOwnershipAndCannotReplay()
    {
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        window.Section.ForwardLimit = 1;
        using var viewModel = new RestorableEditorViewModel { Draft = "notes" };

        (await window.Navigation.PushViewModelAsync(viewModel).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);

        window.Section.CurrentPage!.DataContext.Should().BeSameAs(viewModel);
        var saved = await window.Session.CaptureAsync(new IdentityCodec()).WaitAsync(_timeout);
        saved.Sections["main"].Should().ContainSingle();
        (await window.Navigation.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        await window.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        viewModel.IsDisposed.Should().BeFalse();
        (await window.Navigation.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.NoHistory);
    }

    [AvaloniaTheory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task Push_PageTypeHonorsApplicationRegistration(bool generated, bool registerFirst)
    {
        RestorableEditorPage? customPage = null;
        var target = generated
            ? AppShellPages.RestorableEditor
            : ShellPageTarget.ForRegistration<RestorableEditorViewModel>().WithRestoration<string>("editor");
        var registrations = new ServiceCollection();
        if (registerFirst)
        {
            RegisterCustomPage();
        }

        if (generated)
        {
            registrations.AddAppShell();
        }
        else
        {
            registrations.AddAppShellSession(mapping =>
                mapping.MapWithPageScope<RestorableEditorViewModel, RestorableEditorPage>(target,
                    (_, viewModel) => new RestorableEditorPage(viewModel)));
        }

        if (!registerFirst)
        {
            RegisterCustomPage();
        }

        await using var services = registrations.BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        window.Section.ForwardLimit = 1;
        var codec = new IdentityCodec();

        (await window.Navigation.PushAsync<RestorableEditorPage>().WaitAsync(_timeout))
            .Should().Be(NavigationResult.Completed);

        customPage.Should().NotBeNull();
        window.Section.CurrentPage.Should().BeSameAs(customPage);
        var saved = await window.Session.CaptureAsync(codec).WaitAsync(_timeout);
        saved.Sections["main"].Should().ContainSingle();
        (await window.Navigation.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        window.Navigation.CanGoForward.Should().BeFalse();

        (await window.Navigation.PushAsync(target).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        window.Section.CurrentPage.Should().NotBeSameAs(customPage);
        saved = await window.Session.CaptureAsync(codec).WaitAsync(_timeout);
        saved.Sections["main"][1].RestoreKey.Should().Be("editor");

        void RegisterCustomPage() =>
            registrations.AddScoped(_ => customPage = new RestorableEditorPage(new RestorableEditorViewModel()));
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Push_CustomSession_UsesTheActualPageProvider(bool usePageScopeFactory)
    {
        var customPage = new RestorableEditorPage(new RestorableEditorViewModel());
        await using var pageServices = new ServiceCollection()
            .AddSingleton(customPage)
            .BuildServiceProvider(true);
        IServiceProvider borrowedPageProvider = pageServices;
        await using var windowServices = new ServiceCollection()
            .AddScoped<AppShellSession>(_ => usePageScopeFactory
                ? new AppShellSession
                    { PageScopeFactory = borrowedPageProvider.GetRequiredService<IServiceScopeFactory>() }
                : new AppShellSession { PageServices = borrowedPageProvider })
            .AddAppShell()
            .BuildServiceProvider(true);
        await using var window = new ShellWindow(windowServices);

        var result = await window.Navigation.PushAsync<RestorableEditorPage>().WaitAsync(_timeout);

        result.Should().Be(NavigationResult.Completed);
        window.Section.CurrentPage.Should().BeSameAs(customPage);
        var saved = await window.Session.CaptureAsync(new IdentityCodec()).WaitAsync(_timeout);
        saved.Sections["main"].Should().ContainSingle();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Push_ManualSession_UsesThePageProviderMappingsForCaptureAndForward(bool usePageScopeFactory)
    {
        await using var services = new ServiceCollection().AddAppShell().BuildServiceProvider(true);
        await using var scope = services.CreateAsyncScope();
        var scopeFactory = usePageScopeFactory ? services.GetRequiredService<IServiceScopeFactory>() : null;
        var pageProvider = usePageScopeFactory ? null : scope.ServiceProvider;
        await using var fixture = new PageScopeNavigationFixture(pageProvider, scopeFactory);
        fixture.Section.ForwardLimit = 1;
        var codec = new IdentityCodec();
        var navigation = fixture.Session.Navigation;

        (await navigation.PushAsync<RestorableEditorPage>().WaitAsync(_timeout)).Should()
            .Be(NavigationResult.Completed);
        var page = fixture.Section.CurrentPage!;
        var original = (RestorableEditorViewModel)page.DataContext!;
        original.Draft = "notes";
        page.DataContext = null;
        var saved = await fixture.Session.CaptureAsync(codec).WaitAsync(_timeout);

        saved.Sections["main"].Should().HaveCount(2);
        saved.Sections["main"][1].RestoreKey.Should().Be("editor");
        saved.Sections["main"][1].State!.Value.Value.Should().Be("notes");
        (await navigation.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        (await navigation.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);

        await using var nextScope = services.CreateAsyncScope();
        var nextProvider = usePageScopeFactory ? null : nextScope.ServiceProvider;
        await using var restored = new PageScopeNavigationFixture(nextProvider, scopeFactory);
        var result = await restored.Session.RestoreAsync(saved, codec).WaitAsync(_timeout);

        result.Status.Should().Be(NavigationResult.Completed);
        restored.Section.CurrentPage!.DataContext.Should().BeOfType<RestorableEditorViewModel>().Which.Draft.Should()
            .Be("notes");
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Push_DelegatingScopeFactory_UsesTheOpenedScopeForReplayMetadata(bool customRegistration)
    {
        var lifetimes = new List<PageScopeNavigationTrackingLifetime>();
        var registrations = new ServiceCollection()
            .AddScoped<PageScopeNavigationTrackingLifetime>()
            .AddScoped(provider =>
            {
                lifetimes.Add(provider.GetRequiredService<PageScopeNavigationTrackingLifetime>());
                return new RestorableEditorViewModel();
            })
            .AddAppShell();
        if (customRegistration)
        {
            registrations.AddScoped(provider =>
                new RestorableEditorPage(provider.GetRequiredService<RestorableEditorViewModel>()));
        }

        await using var services = registrations.BuildServiceProvider(true);
        var factory = new DelegatingScopeFactory(services.GetRequiredService<IServiceScopeFactory>());
        await using var fixture = new PageScopeNavigationFixture(pageScopeFactory: factory);
        fixture.Section.ForwardLimit = 1;
        var navigation = fixture.Session.Navigation;
        var opened = await navigation.PushAsync<RestorableEditorPage>().WaitAsync(_timeout);

        opened.Should().Be(NavigationResult.Completed);
        factory.CreatedCount.Should().Be(1);
        var page = fixture.Section.CurrentPage!;
        var original = (RestorableEditorViewModel)page.DataContext!;
        original.Draft = "notes";
        page.DataContext = null;
        var state = await fixture.Session.CaptureAsync(new IdentityCodec()).WaitAsync(_timeout);
        (await navigation.GoBackAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        await fixture.Session.WhenPagesReleasedAsync().WaitAsync(_timeout);
        lifetimes.Should().ContainSingle().Which.Released.Should().BeTrue();

        if (customRegistration)
        {
            state.Sections["main"].Should().ContainSingle();
            (await navigation.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.NoHistory);
            factory.CreatedCount.Should().Be(1);
            return;
        }

        state.Sections["main"].Should().HaveCount(2);
        state.Sections["main"][1].RestoreKey.Should().Be("editor");
        state.Sections["main"][1].State!.Value.Value.Should().Be("notes");
        (await navigation.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        fixture.Section.CurrentPage!.DataContext.Should().BeOfType<RestorableEditorViewModel>().And.NotBeSameAs(original);
        factory.CreatedCount.Should().Be(2);
        lifetimes.Should().HaveCount(2);
        lifetimes[1].Released.Should().BeFalse();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Push_PageTypeWithMultipleMappings_RequiresAnExplicitAddress(bool delegateScopes)
    {
        var creations = 0;
        var editor = ShellPageTarget.ForRegistration<RestorableEditorViewModel>();
        var other = ShellPageTarget.ForRegistration<object>();
        await using var services = new ServiceCollection().AddAppShellSession(registration =>
        {
            registration.MapWithPageScope<RestorableEditorViewModel, ContentPage>(editor, (_, viewModel) =>
            {
                creations++;
                return new ContentPage { DataContext = viewModel };
            });
            registration.MapWithPageScope<object, ContentPage>(other, (_, viewModel) =>
            {
                creations++;
                return new ContentPage { DataContext = viewModel };
            });
        }).BuildServiceProvider(true);
        var factory = services.GetRequiredService<IServiceScopeFactory>();
        await using var fixture = new PageScopeNavigationFixture(
            pageScopeFactory: delegateScopes ? new DelegatingScopeFactory(factory) : factory);
        var navigation = fixture.Session.Navigation;

        var result = await navigation.PushAsync<ContentPage>().WaitAsync(_timeout);

        result.Should().Be(NavigationResult.Rejected);
        creations.Should().Be(0);
        fixture.Section.StackDepth.Should().Be(1);
        (await navigation.PushAsync(other).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        creations.Should().Be(1);
        fixture.Section.CurrentPage!.DataContext.Should().BeOfType<object>();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Push_PageTypeWithRequiredInput_RejectsBeforeResolvingViewModel(bool delegateScopes)
    {
        var resolutions = 0;
        await using var services = new ServiceCollection().AddScoped(provider =>
        {
            resolutions++;
            return new FlightStatusViewModel(provider.GetRequiredService<PageContext<int>>(),
                provider.GetRequiredService<INavigator>());
        }).AddAppShell().BuildServiceProvider(true);
        var factory = services.GetRequiredService<IServiceScopeFactory>();
        await using var fixture = new PageScopeNavigationFixture(
            pageScopeFactory: delegateScopes ? new DelegatingScopeFactory(factory) : factory);
        var navigation = fixture.Session.Navigation;

        var result = await navigation.PushAsync<FlightStatusPage>().WaitAsync(_timeout);

        result.Should().Be(NavigationResult.InputRequired);
        resolutions.Should().Be(0);
        fixture.Section.StackDepth.Should().Be(1);
        (await navigation.PushAsync(AppShellPages.FlightStatus, 42).WaitAsync(_timeout))
            .Should().Be(NavigationResult.Completed);
        resolutions.Should().Be(1);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WithRestoration_UsesOriginalAddressForNavigationAndCapture(bool useContainer)
    {
        var address = useContainer
            ? ShellPageTarget.ForRegistration<RestorableEditorViewModel>()
            : ShellPageTarget.Create(_ => new RestorableEditorViewModel(), viewModel => new RestorableEditorPage(viewModel));
        var registered = address.WithRestoration<string>("manual-editor");
        var registrations = new ServiceCollection();
        registrations.AddAppShellSession(mapping =>
        {
            if (useContainer)
            {
                mapping.MapWithPageScope<RestorableEditorViewModel, RestorableEditorPage>(registered,
                    (_, viewModel) => new RestorableEditorPage(viewModel));
            }
        });
        await using var services = registrations.BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        window.Session.RegisterForRestore(registered);

        (await window.Navigation.PushAsync(address).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
        ((RestorableEditorViewModel)window.Section.CurrentPage!.DataContext!).Draft = "draft";
        var saved = await window.Session.CaptureAsync(new IdentityCodec()).WaitAsync(_timeout);

        registered.Should().BeSameAs(address);
        saved.Sections["main"].Should().HaveCount(2);
        saved.Sections["main"][1].RestoreKey.Should().Be("manual-editor");
        saved.Sections["main"][1].State!.Value.Value.Should().Be("draft");
    }

    [Fact]
    public void WithRestoration_RejectsWrongViewModelStateAtConfiguration()
    {
        var registered = ShellPageTarget.ForRegistration<RestorableEditorViewModel>();
        var direct = ShellPageTarget<int>.Create((_, _) => new RestorableEditorViewModel(),
            viewModel => new RestorableEditorPage(viewModel));

        Action configureRegistered = () => registered.WithRestoration<int>("editor");
        Action configureDirect = () => direct.WithRestoration<int>("editor");

        configureRegistered.Should().Throw<ArgumentException>();
        configureDirect.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void WithRestoration_RejectsReplacingConfiguredMetadata()
    {
        var address = ShellPageTarget.ForRegistration<RestorableEditorViewModel>();
        address.WithRestoration<string>("editor", version: 2);

        Action change = () => address.WithRestoration<string>("editor", version: 3);

        change.Should().Throw<InvalidOperationException>();
        address.WithRestoration<string>("editor", version: 2).Should().BeSameAs(address);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WithRestoration_RejectsChangingAnAddressAfterItsFirstOpening(bool useContainer)
    {
        var address = useContainer
            ? ShellPageTarget.ForRegistration<RestorableEditorViewModel>()
            : ShellPageTarget.Create(_ => new RestorableEditorViewModel(), viewModel => new RestorableEditorPage(viewModel));
        await using var services = new ServiceCollection().AddAppShellSession(mapping =>
        {
            if (useContainer)
            {
                mapping.MapWithPageScope<RestorableEditorViewModel, RestorableEditorPage>(address,
                    (_, viewModel) => new RestorableEditorPage(viewModel));
            }
        }).BuildServiceProvider(true);
        await using var window = new ShellWindow(services);
        window.Section.ForwardLimit = 1;
        (await window.Navigation.PushAsync(address).WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);

        Action configure = () => address.WithRestoration<string>("editor");

        configure.Should().Throw<InvalidOperationException>();
        await window.Navigation.GoBackAsync().WaitAsync(_timeout);
        (await window.Navigation.GoForwardAsync().WaitAsync(_timeout)).Should().Be(NavigationResult.Completed);
    }
}
