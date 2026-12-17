namespace AppShell.Avalonia.Generators.Tests.Navigation;

using AwesomeAssertions;
using Microsoft.CodeAnalysis;

public sealed class ConsumerCallTests
{
    [Theory]
    [InlineData("_ = nav.GetCurrentPageScopeAsync(token)", null)]
    [InlineData("_ = region.GetCurrentPageScopeAsync(token)", null)]
    [InlineData("_ = nav.GetCurrentPageAsync()", "CS1061")]
    [InlineData("_ = region.GetCurrentPageAsync()", "CS1061")]
    [InlineData("_ = nav.Links.CanOpen(new Uri(\"example://list\"))", "CS1061")]
    [InlineData("_ = nav.BottomSheets.SetDetentAsync(0)", "CS1061")]
    [InlineData("_ = context.CanDismissAsync", "CS1061")]
    [InlineData("_ = shell.TabPlacement", "CS1061")]
    [InlineData("_ = Shell.GetRegionHistory(new ItemsControl())", "CS0117")]
    [InlineData("_ = Shell.PaneWidthProperty", "CS0117")]
    [InlineData("_ = Shell.MaxPanesProperty", "CS0117")]
    [InlineData("_ = events.SubscribeAsync<SectionChanged>(Load, EventConcurrency.Latest, EventExecution.UI)",
        "CS1061")]
    [InlineData("life.SubscribeAsync<SectionChanged>(events, Load, EventConcurrency.Latest, EventExecution.UI)",
        "CS1061")]
    [InlineData("_ = new ShellPageTarget(typeof(object))", "CS1729")]
    [InlineData("_ = new ShellPageTarget<int>(typeof(object))", "CS1729")]
    [InlineData("_ = new ShellPageTarget<int, bool>(typeof(object))", "CS1729")]
    [InlineData("_ = toasts.ShowAtAsync(point, \"saved\", duration, token)", null)]
    [InlineData("_ = toasts.ShowAtAsync(point, key, \"saved\", duration, token)", null)]
    [InlineData("_ = toasts.ShowAtAsync(\"saved\", point)", "CS1503")]
    [InlineData("_ = toasts.ShowAtAsync(key, \"saved\", point)", "CS1503")]
    [InlineData("_ = toasts.ShowAtAsync(message: \"saved\", key: key, position: point)", null)]
    [InlineData("_ = ToastStackPolicies.Custom(Plan, defaultDuration: duration)", null)]
    [InlineData("_ = ToastStackPolicies.Custom(Plan, null, ToastStackExecution.Background, null, duration)", null)]
    [InlineData("_ = ToastStackPolicies.Custom(duration, Plan)", "CS1503")]
    [InlineData(
        "_ = life.Subscribe<SectionChanged>(events, Load, EventConcurrency.Sequential, EventExecution.UI).DroppedCount",
        null)]
    [InlineData(
        "life.Subscribe<SectionChanged>(events, Load, EventConcurrency.Sequential, EventExecution.UI).Dispose()",
        "CS1061")]
    [InlineData("AppShellOverlayHost.SetPopupAnchor(button, anchor)", null)]
    [InlineData("PopupAnchorId? id = AppShellOverlayHost.GetPopupAnchor(button)", null)]
    [InlineData("_ = AppShellOverlayHost.GetPopupAnchor(button) == anchor", null)]
    [InlineData("_ = AppShellOverlayHost.GetPopupAnchor(button) == null", null)]
    [InlineData("AttachedProperty<PopupAnchorId?> property = AppShellOverlayHost.PopupAnchorProperty", null)]
    [InlineData("PopupAnchorId id = \"untyped\"", "CS0029")]
    public void PublicContracts_BindOnlySupportedCalls(string statement, string? expectedError)
    {
        // Arrange
        var source = $$"""
                       using System;
                       using System.Threading;
                       using System.Threading.Tasks;
                       using Avalonia;
                       using Avalonia.Controls;
                       using Shell = AppShell.Avalonia.Controls.AppShell;
                       using AppShell.Avalonia.Lifecycle;
                       using AppShell.Avalonia.Navigation.Registration;
                       using AppShell.Avalonia.Overlays.Results;
                       using AppShell.Avalonia.Navigation.Contracts;
                       using AppShell.Avalonia.Navigation.Events;
                       using AppShell.Avalonia.Navigation.Regions;
                       using AppShell.Avalonia.Overlays.Hosting;
                       using AppShell.Avalonia.Overlays.Popups;
                       using AppShell.Avalonia.Overlays.Toasts;
                       using AppShell.Avalonia.Overlays.Toasts.Plans;
                       using AppShell.Avalonia.Overlays.Toasts.Stack;

                       class Consumer
                       {
                           static ToastStackPlan Plan(ToastStackSnapshot s, CancellationToken t) => throw new NotImplementedException();
                           static Task Load(SectionChanged change, CancellationToken token) => Task.CompletedTask;
                           void Call(INavigator nav, NavigationRegion region, IToastService toasts, ShellLifecycle life,
                               INavigationEvents events, Point point, ToastKey key, Button button, PopupAnchorId anchor,
                               TimeSpan duration, CancellationToken token, Shell shell, OverlayContext<int, int> context)
                           {
                               {{statement}};
                           }
                       }
                       """;
        var compilation = NavigationApiTests.CompileSource(source);

        // Act
        var errors = compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(item => item.Severity == DiagnosticSeverity.Error).ToArray();

        // Assert
        if (expectedError is null)
        {
            errors.Should().BeEmpty();
        }
        else
        {
            errors.Should().Contain(error => error.Id == expectedError);
        }
    }
}
