namespace AppShell.Avalonia.Inventory.ViewModels.Documents;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Domain;
using Services;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class EditorViewModel : ObservableObject
{
    private const string SavedOrder = "Заказ сохранён";
    private readonly InventoryState _state;
    private readonly AppShellSession _session;
    private readonly Guid _revision;
    private bool _posted;

    public EditorViewModel(InventoryState state, AppShellSession session, Operation kind, Product? product)
    {
        _state = state;
        _session = session;
        _revision = state.Book.Data.Revision;
        Draft = new DraftViewModel(kind, state.Location, state.Book);
        if (product is not null)
        {
            Draft.AddCommand.Execute(product);
        }
    }

    public DraftViewModel Draft { get; }

    [RelayCommand]
    private async Task PickAsync(CancellationToken token)
    {
        var rows = _state.Book.Data.Products.OrderBy(p => p.Name)
            .Select(p => new StockRow(p, Draft.Location, _state.Book.At(Draft.Location, p.Id))).ToArray();
        var choice = await _session.Modals.ShowAsync<StockRow[], Product>(rows,
            static context => new PickerViewModel(context), InventoryActions.Adaptive, token);
        if (choice is OverlayResult<Product>.Completed item)
        {
            Draft.AddCommand.Execute(item.Value);
        }
    }

    [RelayCommand]
    private async Task PostAsync(CancellationToken token)
    {
        if (_posted || Draft.Build() is not { } document)
        {
            return;
        }

        if (_revision != _state.Book.Data.Revision)
        {
            Draft.Error = Words.NeedsRefresh;
            return;
        }

        var change = _state.Book.Post(document, _state.Today);
        var error = await _state.CommitAsync(change, token);
        if (error is not null)
        {
            Draft.Error = error;
            return;
        }

        _posted = true;
        await _session.Navigation.GoBackAsync(token);
        await _session.Toasts.ShowAsync(Draft.IsOrder ? SavedOrder : Words.Completed, cancellationToken: token);
    }

    [RelayCommand]
    private Task CancelAsync(CancellationToken token) => _session.Navigation.GoBackAsync(token);

    public async ValueTask<bool> CanLeaveAsync(CancellationToken token) =>
        _posted || !PostCommand.IsRunning &&
        (!Draft.Dirty || await _session.Dialogs.ConfirmAsync(Words.DiscardPrompt, token));
}
