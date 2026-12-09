namespace AppShell.Avalonia.Controls;

using global::Avalonia.Automation;
using global::Avalonia.Automation.Peers;
using global::Avalonia.Automation.Provider;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Primitives;
using global::Avalonia.Interactivity;

internal sealed class AppShellTabItem : TabItem
{
    protected override Type StyleKeyOverride => typeof(TabItem);

    protected override AutomationPeer OnCreateAutomationPeer() => new TabItemPeer(this);

    protected override void OnAccessKey(RoutedEventArgs eventArgs)
    {
        if (Parent is not AppShell shell)
        {
            base.OnAccessKey(eventArgs);
            return;
        }

        Focus();
        SelectInShell(shell, this);
        eventArgs.Handled = true;
    }

    private static void SelectInShell(AppShell shell, Control tab)
    {
        var index = shell.IndexFromContainer(tab);
        if (index >= 0 && index < shell.ItemsView.Count)
        {
            shell.SelectItemCommand.Execute(shell.ItemsView[index]);
        }
    }

    private sealed class TabItemPeer : ListItemAutomationPeer, ISelectionItemProvider
    {
        private const string SelectionRequired = "The active shell section cannot be cleared.";
        private const string SingleSelection = "The shell can only select one section.";

        public TabItemPeer(AppShellTabItem owner) : base(owner)
        {
        }

        protected override string? GetNameCore()
        {
            if (Owner.Content is not ShellSection section)
            {
                return base.GetNameCore();
            }

            var name = AutomationProperties.GetName(Owner);
            var title = section.Header switch
            {
                string text when string.IsNullOrWhiteSpace(name) || name == text => text,
                AccessText accessText when string.IsNullOrWhiteSpace(name) => accessText.Text,
                _ => null
            };

            return string.IsNullOrWhiteSpace(title) ? base.GetNameCore() : GetDisplayName(title);
        }

        private static string GetDisplayName(string title)
        {
            // Match AccessText: a single underscore marks the key, two display a literal underscore.
            var index = title.IndexOf('_');
            while (index >= 0 && index < title.Length - 1)
            {
                if (title[index + 1] != '_')
                {
                    title = title.Remove(index, 1);
                    break;
                }

                index = title.IndexOf('_', index + 2);
            }

            return title.Replace("__", "_", StringComparison.Ordinal);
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

                SelectInShell(shell, Owner);
            }
        }
    }
}
