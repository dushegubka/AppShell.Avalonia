namespace AppShell.Avalonia.Tests.Overlays.Registration.Support;

using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Overlays.Results;

internal sealed class NumberPickerModel
{
    private readonly OverlayContext<int, string> _context;

    public NumberPickerModel(OverlayContext<int, string> context, PickerDependency dependency, OverlayProbe probe,
        IAppShellViewModelNavigation navigation)
    {
        _context = context;
        Dependency = dependency;
        Navigation = navigation;
        probe.Opened.Writer.TryWrite(this);
    }

    internal OverlayContext<int, string> Context => _context;
    public int Input => _context.Input;
    public PickerDependency Dependency { get; }
    public IAppShellViewModelNavigation Navigation { get; }

    public void Accept() => _context.Complete(Input.ToString(System.Globalization.CultureInfo.InvariantCulture));
}
