namespace AppShell.Avalonia.Navigation.Regions;

using global::Avalonia.Controls;
using Lifetimes;
using Pages;
using Session;
using State;

internal static class RegionPageFactory
{
    internal static ShellPageContent Create<TModel>(NavigationContext session, TModel model, Func<TModel, Page> create,
        IReplayTarget? target = null, object? context = null)
        where TModel : class
    {
        var lifetime = model switch
        {
            IAsyncDisposable asyncDisposable => asyncDisposable,
            IDisposable disposable => new SynchronousPageLifetime(disposable),
            _ => null
        };
        try
        {
            var page = create(model);
            return new ShellPageContent(page, Lifetime: PageLifetimes.GetFactoryPageLifetime(page, lifetime))
            {
                Registration = target is null ? null : session.DescribePage(target, context, model)
            };
        }
        catch
        {
            session.Pages.Discard(lifetime);
            throw;
        }
    }
}
