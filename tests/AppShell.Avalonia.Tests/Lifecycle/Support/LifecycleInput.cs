namespace AppShell.Avalonia.Tests.Lifecycle.Support;

using System.ComponentModel;

internal sealed class LifecycleInput : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Query { get; private set; } = string.Empty;
    public bool Enabled { get; private set; }
    public int Observers => PropertyChanged?.GetInvocationList().Length ?? 0;

    public void Search(string query)
    {
        Query = query;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Query)));
    }

    public void ChangeEnabled(bool value)
    {
        Enabled = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Enabled)));
    }

    public void SendAll() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}
