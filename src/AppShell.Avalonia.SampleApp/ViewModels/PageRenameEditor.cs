namespace AppShell.Avalonia.SampleApp.ViewModels;

using global::AppShell.Avalonia.Navigation;

public sealed class PageRenameEditor
{
    private readonly ShellPageContext<string, string> _context;

    public PageRenameEditor(ShellPageContext<string, string> context)
    {
        _context = context;
        Name = context.Input;
    }

    public string Name { get; set; }

    public Task<NavigationResult> ConfirmAsync() => _context.CompleteAsync(Name);
}
