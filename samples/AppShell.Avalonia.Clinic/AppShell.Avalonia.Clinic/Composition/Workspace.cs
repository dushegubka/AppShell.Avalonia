namespace AppShell.Avalonia.Clinic.Composition;

using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;
using global::AppShell.Avalonia.Clinic.Presentation;
using global::AppShell.Avalonia.Navigation.Windows;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Clinic.ViewModels;

public sealed class Workspace : IAsyncDisposable
{
    private bool _disposed;

    public Workspace(ClinicStore store, Role role, ShellWindows<Role>? windows, AppShellSession? session = null)
    {
        Model = new MainViewModel(store, role, new ClinicNavigation(session), windows);
    }

    public static Workspace Create() => new(new ClinicStore(), Role.Psychiatrist, null);
    public MainViewModel Model { get; }

    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            _disposed = true;
            await Model.DisposeAsync();
        }
    }
}
