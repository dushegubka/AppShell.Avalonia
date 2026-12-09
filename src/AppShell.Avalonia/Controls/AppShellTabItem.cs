namespace AppShell.Avalonia.Controls;

using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;

internal sealed class AppShellTabItem : TabItem
{
    protected override Type StyleKeyOverride => typeof(TabItem);

    protected override AutomationPeer OnCreateAutomationPeer() => new TabItemPeer(this);

    private sealed class TabItemPeer : ListItemAutomationPeer, ISelectionItemProvider
    {
        private const string SelectionRequired = "The active shell section cannot be cleared.";
        private const string SingleSelection = "The shell can only select one section.";

        public TabItemPeer(AppShellTabItem owner) : base(owner)
        {
        }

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

                var index = shell.IndexFromContainer(Owner);
                if (index >= 0 && index < shell.ItemsView.Count)
                {
                    shell.SelectItemCommand.Execute(shell.ItemsView[index]);
                }
            }
        }
    }
}
