'use strict';

function coursePlatform(stage, {toolkit,di}) {
    const files={
        'PocketLedger.slnx':`<Solution>
  <Project Path="PocketLedger/PocketLedger.csproj" />
  <Project Path="PocketLedger.Desktop/PocketLedger.Desktop.csproj" />
  <Project Path="PocketLedger.Android/PocketLedger.Android.csproj" />
</Solution>`,
        'Directory.Build.props':`<Project>
  <PropertyGroup>
    <AvaloniaVersion>12.*</AvaloniaVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <AvaloniaUseCompiledBindingsByDefault>true</AvaloniaUseCompiledBindingsByDefault>
    <RestoreAdditionalProjectSources Condition="Exists('$(MSBuildThisFileDirectory)packages')">$(MSBuildThisFileDirectory)packages</RestoreAdditionalProjectSources>
  </PropertyGroup>
</Project>`,
        'PocketLedger/PocketLedger.csproj':`<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Avalonia" Version="$(AvaloniaVersion)" />
    <PackageReference Include="Avalonia.Fonts.Inter" Version="$(AvaloniaVersion)" />
    <PackageReference Include="Dushegubka.AppShell.Avalonia" Version="1.0.0" />${toolkit?`
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.4.2" />`:''}${di?`
    <PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="11.0.0" />`:''}
  </ItemGroup>
</Project>`,
        'PocketLedger.Desktop/PocketLedger.Desktop.csproj':`<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../PocketLedger/PocketLedger.csproj" />
    <PackageReference Include="Avalonia.Desktop" Version="$(AvaloniaVersion)" />
    <PackageReference Include="AvaloniaUI.DiagnosticsSupport" Version="2.2.3" Condition="'$(Configuration)'=='Debug'" PrivateAssets="all" />
  </ItemGroup>
</Project>`,
        'PocketLedger.Desktop/Program.cs':`using Avalonia;

namespace PocketLedger.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        var builder = AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont();
#if DEBUG
        builder.WithDeveloperTools();
#endif
        builder.StartWithClassicDesktopLifetime(args);
    }
}`,
        'PocketLedger.Android/PocketLedger.Android.csproj':`<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0-android</TargetFramework>
    <OutputType>Exe</OutputType>
    <SupportedOSPlatformVersion>34</SupportedOSPlatformVersion>
    <ApplicationId>dev.appshell.pocketledger.course</ApplicationId>
    <ApplicationTitle>PocketLedger</ApplicationTitle>
    <AndroidPackageFormats>apk</AndroidPackageFormats>
    <EmbedAssembliesIntoApk>true</EmbedAssembliesIntoApk>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../PocketLedger/PocketLedger.csproj" />
    <PackageReference Include="Avalonia.Android" Version="$(AvaloniaVersion)" />
  </ItemGroup>
</Project>`,
        'PocketLedger.Android/MainActivity.cs':`using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace PocketLedger.Android;

[Activity(Label = "PocketLedger", MainLauncher = true,
    Theme = "@style/Theme.AppCompat.Light.NoActionBar",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize |
        ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
    protected override async void OnDestroy()
    {
        var view = Content as PocketLedger.Views.MainView;
        var app = Avalonia.Application.Current as App;
        base.OnDestroy();
        if (view is null || app is null) return;
        try
        {
            await app.ReleaseActivityAsync(view);
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
        }
    }
}`,
        'PocketLedger.Android/Application.cs':`using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace PocketLedger.Android;

[Application]
public sealed class Application : AvaloniaAndroidApplication<App>
{
    public Application(nint handle, JniHandleOwnership transfer) : base(handle, transfer)
    {
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder) =>
        base.CustomizeAppBuilder(builder).WithInterFont();
}`,
        'PocketLedger/App.axaml':`<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:themes="using:AppShell.Avalonia.Themes"
             x:Class="PocketLedger.App" RequestedThemeVariant="Light">
  <Application.Resources>
    <ResourceDictionary>
      <ResourceDictionary.MergedDictionaries>
        <ResourceInclude Source="avares://AppShell.Avalonia/Themes/AppShellTheme.axaml" />
        <ResourceInclude Source="avares://AppShell.Avalonia/Themes/OverlayTheme.axaml" />
      </ResourceDictionary.MergedDictionaries>
      <SolidColorBrush x:Key="Shell.Accent" Color="#12665B" />
      <SolidColorBrush x:Key="Shell.Selected" Color="#DBF1E9" />
      <SolidColorBrush x:Key="Paper" Color="#F3F6F5" />
      <SolidColorBrush x:Key="Pine" Color="#113F39" />
    </ResourceDictionary>
  </Application.Resources>
  <Application.Styles>
    <themes:ShellTheme />
    <Style Selector="TextBlock.heading">
      <Setter Property="FontSize" Value="23" />
      <Setter Property="FontWeight" Value="SemiBold" />
    </Style>
    <Style Selector="TextBlock.muted">
      <Setter Property="Foreground" Value="#546D67" />
      <Setter Property="FontSize" Value="14" />
    </Style>
    <Style Selector="Border.card">
      <Setter Property="Background" Value="White" />
      <Setter Property="CornerRadius" Value="16" />
      <Setter Property="Padding" Value="18" />
    </Style>
    <Style Selector="Button">
      <Setter Property="MinHeight" Value="48" />
      <Setter Property="CornerRadius" Value="12" />
    </Style>
    <Style Selector="Button.primary">
      <Setter Property="Background" Value="{StaticResource Pine}" />
      <Setter Property="Foreground" Value="White" />
      <Setter Property="Padding" Value="18,10" />
    </Style>
  </Application.Styles>
</Application>`
    };
    return files;
}

function courseCommands(toolkit) {
    return {
        bind(name){return name+(toolkit?'Command':'');},
        method(name, asynchronous=true, args=''){
            return (toolkit?'[RelayCommand]\n    private ':'public ')+(asynchronous?'async Task ':'void ')+name+'('+args+')';
        },
        field(name, initial='""'){
            const lower='_'+name[0].toLowerCase()+name.slice(1);
            return toolkit?`[ObservableProperty]
    public partial string ${name} { get; set; } = ${initial};`:`private string ${lower} = ${initial};
    public string ${name}
    {
        get => ${lower};
        set
        {
            if (${lower} == value) return;
            ${lower} = value;
            Notify(nameof(${name}));
        }
    }`;
        },
        input:toolkit?'using CommunityToolkit.Mvvm.Input;\nusing CommunityToolkit.Mvvm.ComponentModel;\n':'',
        partial:toolkit?'partial ':''
    };
}

