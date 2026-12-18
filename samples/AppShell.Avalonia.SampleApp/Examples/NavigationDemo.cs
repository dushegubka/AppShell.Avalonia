namespace AppShell.Avalonia.SampleApp.Examples;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Lifetimes;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;

internal sealed class NavigationDemo
{
    internal const string Title = "Navigation demo";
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
    private const string OpenSettingsDetailsLabel = "Open settings details in Settings";
    private const string SettingsDetailsTitle = "Settings details";
    private const string BackToSettingsLabel = "Back to Settings";
    private const string ReopenEditorLabel = "Reopen the same editor";
    private const string BackWithTransitionLabel = "Back with custom transition";
    private static readonly ShellPageKey _editorKey = new(DemoDestination.Editor);
    private static readonly ShellSectionId _settingsSection = new("settings");

    private static readonly ShellPageTransitions _defaultEditorTransitions =
        new(new CrossFade(TimeSpan.FromMilliseconds(180)), new CrossFade(TimeSpan.FromMilliseconds(120)));

    private readonly INavigator _navigation;
    private readonly ShellPageTransitions _editorTransitions;

    public NavigationDemo(INavigator navigation, ShellPageTransitions? editorTransitions = null)
    {
        _navigation = navigation;
        _editorTransitions = editorTransitions ?? _defaultEditorTransitions;
    }

    public ValueTask<ShellPageContent> CreateRootAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var page = CreatePage(Title,
            CreateButton(OpenEditorLabel, OpenEditorAsync),
            CreateButton(OpenSettingsDetailsLabel, OpenSettingsDetailsAsync));
        return ValueTask.FromResult(new ShellPageContent(page));
    }

    private Task OpenEditorAsync() => _navigation.PushAsync(new ShellPageRequest(_ =>
        ValueTask.FromResult(new ShellPageContent(CreateEditor())))
    {
        Options = new PageOptions
        {
            Key = _editorKey,
            Reuse = ShellPageReuse.PopToExisting,
            Transitions = _editorTransitions
        }
    });

    private Task OpenSettingsDetailsAsync() => _navigation.PushAsync(new ShellPageRequest(
        CreatePage(SettingsDetailsTitle, CreateButton(BackToSettingsLabel, () => _navigation.GoBackAsync())))
    {
        Options = new PageOptions
        {
            Section = _settingsSection,
            ReturnToPreviousSectionOnBack = true
        }
    });

    private ContentPage CreateEditor() => CreatePage(EditorTitle,
        CreateButton(ShowToastLabel, ShowEditorToastAsync),
        CreateButton(OpenDetailsLabel, OpenDetailsAsync),
        CreateButton(BackWithTransitionLabel, () => _navigation.GoBackAsync()),
        CreateButton(ReplaceEditorLabel,
            () => _navigation.ReplaceAsync(new ShellPageRequest(CreatePage(ReceiptTitle)))));

    private async Task ShowEditorToastAsync()
    {
        if (await _navigation.GetCurrentPageScopeAsync() is { } editor)
        {
            await editor.Toasts.ShowAsync(EditorToast, TimeSpan.FromSeconds(15));
        }
    }

    private async Task OpenDetailsAsync()
    {
        if (await _navigation.GetCurrentPageScopeAsync() is { } editor)
        {
            var details = CreatePage(DetailsTitle, CreateButton(OpenReviewLabel, () => OpenReviewAsync(editor)));
            await _navigation.PushAsync(new ShellPageRequest(details));
        }
    }

    private Task OpenReviewAsync(ShellPageScope editor)
    {
        var review = CreatePage(ReviewTitle,
            CreateButton(ReturnToEditorLabel, () => _navigation.PopToAsync(editor)),
            CreateButton(ReopenEditorLabel, OpenEditorAsync));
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

        return new ContentPage { Header = title, Content = new ScrollViewer { Content = content } };
    }

    private static Button CreateButton(string label, Func<Task> execute)
    {
        var button = new Button { Content = label };
        button.Click += async (_, _) => await execute();
        return button;
    }
}
