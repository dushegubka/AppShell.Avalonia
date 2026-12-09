namespace AppShell.Avalonia;

using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Threading;

/// <summary>Exposes navigation for one shell to view models and composition roots.</summary>
public sealed class AppShellSession
{
    private const string AlreadyHosted = "This AppShellSession is already attached to another shell.";
    private readonly TaskNavigation _navigation;
    private AppShell? _host;
    private ShellSection? _observedSection;

    public AppShellSession()
    {
        _navigation = new TaskNavigation(this);
        Overlays.Changed += Publish;
    }

    public IAppShellNavigation Navigation => _navigation;
    internal OverlayServices Overlays { get; } = new();
    public IDialogService Dialogs => Overlays;
    public IToastService Toasts => Overlays;
    public IPopupService Popups => Overlays;

    internal void Attach(AppShell host)
    {
        if (_host is not null && !ReferenceEquals(_host, host))
        {
            throw new InvalidOperationException(AlreadyHosted);
        }

        _host = host;
    }

    internal void Detach(AppShell host)
    {
        if (ReferenceEquals(_host, host))
        {
            _host = null;
            UpdateSelection();
        }
    }

    internal void UpdateSelection()
    {
        var section = _host?.SelectedSection;
        if (!ReferenceEquals(section, _observedSection))
        {
            if (_observedSection is { } previous)
            {
                previous.PropertyChanged -= OnSectionPropertyChanged;
                previous.Pushed -= OnStackChanged;
                previous.Popped -= OnStackChanged;
                previous.PoppedToRoot -= OnStackChanged;
                previous.PageInserted -= OnStackChanged;
                previous.PageRemoved -= OnStackChanged;
                previous.ModalPushed -= OnStackChanged;
                previous.ModalPopped -= OnStackChanged;
            }

            _observedSection = section;
            if (section is not null)
            {
                section.PropertyChanged += OnSectionPropertyChanged;
                section.Pushed += OnStackChanged;
                section.Popped += OnStackChanged;
                section.PoppedToRoot += OnStackChanged;
                section.PageInserted += OnStackChanged;
                section.PageRemoved += OnStackChanged;
                section.ModalPushed += OnStackChanged;
                section.ModalPopped += OnStackChanged;
            }
        }

        Publish();
    }

    private void OnStackChanged(object? sender, EventArgs args) => Publish();

    private void OnSectionPropertyChanged(object? sender, global::Avalonia.AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == NavigationPage.ContentProperty || args.Property == ShellSection.IdProperty)
        {
            Publish();
        }
    }

    private void Publish()
    {
        var section = _observedSection;
        var page = section?.ModalStack.LastOrDefault() ?? section?.NavigationStack.LastOrDefault();
        var content = page is ContentPage contentPage ? contentPage.Content : page;
        _navigation.Publish(new NavigationSnapshot(
            section?.Id is { } id ? new ShellSectionId(id) : null, content,
            Overlays.CanDismissTop ||
            section is not null && (section.ModalStack.Count > 0 || section.NavigationStack.Count > 1)));
    }

    private sealed class TaskNavigation : IAppShellNavigation
    {
        private readonly AppShellSession _session;
        private readonly SemaphoreSlim _gate = new(1, 1);
        private NavigationSnapshot _current = new(null, null, false);

        public TaskNavigation(AppShellSession session)
        {
            _session = session;
        }

        public NavigationSnapshot Current => Volatile.Read(ref _current);
        public bool CanGoBack => Current.CanGoBack;
        public event EventHandler<NavigationSnapshot>? Changed;

        public Task<NavigationResult> SelectSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default) =>
            DispatchAsync(host =>
            {
                if (!TryFindSection(host, section, out var index, out var target) || target is null)
                {
                    return Task.FromResult(NavigationResult.UnknownSection);
                }

                if (!TabbedPage.GetIsTabEnabled(target))
                {
                    return Task.FromResult(NavigationResult.Rejected);
                }

                host.SetCurrentValue(SelectingItemsControl.SelectedIndexProperty, index);
                return Task.FromResult(host.SelectedIndex == index ? NavigationResult.Completed : NavigationResult.Rejected);
            }, cancellationToken);

        public Task<NavigationResult> PushAsync(ShellPageRequest page, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(page);
            return DispatchAsync(async host =>
            {
                if (host.SelectedSection is not { } section)
                {
                    return NavigationResult.UnknownSection;
                }

                var target = page.Content as Page ?? new ContentPage { Content = page.Content, Header = page.Title };
                await section.PushAsync(target);
                return ReferenceEquals(section.NavigationStack.LastOrDefault(), target)
                    ? NavigationResult.Completed : NavigationResult.Rejected;
            }, cancellationToken);
        }

        public async Task<NavigationResult> GoBackAsync(CancellationToken cancellationToken = default)
        {
            if (await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return _session.Overlays.TryDismissTop();
                }))
            {
                return NavigationResult.Completed;
            }

            return await DispatchAsync(async host =>
            {
                if (_session.Overlays.TryDismissTop())
                {
                    return NavigationResult.Completed;
                }

                if (host.SelectedSection is not { } section)
                {
                    return NavigationResult.NoHistory;
                }

                if (section.ModalStack.Count > 0)
                {
                    return await section.PopModalAsync() is null ? NavigationResult.Rejected : NavigationResult.Completed;
                }

                if (!section.CanGoBack)
                {
                    return NavigationResult.NoHistory;
                }

                return await section.PopAsync() is null ? NavigationResult.Rejected : NavigationResult.Completed;
            }, cancellationToken).ConfigureAwait(false);
        }

        public Task<NavigationResult> ResetSectionAsync(ShellSectionId section, CancellationToken cancellationToken = default) =>
            DispatchAsync(async host =>
            {
                if (!TryFindSection(host, section, out _, out var target) || target is null)
                {
                    return NavigationResult.UnknownSection;
                }

                await target.PopToRootAsync();
                return target.NavigationStack.Count <= 1 ? NavigationResult.Completed : NavigationResult.Rejected;
            }, cancellationToken);

        internal void Publish(NavigationSnapshot snapshot)
        {
            if (_current.Section != snapshot.Section || _current.CanGoBack != snapshot.CanGoBack ||
                !ReferenceEquals(_current.CurrentContent, snapshot.CurrentContent))
            {
                Volatile.Write(ref _current, snapshot);
                Changed?.Invoke(this, snapshot);
            }
        }

        private async Task<NavigationResult> DispatchAsync(Func<AppShell, Task<NavigationResult>> operation, CancellationToken cancellationToken)
        {
            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                return await Dispatcher.UIThread.InvokeAsync(async () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (_session._host is not { } host)
                    {
                        return NavigationResult.HostUnavailable;
                    }

                    var result = await operation(host);
                    _session.UpdateSelection();
                    return result;
                }).ConfigureAwait(false);
            }
            finally
            {
                _gate.Release();
            }
        }

        private static bool TryFindSection(AppShell host, ShellSectionId id, out int index, out ShellSection? section)
        {
            index = -1;
            section = null;
            if (string.IsNullOrEmpty(id.Value))
            {
                return false;
            }

            var position = 0;
            foreach (var item in host.ItemsView)
            {
                if (host.ResolveSection(item) is { } candidate &&
                    string.Equals(candidate.Id, id.Value, StringComparison.Ordinal))
                {
                    if (section is not null)
                    {
                        return false;
                    }

                    index = position;
                    section = candidate;
                }

                position++;
            }

            return section is not null;
        }
    }
}
