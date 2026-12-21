namespace AppShell.Avalonia.Navigation.Registration;

using global::Avalonia.Controls;
using Contracts;
using Microsoft.Extensions.DependencyInjection;
using Pages;
using Session;
using State;

internal static class PageRequestFactory
{
    private const string MissingPageServices =
        "Register the session with AddAppShellSession() or configure PageScopeFactory or PageServices.";

    private const string UnregisteredPage = "The session's page services did not provide a page of type '{0}'.";
    private const string MissingDataScope = "Opening a generated page with input requires a page scope factory.";

    internal static ShellPageRequest Registered(NavigationContext session, AppShellPageMapping mapping,
        PageOptions? options, object? data)
    {
        if (mapping.Target is IReplayTarget target)
        {
            target.FreezePersistence();
        }

        return Mapped(session, mapping, ResolveMappedPage, options, data, mapping);
    }

    internal static ShellPageRequest Registered(NavigationContext session, Type pageType,
        PageOptions? options, bool lookupInScope) =>
        Mapped(session, pageType, ResolvePage, options, destination: pageType, lookupInScope: lookupInScope);

    private static Page ResolveMappedPage(IServiceProvider services, AppShellPageMapping mapping) =>
        mapping.FromScopedInstance is not null
            ? (Page)services.GetRequiredKeyedService(mapping.PageType, mapping)
            : ResolvePage(services, mapping.PageType);

    private static Page ResolvePage(IServiceProvider services, Type pageType)
    {
        if (services.GetService(pageType) is not Page page || !pageType.IsInstanceOfType(page))
        {
            throw new InvalidOperationException(string.Format(UnregisteredPage, pageType));
        }

        return page;
    }

    internal static ShellPageRequest Mapped<T>(NavigationContext session, T state,
        Func<IServiceProvider, T, Page> createPage, PageOptions? options, object? data = null,
        object? destination = null, string? title = null, Func<CancellationToken, ValueTask<bool>>? canLeave = null,
        bool lookupInScope = false)
        where T : class =>
        new(token =>
        {
            token.ThrowIfCancellationRequested();
            var scope = session.WindowSession.Configuration.PageScopeFactory?.CreateAsyncScope();
            try
            {
                if (data is not null && scope is null)
                {
                    throw new InvalidOperationException(MissingDataScope);
                }

                var services = scope is { } pageScope
                    ? pageScope.ServiceProvider
                    : session.WindowSession.Configuration.PageServices ??
                      throw new InvalidOperationException(MissingPageServices);
                var context = scope is null ? null : services.GetService<NavigationScopeContext>();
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

                AppShellPageMapping? scopedMapping = null;
                if (lookupInScope && context is not null && state is Type pageType &&
                    services.GetService<PageTypeMappings>() is { } pageTypes)
                {
                    var selection = pageTypes.Select(pageType, session.Navigation, out scopedMapping);
                    if (selection != NavigationResult.Completed)
                    {
                        return ValueTask.FromResult(
                            new ShellPageContent(new PageAdmissionFailure(selection), Lifetime: scope));
                    }

                    if (scopedMapping?.Target is IReplayTarget scopedTarget)
                    {
                        scopedTarget.FreezePersistence();
                    }
                }

                var page = scopedMapping is not null
                    ? ResolveMappedPage(services, scopedMapping)
                    : createPage(services, state);

                if (title is not null)
                {
                    page.Header = title;
                }

                RememberedPage? registration = null;
                if ((scopedMapping ?? state as AppShellPageMapping) is { Target: IReplayTarget target } mapping)
                {
                    if (context is null && target.Persistence?.Model is not null)
                    {
                        context = services.GetService<NavigationScopeContext>();
                    }

                    registration = session.DescribePage(target, data, context?.GetRestorableModel(mapping));
                    if (scopedMapping is not null && registration is not null &&
                        services.GetService<IReadOnlyDictionary<Type, AppShellPageMapping>>() is { } mappings)
                    {
                        session.Navigation.InitializePageMappings(mappings);
                    }
                }

                return ValueTask.FromResult(new ShellPageContent(page, title, scope, canLeave)
                {
                    Registration = registration
                });
            }
            catch
            {
                session.Pages.Discard(scope, options?.Group);
                throw;
            }
        }) { Options = options, Destination = destination };
}
