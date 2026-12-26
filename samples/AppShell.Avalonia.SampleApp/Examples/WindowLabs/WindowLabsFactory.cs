namespace AppShell.Avalonia.SampleApp.Examples.WindowLabs;

using global::Avalonia.Controls;

internal static class WindowLabsFactory
{
    internal static Control Create(RecipeId id) => new WindowLab(id).View;
}
