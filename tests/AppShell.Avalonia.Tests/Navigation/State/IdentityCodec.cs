namespace AppShell.Avalonia.Tests.Navigation.State;

using global::AppShell.Avalonia.Navigation.State;
using global::Avalonia.Threading;

internal sealed class IdentityCodec : IStateCodec<object>
{
    public object Encode<T>(T value)
    {
        VerifyWorker();
        return value ?? throw new InvalidDataException();
    }

    public T Decode<T>(object data)
    {
        VerifyWorker();
        return (T)data;
    }

    private static void VerifyWorker()
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            throw new InvalidOperationException();
        }
    }
}
