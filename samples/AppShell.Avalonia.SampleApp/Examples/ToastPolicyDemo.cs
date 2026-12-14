namespace AppShell.Avalonia.SampleApp.Examples;

using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Overlays.Toasts;
using global::AppShell.Avalonia.Overlays.Toasts.Plans;
using global::AppShell.Avalonia.Overlays.Toasts.Stack;

internal sealed class ToastPolicyDemo
{
    internal const string MutedReviewMessage = "Muted review notification";
    internal const string ImportantReviewMessage = "Important review notification";
    internal const string OrdinaryMessage = "Document saved immediately";

    private static readonly ToastKey _mutedReview = new("sample-toast-muted-review");
    private static readonly ToastKey _importantReview = new("sample-toast-important-review");
    private readonly IToastService _toasts;
    private readonly TaskCompletionSource _finish = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ToastPolicyDemo(IToastService toasts)
    {
        _toasts = toasts;
        Policy = ToastStackPolicies.Custom(
            appliesTo: static toast => toast.Key == _mutedReview || toast.Key == _importantReview,
            execution: ToastStackExecution.Background,
            decide: Decide,
            defaultDuration: ReviewDuration);
    }

    internal static TimeSpan ReviewDuration { get; } = TimeSpan.FromSeconds(12);

    public IToastStackPolicy Policy { get; }

    public (Task<OverlayDismissal> Muted, Task<OverlayDismissal> Important) Run()
    {
        var muted = _toasts.ShowAsync(_mutedReview, MutedReviewMessage);
        var important = _toasts.ShowAsync(_importantReview, ImportantReviewMessage);
        _ = _toasts.ShowAsync(OrdinaryMessage);
        return (muted, important);
    }

    public void Finish() => _finish.TrySetResult();

    private ToastStackPlan Decide(ToastStackSnapshot snapshot, CancellationToken cancellationToken)
    {
        // This demo pauses the policy on purpose so both stages can be inspected.
        _finish.Task.Wait(cancellationToken);
        var show = new List<ToastId>();
        var dismiss = new List<ToastId>();
        foreach (var toast in snapshot.Items)
        {
            if (toast.Key == _mutedReview)
            {
                dismiss.Add(toast.Id);
            }
            else
            {
                show.Add(toast.Id);
            }
        }

        return new ToastStackPlan(show, dismiss);
    }
}