function courseDomain(stage, {toolkit}, put) {
    put('ViewModels/ScreenViewModel.cs',toolkit?`using CommunityToolkit.Mvvm.ComponentModel;

namespace PocketLedger.ViewModels;

public abstract class ScreenViewModel : ObservableObject
{
    protected void Refresh() => OnPropertyChanged(string.Empty);
    protected void Notify(string name) => OnPropertyChanged(name);
}`:`using System.ComponentModel;

namespace PocketLedger.ViewModels;

public abstract class ScreenViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Refresh() =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));

    protected void Notify(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}`);
    if(stage<2)return;
    put('Models/Kind.cs',`namespace PocketLedger.Models;

public enum Kind { Expense, Income, Transfer }`);
    put('Models/Entry.cs',`using System.Globalization;
using System.Text.Json.Serialization;

namespace PocketLedger.Models;

public sealed record Entry(int Id, DateOnly Date, Kind Kind, decimal Amount,
    string Account, string Member, string Note)
{
    [JsonIgnore]
    public string Other => Account == "Card" ? "Cash" : "Card";

    [JsonIgnore]
    public string Caption => Kind == Kind.Transfer
        ? $"{Account} → {Other}  ·  {Date:dd MMM}"
        : $"{Member}  ·  {Account}  ·  {Date:dd MMM}";

    [JsonIgnore]
    public string Value => (Kind switch
    {
        Kind.Expense => "− ",
        Kind.Income => "+ ",
        _ => "↔ "
    }) + Money(Amount);

    public static string Money(decimal amount) =>
        amount.ToString("#,##0.00", CultureInfo.InvariantCulture) + " ₽";

    public static bool TryAmount(string input, out decimal amount) =>
        decimal.TryParse(input.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out amount)
        && amount is > 0 and <= 1000000000m && decimal.Round(amount, 2) == amount;
}`);
    put('Models/Book.cs',`namespace PocketLedger.Models;

public sealed record Book(decimal Limit, int NextId, Entry[] Entries)
{
    public static Book Example(DateOnly today) => new(32000m, 4,
    [
        new(3, today, Kind.Expense, 840m, "Card", "Alex", "Groceries"),
        new(2, today, Kind.Expense, 320m, "Cash", "Sam", "Metro pass"),
        new(1, today, Kind.Income, 45000m, "Card", "Alex", "Payday")
    ]);

    public decimal Balance(string account) => (account == "Cash" ? 5000m : 0m)
        + Entries.Sum(e => e.Kind switch
        {
            Kind.Transfer => e.Account == account ? -e.Amount : e.Amount,
            Kind.Income when e.Account == account => e.Amount,
            Kind.Expense when e.Account == account => -e.Amount,
            _ => 0m
        });

    public decimal Spent(DateOnly today, string? member = null) =>
        Entries.Where(e => e.Kind == Kind.Expense &&
            e.Date.Year == today.Year && e.Date.Month == today.Month &&
            (member is null || e.Member == member)).Sum(e => e.Amount);
}`);
    put('Services/BookJson.cs',`using System.Text.Json.Serialization;
using PocketLedger.Models;

namespace PocketLedger.Services;

[JsonSerializable(typeof(Book))]
internal partial class BookJson : JsonSerializerContext
{
}`);
    put('Services/LedgerStore.cs',`using System.Text.Json;
using PocketLedger.Models;

namespace PocketLedger.Services;

public sealed class LedgerStore
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PocketLedger.Course");
    private static readonly string PathToBook = Path.Combine(Folder, "book.json");
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Book? _current;
    public Book Current => _current ?? throw new InvalidOperationException("Book not loaded");
    public event Action? Changed;

    public async Task LoadAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_current is not null) return;
            Directory.CreateDirectory(Folder);
            string data;
            try
            {
                data = await File.ReadAllTextAsync(PathToBook);
            }
            catch (FileNotFoundException)
            {
                _current = Book.Example(DateOnly.FromDateTime(DateTime.Today));
                return;
            }

            var book = JsonSerializer.Deserialize(data, BookJson.Default.Book);
            if (book is not { Limit: > 0, Entries.Length: > 0 })
            {
                throw new JsonException("Invalid book");
            }

            var ids = new HashSet<int>();
            foreach (var entry in book.Entries)
            {
                if (entry is not { Id: > 0, Note: not null } ||
                    entry.Id >= book.NextId || !ids.Add(entry.Id))
                {
                    throw new JsonException("Invalid receipt");
                }
            }

            _current = book;
        }
        finally
        {
            _gate.Release();
        }
    }${stage>=4?`

    public Task PostAsync(Entry draft) => CommitAsync(book =>
    {
        if (draft.Amount <= 0 ||
            (draft.Kind != Kind.Income && draft.Amount > book.Balance(draft.Account)))
        {
            throw new InvalidOperationException("Check the amount and available balance.");
        }

        var saved = draft with { Id = book.NextId };
        return book with { Entries = [saved, .. book.Entries], NextId = checked(book.NextId + 1) };
    });
${stage>=6?`
    public Task SetLimitAsync(decimal amount) =>
        CommitAsync(book => book with { Limit = amount });
`:''}
    private async Task CommitAsync(Func<Book, Book> change)
    {
        await _gate.WaitAsync();
        try
        {
            var next = change(Current);
            var temp = PathToBook + ".tmp";
            await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(next, BookJson.Default.Book));
            File.Move(temp, PathToBook, true);
            _current = next;
        }
        finally
        {
            _gate.Release();
        }
        Changed?.Invoke();
    }`:''}
}`);
}

