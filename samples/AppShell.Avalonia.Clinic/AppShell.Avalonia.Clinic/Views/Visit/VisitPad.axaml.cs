namespace AppShell.Avalonia.Clinic.Views.Visit;

using global::Avalonia.Controls;
using global::Avalonia.Threading;

public sealed partial class VisitPad : UserControl
{
    public VisitPad()
    {
        InitializeComponent();
        Viewport.SizeChanged += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is TextBox { IsFocused: true } field &&
                (field == Complaint || field == Notes || field == Conclusion))
            {
                Dispatcher.UIThread.Post(() =>
                {
                    if (field.IsFocused)
                    {
                        field.BringIntoView();
                    }
                }, DispatcherPriority.Loaded);
            }
        };
    }
}
