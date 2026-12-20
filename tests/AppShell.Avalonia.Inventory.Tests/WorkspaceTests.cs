namespace AppShell.Avalonia.Inventory.Tests;

using AwesomeAssertions;
using global::Avalonia.Controls;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Session;
using Domain;
using Storage;
using Services;
using ViewModels;
using ViewModels.Documents;
using Views;

public sealed class WorkspaceTests : IDisposable
{
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(8);
    private readonly string _folder = Directory.CreateTempSubdirectory("InventoryUI-").FullName;

    [AvaloniaTheory]
    [InlineData(410, NavigationMenu.Bar)]
    [InlineData(780, NavigationMenu.Rail)]
    [InlineData(1200, NavigationMenu.Sidebar)]
    public async Task PurchaseAndReceipt_RefreshCatalogAndJournalAcrossLayouts(int width, NavigationMenu menu)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        await using var session = new AppShellSession();
        var state = new InventoryState(new StockFile(_folder), TimeProvider.System);
        var vm = new MainViewModel(state, session);
        await vm.StartCommand.ExecuteAsync(null).WaitAsync(_timeout, token);
        var window = new Window { Width = width, Height = 750, Content = new MainView { DataContext = vm } };
        window.Show();
        try
        {
            window.UpdateLayout();
            var shell = window.GetVisualDescendants().OfType<global::AppShell.Avalonia.Controls.AppShell>().Single();
            var product = state.Book.Data.Products[0];
            var previous = state.Book.At(Warehouse.Central, product.Id);
            var expected = new Document
            {
                Warehouse = Warehouse.Central, Kind = Operation.Purchase, Party = "Warehouse",
                Lines = [new StockLine { ProductId = product.Id, Quantity = 11, Price = product.Cost }]
            };

            // Act
            var saved = await state.CommitAsync(state.Book.Post(expected, state.Today), token)
                .WaitAsync(_timeout, token);
            var order = vm.Orders.Rows.First();
            var result = await state.CommitAsync(state.Book.Resolve(order.Document.Id, true, state.Today), token)
                .WaitAsync(_timeout, token);
            window.UpdateLayout();

            // Assert
            saved.Should().BeNull();
            result.Should().BeNull();
            shell.NavigationMenu.Should().Be(menu);
            vm.Orders.Rows.Should().NotContain(r => r.Document.Id == order.Document.Id);
            vm.Catalog.Rows.Single(r => r.Item.Id == product.Id).Stock.Available.Should().Be(previous.Available + 11);
            vm.Journal.Rows.First().Document.Kind.Should().Be(Operation.Receipt);
            vm.Critical.Should().NotContain(r => r.Item.Id == product.Id);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task PostFromEditor_UsesShellStackAndWritesOnlyOnce()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        await using var session = new AppShellSession();
        var state = new InventoryState(new StockFile(_folder), TimeProvider.System);
        var vm = new MainViewModel(state, session);
        await vm.StartCommand.ExecuteAsync(null).WaitAsync(_timeout, token);
        var window = new Window { Width = 990, Height = 740, Content = new MainView { DataContext = vm } };
        window.Show();
        try
        {
            window.UpdateLayout();
            var count = state.Book.Data.Documents.Length;
            await vm.Actions.StartCommand.ExecuteAsync(Operation.Receipt).WaitAsync(_timeout, token);
            window.UpdateLayout();
            var editor = session.Navigation.Current.CurrentContent.Should().BeOfType<EditorViewModel>().Which;
            editor.Draft.AddCommand.Execute(state.Book.Data.Products[0]);

            // Act
            await editor.PostCommand.ExecuteAsync(null).WaitAsync(_timeout, token);
            await editor.PostCommand.ExecuteAsync(null).WaitAsync(_timeout, token);

            // Assert
            session.Navigation.Current.CanGoBack.Should().BeFalse();
            state.Book.Data.Documents.Should().HaveCount(count + 1);
            vm.Journal.Rows.First().Document.Kind.Should().Be(Operation.Receipt);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task Load_DisposedDuringRead_StopsWithoutSurfacingCancellationToTheUi()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        var state = new InventoryState(new StockFile(_folder), TimeProvider.System);
        var vm = new MainViewModel(state, new AppShellSession());

        // Act
        var starting = vm.StartCommand.ExecuteAsync(null);
        await vm.DisposeAsync();

        // Assert
        await starting.WaitAsync(_timeout, token);
        vm.Error.Should().BeEmpty();
    }

    [AvaloniaFact]
    public async Task InventorySummary_TotalCanExceedInt32()
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        await using var session = new AppShellSession();
        var state = new InventoryState(new StockFile(_folder), TimeProvider.System);
        var vm = new MainViewModel(state, session);
        await vm.StartCommand.ExecuteAsync(null).WaitAsync(_timeout, token);
        var count = new Document
        {
            Warehouse = Warehouse.Central, Kind = Operation.Count,
            Lines = state.Book.Data.Products.Select(p =>
                new StockLine { ProductId = p.Id, Quantity = 100000000, Price = p.Cost }).ToArray()
        };

        // Act
        var result = await state.CommitAsync(state.Book.Post(count, state.Today), token).WaitAsync(_timeout, token);

        // Assert
        result.Should().BeNull();
        vm.StockVolume.Where(char.IsDigit).Should().Equal("3600000000");
    }

