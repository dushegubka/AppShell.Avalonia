namespace AppShell.Avalonia.Tests.Controls.SectionSource.Support;

internal sealed record SectionSourceModel
{
    public SectionSourceModel(string title)
    {
        Title = title;
    }

    public string Title { get; }
}
