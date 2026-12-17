namespace AppShell.Avalonia.Overlays.Modals;

using Hosting;
using Registration;

/// <summary>Per-window presentation rules. Explicit ShowChildAsync arguments take precedence.</summary>
public sealed class FormPresentations
{
    private readonly Dictionary<(Type Parent, Type Child), (ModalPresentation Presentation, ParentModalVisibility
        Visibility)> _rules = [];

    /// <summary>Choose a presentation for this pair of registered forms. A later registration replaces the pair.</summary>
    public void Present<TParentInput, TParentResult, TChildInput, TChildResult>(
        ShellOverlayTarget<TParentInput, TParentResult> parent,
        ShellOverlayTarget<TChildInput, TChildResult> child,
        ModalPresentation presentation,
        ParentModalVisibility parentVisibility = ParentModalVisibility.Hide)
    {
        ArgumentNullException.ThrowIfNull(parent);
        ArgumentNullException.ThrowIfNull(child);
        OverlayServices.ValidateModalPresentation(presentation);
        if (!Enum.IsDefined(parentVisibility))
        {
            throw new ArgumentOutOfRangeException(nameof(parentVisibility));
        }

        lock (_rules)
        {
            _rules[(parent.ViewType, child.ViewType)] = (presentation, parentVisibility);
        }
    }

    internal (ModalPresentation Presentation, ParentModalVisibility Visibility)? Resolve(Type parent, Type child)
    {
        lock (_rules)
        {
            return _rules.TryGetValue((parent, child), out var rule) ? rule : null;
        }
    }
}
