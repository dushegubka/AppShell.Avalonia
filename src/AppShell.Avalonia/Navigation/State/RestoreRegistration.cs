namespace AppShell.Avalonia.Navigation.State;

using Pages;

internal readonly record struct RestoreRegistration(IReplayTarget Target, Func<object?, ShellPageKey>? KeySelector);
