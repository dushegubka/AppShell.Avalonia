using Avalonia.Controls;

namespace AppShell.Avalonia.SampleApp.Examples;

internal static class RecipeFactory
{
    internal static Control Create(RecipeId id) => id switch
    {
        RecipeId.Minimal or RecipeId.Fullscreen or RecipeId.Lazy or
            RecipeId.Guard or RecipeId.Selection or RecipeId.Forward or
            RecipeId.Double or RecipeId.Telemetry or RecipeId.Picker or
            RecipeId.SectionReturn or RecipeId.SectionStacks or RecipeId.LeaveCheck or
            RecipeId.TypedRange or RecipeId.ForwardBranch or RecipeId.AutosaveBack =>
            NavigationLabs.NavigationLabsFactory.Create(id),

        RecipeId.Scope or RecipeId.Progress or RecipeId.Policy or
            RecipeId.Position or RecipeId.ToastHover or RecipeId.ToastOverload or
            RecipeId.JobKeys or RecipeId.UndoDelete or RecipeId.ToastInput or
            RecipeId.ToastDuration or RecipeId.ToastPriority or RecipeId.ToastPoint or
            RecipeId.ToastOwners or RecipeId.PolicyDuration =>
            ToastLabs.ToastLabsFactory.Create(id),

        RecipeId.Shortcut or RecipeId.Filters or RecipeId.Anchor or
            RecipeId.Grip or RecipeId.AdaptiveAddress or RecipeId.GestureSet or
            RecipeId.SheetStops or RecipeId.SheetWidth or RecipeId.RowPopup or
            RecipeId.LostAnchor or RecipeId.PopupSwap =>
            PanelLabs.PanelLabsFactory.Create(id),

        RecipeId.Reports or RecipeId.DocumentWindow or RecipeId.WindowFocus or
            RecipeId.WindowDrafts or RecipeId.EditorHandoff =>
            WindowLabs.WindowLabsFactory.Create(id),

        RecipeId.Checkout or RecipeId.Signup or RecipeId.SkipStep or
            RecipeId.ReturnOrigin or RecipeId.ReuseItem or RecipeId.JoinResult or
            RecipeId.AccountSwitch or RecipeId.HiddenGuard or RecipeId.AccountKeys or
            RecipeId.QueueRetry or RecipeId.AfterNavigation or RecipeId.ResumeWizard =>
            FlowLabs.FlowLabsFactory.Create(id),

        RecipeId.Confirm or RecipeId.Members or RecipeId.ChildDraft or
            RecipeId.BusyDialog or RecipeId.DiscardDialog or RecipeId.NestedChain or
            RecipeId.ModalQueue or RecipeId.ParentVisible or RecipeId.PresentationFallback or
            RecipeId.CancelWait or RecipeId.OwnerDialog or RecipeId.DependentLists =>
            ModalLabs.ModalLabsFactory.Create(id),

        RecipeId.Split or RecipeId.Mail or RecipeId.TwoRegions or
            RecipeId.LatestSelection or RecipeId.BackRegion or RecipeId.SelectionRollback or
            RecipeId.EditConflict =>
            RegionLabs.RegionLabsFactory.Create(id),

        RecipeId.Rail or RecipeId.Search or RecipeId.Secondary or
            RecipeId.Motion or RecipeId.Brand or RecipeId.MenuDesign or
            RecipeId.MenuHistory or RecipeId.FourMenus or RecipeId.RightRail or
            RecipeId.Inspector or RecipeId.FourEdges or RecipeId.ContentShade or
            RecipeId.MoreMenu or RecipeId.SectionTree =>
            MenuLabs.MenuLabsFactory.Create(id),

        RecipeId.Debounce or RecipeId.FirstLoad or RecipeId.Polling or
            RecipeId.ThreeOperations or RecipeId.SelectionRefresh or RecipeId.RetryRequest or
            RecipeId.ManualRefresh or RecipeId.PauseModal =>
            LifeLabs.LifeLabsFactory.Create(id),

        RecipeId.Route or RecipeId.FormLink or RecipeId.NestedUrl or
            RecipeId.UnknownLink or RecipeId.RedirectLoop or RecipeId.ShareUri or
            RecipeId.MultiFilter or RecipeId.LinkPreview or RecipeId.ColdLink =>
            LinkLabs.LinkLabsFactory.Create(id),

        RecipeId.View or RecipeId.Service or RecipeId.AotCheck or
            RecipeId.PageScope or RecipeId.FormConstructor or RecipeId.Restore or
            RecipeId.RestoreStacks or RecipeId.StateMismatch =>
            StateLabs.StateLabsFactory.Create(id),
        _ => throw new ArgumentOutOfRangeException(nameof(id))
    };
}