function courseHomeModel(n, options, put) {
    const {method,field,partial,input}=courseCommands(options.toolkit);
    put('ViewModels/HomeViewModel.cs',`${input}using AppShell.Avalonia.Navigation.Contracts;
using AppShell.Avalonia.Navigation.Sections;
using AppShell.Avalonia.Navigation.Session;${n>=2?`
using PocketLedger.Models;
using PocketLedger.Services;`:''}${n>=3?`
using AppShell.Avalonia.Navigation.Pages;`:''}${n>=4?`
using AppShell.Avalonia.Navigation.Results;`:''}${n>=6?`
using AppShell.Avalonia.Overlays.Results;
using AppShell.Avalonia.Overlays.BottomSheets;`:''}${n>=7?`
using AppShell.Avalonia.Overlays.Popups;`:''}${n>=8?`
using AppShell.Avalonia.Lifecycle;`:''}${n>=10?`
using AppShell.Avalonia.Navigation.Regions;`:''}${n>=11?`
using AppShell.Avalonia.Navigation.DeepLinks;`:''}${n>=13?`
using AppShell.Avalonia.Navigation.Events;`:''}

namespace PocketLedger.ViewModels;

public sealed ${partial}class HomeViewModel : ScreenViewModel, IDisposable
{
    private readonly INavigator _nav;${n>=2?`
    private readonly LedgerStore _store;`:''}${n>=4?`
    private bool _editing;`:''}${n>=7?`
    public PopupAnchorId MemberAnchor { get; } = new("journal-member");
    ${field("Member",'"Everyone"')}`:''}${n>=8?`
    public ShellLifecycle Lifecycle { get; } = new();
    ${field('Query')}
    private string _filter = "";`:''}${n>=10?`
    public NavigationRegion Reader { get; } = new() { ForwardLimit = 5 };`:''}${n>=11?`
    ${field('Link','"/entry/3"')}`:''}${n>=12?`
    private readonly AppShellSession _session;`:''}${n>=13?`
    private readonly IDisposable _events;
    public int Opened { get; private set; }`:''}

    public HomeViewModel(AppShellSession session${n>=2?', LedgerStore store':''})
    {
        _nav = session.Navigation;${n>=2?`
        _store = store;
        _store.Changed += Refresh;`:''}${n>=8?`
        var search = LifecycleOperation.WhileCurrent(ApplyFilterAsync)
            .RestartOn(this, nameof(Query))
            .Debounce(TimeSpan.FromMilliseconds(250));
        Lifecycle.Add(search);`:''}${n>=11?`
        _nav.Links.MapRoute<int>("/entry/{id:int}", (id, ct) =>
        {
            var item = _store.Current.Entries.FirstOrDefault(e => e.Id == id);
            return item is null
                ? Task.FromResult(NavigationResult.UnknownPage)
                : _nav.PushAsync(AppShellPages.Receipt, item,
                    new PageOptions
                    {
                        Section = new ShellSectionId("journal"),
                        ReturnToPreviousSectionOnBack = true
                    }, ct);
        });`:''}${n>=12?`
        _session = session;${options.di?'':`
        session.RegisterForRestore(AppShellPages.Receipt);`}`:''}${n>=13?`
        _events = session.NavigationEvents.Subscribe<PagePushed>(_ =>
        {
            Opened++;
            Notify(nameof(Opened));
        });`:''}
    }

    ${method('Journal')}
    {
        await _nav.SelectSectionAsync(new ShellSectionId("journal"));
    }
${n>=2?`
    private Book Book => _store.Current;
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
    public string Card => Entry.Money(Book.Balance("Card"));
    public string Cash => Entry.Money(Book.Balance("Cash"));
    public string Total => Entry.Money(Book.Balance("Card") + Book.Balance("Cash"));
    public string Spent => Entry.Money(Book.Spent(Today));
    public IEnumerable<${n>=3?'EntryRowViewModel':'Entry'}> JournalRows => Book.Entries${n>=7?`
        .Where(e => Member == "Everyone" || e.Member == Member)`:''}${n>=8?`
        .Where(e => e.Note.Contains(_filter, StringComparison.OrdinalIgnoreCase))`:''}${n>=3?`
        .Select(e => new EntryRowViewModel(_nav, e))`:''};
`:''}${n>=3?`
    ${method('Latest')}
    {
        var item = Book.Entries.First();
        await _nav.PushAsync(AppShellPages.Receipt, item,
            PageOptions.ReuseExisting(item.Id));
    }
`:''}${n>=4?`
    ${method('Expense')} => await AddAsync(Kind.Expense);
    ${method('Income')} => await AddAsync(Kind.Income);${n>=5?`
    ${method('Transfer')} => await AddAsync(Kind.Transfer);`:''}

    private async Task AddAsync(Kind kind)
    {
        if (_editing) return;
        _editing = true;
        try
        {
            var request = new ComposeRequest(kind, Book.Balance("Card"), Book.Balance("Cash"));
            var result = await _nav.PushForResultAsync(AppShellPages.Compose, request);
            if (result is ShellPageResult<Entry>.Completed saved)
            {
                await _store.PostAsync(saved.Value);
                _nav.Toasts.Notify("Recorded");
            }
            else if (result is ShellPageResult<Entry>.NotOpened denied)
            {
                _nav.Toasts.Notify(denied.Reason.ToString());
            }
        }
        catch (Exception ex)
        {
            _nav.Toasts.Notify(ex.Message);
        }
        finally
        {
            _editing = false;
        }
    }
`:''}${n>=6?`
    public string Limit => Entry.Money(Book.Limit);
    public string Left => Entry.Money(Book.Limit - Book.Spent(Today));
    public string Alex => Entry.Money(Book.Spent(Today, "Alex"));
    public string Sam => Entry.Money(Book.Spent(Today, "Sam"));
    public double Used => Math.Min(100, (double)(100 * Book.Spent(Today) / Book.Limit));

    ${method('EditLimit')}
    {
        try
        {
            var result = await _nav.BottomSheets.ShowAsync<decimal, decimal>(
                Book.Limit, context => new LimitViewModel(context),
                new BottomSheetDetents([0.48, 0.8]));
            if (result is OverlayResult<decimal>.Completed saved)
            {
                await _store.SetLimitAsync(saved.Value);
                _nav.Toasts.Notify("Limit updated");
            }
        }
        catch (Exception ex)
        {
            _nav.Toasts.Notify(ex.Message);
        }
    }
`:''}${n>=7?`
    ${method('Filter')}
    {
        var result = await _nav.Popups.ShowAsync<string, string>(
            MemberAnchor, Member, context => new FilterViewModel(context));
        if (result is OverlayResult<string>.Completed selected)
        {
            Member = selected.Value;
            Notify(nameof(JournalRows));
        }
    }
`:''}${n>=8?`
    private Task ApplyFilterAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        _filter = Query.Trim();
        Notify(nameof(JournalRows));
        return Task.CompletedTask;
    }
`:''}${n>=10?`
    ${method('ReviewAlex')} => await ReviewAsync("Alex");
    ${method('ReviewSam')} => await ReviewAsync("Sam");

    private async Task ReviewAsync(string member)
    {
        var item = Book.Entries.FirstOrDefault(e => e.Member == member && e.Kind == Kind.Expense);
        if (item is not null)
        {
            await Reader.ReplaceStackAsync(AppShellPages.Receipt, item);
        }
    }
`:''}${n>=11?`
    ${method('OpenLink')}
    {
        if (!Uri.TryCreate(Link, UriKind.Relative, out var uri) || !_nav.Links.Matches(uri))
        {
            _nav.Toasts.Notify("Try /entry/3");
            return;
        }
        var result = await _nav.Links.OpenDetailedAsync(uri);
        if (result.Status != DeepLinkStatus.Opened)
        {
            _nav.Toasts.Notify("Entry unavailable");
        }
    }
`:''}${n>=12?`
    ${method('Bookmark')}
    {
        try
        {
            await BookmarkStore.SaveAsync(_session, _store);
            _nav.Toasts.Notify("Workspace saved");
        }
        catch (Exception ex)
        {
            _nav.Toasts.Notify(ex.Message);
        }
    }
`:''}
    public void Dispose()
    {${n>=13?`
        _events.Dispose();`:''}${n>=2?`
        _store.Changed -= Refresh;`:''}
    }
}`)
}

