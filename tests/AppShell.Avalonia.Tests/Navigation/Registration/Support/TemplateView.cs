namespace AppShell.Avalonia.Tests.Navigation.Registration.Support;

using global::Avalonia.Controls;
using global::AppShell.Avalonia.Navigation.Registration;

[AppShellView<TemplateViewModel>]
internal sealed class TemplateView : UserControl
{
    public TemplateView() => Content = new TextBox();
}
