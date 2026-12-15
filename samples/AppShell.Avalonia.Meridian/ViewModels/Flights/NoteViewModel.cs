namespace AppShell.Avalonia.Meridian.ViewModels.Flights;

using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Guards;
using global::AppShell.Avalonia.Overlays.Dialogs;
using global::AppShell.Avalonia.Meridian.Traffic;

public sealed class NoteViewModel : Bindable
{
    private const string Discard = "Удалить неотправленный текст?";
    private readonly PageContext<Flight, string> _context;
    private readonly IDialogService _dialogs;
    private string? _text;
    private bool _submitting;

    public NoteViewModel(PageContext<Flight, string> context, IDialogService dialogs)
    {
        _context = context;
        _dialogs = dialogs;
    }

    public Flight Flight => _context.Input;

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

    public async Task Send()
    {
        if (_submitting || string.IsNullOrWhiteSpace(Text))
        {
            return;
        }

        _submitting = true;
        try
        {
            await _context.CompleteAsync(Text.Trim());
        }
        finally
        {
            _submitting = false;
        }
    }

    public async Task CheckLeave(PageLeaveRequest request)
    {
        if (_submitting || !IsValid)
        {
            request.Allow();
            return;
        }

        using var deferral = request.GetDeferral();
        if (await _dialogs.ConfirmAsync(Discard, request.CancellationToken) &&
            !request.CancellationToken.IsCancellationRequested)
        {
            Text = string.Empty;
            request.Allow();
        }
        else
        {
            request.Deny();
        }
    }
}
