namespace AppShell.Avalonia.SampleApp.Examples.NavigationLabs;

using global::Avalonia.Controls;

internal static class NavigationLabsFactory
{
    internal static Control Create(RecipeId id)
    {
        NavigationLab lab = id switch
        {
            RecipeId.Minimal or RecipeId.Fullscreen or RecipeId.Lazy or RecipeId.SectionReturn
                or RecipeId.SectionStacks => new SectionLab(id),
            RecipeId.Forward or RecipeId.ForwardBranch or RecipeId.Double or RecipeId.Telemetry
                or RecipeId.Selection => new HistoryLab(id),
            RecipeId.Picker or RecipeId.TypedRange => new BookingLab(id),
            RecipeId.Guard or RecipeId.LeaveCheck or RecipeId.AutosaveBack => new EditorLab(id),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        return lab.Build();
    }
}
