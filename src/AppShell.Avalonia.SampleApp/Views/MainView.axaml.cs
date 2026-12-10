using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;
using AppShell.Avalonia.Navigation;
using AppShell.Avalonia.Overlays;
using AppShell.Avalonia.SampleApp.Composition;
using AppShell.Avalonia.SampleApp.Examples;
using AppShell.Avalonia.SampleApp.ViewModels;
using Button = Avalonia.Controls.Button;

namespace AppShell.Avalonia.SampleApp.Views;

public sealed partial class MainView : UserControl
{
    private const string ToastText = "Document saved";
    private const string PositionedToastText = "Toast at (24, 96)";
    private const string ConfirmText = "Continue with this action?";
    private const string ConfirmedText = "Action confirmed";
    private const string AlternateThemeKey = "AlternateShellTheme";
    private const string PageRenameConfirmed = "Rename confirmed";
    private const string PageRenameCancelled = "Rename cancelled";
    private const string PageRenameNotOpened = "Rename page unavailable";
    private const string ToastPolicyWaiting = "The ordinary toast appears now. Finish the check to resolve both review notices.";
    private const string ToastPolicyFinished = "The muted review notice was discarded. The important one was shown.";
    private const string ToastPolicyInterrupted = "The background check ended before a decision was applied.";
    private static readonly IToastStackPolicy _newestInputFirst = ToastStackPolicies.Create(
        static toasts => toasts.OrderByDescending(static toast => toast.IsInteractive)
            .ThenByDescending(static toast => toast.ArrivalOrder),
        static (incoming, visible) => incoming.IsInteractive && !visible.IsInteractive);

    private readonly DocumentWorkflow _documents;
    private readonly DocumentFilterDemo _filters;
    private ToastPolicyDemo? _toastPolicyDemo;

    internal static PopupAnchorId RenameAnchor { get; } = new("rename");

    public MainView() : this(SampleComposition.CreateSession())
    {
    }

    internal MainView(AppShellSession session)
        : this(session, new DocumentWorkflow(session.Navigation, session.Dialogs))
    {
    }

    internal MainView(AppShellSession session, DocumentWorkflow documents)
    {
        InitializeComponent();
        Session = session;
        Shell.Session = session;
        Layers.Session = session;
        _documents = documents;
        _filters = new DocumentFilterDemo(session.BottomSheets);
        FilteredDocuments.ItemsSource = _filters.VisibleNames;
        TabPlacementChoice.SelectedIndex = 0;
        ToastCornerChoice.SelectedIndex = 0;
    }

    internal AppShellSession Session { get; }
    internal global::AppShell.Avalonia.Controls.AppShell ShellControl => Shell;
    internal global::AppShell.Avalonia.Overlays.AppShellOverlayHost OverlayHost => Layers;

    private void SwitchLayout(object? sender, RoutedEventArgs args)
    {
        Shell.Theme = AlternateLayout.IsChecked == true ? (ControlTheme)Resources[AlternateThemeKey]! : null;
    }

    private async void OpenDocument(object? sender, RoutedEventArgs args) =>
        await _documents.OpenAsync();

    private async void EditFilters(object? sender, RoutedEventArgs args)
    {
        await _filters.EditAsync();
        FilteredDocuments.ItemsSource = _filters.VisibleNames;
    }

    private async void BackFromFilters(object? sender, RoutedEventArgs args) =>
        await Session.Navigation.GoBackAsync();

