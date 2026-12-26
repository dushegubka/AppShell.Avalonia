namespace AppShell.Avalonia.SampleApp.Examples;

using global::Avalonia.Controls;

internal static class ExpertCases
{
    internal static Control Create(RecipeId id) => id switch
    {
        RecipeId.WorkspaceIde => new Expert.WorkspaceIde.WorkspaceIdeDemo(),
        RecipeId.DetachDocument when OperatingSystem.IsWindows() => new Expert.DetachDocument.DetachDocumentDemo(),
        RecipeId.LoginRedirect => new Expert.LoginRedirect.LoginRedirectDemo(),
        RecipeId.TriplePane => new Expert.TriplePane.TriplePaneDemo(),
        RecipeId.CloseReview when OperatingSystem.IsWindows() => new Expert.CloseReview.CloseReviewDemo(),
        RecipeId.BranchWizard => new Expert.BranchWizard.BranchWizardDemo(),
        RecipeId.JobCenter => new Expert.JobCenter.JobCenterDemo(),
        RecipeId.PartialRecovery => new Expert.PartialRecovery.PartialRecoveryDemo(),
        RecipeId.RoleNavigation => new Expert.RoleNavigation.RoleNavigationDemo(),
        RecipeId.FormCascade => new Expert.FormCascade.FormCascadeDemo(),
        RecipeId.AccountIsolation => new Expert.AccountIsolation.AccountIsolationDemo(),
        RecipeId.ConcurrentRequests => new Expert.ConcurrentRequests.ConcurrentRequestsDemo(),
        RecipeId.ResumeOperation => new Expert.ResumeOperation.ResumeOperationDemo(),
        RecipeId.FeatureModules => new Expert.FeatureModules.FeatureModulesDemo(),
        RecipeId.UnifiedWorkspace when OperatingSystem.IsWindows() =>
            new Expert.UnifiedWorkspace.UnifiedWorkspaceDemo(),
        _ => throw new PlatformNotSupportedException()
    };
}
