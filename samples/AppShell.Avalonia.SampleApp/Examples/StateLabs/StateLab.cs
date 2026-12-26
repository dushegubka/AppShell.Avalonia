namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

using global::Avalonia.Controls;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using System.Runtime.CompilerServices;
using global::Avalonia;
using global::Avalonia.Media;
using global::Avalonia.Layout;
using global::AppShell.Avalonia.Controls;
using global::AppShell.Avalonia.Controls.Sections;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Hosting;
using global::AppShell.Avalonia.Overlays.Results;
using Microsoft.Extensions.DependencyInjection;
using static global::AppShell.Avalonia.SampleApp.Examples.StateLabs.LabUi;
using Shell = global::AppShell.Avalonia.Controls.AppShell;

internal sealed class StateLab : IAsyncDisposable
{
    private readonly RecipeId _id;
    private readonly ServiceProvider _services;
    private readonly Border _viewport = new();
    private readonly TextBlock _status = Label(string.Empty);
    private readonly StackPanel _toolbar = new() { Spacing = 6, Margin = new Thickness(12, 8) };
    private AsyncServiceScope _window;
    private Shell _shell = null!;
    internal AppShellSession Session { get; private set; } = null!;
    private INavigator Navigation => Session.Navigation;

    internal StateLab(RecipeId id, ServiceProvider services)
    {
        _id = id;
        _services = services;
        Grid.SetRow(_viewport, 1);
        Layout = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,*"),
            Children = { _toolbar, _viewport },
            DataTemplates = { new AppShellViews() }
        };
        if (id is RecipeId.Restore or RecipeId.RestoreStacks or RecipeId.StateMismatch)
        {
            var snapshots = new SnapshotLab(id, this, _status);
            _toolbar.Children.Add(snapshots.Actions);
            Start(snapshots.CreateHome);
        }
        else
        {
            Start(CreateHome);
        }

