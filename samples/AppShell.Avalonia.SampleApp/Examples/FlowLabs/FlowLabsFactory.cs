namespace AppShell.Avalonia.SampleApp.Examples.FlowLabs;

using global::Avalonia.Controls;

internal static class FlowLabsFactory
{
    internal static Control Create(RecipeId id) => new FlowLab().CreateView(id);
}
