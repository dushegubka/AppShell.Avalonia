namespace AppShell.Avalonia.Tests.Navigation.Results.Support;

using global::Avalonia.Controls;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using AwesomeAssertions;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class PageResultFixture : IAsyncDisposable
{
    public PageResultFixture()
    {
        Section = new ShellSection { Id = "folders", Content = Root };
        Other = new ShellSection { Id = "other", Content = new ContentPage { Content = "Other" } };
        Shell = new AppShell { Session = Session };
        Shell.Items.Add(Section);
        Shell.Items.Add(Other);
        Window = new Window { Width = 480, Height = 400, Content = Shell };
        Window.Styles.Add(new FluentTheme());
        Shell.Theme = Window.FindResource(typeof(TabControl)).Should().BeOfType<ControlTheme>().Which;
        Window.Show();
        Section.PageTransition = null;
    }

    public AppShellSession Session { get; } = new();
    public ContentPage Root { get; } = new() { Content = "Root" };
    public ContentPage Picker { get; } = new() { Content = "Picker" };
    public ShellSection Section { get; }
    public ShellSection Other { get; }
    public AppShell Shell { get; }
    public Window Window { get; }

    public async Task<(Task<ShellPageResult<TResult>> Result, ShellPageContext<FolderId, TResult> Context)>
        OpenPickerAsync<TResult>(FolderId input, Func<CancellationToken, ValueTask<bool>>? canLeave = null)
    {
        var pushed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Section.Pushed += OnPushed;

        ShellPageContext<FolderId, TResult>? context = null;
        var result = Session.PageResults.PushForResultAsync<FolderId, TResult>(input, pageContext =>
        {
            context = pageContext;
            return new ShellPageContent(Picker, CanLeaveAsync: canLeave);
        });

        try
        {
            await Task.WhenAny(pushed.Task, result);
            Section.CurrentPage.Should().BeSameAs(Picker);
            result.IsCompleted.Should().BeFalse();
            return (result, context!);
        }
        finally
        {
            Section.Pushed -= OnPushed;
        }

        void OnPushed(object? sender, NavigationEventArgs args) => pushed.TrySetResult();
    }

    public async ValueTask DisposeAsync()
    {
        if (Window.IsVisible)
        {
            Window.Close();
        }

        await Session.DisposeAsync();
    }
}
