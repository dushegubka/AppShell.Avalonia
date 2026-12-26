namespace AppShell.Avalonia.SampleApp.Examples.FlowLabs;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Controls.Sections;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed partial class FlowLab : Border, IAsyncDisposable
{
    private readonly Shell _shell = new()
    {
        HandleSystemBack = false,
        IsAdaptive = false,
        PageTransition = null,
        Session = new global::AppShell.Avalonia.Navigation.Session.AppShellSession { MaxPendingNavigations = 1 }
    };

    private readonly ShellSection _section = new() { Id = "flow", PageTransition = null };
    private readonly TextBlock _status = Note(string.Empty);
    private INavigator Nav => _shell.ShellNavigation;

    internal Control CreateView(RecipeId id)
    {
        var root = id switch
        {
            RecipeId.Checkout => Basket(),
            RecipeId.Signup => Registration(),
            RecipeId.SkipStep => Ticket(),
            RecipeId.ReturnOrigin => Catalog(),
            RecipeId.ReuseItem => Records(false),
            RecipeId.JoinResult => Picker(),
            RecipeId.AccountSwitch => Workspace("A"),
            RecipeId.HiddenGuard => Contracts(),
            RecipeId.AccountKeys => Records(true),
            RecipeId.QueueRetry => Tickets(),
            RecipeId.AfterNavigation => Reports(),
            RecipeId.ResumeWizard => Address(),
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        Shell.SetIsNavigationVisible(_section, false);
        NavigationPage.SetHasNavigationBar(_section, false);
        if (id == RecipeId.JoinResult)
        {
            _section.RootPageRequest = new ShellPageContent(root, CanLeaveAsync: WaitForSecondRequest);
        }
        else
        {
            _section.Content = root;
        }

        _shell.Items.Add(_section);
        _shell.SelectedIndex = 0;
        var back = new Button { Content = Pick("Назад", "Back"), Command = _shell.BackCommand };
        var depth = Note(DepthLabel());

        Nav.Changed += (_, _) =>
        {
            depth.Text = DepthLabel();
            _status.Text = string.Empty;
        };
        _shell.Loaded += (_, _) => depth.Text = DepthLabel();
        var bar = new DockPanel { Children = { back, depth } };
        depth.Margin = new Thickness(12, 0, 0, 0);
        depth.VerticalAlignment = global::Avalonia.Layout.VerticalAlignment.Center;
        var grid = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), RowSpacing = 10 };
        Grid.SetRow(_shell, 1);
        Grid.SetRow(_status, 2);
        grid.Children.Add(bar);
        grid.Children.Add(_shell);
        grid.Children.Add(_status);
        Background = Brushes.White;
        Padding = new Thickness(12);
        Child = grid;
        ClipToBounds = true;
        return this;
    }

    public ValueTask DisposeAsync() => _shell.Session!.DisposeAsync();

    private string DepthLabel() =>
        Pick($"Страниц в стеке · {_section.StackDepth}", $"Stack depth · {_section.StackDepth}");

    private static TextBlock Note(string text) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#465471"), FontSize = 14
    };

    private static ContentPage Screen(string title, string description, params Control[] controls)
    {
        var header = Note(title);
        header.FontSize = 21;
        header.FontWeight = FontWeight.SemiBold;
        header.Foreground = Brush.Parse("#252458");
        var panel = new StackPanel { Spacing = 10, Children = { header, Note(description) } };
        foreach (var control in controls)
        {
            panel.Children.Add(control);
        }

        var page = new ContentPage { Content = new ScrollViewer { Content = panel }, Header = title };
        NavigationPage.SetHasNavigationBar(page, false);
        Shell.SetIsNavigationVisible(page, false);
        return page;
    }

    private Button ActionButton(string caption, Func<Task> execute, bool primary = true)
    {
        var button = new Button { Content = caption };
        if (primary)
        {
            button.Classes.Add("primary");
        }

        button.Click += async (_, _) =>
        {
            button.IsEnabled = false;
            _status.Text = string.Empty;
            try
            {
                await execute();
            }
            catch (Exception error)
            {
                _status.Text = Pick($"Ошибка перехода · {error.Message}", $"Navigation failed · {error.Message}");
            }
            finally
            {
                button.IsEnabled = true;
            }
        };
        return button;
    }

    private Task<NavigationResult> Push(ContentPage page, PageOptions? options = null) =>
        Nav.PushAsync(new ShellPageRequest(page) { Options = options });

    private Task<NavigationResult> Restart(ContentPage page) =>
        Nav.ReplaceStackAsync(new ShellPageRequest(page));
}
