namespace AppShell.Avalonia.Navigation.Regions;

using global::Avalonia.Controls;
using Lifetimes;
using Pages;
using Session;
using State;

internal static class RegionPageFactory
{
    internal static ShellPageContent Create<TViewModel>(NavigationContext session, TViewModel viewModel,
        Func<TViewModel, Page> create,
        IReplayTarget? target = null, object? context = null)
        where TViewModel : class
    {
        var lifetime = viewModel switch
        {
            IAsyncDisposable asyncDisposable => asyncDisposable,
            IDisposable disposable => new SynchronousPageLifetime(disposable),
            _ => null
        };
        try
        {
            var page = create(viewModel);
            // PageOpening takes ownership of the view only after checking its current host.
            return new ShellPageContent(page, Lifetime: lifetime)
            {
                Registration = target is null ? null : session.DescribePage(target, context, viewModel)
            };
        }
        catch
        {
            session.Pages.Discard(lifetime);
            throw;
        }
    }
}
