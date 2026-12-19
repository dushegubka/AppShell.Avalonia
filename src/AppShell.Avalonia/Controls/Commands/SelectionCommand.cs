namespace AppShell.Avalonia.Controls.Commands;

using global::AppShell.Avalonia.Notifications;
using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;

internal sealed class SelectionCommand : ICommand
{
    private readonly AppShell _shell;
    private readonly HashSet<ShellSection> _observedSections = new(ReferenceEqualityComparer.Instance);

    public SelectionCommand(AppShell shell)
    {
        _shell = shell;
    }

    public event EventHandler? CanExecuteChanged;

    public void ObserveSections(IReadOnlyList<ShellNavigationItem> items)
    {
        foreach (var section in _observedSections)
        {
            section.PropertyChanged -= OnSectionPropertyChanged;
        }

        _observedSections.Clear();
        foreach (var item in items)
        {
            if (_observedSections.Add(item.Section))
            {
                item.Section.PropertyChanged += OnSectionPropertyChanged;
            }
        }
    }

    public void Invalidate() => ObserverDelivery.Notify(CanExecuteChanged, this);

    public bool CanExecute(object? parameter) => parameter is not null && _shell.IndexOfSectionItem(parameter) >= 0 &&
                                                 _shell.ResolveSection(parameter) is { } section &&
                                                 section.IsAvailable;

    public void Execute(object? parameter)
    {
        if (parameter is not null && CanExecute(parameter))
        {
            _shell.Sections.SelectRequestedItem(parameter, reselect: true);
        }
    }

    private void OnSectionPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.Property == ShellSection.GroupProperty)
        {
            _shell.RefreshGroups();
        }
        else if (args.Property == TabbedPage.IsTabEnabledProperty)
        {
            _shell.RefreshGroupAvailability();
        }
        else if (args.Property == ShellSection.BackTargetProperty && ReferenceEquals(sender, _shell.SelectedSection))
        {
            _shell.AttachedSession?.Publish();
        }
    }
}