    [AvaloniaTheory]
    [InlineData(360)]
    [InlineData(420)]
    [InlineData(550)]
    public async Task Phone_FiveSectionsCoverAvailableWidthAndKeepSelectionAfterResize(int width)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        await using var session = new AppShellSession();
        var state = new InventoryState(new StockFile(_folder), TimeProvider.System);
        var vm = new MainViewModel(state, session);
        await vm.StartCommand.ExecuteAsync(null).WaitAsync(_timeout, token);
        var window = new Window { Width = width, Height = 750, Content = new MainView { DataContext = vm } };
        window.Show();
        try
        {
            window.UpdateLayout();
            var shell = window.GetVisualDescendants().OfType<global::AppShell.Avalonia.Controls.AppShell>().Single();
            var active = shell.SelectedSection!.CurrentPage;
            var tabs = Enumerable.Range(0, 5).Select(i => shell.ContainerFromIndex(i)!).ToArray();
            var available = tabs.Sum(tab => tab.Bounds.Width);

            // Act
            window.Width = 1080;
            window.UpdateLayout();
            window.Width = width;
            window.UpdateLayout();

            // Assert
            available.Should().BeGreaterThan(width * 0.9);
            shell.SelectedSection!.CurrentPage.Should().BeSameAs(active);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData(410)]
    [InlineData(990)]
    public async Task CreateProduct_LeavesPriceFieldsEmptyAndPersistsEnteredNumbers(int width)
    {
        // Arrange
        var token = TestContext.Current.CancellationToken;
        await using var session = new AppShellSession();
        var state = new InventoryState(new StockFile(_folder), TimeProvider.System);
        var vm = new MainViewModel(state, session);
        await vm.StartCommand.ExecuteAsync(null).WaitAsync(_timeout, token);
        var window = new Window { Width = width, Height = 750, Content = new MainView { DataContext = vm } };
        window.Show();
        try
        {
            window.UpdateLayout();
            var host = window.GetVisualDescendants()
                .OfType<global::AppShell.Avalonia.Overlays.Hosting.AppShellOverlayHost>().Single();
            var opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            void Track(object? sender, global::Avalonia.AvaloniaPropertyChangedEventArgs args)
            {
                if (host.Dialog is not null || host.BottomSheet is not null)
                {
                    opened.TrySetResult();
                }
            }

            host.PropertyChanged += Track;
            var create = vm.Actions.CreateProductCommand.ExecuteAsync(null);
            try
            {
                await opened.Task.WaitAsync(_timeout, token);
            }
            finally
            {
                host.PropertyChanged -= Track;
            }

            window.UpdateLayout();
            if (host.BottomSheet is not null)
            {
                foreach (var panel in host.GetVisualDescendants().OfType<Panel>()
                             .Where(p => p.Name == "PART_PaneRoot" && p.TemplatedParent is SplitView))
                {
                    panel.Transitions = null;
                }
            }

            var form = (host.Dialog ?? host.BottomSheet)!.Content.Should()
                .BeOfType<ViewModels.Products.ProductFormViewModel>().Which;
            var price = form.Price;
            var cost = form.Cost;

            // Act
            form.Name = "Test headphones";
            form.Sku = "DEM-500";
            form.Cost = "420";
            form.Price = "695,40";
            await form.SaveCommand.ExecuteAsync(null).WaitAsync(_timeout, token);
            await create.WaitAsync(_timeout, token);

            // Assert
            price.Should().BeEmpty();
            cost.Should().BeEmpty();
            var reopened = await new StockFile(_folder).LoadAsync(state.Today, token).WaitAsync(_timeout, token);
            reopened.Data.Products.Last().Price.Should().Be(695.40m);
            reopened.Data.Products.Last().Cost.Should().Be(420m);
        }
        finally
        {
            window.Close();
        }
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
