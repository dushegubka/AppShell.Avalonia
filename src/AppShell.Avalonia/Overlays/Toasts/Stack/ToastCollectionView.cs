namespace AppShell.Avalonia.Overlays.Toasts.Stack;

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using global::AppShell.Avalonia.Notifications;
using global::AppShell.Avalonia.Overlays.Hosting;

/// <summary>A failed observer must not interrupt delivery to the templates or the remaining stack mutations.</summary>
internal sealed class ToastCollectionView : ReadOnlyObservableCollection<OverlayPresentation>
{
    internal ToastCollectionView(ObservableCollection<OverlayPresentation> items) : base(items)
    {
    }

    protected override event NotifyCollectionChangedEventHandler? CollectionChanged;
    protected override event PropertyChangedEventHandler? PropertyChanged;

    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs args)
    {
        base.OnCollectionChanged(args);
        foreach (var listener in Delegate.EnumerateInvocationList(CollectionChanged))
        {
            try
            {
                listener(this, args);
            }
            catch (Exception error)
            {
                ObserverDelivery.Report(error);
            }
        }
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        ObserverDelivery.Notify(PropertyChanged, this, args);
    }
}
