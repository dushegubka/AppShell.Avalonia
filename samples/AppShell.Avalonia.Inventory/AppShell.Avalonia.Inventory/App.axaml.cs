using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AppShell.Avalonia.Inventory.Views;
using AppShell.Avalonia.Inventory.Services;
using AppShell.Avalonia.Inventory.Storage;
using AppShell.Avalonia.Inventory.ViewModels;
using AppShell.Avalonia.Navigation.Session;

namespace AppShell.Avalonia.Inventory;

public partial class App : global::Avalonia.Application
{
    private const string DirectoryName = "AppShell.Inventory";
    private const string TestDataOption = "--data-dir";

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow { DataContext = CreateModel(desktop.Args) };
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime mobile)
        {
            mobile.MainViewFactory = static () => new MainView { DataContext = CreateModel(null) };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static MainViewModel CreateModel(string[]? args)
    {
        var folder = args is [TestDataOption, var path]
            ? path
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DirectoryName);
        var state = new InventoryState(new StockFile(folder), TimeProvider.System);
        var session = new AppShellSession { DefaultToastDuration = TimeSpan.FromSeconds(1.7) };
        return new MainViewModel(state, session);
    }
}
