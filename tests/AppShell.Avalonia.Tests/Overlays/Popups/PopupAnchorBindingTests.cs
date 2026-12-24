namespace AppShell.Avalonia.Tests.Overlays.Popups;

using System.Text.Json;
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
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void AnchorId_RejectsWhitespaceFromCodeAndJson(string value)
    {
        // Arrange
        var json = JsonSerializer.Serialize(new { Value = value });

        // Act
        Action construct = () => _ = new PopupAnchorId(value);
        Action parse = () => _ = PopupAnchorId.Parse(value);
        Action deserialize = () => _ = JsonSerializer.Deserialize<PopupAnchorId>(json);

        // Assert
        construct.Should().Throw<ArgumentException>();
        parse.Should().Throw<ArgumentException>();
        deserialize.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AnchorId_JsonRoundTripPreservesIdentity()
    {
        // Arrange
        var anchor = new PopupAnchorId("search");

        // Act
        var result = JsonSerializer.Deserialize<PopupAnchorId>(JsonSerializer.Serialize(anchor));

        // Assert
        result.Should().Be(anchor);
    }

    [AvaloniaFact]
    public async Task DefaultAnchor_IsRejectedByPopupServiceAndAttachedProperty()
    {
        // Arrange
        await using var session = new AppShellSession();
        var popups = session.Popups;
        var control = new Button();
        PopupAnchorId invalid = default;

        // Act
        Action setAnchor = () => AppShellOverlayHost.SetPopupAnchor(control, invalid);
        Func<Task> show = () => popups.ShowAsync<int, bool>(invalid, 42, static _ => new TextBox());

        // Assert
        setAnchor.Should().Throw<ArgumentException>();
        await show.Should().ThrowAsync<ArgumentException>().WaitAsync(TimeSpan.FromSeconds(5));
        AppShellOverlayHost.GetPopupAnchor(control).Should().BeNull();
    }

    [AvaloniaFact]
    public void CompiledBinding_DefaultAnchorIsNotApplied()
    {
        // Arrange
        var view = new AnchorView();

        // Act
        view.DataContext = new FilterAnchorsViewModel { Current = default(PopupAnchorId) };

        // Assert
        AppShellOverlayHost.GetPopupAnchor(view.Children.Single(button => button.Name == "Bound")).Should().BeNull();
    }

    [AvaloniaFact]
    public void CompiledMarkup_BindsLiteralsTypedMembersAndNullableValues()
    {
        // Arrange
        var view = new AnchorView();
        var anchors = new FilterAnchorsViewModel { Current = new PopupAnchorId("sort") };

        // Act
        view.DataContext = anchors;
        AttachedProperty<PopupAnchorId?> property = AppShellOverlayHost.PopupAnchorProperty;

        // Assert
        view.Children.Select(button => button.GetValue(property)).Should()
            .Equal(new PopupAnchorId("filters"), FilterAnchorsViewModel.Search, anchors.Current);
        view.DataContext = null;
        view.Children.Select(AppShellOverlayHost.GetPopupAnchor).Should()
            .Equal(new PopupAnchorId("filters"), FilterAnchorsViewModel.Search, null);
    }

    [AvaloniaFact]
    public void GetPopupAnchor_UsesTypedOrdinalIdentity()
    {
        // Arrange
        var view = new AnchorView();

        // Act
        var anchor = AppShellOverlayHost.GetPopupAnchor(view.Children.Single(button => button.Name == "Shared"));

        // Assert
        anchor.Should().Be(FilterAnchorsViewModel.Search);
        anchor.Should().NotBe(new PopupAnchorId("Search"));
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
            var open = session.Popups.ShowAsync<int, bool>(FilterAnchorsViewModel.Search, 42, static _ => new TextBox());
            Dispatcher.UIThread.RunJobs();
            open.IsCompleted.Should().BeFalse();
            var shared =
                view.Children.Single(button => AppShellOverlayHost.GetPopupAnchor(button) == FilterAnchorsViewModel.Search);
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
