namespace AppShell.Avalonia.Tests.Navigation.Regions;

using AwesomeAssertions;
using global::Avalonia.Headless.XUnit;
using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Regions;
using global::AppShell.Avalonia.Tests.Lifetimes;

public sealed class HistoryRetentionTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task ExternalSource_DoesNotKeepRemovedViewModelsAlive()
    {
        // Arrange
        await using var f = new RegionFixture();
        var items = new ItemsControl();
        RegionHistory.SetMinPaneWidth(items, 80);
        RegionHistory.SetSource(items, f.Reader);
        f.Layout.Children.Add(items);
        var probe = new CollectionProbe();
        await OpenViewModelAsync(f.Reader, probe).WaitAsync(_timeout);
        f.Layout.Arrange(new Rect(0, 0, 420, 300));
        items.ItemCount.Should().Be(1);

        // Act
        var external = new[] { "own" };
        items.ItemsSource = external;
        await f.Reader.ReplaceStackAsync(new ShellPageRequest("fresh")).WaitAsync(_timeout);
        f.Window.Window.UpdateLayout();

        // Assert
        await probe.VerifyReleasedAsync().WaitAsync(TimeSpan.FromSeconds(15));
        items.ItemsSource.Should().BeSameAs(external);
        items.ClearValue(ItemsControl.ItemsSourceProperty);
        items.ItemCount.Should().Be(0);
    }

    private static async Task OpenViewModelAsync(NavigationRegion reader, CollectionProbe probe)
    {
        var viewModel = new object();
        probe.Watch(viewModel);
        await reader.PushAsync(new ShellPageRequest(viewModel));
        await reader.PushAsync(new ShellPageRequest("current"));
    }
}
