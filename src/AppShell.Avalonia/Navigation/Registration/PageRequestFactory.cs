namespace AppShell.Avalonia.Navigation.Registration;

using global::Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;

internal static class PageRequestFactory
{
    private const string MissingPageServices =
        "Register the session with AddAppShellSession() or configure PageScopeFactory or PageServices.";

    private const string UnregisteredPage = "The session's page services did not provide a page of type '{0}'.";
    private const string MissingDataScope = "Opening a generated page with input requires a page scope factory.";

    internal static ShellPageRequest Registered(NavigationContext session, Type pageType,
        PageOptions? options, object? data) =>
        Mapped(session, services =>
        {
            if (services.GetService(pageType) is not Page page || !pageType.IsInstanceOfType(page))
            {
                throw new InvalidOperationException(string.Format(UnregisteredPage, pageType));
            }

            return page;
        }, options, data, pageType);

    internal static ShellPageRequest Mapped(NavigationContext session, Func<IServiceProvider, Page> createPage,
        PageOptions? options, object? data = null,
        Type? pageType = null, string? title = null, Func<CancellationToken, ValueTask<bool>>? canLeave = null) =>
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
                if (scope is not null && services.GetService<AppShellPageNavigationContext>() is { } context)
                {
                    context.Owner = session;
                    context.Data = data;
                    context.Group = options?.Group;
                }
                else if (data is not null)
                {
                    throw new InvalidOperationException(MissingDataScope);
                }

                var page = createPage(services);
                if (title is not null)
                {
                    page.Header = title;
                }

                return ValueTask.FromResult(new ShellPageContent(page, title, scope, canLeave));
            }
            catch
            {
                session.Pages.Discard(scope);
                throw;
            }
        }) { Options = options, RegisteredPageType = pageType };
}
