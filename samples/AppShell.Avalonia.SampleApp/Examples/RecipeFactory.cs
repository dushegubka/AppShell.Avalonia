using Avalonia.Controls;

namespace AppShell.Avalonia.SampleApp.Examples;

internal static class RecipeFactory
{
    internal static Control Create(RecipeId id) => Family(id) switch
    {
        RecipeFamily.Expert => ExpertCases.Create(id),
        RecipeFamily.Navigation => NavigationLabs.NavigationLabsFactory.Create(id),
        RecipeFamily.Toast => ToastLabs.ToastLabsFactory.Create(id),
        RecipeFamily.Panel => PanelLabs.PanelLabsFactory.Create(id),
        RecipeFamily.Window => WindowLabs.WindowLabsFactory.Create(id),
        RecipeFamily.Flow => FlowLabs.FlowLabsFactory.Create(id),
        RecipeFamily.Modal => ModalLabs.ModalLabsFactory.Create(id),
        RecipeFamily.Region => RegionLabs.RegionLabsFactory.Create(id),
        RecipeFamily.Menu => MenuLabs.MenuLabsFactory.Create(id),
        RecipeFamily.Life => LifeLabs.LifeLabsFactory.Create(id),
        RecipeFamily.Link => LinkLabs.LinkLabsFactory.Create(id),
        RecipeFamily.State => StateLabs.StateLabsFactory.Create(id),
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };

    internal static RecipeFamily Family(RecipeId id) => id switch
    {
        RecipeId.WorkspaceIde or RecipeId.DetachDocument or RecipeId.LoginRedirect or
            RecipeId.TriplePane or RecipeId.CloseReview or RecipeId.BranchWizard or
            RecipeId.JobCenter or RecipeId.PartialRecovery or RecipeId.RoleNavigation or
            RecipeId.FormCascade or RecipeId.AccountIsolation or RecipeId.ConcurrentRequests or
            RecipeId.ResumeOperation or RecipeId.FeatureModules or RecipeId.UnifiedWorkspace => RecipeFamily.Expert,

        RecipeId.Minimal or RecipeId.Fullscreen or RecipeId.Lazy or
            RecipeId.Guard or RecipeId.Selection or RecipeId.Forward or
            RecipeId.Double or RecipeId.Telemetry or RecipeId.Picker or
            RecipeId.SectionReturn or RecipeId.SectionStacks or RecipeId.LeaveCheck or
            RecipeId.TypedRange or RecipeId.ForwardBranch or RecipeId.AutosaveBack => RecipeFamily.Navigation,

        RecipeId.Scope or RecipeId.Progress or RecipeId.Policy or
            RecipeId.Position or RecipeId.ToastHover or RecipeId.ToastOverload or
            RecipeId.JobKeys or RecipeId.UndoDelete or RecipeId.ToastInput or
            RecipeId.ToastDuration or RecipeId.ToastPriority or RecipeId.ToastPoint or
            RecipeId.ToastOwners or RecipeId.PolicyDuration => RecipeFamily.Toast,

        RecipeId.Shortcut or RecipeId.Filters or RecipeId.Anchor or
            RecipeId.Grip or RecipeId.AdaptiveAddress or RecipeId.GestureSet or
            RecipeId.SheetStops or RecipeId.SheetWidth or RecipeId.RowPopup or
            RecipeId.LostAnchor or RecipeId.PopupSwap => RecipeFamily.Panel,

        RecipeId.Reports or RecipeId.DocumentWindow or RecipeId.WindowFocus or
            RecipeId.WindowDrafts or RecipeId.EditorHandoff => RecipeFamily.Window,

        RecipeId.Checkout or RecipeId.Signup or RecipeId.SkipStep or
            RecipeId.ReturnOrigin or RecipeId.ReuseItem or RecipeId.JoinResult or
            RecipeId.AccountSwitch or RecipeId.HiddenGuard or RecipeId.AccountKeys or
            RecipeId.QueueRetry or RecipeId.AfterNavigation or RecipeId.ResumeWizard => RecipeFamily.Flow,

        RecipeId.Confirm or RecipeId.Members or RecipeId.ChildDraft or
            RecipeId.BusyDialog or RecipeId.DiscardDialog or RecipeId.NestedChain or
            RecipeId.ModalQueue or RecipeId.ParentVisible or RecipeId.PresentationFallback or
            RecipeId.CancelWait or RecipeId.OwnerDialog or RecipeId.DependentLists => RecipeFamily.Modal,

        RecipeId.Split or RecipeId.Mail or RecipeId.TwoRegions or
            RecipeId.LatestSelection or RecipeId.BackRegion or RecipeId.SelectionRollback or
            RecipeId.EditConflict => RecipeFamily.Region,

        RecipeId.Rail or RecipeId.Search or RecipeId.Secondary or
            RecipeId.Motion or RecipeId.Brand or RecipeId.MenuDesign or
            RecipeId.MenuHistory or RecipeId.FourMenus or RecipeId.RightRail or
            RecipeId.Inspector or RecipeId.FourEdges or RecipeId.ContentShade or
            RecipeId.MoreMenu or RecipeId.SectionTree => RecipeFamily.Menu,

        RecipeId.Debounce or RecipeId.FirstLoad or RecipeId.Polling or
            RecipeId.ThreeOperations or RecipeId.SelectionRefresh or RecipeId.RetryRequest or
            RecipeId.ManualRefresh or RecipeId.PauseModal => RecipeFamily.Life,

        RecipeId.Route or RecipeId.FormLink or RecipeId.NestedUrl or
            RecipeId.UnknownLink or RecipeId.RedirectLoop or RecipeId.ShareUri or
            RecipeId.MultiFilter or RecipeId.LinkPreview or RecipeId.ColdLink => RecipeFamily.Link,

        RecipeId.View or RecipeId.Service or RecipeId.AotCheck or
            RecipeId.PageScope or RecipeId.FormConstructor or RecipeId.Restore or
            RecipeId.RestoreStacks or RecipeId.StateMismatch => RecipeFamily.State,
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };
}
