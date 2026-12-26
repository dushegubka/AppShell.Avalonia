namespace AppShell.Avalonia.SampleApp.Examples.ToastLabs;

using global::Avalonia.Controls;

internal static class ToastLabsFactory
{
    internal static Control Create(RecipeId id)
    {
        var surface = new Border();
        ToastLab? lab = null;
        surface.AttachedToVisualTree += (_, _) =>
        {
            lab = new ToastLab(id);
            surface.Child = lab.View;
        };
        surface.DetachedFromVisualTree += async (_, _) =>
        {
            var previous = lab;
            lab = null;
            surface.Child = null;
            if (previous is not null)
            {
                await previous.DisposeAsync();
            }
        };
        return surface;
    }
}