        _toolbar.Children.Add(_status);
    }

    internal Grid Layout { get; }

    private void Start(Func<AppShellSession, Control> home)
    {
        _window = _services.CreateAsyncScope();
        Session = _window.ServiceProvider.GetRequiredService<AppShellSession>();
        var section = new ShellSection
        {
            Id = "notes",
            Header = _id == RecipeId.RestoreStacks ? Pick("Заметки", "Notes") : Pick("Рабочий стол", "Workspace"),
            Content = new ContentPage { Content = new ScrollViewer { Content = home(Session) } },
            PageTransition = null
        };
        NavigationPage.SetHasNavigationBar(section, false);
        Shell.SetIsNavigationVisible(section, _id == RecipeId.RestoreStacks);
        _shell = new Shell
        {
            Background = Brushes.White,
            HandleSystemBack = false,
            IsAdaptive = false,
            PageTransition = null,
            Items = { section },
            NavigationLayouts = { new NavigationLayout { Menu = NavigationMenu.Tabs, Placement = Dock.Top } }
        };
        if (_id == RecipeId.RestoreStacks)
        {
            _shell.Items.Add(SnapshotLab.CreateReader());
        }

        _shell.SelectedIndex = 0;
        _shell.Session = Session;
        _viewport.Child = new AppShellOverlayHost
        {
            Session = this.Session,
            Content = _shell,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Stretch
        };
    }

    internal async Task<AppShellSession> RestartAsync(Func<AppShellSession, Control> home)
    {
        var previous = _window;
        Start(home);
        Layout.UpdateLayout();
        await previous.DisposeAsync();
        return Session;
    }

    public async ValueTask DisposeAsync()
    {
        _viewport.Child = null;
        await _window.DisposeAsync();
        await _services.DisposeAsync();
    }

    private Control CreateHome(AppShellSession session)
    {
        var back = ActionButton(Pick("Назад", "Back"), async () =>
        {
            var lease = _id == RecipeId.PageScope
                ? (_shell.SelectedSection?.CurrentPage?.DataContext as ScopeEditor)?.Lease
                : null;
            await Navigation.GoBackAsync();
            if (lease is not null)
            {
                await session.WhenPagesReleasedAsync();
                _status.Text = lease.Released
                    ? Pick($"Сервис #{lease.Id} освобождён", $"Service #{lease.Id} disposed")
                    : Pick($"Сервис #{lease.Id} активен", $"Service #{lease.Id} is active");
            }
        });
        back.IsVisible = false;
        session.Navigation.Changed += (_, snapshot) => back.IsVisible = snapshot.CanGoBack;
        _toolbar.Children.Add(back);
        return _id switch
        {
            RecipeId.View => Receipt(),
            RecipeId.PageScope => Editor(),
            RecipeId.Service or RecipeId.FormConstructor => Directory(),
            RecipeId.AotCheck => CheckTargets(),
            _ => throw new ArgumentOutOfRangeException(nameof(_id))
        };
    }

    private Control Receipt()
    {
        var serial = new TextBox { Text = "A-210" };
        _status.Text = Pick("Измените номер и откройте карточку проверки. Сравните номер на двух страницах.",
            "Edit the number and verify that the same value appears on the next page.");
        return Panel(
            Heading(Pick("Карточка приёмки", "Intake form")),
            Label(Pick("Серийный номер", "Serial number")), serial,
            ActionButton(Pick("Проверить номер", "Verify number"), async () =>
            {
                if (string.IsNullOrWhiteSpace(serial.Text))
                {
                    _status.Text = Pick("Введите серийный номер.", "Enter a serial number.");
                    return;
                }

                var receipt = new LabReceipt(serial.Text);
                var result = await Navigation.PushViewModelAsync(receipt, title: Pick("Проверка", "Verification"));
                _status.Text = result == NavigationResult.Completed
                    ? "AppShellViews · LabReceipt → LabReceiptView"
                    : result.ToString();
            }));
    }

    private Control Editor()
    {
        _status.Text = Pick("При каждом открытии создаётся область DI.", "Each opening creates a DI scope.");
        return Panel(Heading(Pick("Редактор документа", "Document editor")),
            Label(Pick("Закройте страницу и сравните номер сервиса при повторном открытии.",
                "Close the page and compare service IDs when you reopen it.")),
            ActionButton(Pick("Открыть редактор", "Open editor"), async () =>
            {
                var result = await Navigation.PushViewModelAsync<ScopeEditor>();
                if (result != NavigationResult.Completed)
                {
                    _status.Text = result.ToString();
                }
            }));
    }

    private Control Directory()
    {
        var team = new ComboBox
        {
            ItemsSource = new[] { Pick("Разработка", "Engineering"), Pick("Дизайн", "Design") },
            SelectedIndex = 0
        };
        var panel = Panel();
        if (_id == RecipeId.FormConstructor)
        {
            _status.Text = Pick("Сравните предпросмотр с формой, открытой через DI. Выберите сотрудника в форме.",
                "Compare the preview with the DI form. Choose a colleague in the form.");
            panel.Children.Add(new LabPeopleView());
        }
        else
        {
            _status.Text = Pick("Выберите команду и сотрудника. Откройте форму ещё раз и сравните номер сервиса.",
                "Pick a team and a colleague. Reopen the form to compare service IDs.");
            panel.Children.Add(Heading(Pick("Приглашение в проект", "Project invitation")));
            panel.Children.Add(Label(Pick("Команда", "Team")));
            panel.Children.Add(team);
        }

        panel.Children.Add(ActionButton(Pick("Открыть форму через DI", "Open form via DI"),
            () => PickPersonAsync(team.SelectedIndex + 1)));
        return panel;
    }

    private async Task PickPersonAsync(int team)
    {
        var result = await Session.Dialogs.ShowAsync(AppShellOverlays.LabPeople, team);
        _status.Text = result is OverlayResult<string>.Completed selected
            ? Pick($"Выбран сотрудник · {selected.Value}", $"Selected · {selected.Value}")
            : Pick("Выбор отменён", "Selection canceled");
    }

    private Control CheckTargets()
    {
        _status.Text = RuntimeFeature.IsDynamicCodeSupported
            ? Pick("Динамический код доступен", "Dynamic code is supported")
            : Pick("Динамический код недоступен", "Dynamic code is unavailable");
        return Panel(Heading(Pick("Проверка регистраций", "Registration check")),
            Label(Pick(
                "Откройте черновик, вернитесь назад и выберите сотрудника в форме. Повторите после публикации AOT.",
                "Open the draft, go back and choose a colleague in the form. Repeat after AOT publishing.")),
            ActionButton(Pick("Открыть страницу", "Open page"), async () =>
            {
                var result = await Navigation.PushAsync(AppShellPages.LabNote);
                _status.Text = $"AppShellPages.LabNote · {result}";
            }),
            ActionButton(Pick("Открыть форму", "Open form"), () => PickPersonAsync(1)),
            Label("dotnet publish -c Release -r win-x64 -p:PublishAot=true"));
    }
}
