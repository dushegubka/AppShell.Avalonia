namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using global::AppShell.Avalonia.SampleApp.Examples;
using global::AppShell.Avalonia.SampleApp.Verification.Actions.Expert;

internal static class ExpertActions
{
    internal static void Verify(RecipeId id, DemoProbe ui)
    {
        Action<DemoProbe> exercise = id switch
        {
            RecipeId.WorkspaceIde => WorkspaceIdeActions.Verify,
            RecipeId.DetachDocument => DetachDocumentActions.Verify,
            RecipeId.LoginRedirect => LoginRedirectActions.Verify,
            RecipeId.TriplePane => TriplePaneActions.Verify,
            RecipeId.CloseReview => CloseReviewActions.Verify,
            RecipeId.BranchWizard => BranchWizardActions.Verify,
            RecipeId.JobCenter => JobCenterActions.Verify,
            RecipeId.PartialRecovery => PartialRecoveryActions.Verify,
            RecipeId.RoleNavigation => RoleNavigationActions.Verify,
            RecipeId.FormCascade => FormCascadeActions.Verify,
            RecipeId.AccountIsolation => AccountIsolationActions.Verify,
            RecipeId.ConcurrentRequests => ConcurrentRequestsActions.Verify,
            RecipeId.ResumeOperation => ResumeOperationActions.Verify,
            RecipeId.FeatureModules => FeatureModulesActions.Verify,
            RecipeId.UnifiedWorkspace => UnifiedWorkspaceActions.Verify,
            _ => throw new ArgumentOutOfRangeException(nameof(id))
        };
        exercise(ui);
    }
}
