namespace AppShell.Avalonia.SampleApp.Examples;

using AppShell.Avalonia.Overlays;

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
        Policy = ToastStackPolicies.Create(
            appliesTo: static toast => toast.Key == _mutedReview || toast.Key == _importantReview,
            execution: ToastStackExecution.Background,
            decide: Decide);
    }

    public IToastStackPolicy Policy { get; }

    public Task<OverlayDismissal> RunAsync()
    {
        var muted = _toasts.Show(_mutedReview, MutedReviewMessage);
        _ = _toasts.Show(_importantReview, ImportantReviewMessage);
        _ = _toasts.Show(OrdinaryMessage, TimeSpan.FromSeconds(10));
        return muted;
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
