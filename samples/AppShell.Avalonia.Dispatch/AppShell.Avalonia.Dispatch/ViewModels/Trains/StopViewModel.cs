namespace AppShell.Avalonia.Dispatch.ViewModels.Trains;

using global::AppShell.Avalonia.Dispatch.Operations;

public sealed class StopViewModel
{
    private const string Passed = "Пройдено";
    private const string Next = "Следующая";
    private const string Ahead = "По плану";

    public StopViewModel(Stop stop, int index, int next)
    {
        Stop = stop;
        Order = index + 1;
        IsNext = index == next;
        HasPassed = index < next;
    }

    public Stop Stop { get; }
    public int Order { get; }
    public bool IsNext { get; }
    public bool HasPassed { get; }
    public string Status => IsNext ? Next : HasPassed ? Passed : Ahead;
}
