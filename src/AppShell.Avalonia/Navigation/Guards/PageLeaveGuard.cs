namespace AppShell.Avalonia.Navigation.Guards;

using System.Runtime.CompilerServices;
using global::AppShell.Avalonia.Navigation.Lifetimes;
using global::AppShell.Avalonia.Controls;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.VisualTree;

internal sealed class PageLeaveGuard
{
    private static readonly ConditionalWeakTable<Page, PageLeaveGuard> _guards = new();
    private readonly Page _page;
    internal CancellationToken NavigationCancellation { get; set; }
    private bool _waiting;

    private PageLeaveGuard(Page page)
    {
        _page = page;
        page.Navigating += OnNavigatingAsync;
    }

    internal static void Update(Page page)
    {
        if (AppShell.GetCanLeaveCommand(page) is not null)
        {
            _guards.GetValue(page, static owner => new PageLeaveGuard(owner));
        }
        else if (_guards.TryGetValue(page, out var guard))
        {
            page.Navigating -= guard.OnNavigatingAsync;
            _guards.Remove(page);
        }
    }

    internal static void MoveAfterFactoryGuard(Page page)
    {
        if (_guards.TryGetValue(page, out var guard))
        {
            page.Navigating -= guard.OnNavigatingAsync;
            page.Navigating += guard.OnNavigatingAsync;
        }
    }

    internal static bool IsWaiting(Page page) =>
        _guards.TryGetValue(page, out var guard) && guard._waiting;

    internal static PageLeaveCancellation? ObserveCancellation(PageLifetimes pages, Page? page,
        CancellationToken cancellationToken, CancellationToken attachmentToken = default, bool checkBeforePop = false)
    {
        if (page is null || !cancellationToken.CanBeCanceled && !attachmentToken.CanBeCanceled)
        {
            return null;
        }

        _guards.TryGetValue(page, out var command);
        var callback = pages.FindLeaveCallback(page);
        return !checkBeforePop && command is null && callback is null
            ? null
            : new PageLeaveCancellation(command, callback, cancellationToken, attachmentToken,
                checkBeforePop ? page : null);
    }

    internal static Task<bool> CanLeaveAsync(Page page, CancellationToken cancellationToken) =>
        _guards.TryGetValue(page, out var guard) ? guard.CheckAsync(cancellationToken) : Task.FromResult(true);

    private async Task OnNavigatingAsync(NavigatingFromEventArgs args)
    {
        if (!args.Cancel)
        {
            args.Cancel = !await CheckAsync(NavigationCancellation);
        }
    }

    private async Task<bool> CheckAsync(CancellationToken cancellationToken)
    {
        if (_waiting)
        {
            return false;
        }

        if (AppShell.GetCanLeaveCommand(_page) is not { } command)
        {
            return true;
        }

        var attachment = _page.FindAncestorOfType<AppShell>()?.NavigationAttachmentToken ?? default;
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, attachment);
        var host = TopLevel.GetTopLevel(_page);
        var request = new PageLeaveRequest(lifetime.Token);
        _waiting = true;
        _page.DetachedFromVisualTree += Cancel;
        _page.PropertyChanged += OnPropertyChanged;
        if (host is not null)
        {
            host.Closed += Cancel;
        }

        try
        {
            if (lifetime.IsCancellationRequested)
            {
                return false;
            }

            if (!command.CanExecute(request) || lifetime.IsCancellationRequested)
            {
                return false;
            }

            command.Execute(request);
            return await request.WaitForDecisionAsync() && !lifetime.IsCancellationRequested;
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested)
        {
            return false;
        }
        finally
        {
            if (host is not null)
            {
                host.Closed -= Cancel;
            }

            _page.PropertyChanged -= OnPropertyChanged;
            _page.DetachedFromVisualTree -= Cancel;
            _waiting = false;
        }

        void Cancel(object? sender, EventArgs args) => lifetime.Cancel();

        void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
        {
            if (args.Property == AppShell.CanLeaveCommandProperty)
            {
                lifetime.Cancel();
            }
        }
    }
}
