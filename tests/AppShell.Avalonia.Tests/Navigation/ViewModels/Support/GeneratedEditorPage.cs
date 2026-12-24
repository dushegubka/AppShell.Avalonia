namespace AppShell.Avalonia.Tests.Navigation.ViewModels.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;
using global::AppShell.Avalonia.Navigation.Registration;

[DeepLink("/write", Section = "drafts", ReturnToPreviousSectionOnBack = true)]
[AppShellPage<GeneratedEditorViewModel>]
internal sealed class GeneratedEditorPage : ContentPage, IDisposable
{
    public GeneratedEditorPage(GeneratedEditorViewModel editor)
    {
        throw new InvalidOperationException();
    }

    [ActivatorUtilitiesConstructor]
    public GeneratedEditorPage(GeneratedEditorViewModel editor, [FromKeyedServices("editor")] GeneratedEditorService service,
        int? requestedLimit = null, decimal amount = decimal.MaxValue, double timeout = double.NaN)
    {
        DataContext = editor;
        Service = service;
        RequestedLimit = requestedLimit;
        Amount = amount;
        Timeout = timeout;
    }

    public GeneratedEditorService Service { get; }
    public int? RequestedLimit { get; }
    public decimal Amount { get; }
    public double Timeout { get; }
    public bool IsDisposed { get; private set; }

    public void Dispose()
    {
        Service.IsDisposed.Should().BeFalse();
        IsDisposed = true;
    }
}
