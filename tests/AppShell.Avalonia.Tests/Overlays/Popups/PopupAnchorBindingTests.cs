namespace AppShell.Avalonia.Tests.Overlays.Popups;

using AwesomeAssertions;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Themes;

public sealed class PopupAnchorBindingTests
{
    [AvaloniaFact]
    public void CompiledMarkup_BindsLiteralsTypedMembersAndNullableValues()
    {
        // Arrange
        var view = new AnchorView();
        var anchors = new FilterAnchors { Current = new PopupAnchorId("sort") };

        // Act
        view.DataContext = anchors;
        AttachedProperty<PopupAnchorId?> property = AppShellOverlayHost.PopupAnchorProperty;

        // Assert
        view.Children.Select(button => button.GetValue(property)).Should()
            .Equal(new PopupAnchorId("filters"), FilterAnchors.Search, anchors.Current);
        view.DataContext = null;
        view.Children.Select(AppShellOverlayHost.GetPopupAnchor).Should()
            .Equal(new PopupAnchorId("filters"), FilterAnchors.Search, null);
    }

    [AvaloniaFact]
    public void GetPopupAnchor_ExistingStringComparison_UsesOrdinalIdentity()
    {
        // Arrange
        var view = new AnchorView();

        // Act
        var anchor = AppShellOverlayHost.GetPopupAnchor(view.Children.Single(button => button.Name == "Shared"));

        // Assert
        (anchor == FilterAnchors.Search.Value).Should().BeTrue();
        (anchor != "Search").Should().BeTrue();
        (FilterAnchors.Search.Value == anchor).Should().BeTrue();
        ("Search" != anchor).Should().BeTrue();
        (anchor == null).Should().BeFalse();
    }

    [AvaloniaFact]
    public async Task ShowAsync_StaticAnchorOpensAndClearingItClosesTheSamePopup()
    {
        // Arrange
        await using var session = new AppShellSession();
        var view = new AnchorView();
        var host = new AppShellOverlayHost
        {
            Session = session,
            Template = new FuncControlTemplate<AppShellOverlayHost>((_, _) => view)
        };
        var window = new Window { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new ShellTheme());
        window.Show();
        try
        {
            // Act
            var open = session.Popups.ShowAsync<int, bool>(FilterAnchors.Search, 42, static _ => new TextBox());
            Dispatcher.UIThread.RunJobs();
            open.IsCompleted.Should().BeFalse();
            var shared =
                view.Children.Single(button => AppShellOverlayHost.GetPopupAnchor(button) == FilterAnchors.Search);
            AppShellOverlayHost.SetPopupAnchor(shared, null);

            // Assert
            var result = await open.WaitAsync(TimeSpan.FromSeconds(5));
            result.Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.AnchorUnavailable));
        }
        finally
        {
            window.Close();
        }
    }
}
