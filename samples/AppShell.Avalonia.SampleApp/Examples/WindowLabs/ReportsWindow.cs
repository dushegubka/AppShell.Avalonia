namespace AppShell.Avalonia.SampleApp.Examples.WindowLabs;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class ReportsWindow : Window
{
    public ReportsWindow(AppShellSession session)
    {
        Pane = new LabPane(session, Pick("B  ·  Отчёты", "B  ·  Reports"));
        Content = Pane.View;
    }

    internal LabPane Pane { get; }
}
