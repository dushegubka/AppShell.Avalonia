namespace AppShell.Avalonia.Navigation.DeepLinks;

using global::AppShell.Avalonia.Navigation.Results;
using global::AppShell.Avalonia.Overlays.Results;

/// <summary>The opening status and the result of a page or form, if one was dispatched.</summary>
public sealed record DeepLinkResult<TResult>
{
    /// <summary>Creates an opening outcome without a page or form result.</summary>
    public DeepLinkResult(DeepLinkResult opening) : this(opening, null, null)
    {
    }

    private DeepLinkResult(DeepLinkResult opening, ShellPageResult<TResult>? page, OverlayResult<TResult>? form)
    {
        Opening = opening;
        Page = page;
        Form = form;
    }

    public DeepLinkResult Opening { get; }
    public ShellPageResult<TResult>? Page { get; }
    public OverlayResult<TResult>? Form { get; }

    /// <summary>Creates an opening outcome with a page result.</summary>
    public static DeepLinkResult<TResult> FromPage(DeepLinkResult opening, ShellPageResult<TResult> page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return new DeepLinkResult<TResult>(opening, page, null);
    }

    /// <summary>Creates an opening outcome with a form result.</summary>
    public static DeepLinkResult<TResult> FromForm(DeepLinkResult opening, OverlayResult<TResult> form)
    {
        ArgumentNullException.ThrowIfNull(form);
        return new DeepLinkResult<TResult>(opening, null, form);
    }

    public void Deconstruct(out DeepLinkResult opening, out ShellPageResult<TResult>? page,
        out OverlayResult<TResult>? form)
    {
        opening = Opening;
        page = Page;
        form = Form;
    }
}
