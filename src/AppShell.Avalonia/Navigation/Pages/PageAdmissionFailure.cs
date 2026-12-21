namespace AppShell.Avalonia.Navigation.Pages;

using Contracts;

internal sealed class PageAdmissionFailure
{
    internal PageAdmissionFailure(NavigationResult result)
    {
        Result = result;
    }

    internal NavigationResult Result { get; }
}
