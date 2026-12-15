namespace AppShell.Avalonia.Benchmarks;

using global::Avalonia.Controls;
using global::Avalonia.Controls.ApplicationLifetimes;
using global::Avalonia.Markup.Xaml;
using Measurement;

public sealed class App : global::Avalonia.Application
{
    private const string Caption = "AppShell · Navigation benchmarks";

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new Window
            {
                Title = Caption,
                CanResize = false,
                ShowActivated = false,
                ShowInTaskbar = false,
                Width = 480,
                Height = 680,
                Content = new BenchmarkSurface(desktop)
            };
        }
#if ANDROID
        else if (ApplicationLifetime is IActivityApplicationLifetime activity)
        {
            activity.MainViewFactory = static () => new BenchmarkSurface(null);
        }
#endif
        base.OnFrameworkInitializationCompleted();
    }
}
