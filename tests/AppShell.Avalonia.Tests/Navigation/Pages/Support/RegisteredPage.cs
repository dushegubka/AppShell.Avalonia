namespace AppShell.Avalonia.Tests.Navigation.Pages.Support;

using global::Avalonia.Controls;

internal sealed class RegisteredPage : ContentPage
{
    public RegisteredPage(object viewModel)
    {
        DataContext = viewModel;
    }
}
