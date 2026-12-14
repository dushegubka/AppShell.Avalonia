namespace AppShell.Avalonia.Navigation.Registration;

using global::Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;

internal static class PageRequestFactory
{
    private const string MissingPageServices =
        "Register the session with AddAppShellSession() or configure PageScopeFactory or PageServices.";

    private const string UnregisteredPage = "The session's page services did not provide a page of type '{0}'.";
    private const string MissingDataScope = "Opening a generated page with input requires a page scope factory.";

    internal static ShellPageRequest Registered(AppShellSession session, Type pageType,
        IAppShellViewModelNavigation? windowNavigation,
        ShellPageOptions? options, object? data) =>
        Mapped(session, services =>
        {
            if (services.GetService(pageType) is not Page page || !pageType.IsInstanceOfType(page))
            {
                throw new InvalidOperationException(string.Format(UnregisteredPage, pageType));
            }

            return page;
        }, windowNavigation, options, data, pageType);

    internal static ShellPageRequest Mapped(AppShellSession session, Func<IServiceProvider, Page> createPage,
        IAppShellViewModelNavigation? windowNavigation, ShellPageOptions? options, object? data = null,
        Type? pageType = null) =>
        new(token =>
        {
            token.ThrowIfCancellationRequested();
            var scope = session.WindowSession.PageScopeFactory?.CreateAsyncScope();
            try
            {
                if (data is not null && scope is null)
                {
                    throw new InvalidOperationException(MissingDataScope);
                }

                var services = scope is { } pageScope
                    ? pageScope.ServiceProvider
                    : session.WindowSession.PageServices ?? throw new InvalidOperationException(MissingPageServices);
                if (data is not null ||
                    scope is not null && (windowNavigation is not null || options?.Group is not null))
                {
                    var context = data is null
                        ? services.GetService<AppShellPageNavigationContext>()
                        : services.GetRequiredService<AppShellPageNavigationContext>();
                    if (context is not null)
                    {
                        context.Navigation = windowNavigation;
                        context.Data = data;
                        context.Group = options?.Group;
                    }
                }

                var page = scope is not null && services.GetService<NavigationEventOwners>() is { } owners
                    ? owners.Create(services, session, createPage)
                    : createPage(services);
                return ValueTask.FromResult(new ShellPageContent(page, Lifetime: scope));
            }
            catch
            {
                session.Pages.Discard(scope);
                throw;
            }
        }) { Options = options, RegisteredPageType = pageType };
}
