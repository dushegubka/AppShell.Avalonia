namespace AppShell.Avalonia.Patchbay.ViewModels.Planning;

using System.Globalization;
using global::AppShell.Avalonia.Patchbay.Inventory;
using global::AppShell.Avalonia.Patchbay.Planning;

public sealed class PortInfo
{
    private const string PortFormat = "Порт {0:00}";
    private const string ModuleFormat = "{0}  /  {1}  /  {2}";
    private const string PortDetails = "{0} · Порт {1:00}";
    private const string NoLink = "Без подключения";
    private const string Normal = "В работе";
    private const string Planned = "По плану";
    private const string Free = "Свободен";
    private const string NoData = "—";
    private const string Reading = "{0:F2} dBm";
    private const string Cord = "{0} м  ·  OS2";
    private const string SerialFormat = "PB-{0:00}{1:00}-{2:0000}";
    private static readonly CultureInfo _culture = CultureInfo.GetCultureInfo("ru-RU");

    public PortInfo(PortId port, Fiber? line, bool planned)
    {
        Port = port;
        Line = line;
        IsPlanned = planned;
    }

    public PortId Port { get; }
    public Fiber? Line { get; }
    public bool IsPlanned { get; }
    public PortId? Peer => Line?.Other(Port);
    public bool Connected => Line is not null;
    public string Name => string.Format(PortFormat, Port.Number);
    public string Module => string.Format(ModuleFormat, Port.RackName, Port.Card, Port.Unit);
    public string Local => string.Format(PortDetails, Port.Card, Port.Number);
    public string Remote => Peer is { } target ? string.Format(PortDetails, target.Card, target.Number) : NoData;
    public string RemoteRack => Peer?.RackName ?? NoData;
    public string Title => Line?.Label ?? NoLink;
    public string Status => IsPlanned ? Planned : Connected ? Normal : Free;

    public string Length =>
        Peer is { } target ? string.Format(Cord, 3 + Math.Abs(target.Rack - Port.Rack) * 2) : NoData;

    public string Serial =>
        string.Format(SerialFormat, Port.Rack + 1, Port.Slot + 1, Port.Number + (Port.Rear ? 100 : 0));

    public string Rx => Measured ? string.Format(_culture, Reading, -3.1 - Port.Number * 0.21) : NoData;
    public string Tx => Measured ? string.Format(_culture, Reading, -1.2 - Port.Number * 0.09) : NoData;
    public Jacket Color => Line?.Jacket ?? Jacket.Mint;
    public double RxLevel => 76 - Port.Number * 2;
    public double TxLevel => 91 - Port.Number * 1.5;
    public bool Passive => Port.Slot % 2 == 1;
    public bool Measured => Connected && !IsPlanned && !Passive;
    public bool ShowTransceiver => !Passive && !Port.Rear;
    public bool ShowUplink => !Passive && Port.Rear;
}
