namespace AppShell.Avalonia.Tests.Lifecycle;

internal sealed class UnformattableException : Exception
{
    public override string ToString() => throw new InvalidOperationException();
}
