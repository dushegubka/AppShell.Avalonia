namespace AppShell.Avalonia.Meridian.ViewModels.Timeline;

using global::AppShell.Avalonia.Meridian.Traffic;

public sealed record Block(
    Flight Flight,
    double X,
    double Y,
    double Width,
    bool Selected,
    bool Past,
    bool Next,
    bool Boarding)
{
    public bool ShowCode => Width > 54;
}
