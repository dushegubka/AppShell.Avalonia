namespace AppShell.Avalonia.Controls;

using global::Avalonia;
using global::Avalonia.Animation;
using Transitions;

/// <summary>Applies independent Avalonia animations to the incoming and outgoing visuals.</summary>
/// <remarks>Each animation must be finite. An omitted direction completes immediately.</remarks>
public sealed class KeyFrameTransition : IPageTransition
{
    private const string InfiniteTransition = "Enter and exit animations must have a finite iteration count.";

    internal static void Validate(Animation? animation)
    {
        if (animation?.IterationCount.IsInfinite == true)
        {
            throw new InvalidOperationException(InfiniteTransition);
        }
    }

    /// <summary>Animation for the incoming visual. A drawer can resume numeric opacity and translation
    /// setters in the first frame at zero on normal playback without mutating the shared animation.</summary>
    public Animation? Enter { get; set; }

    /// <summary>Animation for the outgoing visual.</summary>
    public Animation? Exit { get; set; }

    /// <inheritdoc />
    public Task Start(Visual? from, Visual? to, bool forward, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.CompletedTask;
        }

        var enter = to is null ? null : Enter;
        var exit = from is null ? null : Exit;
        // Validate both sides before either animation can acquire a clock.
        Validate(enter);
        Validate(exit);
        if (enter is null)
        {
            return exit is null ? Task.CompletedTask : CompositionTransition.PlayAsync(from!, exit, cancellationToken);
        }

        if (exit is null)
        {
            return CompositionTransition.PlayAsync(to!, enter, cancellationToken);
        }

        return Task.WhenAll(CompositionTransition.PlayAsync(to!, enter, cancellationToken),
            CompositionTransition.PlayAsync(from!, exit, cancellationToken));
    }
}
