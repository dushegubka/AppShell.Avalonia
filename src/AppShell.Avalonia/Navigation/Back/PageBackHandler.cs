namespace AppShell.Avalonia.Navigation.Back;

using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class PageBackHandler
{
    private Page? _backPage;
    private ICommand? _backHandler;

    internal bool CanHandle => _backHandler?.CanExecute(null) == true;

    private readonly NavigationContext _session;
    private readonly EventHandler<AvaloniaPropertyChangedEventArgs> _pageChanged;
    private readonly Func<NavigatingFromEventArgs, Task> _nativeBack;

    internal PageBackHandler(NavigationContext session)
    {
        _session = session;
        _pageChanged = OnBackPageChanged;
        _nativeBack = OnNativeBackAsync;
    }

    internal void ObserveBackHandler(Page? page)
    {
        if (!ReferenceEquals(_backPage, page))
        {
            if (_backPage is not null)
            {
                _backPage.PropertyChanged -= _pageChanged;
                _backPage.Navigating -= _nativeBack;
            }

            _backPage = page;
            if (page is not null)
            {
                page.PropertyChanged += _pageChanged;
                page.Navigating += _nativeBack;
                // The native toolbar, Alt+Left and the edge gesture all call NavigationPage.PopAsync.
                // Keep the contextual action ahead of both kinds of leave guard.
                if (_session.Pages.FindGuard(page) is { } guard)
                {
                    page.Navigating -= guard;
                    page.Navigating += guard;
                }

                PageLeaveGuard.MoveAfterFactoryGuard(page);
            }
        }

        var command = page is null ? null : AppShell.GetBackHandler(page);
        if (ReferenceEquals(command, _backHandler))
        {
            return;
        }

        if (_backHandler is not null)
        {
            _backHandler.CanExecuteChanged -= OnBackAvailabilityChanged;
        }

        _backHandler = command;
        if (command is not null)
        {
            command.CanExecuteChanged += OnBackAvailabilityChanged;
        }
    }

    private void OnBackPageChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == AppShell.BackHandlerProperty)
        {
            _session.Publish();
        }
    }

    private void OnBackAvailabilityChanged(object? sender, EventArgs args)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            _session.Publish();
        }
        else
        {
            Dispatcher.UIThread.Post(_session.Publish);
        }
    }

    private Task OnNativeBackAsync(NavigatingFromEventArgs args)
    {
        if (!args.Cancel && args.NavigationType == NavigationType.Pop &&
            _session.ObservedSection is { } section &&
            !ReferenceEquals(_session.Navigator.ExplicitPopSection, section) &&
            section.IsPreviousPage(args.DestinationPage))
        {
            if (_session.Regions is { CanGoBack: true } regions)
            {
                return regions.ForwardNativeBackAsync(args);
            }

            args.Cancel = _session.TryDismissTop() is not null || TryHandlePageBack(section);
        }

        return Task.CompletedTask;
    }

    internal bool TryHandlePageBack(NavigationPage section)
    {
        if (NavigationContext.ActivePageOf(section) is not { } page ||
            AppShell.GetBackHandler(page) is not { } command || !command.CanExecute(null))
        {
            return false;
        }

        command.Execute(null);
        _session.Publish();
        return true;
    }
}
