namespace AppShell.Avalonia.Navigation;

using System.Windows.Input;
using global::AppShell.Avalonia.Controls;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Threading;

public sealed partial class AppShellSession
{
    private Page? _backPage;
    private ICommand? _backHandler;

    private void ObserveBackHandler(Page? page)
    {
        if (!ReferenceEquals(_backPage, page))
        {
            if (_backPage is not null)
            {
                _backPage.PropertyChanged -= OnBackPageChanged;
                _backPage.Navigating -= OnNativeBackAsync;
            }

            _backPage = page;
            if (page is not null)
            {
                page.PropertyChanged += OnBackPageChanged;
                page.Navigating += OnNativeBackAsync;
                // The native toolbar, Alt+Left and the edge gesture all call NavigationPage.PopAsync.
                // Keep the contextual action ahead of both kinds of leave guard.
                if (_pageLifetimes.FindGuard(page) is { } guard)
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
            Publish();
        }
    }

    private void OnBackAvailabilityChanged(object? sender, EventArgs args)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            Publish();
        }
        else
        {
            Dispatcher.UIThread.Post(Publish);
        }
    }

    private Task OnNativeBackAsync(NavigatingFromEventArgs args)
    {
        if (!args.Cancel && args.NavigationType == NavigationType.Pop &&
            _observedSection is { } section && !ReferenceEquals(_navigation.ExplicitPopSection, section) &&
            section.NavigationStack.Count > 1 &&
            ReferenceEquals(args.DestinationPage, section.NavigationStack[^2]))
        {
            args.Cancel = Overlays.TryDismissTop() || TryHandlePageBack(section);
        }

        return Task.CompletedTask;
    }

    private bool TryHandlePageBack(ShellSection section)
    {
        if (ActivePageOf(section) is not { } page ||
            AppShell.GetBackHandler(page) is not { } command || !command.CanExecute(null))
        {
            return false;
        }

        command.Execute(null);
        Publish();
        return true;
    }
}