function coursePages(n, options, put) {
    if(n<3)return;
    const {method,bind,field,input,partial}=courseCommands(options.toolkit);
    put('ViewModels/EntryRowViewModel.cs',`${input}using PocketLedger.Models;
using AppShell.Avalonia.Navigation.Contracts;
using AppShell.Avalonia.Navigation.Pages;

namespace PocketLedger.ViewModels;

public sealed ${partial}class EntryRowViewModel
{
    private readonly INavigator _nav;
    public Entry Item { get; }

    public EntryRowViewModel(INavigator nav, Entry item)
    {
        _nav = nav;
        Item = item;
    }

    ${method('Open')}
    {
        var options = PageOptions.JoinDuplicates((typeof(Entry), Item.Id));
        await _nav.PushAsync(AppShellPages.Receipt, Item, options);
    }
}`)
    put('ViewModels/ReceiptViewModel.cs',`${n>=14?input+'using AppShell.Avalonia.Navigation.Contracts;\n':''}using AppShell.Avalonia.Navigation.Pages;
using PocketLedger.Models;

namespace PocketLedger.ViewModels;

public sealed ${n>=14?partial:''}class ReceiptViewModel
{${n>=14?'\n    private readonly INavigator _nav;':''}
    public Entry Item { get; }
    public string Reference => $"#{Item.Id}  ·  {Item.Kind}  ·  {Item.Member}";

    public ReceiptViewModel(PageContext<Entry> context${n>=14?', INavigator nav':''})
    {
        Item = context.Input;${n>=14?'\n        _nav = nav;':''}
    }${n>=14?`

    ${method('Explain')}
    {
        var scope = await _nav.GetCurrentPageScopeAsync();
        if (scope is null) return;
        var view = new TrailViewModel(_nav, scope, Item, false);
        await _nav.PushAsync(new ShellPageRequest(view, "Impact"));
    }`:''}
}`)
    put('Views/ReceiptPage.axaml',`<ContentPage xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vm="using:PocketLedger.ViewModels"
             x:Class="PocketLedger.Views.ReceiptPage" x:DataType="vm:ReceiptViewModel"
             Header="Transaction">
  <ScrollViewer>
    <StackPanel Margin="16" Spacing="8">
      <TextBlock Classes="muted" Text="{Binding Reference}" />
      <TextBlock Classes="heading" Text="{Binding Item.Note}" TextWrapping="Wrap" />
      <TextBlock FontSize="26" Text="{Binding Item.Value}" />
      <TextBlock Text="{Binding Item.Caption}" />${n>=14?`\n      <Button Content="Explain amount" Command="{Binding ${bind('Explain')}}" />`:''}
    </StackPanel>
  </ScrollViewer>
</ContentPage>`)
    function page(name,key=''){
        put('Views/'+name+'Page.axaml.cs',`using Avalonia.Controls;
using AppShell.Avalonia.Navigation.Registration;
using PocketLedger.ViewModels;

namespace PocketLedger.Views;

[AppShellPage<${name}ViewModel>${key}]
public sealed partial class ${name}Page : ContentPage
{
    public ${name}Page()
    {
        InitializeComponent();
    }
}`)
    }
    page('Receipt',n>=12?'(RestoreKey = "entry", RestoreVersion = 1)':'')
    if(n<4)return;
    put('Models/ComposeRequest.cs',`namespace PocketLedger.Models;

public sealed record ComposeRequest(Kind Kind, decimal Card, decimal Cash);`)
    put('ViewModels/ComposeViewModel.cs',`${input}using AppShell.Avalonia.Navigation.Contracts;
using AppShell.Avalonia.Navigation.Pages;
using PocketLedger.Models;${n>=5?`
using AppShell.Avalonia.Navigation.Guards;`:''}

namespace PocketLedger.ViewModels;

public sealed ${partial}class ComposeViewModel : ScreenViewModel
{
    private readonly PageContext<ComposeRequest, Entry> _context;
    private readonly INavigator _nav;
    public string Heading => _context.Input.Kind.ToString();
    public string Account { get; private set; } = "Card";
    public string Member { get; private set; } = "Alex";
    public string Route => _context.Input.Kind == Kind.Transfer
        ? Account + " → " + (Account == "Card" ? "Cash" : "Card")
        : Account;
    ${field('Note')}
    ${field('Amount')}

    public ComposeViewModel(PageContext<ComposeRequest, Entry> context, INavigator nav)
    {
        _context = context;
        _nav = nav;
    }

    ${method('SwitchAccount',false)}
    {
        Account = Account == "Card" ? "Cash" : "Card";
        Refresh();
    }

    ${method('SwitchMember',false)}
    {
        Member = Member == "Alex" ? "Sam" : "Alex";
        Refresh();
    }
${n>=5?`
    private bool _accepting;

    ${method('Leave',true,'PageLeaveRequest request')}
    {
        if (_accepting || (Amount.Length == 0 && Note.Length == 0))
        {
            request.Allow();
            return;
        }

        try
        {
            await request.DecideAsync(token =>
                _nav.Dialogs.ConfirmAsync("Discard this draft?", token));
        }
        catch (OperationCanceledException) when (request.CancellationToken.IsCancellationRequested)
        {
            // The navigation was canceled.
        }
    }
`:''}
    ${method('Save')}
    {
        if (!Entry.TryAmount(Amount, out var value))
        {
            _nav.Toasts.Notify("Enter a positive amount with up to two decimals.");
            return;
        }

        var input = _context.Input;
        var available = Account == "Card" ? input.Card : input.Cash;
        if (input.Kind != Kind.Income && value > available)
        {
            _nav.Toasts.Notify("Insufficient funds on " + Account);
            return;
        }

        var draft = new Entry(0, DateOnly.FromDateTime(DateTime.Today),
            input.Kind, value, Account, Member,
            string.IsNullOrWhiteSpace(Note) ? Heading : Note.Trim());
${n>=5?`        _accepting = true;
        try
        {
            await _context.CompleteAsync(draft);
        }
        finally
        {
            _accepting = false;
        }`:`        await _context.CompleteAsync(draft);`}
    }
}`)
    put('Views/ComposePage.axaml',`<ContentPage xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vm="using:PocketLedger.ViewModels"
             xmlns:shell="using:AppShell.Avalonia.Controls"
             x:Class="PocketLedger.Views.ComposePage" x:DataType="vm:ComposeViewModel"
             Header="New transaction"${n>=5?`
             shell:AppShell.CanLeaveCommand="{Binding ${bind('Leave')}}"`:''}>
  <ScrollViewer>
    <StackPanel Margin="20" MaxWidth="520" Spacing="12">
      <TextBlock Classes="heading" Text="{Binding Heading}" />
      <TextBox Text="{Binding Amount, Mode=TwoWay}" PlaceholderText="Amount in ₽"
               AutomationProperties.Name="Amount" />
      <TextBox Text="{Binding Note, Mode=TwoWay}" MaxLength="76" PlaceholderText="Note"
               AutomationProperties.Name="Note" />
      <TextBlock Classes="muted" Text="Tap to change account or family member" />
      <WrapPanel>
        <Button Content="{Binding Route}" Command="{Binding ${bind('SwitchAccount')}}" Margin="0,0,8,8" />
        <Button Content="{Binding Member}" Command="{Binding ${bind('SwitchMember')}}" />
      </WrapPanel>
      <Button Classes="primary" Content="Save transaction" Command="{Binding ${bind('Save')}}" />
    </StackPanel>
  </ScrollViewer>
</ContentPage>`)
    page('Compose')
    if(n<6)return;
    put('ViewModels/LimitViewModel.cs',`${input}using AppShell.Avalonia.Overlays.Results;
using PocketLedger.Models;

namespace PocketLedger.ViewModels;

public sealed ${partial}class LimitViewModel : ScreenViewModel
{
    private readonly OverlayContext<decimal, decimal> _context;
    ${field('Amount')}
    ${field('Error')}

    public LimitViewModel(OverlayContext<decimal, decimal> context)
    {
        _context = context;
        Amount = context.Input.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    ${method('Apply',false)}
    {
        if (Entry.TryAmount(Amount, out var limit)) _context.Complete(limit);
        else Error = "Enter a positive monthly limit.";
    }
}`)
    if(n<7)return;
    put('ViewModels/FilterViewModel.cs',`${input}using AppShell.Avalonia.Overlays.Results;

namespace PocketLedger.ViewModels;

public sealed ${partial}class FilterViewModel
{
    private readonly OverlayContext<string, string> _context;

    public FilterViewModel(OverlayContext<string, string> context)
    {
        _context = context;
    }

    ${method('Everyone',false)} => _context.Complete("Everyone");
    ${method('Alex',false)} => _context.Complete("Alex");
    ${method('Sam',false)} => _context.Complete("Sam");
}`)
}

