namespace AppShell.Avalonia.SampleApp.Verification.Actions;

using System.Diagnostics;
using global::AppShell.Avalonia.SampleApp.Views.Catalog;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Headless;
using global::Avalonia.Input;
using global::Avalonia.Threading;
using global::Avalonia.VisualTree;

internal sealed class DemoProbe
{
    internal DemoProbe(Window window, Control root)
    {
        Window = window;
        Root = root;
    }

    internal Window Window { get; }
    internal Control Root { get; }

    internal IEnumerable<T> All<T>() where T : Control =>
        Window.GetVisualDescendants().Prepend(Window).OfType<T>().Where(item => item.IsEffectivelyVisible &&
            (Root == item || Root.IsVisualAncestorOf(item) || item.FindAncestorOfType<ExampleView>() is null));

    internal bool Has(string substring) => All<Control>().Any(item => Text(item)?.Contains(substring, StringComparison.OrdinalIgnoreCase) == true);

    internal Button Button(string text)
    {
        var button = All<Button>().FirstOrDefault(candidate => Text(candidate) == text ||
            candidate.GetVisualDescendants().OfType<TextBlock>().Any(label => label.IsEffectivelyVisible && label.Text == text));
        return button ?? throw new InvalidOperationException($"Button '{text}' not found. {Summary()}");
    }

    internal void Click(string text) => Click(Button(text));

    internal void Click(Button button)
    {
        button.BringIntoView();
        Pump();
        Wait(() => button.IsEffectivelyEnabled && button.IsEffectivelyVisible && button.Bounds.Width > 0 &&
            button.Bounds.Height > 0, $"Unavailable button: {button.Content}");
        if (button.Focus(NavigationMethod.Tab) && button.IsFocused)
        {
            Window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            Window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        }
        else
        {
            var point = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), Window)
                        ?? throw new InvalidOperationException("Button has no position");
            Window.MouseDown(point, MouseButton.Left);
            Window.MouseUp(point, MouseButton.Left);
        }
        Pump();
    }

    internal void Enter(TextBox input, string text)
    {
        input.Text = text;
        Pump();
    }

    internal void Wait(Func<bool> condition, string message)
    {
        var timer = Stopwatch.StartNew();
        while (!condition() && timer.ElapsedMilliseconds < 5000)
        {
            Pump(10);
        }

        Expect(condition(), message);
    }

    internal void Expect(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException($"{message}. {Summary()}");
        }
    }

    internal void Pump(int milliseconds = 0)
    {
        var timer = Stopwatch.StartNew();
        do
        {
            Window.UpdateLayout();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            Dispatcher.UIThread.RunJobs();
            if (timer.ElapsedMilliseconds < milliseconds)
            {
                Thread.Sleep(2);
            }
        } while (timer.ElapsedMilliseconds < milliseconds);
        Window.UpdateLayout();
    }

    private static string? Text(Control item) => item switch
    {
        TextBox box => box.Text,
        TextBlock label => label.Text,
        ContentControl { Content: string caption } => caption,
        _ => null
    };

    private string Summary() => string.Join(" | ", All<Control>().Select(Text)
        .Where(value => !string.IsNullOrWhiteSpace(value)).Distinct().TakeLast(24));
}
