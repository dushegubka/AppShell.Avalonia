namespace AppShell.Avalonia.Dispatch.Views;

using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Dispatch.ViewModels.Desk;
using global::AppShell.Avalonia.Navigation.Contracts;

public sealed class MirrorWindow : MainWindow
{
    private const string MirrorTitle = "Dispatch · Копия рабочего места";
    private const string CannotRestore = "Не удалось восстановить историю окна";
    private readonly DeskViewModel _desk;

    public MirrorWindow(MainView view, DeskViewModel desk) : base(view)
    {
        _desk = desk;
        desk.PrepareRestore();
        Title = MirrorTitle;
    }

    internal async Task RestoreAsync(DeskState state, CancellationToken token)
    {
        UpdateLayout();
        if (await _desk.RestoreAsync(state, token) != NavigationResult.Completed)
        {
            throw new InvalidOperationException(CannotRestore);
        }
    }
}
