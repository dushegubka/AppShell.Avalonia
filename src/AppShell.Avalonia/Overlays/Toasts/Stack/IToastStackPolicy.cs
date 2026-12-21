namespace AppShell.Avalonia.Overlays.Toasts.Stack;

/// <summary>Base contract shared by the two kinds of toast policy.</summary>
/// <remarks>Implement exactly one of <see cref="IToastOrderPolicy"/> and
/// <see cref="Plans.IToastPlanPolicy"/>. <see cref="ToastStackPolicies"/> provides factories for both.</remarks>
public interface IToastStackPolicy
{
}
