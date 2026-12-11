namespace AppShell.Avalonia.Navigation;

using global::AppShell.Avalonia.Controls;
using global::Avalonia.Controls;

public sealed partial class AppShellSession
{
    private sealed partial class TaskNavigation
    {
        private Dictionary<ShellSection, ShellSection>? _previousSections;

        internal bool HasPreviousSections => _previousSections is { Count: > 0 };

        internal bool CanReturnToPreviousSection(AppShell host, ShellSection section) =>
            FindPreviousSection(host, section) is not null;

        internal void ClearPreviousSections() => _previousSections = null;

        internal void ReconcilePreviousSections(IReadOnlyList<ShellNavigationItem> items)
        {
            if (_previousSections is not { } previousSections)
            {
                return;
            }

            foreach (var (section, previous) in previousSections)
            {
                if (FindSectionItem(items, section) is null || FindSectionItem(items, previous) is null)
                {
                    previousSections.Remove(section);
                }
            }

            if (previousSections.Count == 0)
            {
                _previousSections = null;
            }
        }

        private void UpdatePreviousSection(AppShell host, ShellSection section, ShellSection previous, bool enabled)
        {
            if (enabled && FindSectionItem(host.NavigationItems, previous) is not null &&
                FindSectionItem(host.NavigationItems, section) is not null)
            {
                (_previousSections ??= new(ReferenceEqualityComparer.Instance))[section] = previous;
            }
            else
            {
                _previousSections?.Remove(section);
            }
        }

        private async Task<NavigationResult> ReturnToPreviousSectionAsync(AppShell host, ShellSection section,
            CancellationToken cancellationToken)
        {
            if (FindPreviousSection(host, section) is not { } item)
            {
                return NavigationResult.NoHistory;
            }

            var result = await SelectItemAsync(host, item.Item, cancellationToken);
            if (result == NavigationResult.Completed)
            {
                _previousSections?.Remove(section);
            }

            return result;
        }

        private ShellNavigationItem? FindPreviousSection(AppShell host, ShellSection section) =>
            section.NavigationStack.Count == 1 && _previousSections?.TryGetValue(section, out var previous) == true &&
                TabbedPage.GetIsTabEnabled(previous)
                ? FindSectionItem(host.NavigationItems, previous)
                : null;

        private static ShellNavigationItem? FindSectionItem(IReadOnlyList<ShellNavigationItem> items,
            ShellSection section)
        {
            foreach (var item in items)
            {
                if (ReferenceEquals(item.Section, section))
                {
                    return item;
                }
            }

            return null;
        }
    }
}
