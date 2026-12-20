namespace AppShell.Avalonia.Inventory.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using Domain;
using Services;
using Documents;
using Reports;

public sealed partial class MainViewModel : ObservableObject, IAsyncDisposable
{
    public const string CatalogSection = "catalog";
    public const string OrdersSection = "orders";
    public const string JournalSection = "journal";
    public const string SalesSection = "sales";
    private const string ResetDone = "Демоданные восстановлены";
    private const string ReloadDone = "Данные обновлены";
    private readonly InventoryState _state;

    public MainViewModel(InventoryState state, AppShellSession session)
    {
        _state = state;
        Session = session;
        Actions = new InventoryActions(state, session);
        session.Navigation.Changed += OnNavigation;
        state.Changed += Refresh;
    }

    public AppShellSession Session { get; }
    public InventoryActions Actions { get; }
    public CatalogViewModel Catalog { get; } = new();
    public JournalViewModel Orders { get; } = new(true);
    public JournalViewModel Journal { get; } = new(false);
    public string[] Locations { get; } = Enum.GetValues<Warehouse>().Select(w => w.Label()).ToArray();

    [ObservableProperty] public partial bool Ready { get; private set; }
    [ObservableProperty] public partial bool Editing { get; private set; }
    [ObservableProperty] public partial string Error { get; private set; } = string.Empty;
    [ObservableProperty] public partial int LocationIndex { get; set; }
    [ObservableProperty] public partial bool Monthly { get; private set; }
    [ObservableProperty] public partial SalesReport? Report { get; private set; }
    [ObservableProperty] public partial StockRow[] Critical { get; private set; } = [];
    [ObservableProperty] public partial EntryRow[] Recent { get; private set; } = [];
    [ObservableProperty] public partial string StockValue { get; private set; } = string.Empty;
    [ObservableProperty] public partial string StockVolume { get; private set; } = string.Empty;
    [ObservableProperty] public partial string OrderTotal { get; private set; } = string.Empty;
    [ObservableProperty] public partial int PendingCount { get; private set; }
    [ObservableProperty] public partial int LowCount { get; private set; }
    [ObservableProperty] public partial string Today { get; private set; } = string.Empty;

    private void OnNavigation(object? sender, NavigationSnapshot snapshot) =>
        Editing = snapshot.CurrentContent is EditorViewModel;

    partial void OnLocationIndexChanged(int value)
    {
        if (value >= 0 && value < Locations.Length)
        {
            _state.Location = (Warehouse)value;
            Refresh(this, EventArgs.Empty);
        }
    }

    [RelayCommand]
    private async Task StartAsync(CancellationToken token)
    {
        Error = string.Empty;
        try
        {
            await _state.LoadAsync(token);
            Ready = true;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // The window can close before the first read completes.
        }
        catch (InvalidDataException ex)
        {
            Error = ex.Message;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Error = Words.LoadError;
        }
    }

    private void Refresh(object? sender, EventArgs args)
    {
        if (!_state.Ready)
        {
            return;
        }

        var book = _state.Book;
        var location = _state.Location;
        Catalog.Refresh(book, location);
        var all = book.Data.Products.Select(p => new StockRow(p, location, book.At(location, p.Id))).ToArray();
        var low = all.Where(r => r.Low).OrderBy(r => r.Stock.Available).ToArray();
        LowCount = low.Length;
        Critical = low.Take(4).ToArray();
        StockValue = Words.Money(all.Sum(r => r.Stock.OnHand * r.Item.Cost));
        StockVolume = Words.Pcs(all.Sum(r => (long)r.Stock.OnHand));
        var entries = book.Data.Documents.Reverse().Where(d => d.Involves(location))
            .Select(d => new EntryRow(d, location)).ToArray();
        Orders.Refresh(book, entries);
        Journal.Refresh(book, entries);
        Recent = entries.Take(6).ToArray();
        var pending = entries.Where(d => d.Pending).ToArray();
        PendingCount = pending.Length;
        OrderTotal = Words.Money(pending.Sum(d => d.Document.Total));
        Today = Words.LongDate(_state.Today);
        UpdateReport();
    }

    private void UpdateReport() =>
        Report = new SalesReport(_state.Book, _state.Location, _state.Today, Monthly ? 30 : 7);

    [RelayCommand]
    private void Week()
    {
        Monthly = false;
        UpdateReport();
    }

    [RelayCommand]
    private void Month()
    {
        Monthly = true;
        UpdateReport();
    }

    [RelayCommand]
    private Task ProductsAsync(CancellationToken token)
    {
        Catalog.ClearCommand.Execute(null);
        return Session.Navigation.SelectSectionAsync(new ShellSectionId(CatalogSection), token);
    }

    [RelayCommand]
    private Task LowStockAsync(CancellationToken token)
    {
        Catalog.ClearCommand.Execute(null);
        Catalog.OnlyLow = true;
        return Session.Navigation.SelectSectionAsync(new ShellSectionId(CatalogSection), token);
    }

    [RelayCommand]
    private Task AllDocumentsAsync(CancellationToken token)
    {
        Journal.ClearCommand.Execute(null);
        return Session.Navigation.SelectSectionAsync(new ShellSectionId(JournalSection), token);
    }

    [RelayCommand]
    private Task PendingAsync(CancellationToken token)
    {
        Orders.ClearCommand.Execute(null);
        Orders.OnlyPending = true;
        return Session.Navigation.SelectSectionAsync(new ShellSectionId(OrdersSection), token);
    }

    [RelayCommand]
    private Task SalesAsync(CancellationToken token) =>
        Session.Navigation.SelectSectionAsync(new ShellSectionId(SalesSection), token);

    [RelayCommand]
    private async Task SettingsAsync(CancellationToken token)
    {
        var result = await Actions.SettingsAsync(token);
        if (result == SettingsAction.Reset && await Session.Dialogs.ConfirmAsync(Words.ResetPrompt, token))
        {
            var error = await _state.ResetAsync(token);
            if (error is null)
            {
                Catalog.ClearCommand.Execute(null);
                Orders.ClearCommand.Execute(null);
                Orders.OnlyPending = true;
                Journal.ClearCommand.Execute(null);
                LocationIndex = 0;
            }

            await Session.Toasts.ShowAsync(error ?? ResetDone, cancellationToken: token);
        }
        else if (result == SettingsAction.Refresh)
        {
            await StartAsync(token);
            await Session.Toasts.ShowAsync(string.IsNullOrEmpty(Error) ? ReloadDone : Error, cancellationToken: token);
        }
    }

    public ValueTask DisposeAsync()
    {
        StartCommand.Cancel();
        _state.Changed -= Refresh;
        Session.Navigation.Changed -= OnNavigation;
        return Session.DisposeAsync();
    }
}