function courseTrail(n,options,put){
    if(n<14)return;
    const {method,input,partial}=courseCommands(options.toolkit);
    put('ViewModels/TrailViewModel.cs',`${input}using AppShell.Avalonia.Navigation.Contracts;
using AppShell.Avalonia.Navigation.Lifetimes;
using AppShell.Avalonia.Navigation.Pages;
using PocketLedger.Models;

namespace PocketLedger.ViewModels;

public sealed ${partial}class TrailViewModel
{
    private readonly INavigator _nav;
    private readonly ShellPageScope _receipt;
    private readonly Entry _item;
    private readonly bool _person;

    public TrailViewModel(INavigator nav, ShellPageScope receipt, Entry item, bool person)
    {
        _nav = nav;
        _receipt = receipt;
        _item = item;
        _person = person;
    }

    public string Explanation => _person
        ? $"{_item.Member} · {_item.Kind} · {_item.Value}"
        : _item.Kind == Kind.Transfer
            ? $"{_item.Account} → {_item.Other} · family total unchanged"
            : $"{_item.Account} · {_item.Value}";

    private ShellPageRequest Next() => new(
        new TrailViewModel(_nav, _receipt, _item, !_person),
        _person ? "Account impact" : "Member");

    ${method('Compare')} => await _nav.PushAsync(Next());

    ${method('Switch')} => await _nav.ReplaceAsync(Next());

    ${method('Return')}
    {
        var result = await _nav.PopToAsync(_receipt);
        if (result != NavigationResult.Completed)
        {
            _nav.Toasts.Notify(result.ToString());
        }
    }
}`)
}

