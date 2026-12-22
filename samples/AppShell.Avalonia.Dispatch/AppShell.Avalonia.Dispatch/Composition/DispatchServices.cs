namespace AppShell.Avalonia.Dispatch.Composition;

using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Dispatch.Operations;
using global::AppShell.Avalonia.Dispatch.ViewModels.Desk;
using global::AppShell.Avalonia.Dispatch.ViewModels.Review;
using global::AppShell.Avalonia.Dispatch.Views;
using global::AppShell.Avalonia.Overlays.Modals;

public static class DispatchServices
{
    public static ServiceProvider Create()
    {
        return new ServiceCollection()
            .AddSingleton<DispatchShift>()
            .AddSingleton<IReviewWindows, ReviewWindows>()
            .AddAppShell(options =>
            {
                options.DefaultModalPresentation = new ModalPresentation.Adaptive(680, ModalPlacement.BottomSheet,
                    ModalPlacement.Dialog);
                options.DefaultToastDuration = TimeSpan.FromSeconds(4);
            })
            .AddScoped<TrainFilters>()
            .AddScoped<RevisionWorkflow>()
            .AddScoped<ScheduleViewModel>()
            .AddScoped<ReviewViewModel>()
            .AddScoped<DeskViewModel>()
            .AddScoped<MirrorWindow>()
            .AddScoped<MainView>()
            .AddScoped<MainWindow>()
            .BuildServiceProvider(validateScopes: true);
    }
}
