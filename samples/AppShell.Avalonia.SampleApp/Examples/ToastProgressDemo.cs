namespace AppShell.Avalonia.SampleApp.Examples;

using global::AppShell.Avalonia.Overlays.Toasts;

internal static class ToastProgressDemo
{
    private const string Preparing = "Preparing export";
    private const string Exporting = "Exporting";
    private const string Completed = "Export completed";
    private static readonly ToastKey _key = new("sample-export");

    internal static async Task RunAsync(IToastService toasts)
    {
        var dismissed = toasts.ShowAsync(_key, Preparing, TimeSpan.FromSeconds(10));
        for (var completed = 1; completed <= 4 && !dismissed.IsCompleted; completed++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(400));
            if (!await toasts.UpdateAsync(_key, Exporting, progress: completed / 4d))
            {
                return;
            }
        }

        await toasts.UpdateAsync(_key, Completed, duration: TimeSpan.FromSeconds(3));
    }
}
