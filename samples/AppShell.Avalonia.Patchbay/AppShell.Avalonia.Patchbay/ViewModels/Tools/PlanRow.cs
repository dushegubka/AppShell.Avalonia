namespace AppShell.Avalonia.Patchbay.ViewModels.Tools;

using global::AppShell.Avalonia.Patchbay.Planning;
using global::AppShell.Avalonia.Patchbay.ViewModels.Planning;

public sealed class PlanRow
{
    public PlanRow(PatchStep step, int index, int position)
    {
        Index = index;
        Text = PlanText.Describe(step);
        Current = index == position;
        Target = step.After ?? step.Before!;
    }

    public int Index { get; }
    public string Text { get; }
    public bool Current { get; }
    public Fiber Target { get; }
}
