namespace AppShell.Avalonia.Meridian.ViewModels.Moves;

using System.ComponentModel;
using global::AppShell.Avalonia.Overlays.Results;
using global::AppShell.Avalonia.Meridian.Planning;

public sealed class ConnectionViewModel : IDisposable
{
    private readonly OverlayContext<DispatchBoard, bool> _context;

    public ConnectionViewModel(OverlayContext<DispatchBoard, bool> context)
    {
        _context = context;
        context.Input.PropertyChanged += OnConnection;
    }

    private void OnConnection(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(DispatchBoard.Connected) && _context.Input.Connected)
        {
            _context.Cancel();
        }
    }

    public void Restore() => _context.Complete(true);
    public void Dispose() => _context.Input.PropertyChanged -= OnConnection;
}
