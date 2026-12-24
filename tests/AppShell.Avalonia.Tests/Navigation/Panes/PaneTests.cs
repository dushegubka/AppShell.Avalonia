namespace AppShell.Avalonia.Tests.Navigation.Panes;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Threading;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Panes;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Themes;

public sealed class PaneTests
{
    [AvaloniaTheory]
    [InlineData(639, false, false)]
    [InlineData(640, true, false)]
    [InlineData(999, true, false)]
    [InlineData(1000, true, true)]
    public void Xaml_UsesLocalWidth_WithoutLayoutCodeInViewModel(int width, bool folders, bool reader)
    {
        // Arrange
        var mail = new MailLayout { DataContext = new MailboxViewModel(), Width = width };
        var window = Show(mail);
        try
        {
            // Act
            window.UpdateLayout();

            // Assert
            mail.Messages.IsVisible.Should().BeTrue();
            mail.Folders.IsVisible.Should().Be(folders);
            mail.Reader.IsVisible.Should().Be(reader);
            mail.Body.ColumnDefinitions[0].ActualWidth.Should().Be(folders ? 180 : 0);
            mail.Body.ColumnDefinitions[4].ActualWidth.Should().Be(reader ? 300 : 0);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Selection_ChangesAndBack_RetainsDraftAndDoesNotReopenOnRefresh()
    {
        // Arrange
        var viewModel = new MailboxViewModel();
        var mail = new MailLayout { DataContext = viewModel, Width = 480 };
        await using var session = new AppShellSession();
        var shell = new AppShell { Session = session, SelectedIndex = 0 };
        shell.Items.Add(new ShellSection { Id = "inbox", Content = mail });
        var window = Show(shell);
        try
        {
            // Act
            mail.Body.Bounds.Width.Should().Be(480);
            mail.Reader.IsVisible.Should().BeFalse();
            viewModel.SelectedMessage = 12;
            viewModel.Refresh();
            mail.Reader.IsVisible.Should().BeTrue();
            mail.Reader.Text = "draft";
            var result = await session.Navigation.GoBackAsync(TestContext.Current.CancellationToken)
                .WaitAsync(TimeSpan.FromSeconds(4), TestContext.Current.CancellationToken);
            mail.Reader.IsVisible.Should().BeFalse();
            viewModel.Refresh();

            // Assert
            result.Should().Be(NavigationResult.Completed);
            mail.Messages.IsVisible.Should().BeTrue();
            mail.Reader.IsVisible.Should().BeFalse();
            mail.OpenReader.Command!.Execute(null);
            mail.Reader.IsVisible.Should().BeTrue();
            mail.Parent.Should().NotBeNull();
            mail.Width = 1080;
            window.UpdateLayout();
            mail.Messages.IsVisible.Should().BeTrue();
            session.Navigation.CanGoBack.Should().BeFalse();
            mail.Width = 480;
            window.UpdateLayout();
            mail.Reader.IsVisible.Should().BeTrue();
            mail.Reader.Text.Should().Be("draft");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void RevokedAccess_ReturnsToPrimary_AndIgnoresNavigationToDisabledPane()
    {
        // Arrange
        var viewModel = new MailboxViewModel();
        var mail = new MailLayout { DataContext = viewModel, Width = 460 };
        var window = Show(mail);
        try
        {
            var command = mail.OpenReader.Command!;
            command.Execute(null);
            mail.Reader.IsVisible.Should().BeTrue();

            // Act
            viewModel.CanRead = false;
            viewModel.SelectedMessage = 3;
            viewModel.Refresh();
            command.Execute(null);

            // Assert
            command.CanExecute(null).Should().BeFalse();
            mail.Messages.IsVisible.Should().BeTrue();
            mail.Reader.IsVisible.Should().BeFalse();
            viewModel.CanRead = true;
            viewModel.Refresh();
            mail.Reader.IsVisible.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void PlainPanels_SelectionAndRemoval_AreLocalToTheirOwnGroup()
    {
        // Arrange
        var source = new Panel();
        var other = new Panel();
        var primary = new Border();
        var inspector = new Border();
        var dashboard = new Border();
        Pane.SetIsPrimary(primary, true);
        Pane.SetIsPrimary(dashboard, true);
        Pane.SetMinSharedWidth(inspector, 800);
        source.Children.Add(primary);
        source.Children.Add(inspector);
        other.Children.Add(dashboard);
        var window = Show(new StackPanel { Width = 460, Children = { source, other } });
        try
        {
            // Act
            var previous = Pane.GetState(inspector)!;
            previous.Select();
            primary.IsVisible.Should().BeFalse();
            dashboard.IsVisible.Should().BeTrue();
            source.Children.Remove(inspector);
            other.Children.Add(inspector);
            window.UpdateLayout();
            previous.Select();

            // Assert
            primary.IsVisible.Should().BeTrue();
            inspector.IsVisible.Should().BeFalse();
            Pane.GetState(inspector)!.Select();
            dashboard.IsVisible.Should().BeFalse();
            primary.IsVisible.Should().BeTrue();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ChangeThreshold_WhileViewingDetail_PreservesSelectionAndRestoresWidth()
    {
        // Arrange
        var mail = new MailLayout { DataContext = new MailboxViewModel(), Width = 760 };
        var window = Show(mail);
        try
        {
            mail.OpenReader.Command!.Execute(null);
            var active = Pane.GetState(mail.Reader);

            // Act
            Pane.SetMinSharedWidth(mail.Reader, 720);
            window.UpdateLayout();
            mail.Body.ColumnDefinitions[4].ActualWidth.Should().Be(300);
            Pane.SetMinSharedWidth(mail.Reader, 900);
            window.UpdateLayout();

            // Assert
            Pane.GetState(mail.Reader).Should().BeSameAs(active);
            mail.Reader.IsVisible.Should().BeTrue();
            mail.Messages.IsVisible.Should().BeFalse();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void RemoveLastPane_RestoresOriginalColumnAndReleasesGroup()
    {
        // Arrange
        var panel = new Grid { Width = 420, ColumnDefinitions = new ColumnDefinitions("225") };
        var child = new Border();
        panel.Children.Add(child);
        Pane.SetMinSharedWidth(child, 600);
        var window = Show(panel);
        try
        {
            panel.ColumnDefinitions[0].Width.Value.Should().Be(0);

            // Act
            Pane.SetMinSharedWidth(child, null);

            // Assert
            panel.ColumnDefinitions[0].Width.Value.Should().Be(225);
            child.IsVisible.Should().BeTrue();
            Pane.GetState(child).Should().BeNull();
            Pane.GetGroup(panel).Should().BeNull();
        }
        finally
        {
            window.Close();
        }
    }

    internal static Window Show(Control content)
    {
        var window = new Window { Width = 1240, Height = 620 };
        window.Styles.Add(new ShellTheme());
        if (content is AppShell shell)
        {
            shell.Theme = (global::Avalonia.Styling.ControlTheme)window.FindResource(typeof(TabControl))!;
        }

        window.Content = content;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }
}
