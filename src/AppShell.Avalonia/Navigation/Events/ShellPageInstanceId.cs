namespace AppShell.Avalonia.Navigation.Events;

/// <summary>Identifies one page object within its window session, independently of its route key.</summary>
public readonly record struct ShellPageInstanceId(long Value);