function courseView(n,options,put){
    const {bind}=courseCommands(options.toolkit);
    const action=(label,method,primary=false)=>`<Button Content="${label}" Command="{Binding ${bind(method)}}"${primary?' Classes="primary"':''} Margin="0,0,8,8" />`;
    const stack=(content)=>`<ScrollViewer HorizontalScrollBarVisibility="Disabled">
          <StackPanel Margin="16" MaxWidth="840" Spacing="14">
${content}
          </StackPanel>
        </ScrollViewer>`;
    const amount=(text,prop,col=0)=>`<StackPanel Grid.Column="${col}" Spacing="6">
                    <TextBlock Text="${text}" Classes="muted" />
                    <TextBlock Text="{Binding ${prop}}" FontSize="17" FontWeight="SemiBold" TextWrapping="Wrap" />
                  </StackPanel>`;
    const icon=(data)=>`<sections:ShellSection.Icon>
          <Path Data="${data}" Width="20" Height="20" Stretch="Uniform" Stroke="{StaticResource Pine}" StrokeThickness="1.8" />
        </sections:ShellSection.Icon>`;
    const budget=n>=6?`
      <sections:ShellSection Header="Family" Id="family">
        ${icon('M2,19 V12 H6 V19 Z M10,19 V4 H14 V19 Z M18,19 V8 H22 V19 Z')}
        <ContentPage Header="Family" NavigationPage.HasNavigationBar="False">
          ${stack(`            <TextBlock Classes="heading" Text="Family budget" />
            <Border Classes="card">
              <StackPanel Spacing="16">
                <Grid ColumnDefinitions="*,*" ColumnSpacing="10">
                  ${amount("Monthly limit","Limit")}
                  ${amount("Remaining","Left",1)}
                </Grid>
                <ProgressBar Value="{Binding Used}" Maximum="100" />
                <Grid ColumnDefinitions="*,*" ColumnSpacing="10">
                  ${amount("Alex spent","Alex")}
                  ${amount("Sam spent","Sam",1)}
                </Grid>
                ${action("Edit limit","EditLimit",true)}
              </StackPanel>
            </Border>${n>=10?`
            <TextBlock Text="Latest expense" Classes="muted" />
            <WrapPanel>
              ${action('Alex','ReviewAlex')}
              ${action('Sam','ReviewSam')}
            </WrapPanel>
            <Border CornerRadius="16" Background="White" ClipToBounds="True">
              <NavigationPage Height="280" shell:AppShell.Region="{Binding Reader}"
                              shell:AppShell.ClearRootOnBack="True" />
            </Border>`:''}`)}
        </ContentPage>
      </sections:ShellSection>`:'';
    const bar=n<9?'':`
      <shell:AppShell.NavigationLayouts>
        <shell:NavigationLayout Menu="Bar" Placement="Bottom" Labels="Always" Height="72"${n>=15?` IsFloating="True" CornerRadius="26" Margin="12,4,12,10"`:''} />
        <shell:NavigationLayout MinWidth="650" Menu="Rail" Width="76" Placement="Left"
                                ShowExpandButton="True" ExpandedWidth="210" ExpansionMode="Overlay" />
        <shell:NavigationLayout MinWidth="960" Menu="Sidebar" Placement="Left" Width="202"${n>=15?`>
          <shell:NavigationLayout.MenuTemplate>
            <DataTemplate x:DataType="shell:AppShell">
              <StackPanel Margin="8,16" Spacing="12">
                <TextBlock Text="WORKSPACE" Classes="muted" Margin="12,4" />
                <shell:NavigationItemsPresenter />
              </StackPanel>
            </DataTemplate>
          </shell:NavigationLayout.MenuTemplate>
        </shell:NavigationLayout>`:' />'}
      </shell:AppShell.NavigationLayouts>`;
    const templates=n<6?'':`
  <UserControl.DataTemplates>${n>=14?`
    <DataTemplate DataType="vm:TrailViewModel" x:DataType="vm:TrailViewModel">
      <ScrollViewer>
        <StackPanel Margin="16" Spacing="8">
          <TextBlock Text="{Binding Explanation}" TextWrapping="Wrap" FontSize="18" />
          <WrapPanel>
            ${action("Compare","Compare")}
            ${action("Switch view","Switch")}
            ${action("Return to receipt","Return",true)}
          </WrapPanel>
        </StackPanel>
      </ScrollViewer>
    </DataTemplate>`:''}
    <DataTemplate DataType="vm:LimitViewModel" x:DataType="vm:LimitViewModel">
      <StackPanel Margin="18" Spacing="12">
        <TextBlock Text="Monthly expense limit" Classes="heading" />
        <TextBox Text="{Binding Amount, Mode=TwoWay}" AutomationProperties.Name="Limit" />
        <TextBlock Text="{Binding Error}" Classes="muted" />
        ${action('Apply','Apply',true)}
      </StackPanel>
    </DataTemplate>${n>=7?`
    <DataTemplate DataType="vm:FilterViewModel" x:DataType="vm:FilterViewModel">
      <StackPanel MinWidth="180" Margin="8" Spacing="4">
        ${action("Everyone","Everyone")}
        ${action("Alex","Alex")}
        ${action("Sam","Sam")}
      </StackPanel>
    </DataTemplate>`:''}
  </UserControl.DataTemplates>`;
    const home=stack(n===1?`            <TextBlock Classes="heading" Text="PocketLedger" />
            ${action("Open journal","Journal",true)}`:`            <Border Background="{StaticResource Pine}" CornerRadius="22" Padding="22">
              <StackPanel Spacing="10">
                <TextBlock Text="FAMILY BALANCE" FontSize="12" LetterSpacing="1.4" Foreground="#A1E2CA" />
                <TextBlock Text="{Binding Total}" FontSize="30" Foreground="White" FontWeight="SemiBold" TextWrapping="Wrap" />
                <TextBlock Text="Spent this month" Foreground="#C5E6DA" />
                <TextBlock Text="{Binding Spent}" Foreground="White" FontSize="17" />
              </StackPanel>
            </Border>
            <Border Classes="card">
              <Grid ColumnDefinitions="*,*" ColumnSpacing="8">
                ${amount("Card","Card")}
                ${amount("Cash","Cash",1)}
              </Grid>
            </Border>${n>=4?`
            <WrapPanel>
              ${action('− Expense','Expense',true)}
              ${action('+ Income','Income')}${n>=5?`
              ${action('Transfer','Transfer')}`:''}
            </WrapPanel>`:''}
            <Border Classes="card">
              <StackPanel Spacing="10">
                <TextBlock Text="Activity" Classes="heading" />
                <WrapPanel>
                  ${action('Open journal','Journal')}${n>=3?`
                  ${action('Latest receipt','Latest')}`:''}
                </WrapPanel>
              </StackPanel>
            </Border>${n>=11?`
            <Border Classes="card">
              <StackPanel Spacing="8">
                <TextBlock Text="Open by reference" Classes="muted" />
                <TextBox Text="{Binding Link, Mode=TwoWay}" AutomationProperties.Name="Entry link" />
                <WrapPanel>
                  ${action('Open link','OpenLink')}${n>=12?`
                  ${action('Bookmark','Bookmark')}`:''}
                </WrapPanel>
              </StackPanel>
            </Border>`:''}`);
    const prefix=n>=3?'Item.':'';
    const row=`<Grid ColumnDefinitions="*,Auto" RowDefinitions="Auto,Auto" ColumnSpacing="8" RowSpacing="4">
                      <TextBlock Text="{Binding ${prefix}Note}" FontWeight="SemiBold" TextTrimming="CharacterEllipsis" />
                      <TextBlock Grid.Row="1" Classes="muted" Text="{Binding ${prefix}Caption}" TextTrimming="CharacterEllipsis" />
                      <TextBlock Grid.Column="1" Grid.RowSpan="2" VerticalAlignment="Center"
                                 FontWeight="SemiBold" Text="{Binding ${prefix}Value}" />
                    </Grid>`;
    const shell=`  <hosting:AppShellOverlayHost x:Name="Layers" MaxVisibleToasts="2"
          ShowBottomSheetHandle="True" BottomSheetScrollMode="HandleOnly"
          MaxBottomSheetWidth="480" BottomSheetHorizontalAlignment="Center">
    <shell:AppShell x:Name="Shell" Background="{StaticResource Paper}">
      <shell:AppShell.Header>
        <DockPanel Margin="16,10">
          <StackPanel DockPanel.Dock="Right" Orientation="Horizontal" Spacing="6">
${n>=10?`            <Button x:Name="DesktopBack" Content="←" Command="{Binding #Shell.BackCommand}"
                    AutomationProperties.Name="Back" ToolTip.Tip="Back in active region or section" />
`:''}${n>=3?`            <Button Content="→" Command="{Binding #Shell.ForwardCommand}" AutomationProperties.Name="Forward" />`:''}${n>=8?`
            <Button Content="Tools" Click="ToggleTools" />`:''}
          </StackPanel>
          <TextBlock Classes="heading" Text="PocketLedger" TextTrimming="CharacterEllipsis" VerticalAlignment="Center" />
        </DockPanel>
      </shell:AppShell.Header>${bar}${n>=8?`
      <shell:AppShell.Drawers>
        <DrawerPage x:Name="Tools" DrawerPlacement="Top" DrawerLength="180"
                    DrawerBehavior="Flyout" DrawerLayoutBehavior="Overlay" shell:Drawer.BackdropScope="Shell">
          <DrawerPage.Drawer>
            <StackPanel Margin="18" Spacing="8">
              <TextBlock Text="Workspace" Classes="heading" />
              <WrapPanel>
                <Button Content="Journal" Click="OpenJournal" Margin="0,0,8,0" />${n>=12?`
                <Button Content="Bookmark" Command="{Binding ${bind('Bookmark')}}" Margin="0,0,8,0" />`:''}${n>=13?`
                <Button x:Name="Board" Content="2nd window" Click="ShowBoard" />`:''}
              </WrapPanel>${n>=13?`
              <TextBlock Text="{Binding Opened, StringFormat='Pages opened here: {0}'}" Classes="muted" />`:''}
            </StackPanel>
          </DrawerPage.Drawer>
        </DrawerPage>
      </shell:AppShell.Drawers>`:''}
      <sections:ShellSection Id="home" Header="Home" ForwardLimit="6">
        ${icon('M2,10 L12,2 22,10 V22 H15 V14 H9 V22 H2 Z')}
        <ContentPage Header="Home" NavigationPage.HasNavigationBar="False">
          ${home}
        </ContentPage>
      </sections:ShellSection>
      <sections:ShellSection Id="journal" Header="Journal" ForwardLimit="6">
        ${icon('M3,3 H21 V21 H3 Z M7,8 H17 M7,12 H16 M7,16 H12')}
        <ContentPage Header="Journal" NavigationPage.HasNavigationBar="False"${n>=8?` shell:AppShell.Lifecycle="{Binding Lifecycle}"`:''}>
          <Grid Margin="16" RowDefinitions="Auto,Auto,*" RowSpacing="10">
            <DockPanel>${n>=7?`
              <Border DockPanel.Dock="Right" hosting:AppShellOverlayHost.PopupAnchor="{Binding MemberAnchor}">
                <Button Content="{Binding Member}" Command="{Binding ${bind('Filter')}}" />
              </Border>`:''}
              <TextBlock Text="Journal" Classes="heading" VerticalAlignment="Center" />
            </DockPanel>${n>=8?`
            <TextBox Grid.Row="1" Text="{Binding Query, Mode=TwoWay}" PlaceholderText="Search by note"
                     AutomationProperties.Name="Search transactions" />`:''}${n>=2?`
            <ListBox Grid.Row="2" ItemsSource="{Binding JournalRows}" Background="Transparent">
              <ListBox.ItemTemplate>
                <DataTemplate x:DataType="${n>=3?'vm:EntryRowViewModel':'m:Entry'}">
                  ${n>=3?`<Button Command="{Binding ${bind('Open')}}" HorizontalAlignment="Stretch"
                          HorizontalContentAlignment="Stretch" Padding="14" Background="White">
                    ${row}
                  </Button>`:row}
                </DataTemplate>
              </ListBox.ItemTemplate>
            </ListBox>`:`\n            <TextBlock Grid.Row="2" Text="No transactions yet" />`}
          </Grid>
        </ContentPage>
      </sections:ShellSection>${budget}
    </shell:AppShell>
  </hosting:AppShellOverlayHost>`;
    put('Views/MainView.axaml',`<UserControl xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:shell="using:AppShell.Avalonia.Controls"
             xmlns:sections="using:AppShell.Avalonia.Controls.Sections"
             xmlns:hosting="using:AppShell.Avalonia.Overlays.Hosting"
             xmlns:m="using:PocketLedger.Models"
             xmlns:vm="using:PocketLedger.ViewModels"
             x:Class="PocketLedger.Views.MainView" x:DataType="vm:HomeViewModel">${templates}
  <Grid>
${shell.replace(/^  /gm,'    ')}
    <StackPanel x:Name="LoadFailure" IsVisible="False" VerticalAlignment="Center"
                HorizontalAlignment="Center" Margin="24" Spacing="12" MaxWidth="420">
      <TextBlock Classes="heading" Text="Could not load the ledger" TextWrapping="Wrap" />
      <TextBlock Text="Check access to book.json or restore a valid copy, then try again."
                 TextWrapping="Wrap" />
      <Button x:Name="RetryLoad" Content="Retry" Classes="primary" />
    </StackPanel>
  </Grid>
</UserControl>`)
}

