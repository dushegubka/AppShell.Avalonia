namespace AppShell.Avalonia.SampleApp.Examples.Expert.FeatureModules;

using global::AppShell.Avalonia.Navigation.Contracts;

internal sealed class OrderSummary
{
    internal OrderSummary(INavigator navigator)
    {
        Navigator = navigator;
    }

    internal INavigator Navigator { get; }

    internal int Number { get; } = 481;
    internal int Lamps { get; } = 5;
}
