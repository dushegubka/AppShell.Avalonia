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

    public static readonly StyledProperty<string?> IdProperty =
        AvaloniaProperty.Register<ShellSection, string?>(nameof(Id));

    public static readonly StyledProperty<object?> BadgeProperty =
        AvaloniaProperty.Register<ShellSection, object?>(nameof(Badge));

    public static readonly StyledProperty<ShellPageRequest?> RootPageRequestProperty =
        AvaloniaProperty.Register<ShellSection, ShellPageRequest?>(nameof(RootPageRequest));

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
