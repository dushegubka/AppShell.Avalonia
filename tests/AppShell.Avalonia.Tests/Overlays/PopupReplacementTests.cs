namespace AppShell.Avalonia.Tests.Overlays;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Templates;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Popups;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Tests.Lifetimes;
using global::AppShell.Avalonia.Tests.Overlays.Registration.Support;

public sealed class PopupReplacementTests
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(5);

    [AvaloniaFact]
    public async Task ShowChild_ParentTemplateFailsOnRestore_FaultsOwnerAndPreservesChildCancellation()
    {
        // Arrange
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddScoped<PickerDependency>()
            .AddAppShell()
            .BuildServiceProvider(true);
        using var cancel = new CancellationTokenSource();
        using var ownerLifetime = new CancellationTokenSource();
        await using var fixture = new GeneratedOverlayFixture(services);
        var failure = new InvalidOperationException();
        Action cancelChild = cancel.Cancel;
        var builds = 0;
        var editor = new TextBox();
        fixture.Host.PopupTemplate = new FuncDataTemplate<OverlayPresentation>((_, _) =>
            ++builds == 1 ? editor : throw failure);
        OverlayContext<int, bool>? parent = null;
        var owner = fixture.Session.Popups.ShowAsync<int, bool>(fixture.Anchor, 7, context =>
        {
            parent = context;
            return context.Input;
        }, ownerLifetime.Token);
        await fixture.LayoutAsync();
        editor.IsAttachedToVisualTree().Should().BeTrue();
        editor.DetachedFromVisualTree += OnDetached;

        // Act
        try
        {
            var child = parent!.ShowChildAsync(AppShellOverlays.NumberPicker, 42,
                ModalPresentation.Dialog, cancellationToken: cancel.Token);

            // Assert
            var observe = async () => await owner.WaitAsync(_timeout);
            (await observe.Should().ThrowAsync<InvalidOperationException>()).Which.Should().BeSameAs(failure);
            (await child.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(OverlayDismissal.Cancelled));
            fixture.Host.HasModal.Should().BeFalse();
            fixture.Session.Navigation.CanGoBack.Should().BeFalse();
        }
        finally
        {
            editor.DetachedFromVisualTree -= OnDetached;
            await ownerLifetime.CancelAsync();
            await cancel.CancelAsync();
        }

        void OnDetached(object? sender, VisualTreeAttachmentEventArgs args) => cancelChild();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ShowChild_ParentDetachesDuringOpening_CancelsChildWithoutOrphaningTheParent(bool closeWindow)
    {
        // Arrange
        await using var services = new ServiceCollection()
            .AddSingleton<OverlayProbe>()
            .AddScoped<PickerDependency>()
            .AddAppShell()
            .BuildServiceProvider(true);
        using var cancel = new CancellationTokenSource();
        using var ownerLifetime = new CancellationTokenSource();
        await using var fixture = new GeneratedOverlayFixture(services);
        Action interrupt = closeWindow ? fixture.Window.Close : cancel.Cancel;
        var editor = new TextBox();
        OverlayContext<int, bool>? parent = null;
        var owner = fixture.Session.Popups.ShowAsync<int, bool>(fixture.Anchor, 7, context =>
        {
            parent = context;
            return editor;
        }, ownerLifetime.Token);
        await fixture.LayoutAsync();
        editor.IsAttachedToVisualTree().Should().BeTrue();
        editor.DetachedFromVisualTree += OnDetached;

        // Act
        try
        {
            var child = parent!.ShowChildAsync(AppShellOverlays.NumberPicker, 42,
                ModalPresentation.Dialog, cancellationToken: cancel.Token);

            // Assert
            var reason = closeWindow ? OverlayDismissal.HostClosed : OverlayDismissal.Cancelled;
            (await child.WaitAsync(_timeout)).Should().Be(new OverlayResult<string>.Closed(reason));
            fixture.Host.HasDialog.Should().BeFalse();
            if (closeWindow)
            {
                (await owner.WaitAsync(_timeout)).Should()
                    .Be(new OverlayResult<bool>.Closed(OverlayDismissal.HostClosed));
            }
            else
            {
                await fixture.LayoutAsync();
                editor.IsAttachedToVisualTree().Should().BeTrue();
                parent.Complete(true);
                (await owner.WaitAsync(_timeout)).Should().Be(new OverlayResult<bool>.Completed(true));
            }
        }
        finally
        {
            editor.DetachedFromVisualTree -= OnDetached;
            await cancel.CancelAsync();
            await ownerLifetime.CancelAsync();
        }

        void OnDetached(object? sender, VisualTreeAttachmentEventArgs args)
        {
            editor.DetachedFromVisualTree -= OnDetached;
            interrupt();
        }
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ShowDialog_PopupDismissalClosesOrCancelsOwner_DoesNotMountClosedForm(bool closeWindow)
    {
        // Arrange
        await using var fixture = new LifetimeWindow();
        using var cancel = new CancellationTokenSource();
        Action interrupt = closeWindow ? fixture.Window.Close : cancel.Cancel;
        var replaced = false;
        var anchor = new Button { Content = "Open" };
        var id = new PopupAnchorId("picker");
        AppShellOverlayHost.SetPopupAnchor(anchor, id.Value);
        fixture.Section.CurrentPage.Should().BeOfType<ContentPage>().Which.Content = anchor;
        fixture.Window.UpdateLayout();
        var session = fixture.Session;
        var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        session.Navigation.Changed += OnNavigationChanged;

        void OnNavigationChanged(object? sender, NavigationSnapshot snapshot)
        {
            if (snapshot.CanGoBack)
            {
                shown.TrySetResult();
            }
            else if (shown.Task.IsCompleted && !replaced)
            {
                replaced = true;
                interrupt();
            }
        }

        try
        {
            var popup = session.Popups.ShowAsync<int, bool>(id, 1, static context => context.Input);
            await shown.Task.WaitAsync(_timeout);

            // Act
            var dialog = session.Dialogs.ShowAsync<int, bool>(2, static context => context.Input, cancel.Token);
            var reason = closeWindow ? OverlayDismissal.HostClosed : OverlayDismissal.Cancelled;

            // Assert
            (await popup.WaitAsync(_timeout)).Should().Be(new OverlayResult<bool>.Closed(OverlayDismissal.Dismissed));
            (await dialog.WaitAsync(_timeout)).Should().Be(new OverlayResult<bool>.Closed(reason));
        }
        finally
        {
            session.Navigation.Changed -= OnNavigationChanged;
        }

        fixture.Host.HasDialog.Should().BeFalse();
        fixture.Host.IsContentBlocked.Should().BeFalse();
        session.Navigation.CanGoBack.Should().BeFalse();
    }
}
