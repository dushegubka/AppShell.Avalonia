namespace AppShell.Avalonia.Controls.Transitions;

using global::Avalonia;
using global::Avalonia.Animation;
using global::Avalonia.Animation.Easings;
using global::Avalonia.Media;
using global::Avalonia.Rendering.Composition;

/// <summary>A numeric translation and/or opacity timeline. No visual or binding crosses onto the render thread.</summary>
internal sealed class CompositionTrack
{
    private readonly MotionFrame _from;
    private Vector _origin;
    private readonly RenderProgress _progress;
    private readonly (float Cue, MotionFrame Frame, RenderProgress Progress)[] _middle;

    internal CompositionTrack(MotionFrame from, MotionFrame to, Easing easing, TimeSpan duration, int middleCount = 0)
    {
        _from = from;
        End = to;
        Duration = duration;
        _progress = new RenderProgress(easing);
        _middle = middleCount == 0 ? [] : new (float, MotionFrame, RenderProgress)[middleCount];
    }

    internal TimeSpan Duration { get; }
    internal MotionFrame End { get; }
    internal bool Moves => _from.X.HasValue || _from.Y.HasValue;
    internal bool Fades => _from.Opacity.HasValue;

    internal static bool Supports(Easing easing, TimeSpan duration) =>
        duration >= TimeSpan.FromMilliseconds(1) && duration.TotalMilliseconds <= int.MaxValue &&
        easing is LinearEasing or SineEaseInOut or SineEaseOut or SineEaseIn or
            QuadraticEaseIn or QuadraticEaseOut or QuadraticEaseInOut or
            CubicEaseIn or CubicEaseOut or CubicEaseInOut &&
        easing.GetType().Assembly == typeof(Easing).Assembly;

    internal static CompositionTrack? Read(Animation animation)
    {
        var frames = animation.Children;
        if (frames.Count < 2 || animation.Delay != TimeSpan.Zero ||
            animation.PlaybackDirection != PlaybackDirection.Normal ||
            animation.PlaybackBehavior == PlaybackBehavior.OnlyIfVisible ||
            animation.IterationCount.IsInfinite || animation.IterationCount.Value != 1 ||
            animation.SpeedRatio <= 0 || !double.IsFinite(animation.SpeedRatio) ||
            // Avalonia applies easing globally, composition applies it per segment.
            frames.Count > 2 && animation.Easing is not LinearEasing)
        {
            return null;
        }

        var ticks = animation.Duration.Ticks / animation.SpeedRatio;
        if (ticks > TimeSpan.TicksPerMillisecond * (double)int.MaxValue || ticks < TimeSpan.TicksPerMillisecond)
        {
            return null;
        }

        var duration = TimeSpan.FromTicks((long)ticks);
        if (!Supports(animation.Easing, duration) ||
            frames[0].Cue.CueValue != 0 || frames[0].KeyTime != TimeSpan.Zero ||
            (!frames[^1].Cue.CueValue.Equals(1d) && frames[^1].KeyTime != animation.Duration) ||
            !MotionFrame.TryRead(frames[0], out var from) || !MotionFrame.TryRead(frames[^1], out var to) ||
            !from.SameChannels(to))
        {
            return null;
        }

        var track = new CompositionTrack(from, to, animation.Easing, duration, frames.Count - 2);
        var previous = 0f;
        for (var index = 1; index < frames.Count - 1; index++)
        {
            var key = frames[index];
            var cue = (float)(key.KeyTime == TimeSpan.Zero ? key.Cue.CueValue : key.KeyTime / animation.Duration);
            if (!(cue > previous && cue < 1) || !MotionFrame.TryRead(key, out var value) || !from.SameChannels(value))
            {
                return null;
            }

            track._middle[index - 1] = (cue, value, new RenderProgress(animation.Easing));
            previous = cue;
        }

        return track;
    }

    internal MotionFrame Sample(Visual surface)
    {
        var start = _from;
        var current = start;
        foreach (var key in _middle)
        {
            if (key.Progress.Value is { } fraction)
            {
                current = start.Interpolate(key.Frame, fraction);
            }

            start = key.Frame;
        }

        if (_progress.Value is { } progress)
        {
            current = start.Interpolate(End, progress);
        }

        // If a style moved the transform, transfer that movement as well as the animated delta.
        if (surface.RenderTransform is TranslateTransform transform)
        {
            current.X += transform.X - _origin.X;
            current.Y += transform.Y - _origin.Y;
        }

        return current;
    }

    internal void Start(CompositionVisual visual, Visual surface)
    {
        if (Moves)
        {
            var origin = surface.RenderTransform as TranslateTransform;
            _origin = new Vector(origin?.X ?? 0, origin?.Y ?? 0);
            var start = _from.RelativeTo(origin);
            var end = End.RelativeTo(origin);
            var movement = visual.Compositor.CreateVector3DKeyFrameAnimation();
            movement.Duration = Duration;
            movement.InsertKeyFrame(0, start);
            var offset = end == default ? start : end;
            foreach (var key in _middle)
            {
                var value = key.Frame.RelativeTo(origin);
                movement.InsertKeyFrame(key.Cue, value, key.Progress);
                if (offset == default)
                {
                    offset = value;
                }
            }

            movement.InsertKeyFrame(1, end, _progress);
            if (offset != default)
            {
                // Keep a distinct client value so restoring zero also removes a not-yet-committed animation.
                visual.Translation = offset;
                visual.StartAnimation(nameof(CompositionVisual.Translation), movement);
            }
        }

        if (_from.Opacity is { } opacity && End.Opacity is { } endOpacity)
        {
            var fade = visual.Compositor.CreateScalarKeyFrameAnimation();
            fade.Duration = Duration;
            fade.InsertKeyFrame(0, (float)opacity);
            foreach (var key in _middle)
            {
                fade.InsertKeyFrame(key.Cue, (float)key.Frame.Opacity!.Value, key.Progress);
            }

            fade.InsertKeyFrame(1, (float)endOpacity, _progress);
            visual.Opacity = (float)surface.Opacity;
            visual.StartAnimation(nameof(CompositionVisual.Opacity), fade);
        }
    }
}
