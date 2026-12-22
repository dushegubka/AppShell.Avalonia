namespace AppShell.Avalonia.Controls.Sections;

using System.Windows.Input;
using global::Avalonia;
using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Pages;

/// <summary>A top-level destination with its own native navigation stack.</summary>
public sealed class ShellSection : NavigationPage
{
    public static readonly StyledProperty<SectionGroup?> GroupProperty =
        AvaloniaProperty.Register<ShellSection, SectionGroup?>(nameof(Group));

    /// <summary>Optional navigation group. Reassignment leaves the section's stack intact.</summary>
    public SectionGroup? Group
    {
        get => GetValue(GroupProperty);
        set => SetValue(GroupProperty, value);
    }

    internal bool IsAvailable
    {
        get
        {
            for (var group = Group; group is not null; group = group.Parent)
            {
                if (!group.IsEnabled)
                {
                    return false;
                }
            }

            return TabbedPage.GetIsTabEnabled(this);
        }
    }

    public static readonly StyledProperty<ShellSection?> BackTargetProperty =
        AvaloniaProperty.Register<ShellSection, ShellSection?>(nameof(BackTarget));

    /// <summary>Optional section selected by Back at the root after explicit return history is exhausted.
    /// Must be a different enabled section in the same shell. Normal leave guards apply.</summary>
    public ShellSection? BackTarget
    {
        get => GetValue(BackTargetProperty);
        set => SetValue(BackTargetProperty, value);
    }

    public static readonly StyledProperty<int> ForwardLimitProperty =
        AvaloniaProperty.Register<ShellSection, int>(nameof(ForwardLimit), validate: static value => value >= 0);

    /// <summary>Maximum number of typed pages that can be reopened after Back. Zero disables Forward.</summary>
    /// <remarks>Enable before opening pages. Supply data-only inputs and avoid factories that capture live controls.
    /// The history stores inputs and targets, never the old scope. Non-scalar keys are retained weakly.</remarks>
    public int ForwardLimit
    {
        get => GetValue(ForwardLimitProperty);
        set => SetValue(ForwardLimitProperty, value);
    }

    public static readonly StyledProperty<string?> IdProperty =
        AvaloniaProperty.Register<ShellSection, string?>(nameof(Id));

    public static readonly StyledProperty<object?> BadgeProperty =
        AvaloniaProperty.Register<ShellSection, object?>(nameof(Badge));

    public static readonly StyledProperty<ShellPageRequest?> RootPageRequestProperty =
        AvaloniaProperty.Register<ShellSection, ShellPageRequest?>(nameof(RootPageRequest),
            coerce: static (_, request) =>
            {
                request?.Validate(PageOperation.Push);
                return request;
            });

    public static readonly StyledProperty<bool> ResetOnReselectProperty =
        AvaloniaProperty.Register<ShellSection, bool>(nameof(ResetOnReselect));

    public static readonly StyledProperty<ICommand?> ReselectCommandProperty =
        AvaloniaProperty.Register<ShellSection, ICommand?>(nameof(ReselectCommand));

    public static readonly StyledProperty<object?> ReselectCommandParameterProperty =
        AvaloniaProperty.Register<ShellSection, object?>(nameof(ReselectCommandParameter));

    public string? Id
    {
        get => GetValue(IdProperty);
        set => SetValue(IdProperty, value);
    }

    public object? Badge
    {
        get => GetValue(BadgeProperty);
        set => SetValue(BadgeProperty, value);
    }

    internal bool HasRoot => Content is not null || NavigationStack.Count > 0;
    internal bool NeedsRoot => RootPageRequest is not null && !HasRoot;

    /// <summary>Creates the root of an empty section on its first selection.</summary>
    public ShellPageRequest? RootPageRequest
    {
        get => GetValue(RootPageRequestProperty);
        set => SetValue(RootPageRequestProperty, value);
    }

    /// <summary>Returns to the section root on explicit reactivation when the stack has history.</summary>
    public bool ResetOnReselect
    {
        get => GetValue(ResetOnReselectProperty);
        set => SetValue(ResetOnReselectProperty, value);
    }

    /// <summary>Runs on explicit reactivation when a stack reset is unnecessary.</summary>
    public ICommand? ReselectCommand
    {
        get => GetValue(ReselectCommandProperty);
        set => SetValue(ReselectCommandProperty, value);
    }

    public object? ReselectCommandParameter
    {
        get => GetValue(ReselectCommandParameterProperty);
        set => SetValue(ReselectCommandParameterProperty, value);
    }

    internal bool HasReselectAction => ResetOnReselect || ReselectCommand is not null;

    protected override Type StyleKeyOverride => typeof(NavigationPage);
}
