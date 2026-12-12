namespace AppShell.Avalonia.Controls.Sections;

using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;

internal sealed class TabItemPeer : ListItemAutomationPeer, ISelectionItemProvider
{
    private const string SelectionRequired = "The active shell section cannot be cleared.";
    private const string SingleSelection = "The shell can only select one section.";

    public TabItemPeer(AppShellTabItem owner) : base(owner)
    {
    }

    protected override string? GetNameCore() =>
        ((AppShellTabItem)Owner).GetSectionDisplayName() ?? base.GetNameCore();

    void ISelectionItemProvider.Select() => RequestSelection();

    void ISelectionItemProvider.AddToSelection() => RequestSelection(add: true);

    void ISelectionItemProvider.RemoveFromSelection()
    {
        EnsureEnabled();
        if (IsSelected)
        {
            throw new InvalidOperationException(SelectionRequired);
        }
    }

    private void RequestSelection(bool add = false)
    {
        EnsureEnabled();
        if (Owner.Parent is AppShell shell)
        {
            if (add && !IsSelected && shell.SelectedIndex >= 0)
            {
                throw new InvalidOperationException(SingleSelection);
            }

            if (!IsSelected)
            {
                AppShellTabItem.SelectInShell(shell, Owner);
            }
        }
    }
}
