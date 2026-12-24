namespace AppShell.Avalonia.Tests.Controls.SectionSource.Support;

internal sealed record SectionSourceViewModel
{
    public SectionSourceViewModel(string title)
    {
        Title = title;
    }

    public string Title { get; }
}
