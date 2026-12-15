namespace AppShell.Avalonia.Atlas.ViewModels.Missions;

using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Atlas.Fieldwork;

public sealed class ReportViewModel : Bindable
{
    private readonly PageContext<Mission, string> _context;
    private readonly IDialogService _dialogs;
    private string? _text;
    private bool _saving;

    public ReportViewModel(PageContext<Mission, string> context, IDialogService dialogs)
    {
        _context = context;
        _dialogs = dialogs;
    }

    public Mission Mission => _context.Input;

    public string? Text
    {
        get => _text;
        set
        {
            if (Set(ref _text, value))
            {
                Notify(nameof(IsValid));
            }
        }
    }

    public bool IsValid => !string.IsNullOrWhiteSpace(Text);
    public Task Back() => _context.CancelAsync();

    public async Task Save()
    {
        if (_saving || string.IsNullOrWhiteSpace(Text))
        {
            return;
        }

        _saving = true;
        try
        {
            await _context.CompleteAsync(Text.Trim());
        }
        finally
        {
            _saving = false;
        }
    }

    public async Task CheckLeave(PageLeaveRequest request)
    {
        if (_saving || !IsValid)
        {
            request.Allow();
            return;
        }

        using var deferral = request.GetDeferral();
        var result = await _dialogs.ShowAsync(AppShellOverlays.Discard, Mission.Plan.Title, request.CancellationToken);
        if (result is OverlayResult<bool>.Completed { Value: true } &&
            !request.CancellationToken.IsCancellationRequested)
        {
            // A section change retains the editor on its original stack.
            Text = string.Empty;
            request.Allow();
        }
        else
        {
            request.Deny();
        }
    }
}
