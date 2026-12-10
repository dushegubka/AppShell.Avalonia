namespace AppShell.Avalonia.SampleApp.Examples;

using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation;

internal sealed class NavigationDemo
{
    private const string ActivityTitle = "Activity";
    private const string EditorTitle = "Editor";
    private const string DetailsTitle = "Details";
    private const string ReviewTitle = "Review";
    private const string ReceiptTitle = "Receipt";
    private const string OpenEditorLabel = "Open editor";
    private const string ShowToastLabel = "Show editor toast";
    private const string OpenDetailsLabel = "Open details";
    private const string OpenReviewLabel = "Open review";
    private const string ReturnToEditorLabel = "Return to editor";
    private const string ReplaceEditorLabel = "Replace editor with receipt";
    private const string EditorToast = "This toast belongs to the editor";

    private readonly IAppShellStackNavigation _navigation;

    public NavigationDemo(IAppShellStackNavigation navigation)
    {
        _navigation = navigation;
    }

    public ValueTask<ShellPageContent> CreateRootAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var page = CreatePage(ActivityTitle, CreateButton(OpenEditorLabel,
            () => _navigation.PushAsync(new ShellPageRequest(CreateEditor()))));
        return ValueTask.FromResult(new ShellPageContent(page));
    }

    private ContentPage CreateEditor() => CreatePage(EditorTitle,
        CreateButton(ShowToastLabel, ShowEditorToastAsync),
        CreateButton(OpenDetailsLabel, OpenDetailsAsync),
        CreateButton(ReplaceEditorLabel,
            () => _navigation.ReplaceAsync(new ShellPageRequest(CreatePage(ReceiptTitle)))));

    private async Task ShowEditorToastAsync()
    {
        if (await _navigation.GetCurrentPageAsync() is { } editor)
        {
            await editor.Toasts.Show(EditorToast, TimeSpan.FromSeconds(15));
        }
    }

    private async Task OpenDetailsAsync()
    {
        if (await _navigation.GetCurrentPageAsync() is { } editor)
        {
            var details = CreatePage(DetailsTitle, CreateButton(OpenReviewLabel, () => OpenReviewAsync(editor)));
            await _navigation.PushAsync(new ShellPageRequest(details));
        }
    }

    private Task OpenReviewAsync(ShellPageScope editor)
    {
        var review = CreatePage(ReviewTitle, CreateButton(ReturnToEditorLabel, () => _navigation.PopToAsync(editor)));
        return _navigation.PushAsync(new ShellPageRequest(review));
    }

    private static ContentPage CreatePage(string title, params Button[] actions)
    {
        var content = new StackPanel { Margin = new Thickness(24), Spacing = 12 };
        content.Children.Add(new TextBlock { Text = title, FontSize = 26 });
        foreach (var action in actions)
        {
            content.Children.Add(action);
        }

        return new ContentPage { Header = title, Content = content };
    }

    private static Button CreateButton(string label, Func<Task> execute)
    {
        var button = new Button { Content = label };
        button.Click += async (_, _) => await execute();
        return button;
    }
}