function courseComposition(n,{di},put){
    if(di)put('Composition/Services.cs',`using AppShell.Avalonia.Navigation.Registration;
using Microsoft.Extensions.DependencyInjection;${n>=2?`
using PocketLedger.Services;`:''}
using PocketLedger.ViewModels;
using PocketLedger.Views;

namespace PocketLedger.Composition;

internal static class Services
{
    internal static IServiceCollection AddPocketLedger(this IServiceCollection services)
    {${n>=2?`
        services.AddSingleton<LedgerStore>();`:''}
        services.${n>=3?'AddAppShell':'AddAppShellSession'}();
        services.AddScoped<HomeViewModel>();
        services.AddScoped<MainView>();${n>=13?`
        services.AddScoped<BoardWindow>();`:''}
        return services;
    }
}`)
    put('Composition/MainScope.cs',`using Avalonia.Interactivity;
using AppShell.Avalonia.Navigation.Session;${di?`
using Microsoft.Extensions.DependencyInjection;`:''}${n>=2?`
using PocketLedger.Services;`:''}
using PocketLedger.ViewModels;
using PocketLedger.Views;

namespace PocketLedger.Composition;

internal sealed class MainScope : IAsyncDisposable
{${di?`
    private readonly AsyncServiceScope _scope;`:`
    private readonly AppShellSession _session = new();${n>=2?`
    private readonly LedgerStore _store;`:''}
    private HomeViewModel? _home;`}
    private MainView? _view;
    private bool _closed;${n>=12?`
    private readonly CancellationTokenSource _startup = new();`:''}
${di?`
    public MainScope(IServiceProvider root)
    {
        _scope = root.CreateAsyncScope();
    }
`:n>=2?`
    public MainScope(LedgerStore store)
    {
        _store = store;
    }
`:''}
    public MainView CreateView()
    {
        _view = ${di?'_scope.ServiceProvider.GetRequiredService<MainView>()':'new MainView(_session)'};
        _view.Loaded += Start;
        return _view;
    }

    private ${n>=2?'async ':''}void Start(object? sender, RoutedEventArgs args)
    {
        if (_closed || _view is not { } view) return;
        view.Loaded -= Start;${n>=2?`
        view.RetryLoad.Click -= Start;
        view.IsEnabled = false;
        var store = ${di?'_scope.ServiceProvider.GetRequiredService<LedgerStore>()':'_store'};
        try
        {
            await store.LoadAsync();
        }
        catch (Exception ex)
        {
            if (_closed) return;
            System.Diagnostics.Trace.TraceError(ex.ToString());
            view.Layers.IsVisible = false;
            view.LoadFailure.IsVisible = true;
            view.RetryLoad.Click += Start;
            view.IsEnabled = true;
            view.RetryLoad.Focus();
            return;
        }

        if (_closed) return;
        view.LoadFailure.IsVisible = false;
        view.Layers.IsVisible = true;
        view.DataContext = ${di?'_scope.ServiceProvider.GetRequiredService<HomeViewModel>()':'_home = new HomeViewModel(_session, store)'};${n>=12?`
        try
        {
            await BookmarkStore.RestoreAsync(view.Session, store, _startup.Token);
        }
        catch (Exception ex)
        {
            if (_closed) return;
            System.Diagnostics.Trace.TraceError(ex.ToString());
            view.Session.Toasts.Notify("Could not restore the saved page.");
        }`:''}
        if (!_closed) view.IsEnabled = true;`:`
        view.DataContext = ${di?'_scope.ServiceProvider.GetRequiredService<HomeViewModel>()':'_home = new HomeViewModel(_session)'};`}
    }

    public async ValueTask DisposeAsync()
    {
        if (_closed) return;
        _closed = true;
        if (_view is not null)
        {
            _view.Loaded -= Start;
            _view.RetryLoad.Click -= Start;
        }${n>=12?`
        _startup.Cancel();
        _startup.Dispose();`:''}${di?`
        await _scope.DisposeAsync();`:`
        _home?.Dispose();
        await _session.DisposeAsync();`}
    }
}`)
    put('App.axaml.cs',`using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using PocketLedger.Composition;
using PocketLedger.Views;${di?`
using Microsoft.Extensions.DependencyInjection;`:n>=2?`
using PocketLedger.Services;`:''}${n>=13?`
using AppShell.Avalonia.Navigation.Windows;`:''}

namespace PocketLedger;

public partial class App : Application
{${di?`
    private readonly ServiceProvider _root = new ServiceCollection()
        .AddPocketLedger()
        .BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });`:n>=2?`
    private readonly LedgerStore _store = new();`:''}${!di&&n>=13?`
    private readonly ShellWindows<LedgerStore> _boards =
        new((store, session) => new BoardWindow(store, session));`:''}
    private readonly Dictionary<MainView, MainScope> _activities = [];
    private int _windows;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var (view, scope) = OpenMain();${n>=13?`
            view.BoardRequested += OpenBoard;`:''}
            var window = new Window
            {
                Title = "PocketLedger", Width = 1080, Height = 760,
                MinWidth = 350, MinHeight = 480, Content = view
            };
            _windows++;
            window.Closed += async (_, _) =>
            {${n>=13?`
                view.BoardRequested -= OpenBoard;`:''}
                try
                {
                    await scope.DisposeAsync();
                }
                finally
                {
                    await WindowReleasedAsync(desktop);
                }
            };
            desktop.MainWindow = window;
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime android)
        {
            android.MainViewFactory = () =>
            {
                var (view, scope) = OpenMain();
                _activities.Add(view, scope);
                return view;
            };
        }
        base.OnFrameworkInitializationCompleted();
    }

    private (MainView, MainScope) OpenMain()
    {
        var scope = new MainScope(${di?'_root':n>=2?'_store':''});
        try
        {
            return (scope.CreateView(), scope);
        }
        catch
        {
            _ = ReleaseFailedScopeAsync(scope);
            throw;
        }
    }

    private static async Task ReleaseFailedScopeAsync(MainScope scope)
    {
        try
        {
            await scope.DisposeAsync();
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
        }
    }

    public ValueTask ReleaseActivityAsync(MainView view) =>
        _activities.Remove(view, out var scope)
            ? scope.DisposeAsync()
            : ValueTask.CompletedTask;
${n>=13?`
    private async void OpenBoard(object? sender, EventArgs args)
    {
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return;
        _windows++;
        try
        {${di?`
            var window = await _root.OpenShellWindowAsync<BoardWindow>();
            await window.WhenShellWindowClosedAsync();`:`
            _boards.Open(_store, out var closed);
            await closed;`}
        }
        catch (Exception error)
        {
            System.Diagnostics.Trace.TraceError(error.ToString());
        }
        finally
        {
            await WindowReleasedAsync(desktop);
        }
    }
