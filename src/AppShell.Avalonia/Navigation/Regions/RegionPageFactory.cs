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
            // PageOpening takes ownership of the view only after checking its current host.
            return new ShellPageContent(page, Lifetime: lifetime)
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
