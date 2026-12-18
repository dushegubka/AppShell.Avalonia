namespace AppShell.Avalonia.Navigation.Panes;

using global::AppShell.Avalonia.Notifications;
using System.Windows.Input;

internal sealed class PaneBackCommand : ICommand
{
    private readonly PaneGroup _group;
    private List<PaneHost>? _children;
    private bool _canGoBack;

    internal PaneBackCommand(PaneGroup group)
    {
        _group = group;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) =>
        _group.Host is not { IsVisible: false } && (CanReturn || ActiveChild() is not null);

    private bool CanReturn => _group.Host is not { HasPrimary: false } &&
                              !_group.Primary.IsVisible && _group.Primary.CanSelect;

    public void Execute(object? parameter)
    {
        if (_group.Host is { IsVisible: false })
        {
            return;
        }

        if (ActiveChild() is { } child)
        {
            child.Execute(null);
        }
        else if (CanReturn)
        {
            _group.Primary.Select();
        }
    }

    internal void Register(PaneHost child)
    {
        (_children ??= []).Add(child);
        child.Back.CanExecuteChanged += ChildChanged;
        Refresh();
    }

    internal void Activate(PaneHost child)
    {
        if (_children is { Count: > 1 } children && children[^1] != child && children.Remove(child))
        {
            children.Add(child);
        }

        _group.Host?.Activate();
    }

    internal void Unregister(PaneHost child)
    {
        child.Back.CanExecuteChanged -= ChildChanged;
        _children?.Remove(child);
        Refresh();
    }

    private PaneBackCommand? ActiveChild()
    {
        if (_children is { } children)
        {
            for (var index = children.Count - 1; index >= 0; index--)
            {
                var child = children[index];
                if (child.IsVisible && child.Back.CanExecute(null))
                {
                    return child.Back;
                }
            }
        }

        return null;
    }

    private void ChildChanged(object? sender, EventArgs args) => Refresh();

    internal void Refresh()
    {
        var current = CanExecute(null);
        if (current != _canGoBack)
        {
            _canGoBack = current;
            ObserverDelivery.Notify(CanExecuteChanged, this);
        }
    }
}
