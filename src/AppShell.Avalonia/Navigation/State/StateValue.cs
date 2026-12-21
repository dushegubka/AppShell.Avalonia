namespace AppShell.Avalonia.Navigation.State;

/// <summary>Distinguishes a present value (including null or zero) from an absent field.</summary>
public readonly record struct StateValue<TPayload>(TPayload Value);
