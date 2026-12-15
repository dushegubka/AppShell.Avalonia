namespace AppShell.Avalonia.Navigation.Session;

using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

/// <summary>Reuses the native event handlers as the active stack changes.</summary>
internal sealed class ActiveStackObserver
{
    private readonly NavigationContext _session;
    private readonly EventHandler<AvaloniaPropertyChangedEventArgs> _propertyChanged;
    private readonly EventHandler<NavigationEventArgs> _stackChanged;
    private readonly EventHandler<PageInsertedEventArgs> _inserted;
    private readonly EventHandler<PageRemovedEventArgs> _removed;
    private readonly EventHandler<ModalPushedEventArgs> _modalPushed;
    private readonly EventHandler<ModalPoppedEventArgs> _modalPopped;

    internal ActiveStackObserver(NavigationContext session)
    {
        _session = session;
        _propertyChanged = OnSectionPropertyChanged;
        _stackChanged = OnStackChanged;
        _inserted = OnStackChanged;
        _removed = OnStackChanged;
        _modalPushed = OnStackChanged;
        _modalPopped = OnStackChanged;
    }

    internal NavigationPage? Current { get; private set; }

    internal void Observe(NavigationPage? section)
    {
        if (Current is { } previous)
        {
            previous.PropertyChanged -= _propertyChanged;
            previous.Pushed -= _stackChanged;
            previous.Popped -= _stackChanged;
            previous.PoppedToRoot -= _stackChanged;
            previous.PageInserted -= _inserted;
            previous.PageRemoved -= _removed;
            previous.ModalPushed -= _modalPushed;
            previous.ModalPopped -= _modalPopped;
        }

        Current = section;
        if (section is null)
        {
            return;
        }

        section.PropertyChanged += _propertyChanged;
        section.Pushed += _stackChanged;
        section.Popped += _stackChanged;
        section.PoppedToRoot += _stackChanged;
        section.PageInserted += _inserted;
        section.PageRemoved += _removed;
        section.ModalPushed += _modalPushed;
        section.ModalPopped += _modalPopped;
    }

    private void OnStackChanged(object? sender, EventArgs args) => _session.Publish();

    private void OnSectionPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is not NavigationPage section || !ReferenceEquals(section, Current))
        {
            return;
        }

        if (args.Property == AppShell.LifecycleProperty)
        {
            _session.RefreshLifecycle();
        }
        else if (args.Property == NavigationPage.ContentProperty || args.Property == ShellSection.IdProperty ||
                 args.Property == NavigationPage.IsNavigatingProperty && !section.IsNavigating)
        {
            _session.Publish();
        }
        else if (args.Property == ShellSection.RootPageRequestProperty && section is ShellSection root &&
                 _session.AttachedShell is { } host)
        {
            _session.Roots.ReconcileOpeningRoots(host);
            _ = _session.Roots.EnsureSectionRootAsync(root);
        }
    }
}
