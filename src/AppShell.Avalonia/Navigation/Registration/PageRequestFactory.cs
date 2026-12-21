namespace AppShell.Avalonia.Navigation.Registration;

using global::Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using State;

internal static class PageRequestFactory
{
    private const string MissingPageServices =
        "Register the session with AddAppShellSession() or configure PageScopeFactory or PageServices.";

    private const string UnregisteredPage = "The session's page services did not provide a page of type '{0}'.";
    private const string MissingDataScope = "Opening a generated page with input requires a page scope factory.";

    internal static ShellPageRequest Registered(NavigationContext session, AppShellPageMapping mapping,
        PageOptions? options, object? data) =>
        mapping.FromScopedInstance is not null
            ? Mapped(session, mapping, static (provider, entry) =>
                (Page)provider.GetRequiredKeyedService(entry.PageType, entry), options, data, mapping)
            : Registered(session, mapping.PageType, options, data, mapping);

    internal static ShellPageRequest Registered(NavigationContext session, Type pageType,
        PageOptions? options, object? data, AppShellPageMapping? mapping = null) =>
        Mapped(session, pageType, static (services, type) =>
        {
            if (services.GetService(type) is not Page page || !type.IsInstanceOfType(page))
            {
                throw new InvalidOperationException(string.Format(UnregisteredPage, type));
            }

            return page;
        }, options, data, mapping ?? (object)pageType);

    internal static ShellPageRequest Mapped<T>(NavigationContext session, T state,
        Func<IServiceProvider, T, Page> createPage, PageOptions? options, object? data = null,
        object? destination = null, string? title = null, Func<CancellationToken, ValueTask<bool>>? canLeave = null)
        where T : class =>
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
                var context = scope is null ? null : services.GetService<AppShellPageNavigationContext>();
                if (context is not null)
                {
                    context.Owner = session;
                    context.Data = data;
                    context.Group = options?.Group;
                }
                else if (data is not null)
                {
                    throw new InvalidOperationException(MissingDataScope);
                }

                var page = createPage(services, state);

                if (title is not null)
                {
                    page.Header = title;
                }

                return ValueTask.FromResult(new ShellPageContent(page, title, scope, canLeave)
                {
                    Registration = state is AppShellPageMapping { Target: IReplayTarget target }
                        ? session.DescribePage(target, data, context?.RestorableModel)
                        : null
                });
            }
            catch
            {
                session.Pages.Discard(scope, options?.Group);
                throw;
            }
        }) { Options = options, Destination = destination };
}