`:''}
    private ${di?'async ':''}Task WindowReleasedAsync(IClassicDesktopStyleApplicationLifetime desktop)
    {${di?`
        if (--_windows != 0) return;
        try
        {
            await _root.DisposeAsync();
        }
        finally
        {
            desktop.Shutdown();
        }`:`
        if (--_windows == 0) desktop.Shutdown();
        return Task.CompletedTask;`}
    }
}`)
}

function courseWindow(n,{di},put){
    put('Views/MainView.axaml.cs',`using Avalonia.Controls;
using AppShell.Avalonia.Navigation.Session;${n>=8?`
using Avalonia.Interactivity;
using AppShell.Avalonia.Navigation.Sections;`:''}

namespace PocketLedger.Views;

public sealed partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
    }

    public MainView(AppShellSession session) : this()
    {
        Layers.Session = Shell.Session = session;${n>=10?`
        DesktopBack.IsVisible = App.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime;`:''}${n>=13?`
        Board.IsVisible = DesktopBack.IsVisible;`:''}
    }

    internal AppShellSession Session => Shell.Session ?? throw new InvalidOperationException(nameof(Shell.Session));${n>=8?`

    private void ToggleTools(object? sender, RoutedEventArgs args) =>
        Tools.IsOpen = !Tools.IsOpen;

    private async void OpenJournal(object? sender, RoutedEventArgs args)
    {
        Tools.IsOpen = false;
        await Session.Navigation.SelectSectionAsync(new ShellSectionId("journal"));
    }`:''}${n>=13?`

    internal event EventHandler? BoardRequested;

    private void ShowBoard(object? sender, RoutedEventArgs args)
    {
        Tools.IsOpen = false;
        if (DataContext is not null) BoardRequested?.Invoke(this, EventArgs.Empty);
    }`:''}
}`)
    if(n>=12){
        put('Services/BookmarkStore.cs',`using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using AppShell.Avalonia.Navigation.Session;
using AppShell.Avalonia.Navigation.State;
using AppShell.Avalonia.Navigation.Contracts;
using PocketLedger.Models;

namespace PocketLedger.Services;

internal sealed class BookmarkStore : IStateCodec<string>
{
    private static readonly string FileName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PocketLedger.Course", "workspace.json");
    private readonly Book _book;

    private BookmarkStore(Book book)
    {
        _book = book;
    }

    public string Encode<T>(T value) => value is Entry item
        ? item.Id.ToString(CultureInfo.InvariantCulture)
        : throw new NotSupportedException("Only receipts are bookmarked.");

    public T Decode<T>(string data)
    {
        var id = int.Parse(data, CultureInfo.InvariantCulture);
        return _book.Entries.FirstOrDefault(e => e.Id == id) is T item
            ? item : throw new InvalidDataException("Missing receipt");
    }

    public static async Task SaveAsync(AppShellSession session, LedgerStore store)
    {
        var state = await session.CaptureAsync(new BookmarkStore(store.Current));
        var json = JsonSerializer.Serialize(state, BookmarkJson.Default.Snapshot);
        await File.WriteAllTextAsync(FileName + ".tmp", json);
        File.Move(FileName + ".tmp", FileName, true);
    }

    public static async Task RestoreAsync(AppShellSession session, LedgerStore store, CancellationToken ct)
    {
        if (!File.Exists(FileName)) return;
        var json = await File.ReadAllTextAsync(FileName, ct);
        ct.ThrowIfCancellationRequested();
        var state = JsonSerializer.Deserialize(json, BookmarkJson.Default.Snapshot);
        if (state is null) return;
        var outcome = await session.RestoreAsync(state, new BookmarkStore(store.Current), ct);
        if (outcome.Status != NavigationResult.Completed)
        {
            session.Toasts.Notify(outcome.IsPartial ? "Partial restore" : "Cannot restore workspace");
        }
    }
}`)
        put('Services/BookmarkJson.cs',`using System.Text.Json.Serialization;
using AppShell.Avalonia.Navigation.State;

namespace PocketLedger.Services;

[JsonSerializable(typeof(NavigationState<string>), TypeInfoPropertyName = "Snapshot")]
internal partial class BookmarkJson : JsonSerializerContext
{
}`)
    }
    if(n>=13){
        put('Views/BoardWindow.axaml',`<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:shell="using:AppShell.Avalonia.Controls"
        xmlns:sections="using:AppShell.Avalonia.Controls.Sections"
        x:Class="PocketLedger.Views.BoardWindow" Title="Family · PocketLedger"
        Width="480" Height="360" MinWidth="320" MinHeight="280">
  <shell:AppShell x:Name="BoardShell">
    <sections:ShellSection Id="budget" Header="Budget">
      <ContentPage Header="This month">
        <StackPanel Margin="24" Spacing="8">
          <TextBlock Text="Remaining" Classes="muted" />
          <TextBlock x:Name="Remaining" Classes="heading" />
        </StackPanel>
      </ContentPage>
    </sections:ShellSection>
    <sections:ShellSection Id="people" Header="Members">
      <ContentPage Header="This month">
        <TextBlock Margin="24" x:Name="Breakdown" FontSize="18" />
      </ContentPage>
    </sections:ShellSection>
  </shell:AppShell>
</Window>`)
        put('Views/BoardWindow.axaml.cs',`using Avalonia.Controls;
using AppShell.Avalonia.Navigation.Session;
using PocketLedger.Services;
using PocketLedger.Models;

namespace PocketLedger.Views;

public sealed partial class BoardWindow : Window
{
    public BoardWindow()
    {
        InitializeComponent();
    }

    public BoardWindow(LedgerStore store, AppShellSession session) : this()
    {
        BoardShell.Session = session;
        void Update() => ShowBook(store.Current);
        store.Changed += Update;
        Closed += (_, _) => store.Changed -= Update;
        Update();
    }

    private void ShowBook(Book book)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        Remaining.Text = Entry.Money(book.Limit - book.Spent(today));
        Breakdown.Text = "Alex   " + Entry.Money(book.Spent(today, "Alex"))
            + "\\nSam   " + Entry.Money(book.Spent(today, "Sam"));
    }
}`)
    }
}

function courseProject(stage, options) {
    const files=coursePlatform(stage,options);
    const put=(name,body)=>{files['PocketLedger/'+name]=body;};
    courseDomain(6,options,put);
    courseHomeModel(stage,options,put);
    coursePages(stage,options,put);
    courseTrail(stage,options,put);
    courseView(stage,options,put);
    courseComposition(stage,options,put);
    courseWindow(stage,options,put);
    return files;
}
