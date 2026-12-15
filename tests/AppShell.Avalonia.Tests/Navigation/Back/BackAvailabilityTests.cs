namespace AppShell.Avalonia.Tests.Navigation.Back;

using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Tests.Controls.Sections.Support;

public sealed class BackAvailabilityTests
{
    [AvaloniaFact(Timeout = 10000)]
    public async Task PopToRoot_CommandChangesDuringRemoval_NeverPublishesAnIntermediatePage()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var nav = fixture.Session.Navigation;
        var root = nav.Current.CurrentContent;
        var command = new Support.SelectionCommand();
        var top = new ContentPage { Content = "top" };
        AppShell.SetBackHandler(top, command);
        await fixture.Section.PushAsync(new ContentPage { Content = "middle" });
        await fixture.Section.PushAsync(top);
        var published = new List<object?>();
        nav.Changed += (_, snapshot) => published.Add(snapshot.CurrentContent);
        top.PropertyChanged += (_, args) =>
        {
            if (args.Property == Page.NavigationProperty && top.Navigation is null)
            {
                command.Select();
            }
        };

        // Act
        await fixture.Section.PopToRootAsync();

        // Assert
        published.Should().ContainSingle().Which.Should().BeSameAs(root);
        nav.Current.CurrentContent.Should().BeSameAs(root);
    }

    [AvaloniaFact(Timeout = 10000)]
    public async Task Push_WithHistory_ChecksContextualCommandOnlyWhenBackIsInvoked()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var command = new CountingCommand();
        var detail = new ContentPage();
        AppShell.SetBackHandler(detail, command);
        var navigation = fixture.Session.Navigation;

        // Act
        var opened = await navigation.PushAsync(new ShellPageRequest(detail));
        var available = navigation.CanGoBack;
        var beforeBack = command.CanExecuteCalls;
        var handled = await navigation.GoBackAsync();

        // Assert
        opened.Should().Be(NavigationResult.Completed);
        available.Should().BeTrue();
        beforeBack.Should().Be(0);
        handled.Should().Be(NavigationResult.Completed);
        command.Parameters.Should().ContainSingle();
        fixture.Section.CurrentPage.Should().BeSameAs(detail);
    }

    [AvaloniaFact(Timeout = 10000)]
    public async Task PopToRoot_RestoresAvailabilityFromRootCommand()
    {
        // Arrange
        await using var fixture = new SectionAttachmentFixture();
        var command = new CountingCommand();
        var root = fixture.Section.CurrentPage!;
        await fixture.Section.PushAsync(new ContentPage());
        AppShell.SetBackHandler(root, command);

        // Act
        await fixture.Section.PopToRootAsync();
        var available = fixture.Session.Navigation.CanGoBack;
        AppShell.SetBackHandler(root, null);

        // Assert
        available.Should().BeTrue();
        fixture.Session.Navigation.CanGoBack.Should().BeFalse();
    }
}
