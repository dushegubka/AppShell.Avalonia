namespace AppShell.Avalonia.Navigation.State;

using Contracts;
using Sections;

/// <summary>Outcome of one restoration attempt.</summary>
public sealed class RestoreResult
{
    internal RestoreResult()
    {
    }

    /// <summary>The final navigation status. A missing target and an incompatible version both use UnknownPage.</summary>
    public NavigationResult Status { get; internal set; }

    /// <summary>At least one page or section switch committed, even if a later step failed.</summary>
    public bool HasChanges { get; internal set; }

    /// <summary>Start a new window or reset the affected stacks before retrying.</summary>
    public bool IsPartial => HasChanges && Status != NavigationResult.Completed;

    public ShellSectionId? FailedSection { get; internal set; }

    /// <summary>The innermost named region at the failure site, when applicable.</summary>
    public string? FailedRegion { get; internal set; }

    /// <summary>The restore key of the failing page, if known.</summary>
    public string? FailedKey { get; internal set; }

    /// <summary>The target exists, but its declared version does not match the saved version.</summary>
    public bool VersionMismatch { get; internal set; }

    /// <summary>An exception or cancellation after a change committed. Before any change, exceptions propagate.</summary>
    public Exception? Error { get; internal set; }

    internal void Locate(ShellSectionId? section, string? region = null, string? key = null)
    {
        FailedSection = section;
        FailedRegion = region;
        FailedKey = key;
    }
}
