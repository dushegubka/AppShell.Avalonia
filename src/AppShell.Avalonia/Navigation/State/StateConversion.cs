namespace AppShell.Avalonia.Navigation.State;

using Groups;
using Pages;
using Sections;

/// <summary>Convert the detached tree on a worker. Decode all entries before changing any live stack.</summary>
internal static class StateConversion
{
    private const int MaxDepth = 64;
    private const string InvalidSnapshot = "The saved navigation tree is malformed or too deeply nested.";

    internal static void CheckDepth(int depth)
    {
        if (depth > MaxDepth)
        {
            throw new InvalidDataException(InvalidSnapshot);
        }
    }

    internal static Dictionary<string, IReadOnlyList<PageState<T>>> Encode<T>(
        Dictionary<string, PageImage[]> stacks, IStateCodec<T> codec, CancellationToken token)
    {
        var result = new Dictionary<string, IReadOnlyList<PageState<T>>>(StringComparer.Ordinal);
        foreach (var (key, stack) in stacks)
        {
            var entries = new PageState<T>[stack.Length];
            for (var index = 0; index < stack.Length; index++)
            {
                token.ThrowIfCancellationRequested();
                var page = stack[index];
                var replay = page.Replay;
                var definition = replay?.Target.Persistence;
                entries[index] = new PageState<T>(definition?.Key, definition?.Version ?? 1,
                    replay?.Target.EncodeInput(replay.Context, codec),
                    definition?.ViewModelState?.Encode(page.State, codec),
                    page.Regions is null ? null : Encode(page.Regions, codec, token), replay?.Group?.Id);
            }

            result.Add(key, entries);
        }

        return result;
    }

    internal static Dictionary<string, PageImage[]>? Decode<T>(
        IReadOnlyDictionary<string, IReadOnlyList<PageState<T>>> stacks,
        IReadOnlyDictionary<string, RestoreRegistration> targets, IStateCodec<T> codec, CancellationToken token,
        RestoreResult outcome, int depth = 0)
    {
        CheckDepth(depth);
        if (stacks is null)
        {
            throw new InvalidDataException(InvalidSnapshot);
        }

        var result = new Dictionary<string, PageImage[]>(StringComparer.Ordinal);
        Dictionary<Guid, ReplayGroup>? groups = null;
        foreach (var (key, pages) in stacks)
        {
            if (string.IsNullOrWhiteSpace(key) || pages is null)
            {
                throw new InvalidDataException(InvalidSnapshot);
            }

            var entries = new PageImage[pages.Count];
            for (var index = 0; index < pages.Count; index++)
            {
                token.ThrowIfCancellationRequested();
                var page = pages[index] ?? throw new InvalidDataException(InvalidSnapshot);
                outcome.Locate(depth == 0 ? new ShellSectionId(key) : outcome.FailedSection,
                    depth == 0 ? null : key, page.RestoreKey);
                PageReplay? replay = null;
                object? decodedState = null;
                if (page.RestoreKey is { } id)
                {
                    if (!targets.TryGetValue(id, out var registration) ||
                        registration.Target.Persistence is not { } definition)
                    {
                        return null;
                    }

                    if (page.Version != definition.Version)
                    {
                        outcome.VersionMismatch = true;
                        return null;
                    }

                    if ((definition.ViewModelState is null) == page.State.HasValue)
                    {
                        throw new InvalidDataException(InvalidSnapshot);
                    }

                    ReplayGroup? group = null;
                    if (page.GroupId is { } groupId)
                    {
                        groups ??= [];
                        if (!groups.TryGetValue(groupId, out group))
                        {
                            group = new ReplayGroup();
                            groups.Add(groupId, group);
                        }
                    }

                    var target = registration.Target;
                    var input = target.DecodeInput(page.Input, codec);
                    var options = registration.KeySelector is { } select
                        ? new PageOptions { Key = select(input) }
                        : null;
                    replay = new PageReplay(target, input, options, group);
                    if (page.State is { } state)
                    {
                        decodedState = definition.ViewModelState!.Decode(state, codec);
                    }
                }
                else if (index != 0 || page.GroupId.HasValue || page.Input.HasValue || page.State.HasValue ||
                         page.Version != 1)
                {
                    throw new InvalidDataException(InvalidSnapshot);
                }

                Dictionary<string, PageImage[]>? children = null;
                if (page.Regions is not null)
                {
                    children = Decode(page.Regions, targets, codec, token, outcome, depth + 1);
                    if (children is null)
                    {
                        return null;
                    }
                }

                entries[index] = new PageImage(replay, decodedState, children);
            }

            result.Add(key, entries);
        }

        return result;
    }
}
