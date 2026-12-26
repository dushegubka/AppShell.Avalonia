namespace AppShell.Avalonia.SampleApp.Examples.Expert.FeatureModules;

using global::AppShell.Avalonia.Navigation.Contracts;

internal sealed class StockItem
{
    internal StockItem(INavigator navigator)
    {
        Navigator = navigator;
    }

    internal INavigator Navigator { get; }

    internal int Quantity { get; private set; } = 12;

    internal void Receive(int quantity) => Quantity += quantity;
}
