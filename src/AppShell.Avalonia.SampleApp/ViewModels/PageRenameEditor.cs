namespace AppShell.Avalonia.SampleApp.ViewModels;

using System.Windows.Input;
using global::AppShell.Avalonia.Navigation;
using global::AppShell.Avalonia.Overlays;

public sealed class PageRenameEditor
{
    private const string DiscardPrompt = "Leave without saving the new name?";
    private readonly ShellPageContext<string, string> _context;
    private readonly IDialogService _dialogs;
    private bool _confirming;

    public PageRenameEditor(ShellPageContext<string, string> context, IDialogService dialogs)
    {
        _context = context;
        _dialogs = dialogs;
        Name = context.Input;
        CanLeaveCommand = new LeaveCommand(this);
    }

    public string Name { get; set; }
    public ICommand CanLeaveCommand { get; }

    public async Task ConfirmAsync()
    {
        if (_confirming)
        {
            return;
        }

        _confirming = true;
        try
        {
            await _context.CompleteAsync(Name);
        }
        finally
        {
            _confirming = false;
        }
    }

    private async Task DecideLeaveAsync(PageLeaveRequest request)
    {
        if (_confirming || string.Equals(Name, _context.Input, StringComparison.Ordinal))
        {
            request.Allow();
            return;
        }

        using var deferral = request.GetDeferral();
        var result = await _dialogs.ShowAsync<string, bool>(DiscardPrompt,
            static context => new DiscardRenamePrompt(context), request.CancellationToken);

        if (result is OverlayResult<bool>.Completed { Value: true })
        {
            request.Allow();
        }
    }

    private sealed class LeaveCommand : ICommand
    {
        private readonly PageRenameEditor _editor;

        public LeaveCommand(PageRenameEditor editor)
        {
            _editor = editor;
        }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => parameter is PageLeaveRequest;

        public async void Execute(object? parameter)
        {
            if (parameter is PageLeaveRequest request)
            {
                await _editor.DecideLeaveAsync(request);
            }
        }
    }
}