    private void ApplyFilters(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: DocumentFilterEditor editor })
        {
            editor.Apply();
        }
    }

    private void ChangeTabPlacement(object? sender, SelectionChangedEventArgs args)
    {
        if (sender is ComboBox { SelectedItem: ComboBoxItem { Tag: Dock placement } })
        {
            Shell.TabStripPlacement = placement;
        }
        else
        {
            Shell.ClearValue(TabControl.TabStripPlacementProperty);
        }
    }

    private void ChangeToastCorner(object? sender, SelectionChangedEventArgs args)
    {
        if (sender is ComboBox { SelectedItem: ComboBoxItem { Tag: ToastCorner corner } })
        {
            Layers.ToastCorner = corner;
        }
    }

    private void ChangeToastStackPosition(object? sender, RoutedEventArgs args)
    {
        Layers.ToastStackPosition = sender is global::Avalonia.Controls.CheckBox { IsChecked: true }
            ? new Point(250, 100)
            : null;
    }

    private void ChangeToastLimit(object? sender, RoutedEventArgs args) =>
        Layers.MaxVisibleToasts = sender is global::Avalonia.Controls.CheckBox { IsChecked: true } ? 2 : null;

    private void ChangeInteractiveToastLimit(object? sender, RoutedEventArgs args) =>
        Layers.MaxVisibleInteractiveToasts = sender is global::Avalonia.Controls.CheckBox { IsChecked: true } ? 1 : null;

    private void ChangeToastStackPolicy(object? sender, RoutedEventArgs args) =>
        Layers.ToastStackPolicy = sender is global::Avalonia.Controls.CheckBox { IsChecked: true }
            ? _newestInputFirst
            : ToastStackPolicies.InteractiveFirst;

    private async void ShowToast(object? sender, RoutedEventArgs args) => await Session.Toasts.Show(ToastText);

    private async void RunToastPolicyDemo(object? sender, RoutedEventArgs args)
    {
        var demo = new ToastPolicyDemo(Session.Toasts);
        var previousPolicy = Layers.ToastStackPolicy;
        _toastPolicyDemo = demo;
        StartToastPolicyDemo.IsEnabled = false;
        ReleaseToastPolicyDemo.IsEnabled = true;
        ToastPolicyStatus.Text = ToastPolicyWaiting;
        Layers.ToastStackPolicy = demo.Policy;

        try
        {
            var result = await demo.RunAsync();
            ToastPolicyStatus.Text = result == OverlayDismissal.DismissedByPolicy
                ? ToastPolicyFinished
                : ToastPolicyInterrupted;
        }
        finally
        {
            if (ReferenceEquals(Layers.ToastStackPolicy, demo.Policy))
            {
                Layers.ToastStackPolicy = previousPolicy;
            }

            _toastPolicyDemo = null;
            StartToastPolicyDemo.IsEnabled = true;
            ReleaseToastPolicyDemo.IsEnabled = false;
        }
    }

    private void FinishToastPolicyDemo(object? sender, RoutedEventArgs args)
    {
        ReleaseToastPolicyDemo.IsEnabled = false;
        _toastPolicyDemo?.Finish();
    }

    private async void ShowPositionedToast(object? sender, RoutedEventArgs args) =>
        await Session.Toasts.ShowAt(PositionedToastText, new Point(24, 96));

    private async void ConfirmAction(object? sender, RoutedEventArgs args)
    {
        if (await Session.Dialogs.ConfirmAsync(ConfirmText))
        {
            await Session.Toasts.Show(ConfirmedText);
        }
    }

    private async void RenameOnPage(object? sender, RoutedEventArgs args)
    {
        var result = await Session.PageResults.PushForResultAsync<string, string>(DocumentName.Text!, context =>
            new ShellPageContent(new PageRenameView { DataContext = new PageRenameEditor(context, Session.Dialogs) }));

        if (result is ShellPageResult<string>.Completed completed)
        {
            DocumentName.Text = completed.Value;
            PageRenameStatus.Text = PageRenameConfirmed;
        }
        else
        {
            PageRenameStatus.Text = result is ShellPageResult<string>.Closed ? PageRenameCancelled : PageRenameNotOpened;
        }

        PageRenameStatus.IsVisible = true;
    }

    private void KeepEditingRename(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: DiscardRenamePrompt prompt })
        {
            prompt.KeepEditing();
        }
    }

    private void DiscardRename(object? sender, RoutedEventArgs args)
    {
        if (sender is Button { DataContext: DiscardRenamePrompt prompt })
        {
            prompt.Discard();
        }
    }

    private async void RenameInDialog(object? sender, RoutedEventArgs args) =>
        ApplyRename(await Session.Dialogs.ShowAsync<string, string>(DocumentName.Text!, CreateRenameEditor));

    private async void RenameAdaptively(object? sender, RoutedEventArgs args) =>
        ApplyRename(await Session.Modals.ShowAsync<string, string>(DocumentName.Text!, CreateRenameEditor,
            new ModalPresentation.Adaptive(700, ModalPlacement.BottomSheet, ModalPlacement.Dialog)));

    private async void RenameInToast(object? sender, RoutedEventArgs args) =>
        ApplyRename(await Session.Toasts.ShowAsync<string, string>(DocumentName.Text!, CreateRenameEditor));

    internal Task PopupRenameOperation { get; private set; } = Task.CompletedTask;

    private async void RenameInPopup(object? sender, RoutedEventArgs args)
    {
        PopupRenameOperation = RenameInPopupAsync();
        await PopupRenameOperation;
    }

    private async Task RenameInPopupAsync() =>
        ApplyRename(await Session.Popups.ShowAsync<string, string>(RenameAnchor, DocumentName.Text!, CreateRenameEditor));

    private static RenameEditor CreateRenameEditor(OverlayContext<string, string> context) => new(context);

    private void ApplyRename(OverlayResult<string> result)
    {
        if (result is OverlayResult<string>.Completed completed)
        {
            DocumentName.Text = completed.Value;
        }
    }
}
