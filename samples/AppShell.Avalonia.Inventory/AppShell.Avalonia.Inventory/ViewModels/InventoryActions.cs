namespace AppShell.Avalonia.Inventory.ViewModels;

using CommunityToolkit.Mvvm.Input;
using Domain;
using Services;
using Documents;
using Products;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;

public sealed partial class InventoryActions
{
    internal static ModalPresentation Adaptive { get; } =
        new ModalPresentation.Adaptive(640, ModalPlacement.BottomSheet, ModalPlacement.Dialog);

    private readonly InventoryState _state;
    private readonly AppShellSession _session;

    public InventoryActions(InventoryState state, AppShellSession session)
    {
        _state = state;
        _session = session;
    }

    [RelayCommand]
    private async Task ChooseAsync(CancellationToken token)
    {
        var result = await _session.Modals.ShowAsync<Warehouse, Operation>(_state.Location,
            static context => new OperationPickerViewModel(context), Adaptive, token);
        if (result is OverlayResult<Operation>.Completed operation)
        {
            await StartAsync(operation.Value, token);
        }
    }

    [RelayCommand]
    private Task StartAsync(Operation kind, CancellationToken token) => EditDocumentAsync(kind, null, token);

    private Task EditDocumentAsync(Operation kind, Product? product, CancellationToken token)
    {
        var editor = new EditorViewModel(_state, _session, kind, product);
        var content = new ShellPageContent(editor, kind.Label(), CanLeaveAsync: editor.CanLeaveAsync);
        return _session.Navigation.PushAsync(new ShellPageRequest(content), token);
    }

    [RelayCommand]
    private Task CreateProductAsync(CancellationToken token) =>
        EditProductAsync(new Product { Name = string.Empty, Sku = string.Empty, Minimum = 5 }, token);

    private async Task EditProductAsync(Product input, CancellationToken token)
    {
        var result = await _session.Modals.ShowAsync<Product, bool>(input,
            context => new ProductFormViewModel(context, _state), Adaptive, token);
        if (result is OverlayResult<bool>.Completed)
        {
            await _session.Toasts.ShowAsync(Words.ProductSaved, cancellationToken: token);
        }
    }

    [RelayCommand]
    private async Task ProductAsync(Product product, CancellationToken token)
    {
        var result = await _session.Modals.ShowAsync<Product, ProductAction>(product,
            context => new ProductCardViewModel(context, _state), Adaptive, token);
        if (result is not OverlayResult<ProductAction>.Completed choice)
        {
            return;
        }

        if (choice.Value == ProductAction.Edit)
        {
            await EditProductAsync(product, token);
            return;
        }

        var operation = choice.Value switch
        {
            ProductAction.Receive => Operation.Receipt,
            ProductAction.Sell => Operation.Sale,
            ProductAction.Transfer => Operation.Transfer,
            ProductAction.Order => Operation.Purchase,
            ProductAction.Reserve => Operation.Reserve,
            ProductAction.Count => Operation.Count,
            _ => throw new ArgumentOutOfRangeException(nameof(choice))
        };
        await EditDocumentAsync(operation, product, token);
    }

    [RelayCommand]
    private async Task DocumentAsync(EntryRow row, CancellationToken token)
    {
        var result = await _session.Modals.ShowAsync<EntryRow, bool>(row,
            context => new DocumentCardViewModel(context, _state.Book), Adaptive, token);
        if (result is not OverlayResult<bool>.Completed choice || !row.Pending)
        {
            return;
        }

        if (!choice.Value && !await _session.Dialogs.ConfirmAsync(Words.CancelPrompt, token))
        {
            return;
        }

        var change = _state.Book.Resolve(row.Document.Id, choice.Value, _state.Today);
        var error = await _state.CommitAsync(change, token);
        await _session.Toasts.ShowAsync(error ?? (choice.Value ? Words.Completed : Words.Cancelled),
            cancellationToken: token);
    }

    public async Task<SettingsAction?> SettingsAsync(CancellationToken token)
    {
        var result = await _session.Modals.ShowAsync<string, SettingsAction>(_state.Path,
            static context => new SettingsViewModel(context), Adaptive, token);
        return result is OverlayResult<SettingsAction>.Completed choice ? choice.Value : null;
    }
}
