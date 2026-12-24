namespace AppShell.Avalonia.Tests.Navigation.Registration;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Controls.Layouts;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::Avalonia.Threading;
using Support;

public sealed class ViewMappingTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public void CompiledXaml_OnlyBuildsExplicitlyMappedTypes_AndDoesNotReuseControls()
    {
        // Arrange
        var template = ReadTemplate();
        var viewModel = new TemplateViewModel { Caption = "first" };

        // Act
        var first = template.Build(viewModel);
        var second = template.Build(viewModel);

        // Assert
        template.Match(null).Should().BeFalse();
        template.Match(new object()).Should().BeFalse();
        template.Build(new object()).Should().BeNull();
        template.Match(viewModel).Should().BeTrue();
        first.Should().BeOfType<TemplateView>().Which.DataContext.Should().BeSameAs(viewModel);
        second.Should().NotBeSameAs(first);
    }

    [AvaloniaFact]
    public async Task PageAndChild_UseOneTemplate_AndReturnToTheSameParentWithoutServices()
    {
        // Arrange
        await using var f = new LayoutFixture();
        var themePath = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        f.Window.Resources.MergedDictionaries.Add(new ResourceInclude(themePath) { Source = themePath });
        var content = f.Window.Content;
        f.Window.Content = null;
        var host = new AppShellOverlayHost { Session = f.Session, Content = content };
        host.DataTemplates.Add(ReadTemplate());
        f.Window.Content = host;
        f.Resize(800);
        var page = new TemplateViewModel { Caption = "page" };
        var pushed = await f.Session.Navigation.PushAsync(new ShellPageRequest(page)).WaitAsync(_timeout);
        await Dispatcher.UIThread.InvokeAsync(f.Window.UpdateLayout, DispatcherPriority.Background);
        pushed.Should().Be(NavigationResult.Completed);
        var pageView = f.Shell.GetVisualDescendants().OfType<TemplateView>().Should().ContainSingle().Which;
        var parentView = new TextBox { Text = "draft" };
        var ready = new TaskCompletionSource<OverlayContext<int, bool>>(TaskCreationOptions
            .RunContinuationsAsynchronously);
        var parent = f.Session.Modals.ShowAsync<int, bool>(1, owner =>
        {
            ready.SetResult(owner);
            return parentView;
        });
        var parentContext = await ready.Task.WaitAsync(_timeout);
        await Dispatcher.UIThread.InvokeAsync(f.Window.UpdateLayout, DispatcherPriority.Background);
        var context =
            new TaskCompletionSource<OverlayContext<TemplateViewModel, bool>>(TaskCreationOptions
                .RunContinuationsAsynchronously);
        var childViewModel = new TemplateViewModel { Caption = "details" };

        // Act
        var child = parentContext.ShowChildAsync<TemplateViewModel, bool>(childViewModel, editor =>
        {
            context.SetResult(editor);
            return editor.Input;
        });
        var opened = await context.Task.WaitAsync(_timeout);
        await Dispatcher.UIThread.InvokeAsync(f.Window.UpdateLayout, DispatcherPriority.Background);
        var view = f.Window.GetVisualDescendants().OfType<TemplateView>()
            .Single(current => ReferenceEquals(current.DataContext, childViewModel));
        opened.Complete(true);
        var result = await child.WaitAsync(_timeout);
        await Dispatcher.UIThread.InvokeAsync(f.Window.UpdateLayout, DispatcherPriority.Background);

        // Assert
        view.Should().NotBeSameAs(pageView);
        pageView.DataContext.Should().BeSameAs(page);
        result.Should().Be(new OverlayResult<bool>.Completed(true));
        host.Dialog!.Content.Should().BeSameAs(parentView);
        parent.IsCompleted.Should().BeFalse();
    }

    private static IDataTemplate ReadTemplate()
    {
        var path = new Uri("avares://AppShell.Avalonia.Tests/Navigation/Registration/Support/TemplateResources.axaml");
        return (IDataTemplate)new ResourceInclude(path) { Source = path }.Loaded["ViewMappings"]!;
    }
}
