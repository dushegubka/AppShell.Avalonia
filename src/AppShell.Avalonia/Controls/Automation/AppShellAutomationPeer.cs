namespace AppShell.Avalonia.Controls.Automation;

using global::Avalonia.Automation.Peers;

internal sealed class AppShellAutomationPeer : SelectingItemsControlAutomationPeer
{
    public AppShellAutomationPeer(AppShell owner) : base(owner)
    {
    }

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Tab;
}
