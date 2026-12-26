namespace AppShell.Avalonia.SampleApp.Examples.LinkLabs;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Media;
using global::AppShell.Avalonia.Navigation.Contracts;
using global::AppShell.Avalonia.Navigation.DeepLinks;
using global::AppShell.Avalonia.Navigation.Pages;
using global::AppShell.Avalonia.Navigation.Sections;
using global::AppShell.Avalonia.Navigation.Session;
using global::AppShell.Avalonia.Overlays.Modals;
using global::AppShell.Avalonia.Overlays.Results;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static global::AppShell.Avalonia.SampleApp.Examples.LinkLabs.LinkLabsFactory;

internal sealed class LinkLab
{
    private readonly INavigator _nav;
    private readonly RecipeId _id;
    private readonly TextBox _uri = new() { Classes = { "formField" } };
    private readonly TextBlock _hint = Label("");
    private readonly TextBlock _status = Label("");
    private readonly WrapPanel _actions = new();
    private readonly StackPanel _fields = new() { Spacing = 8 };
    private readonly WrapPanel _fallback = new() { IsVisible = false };
    private int _checks;

    internal LinkLab(AppShellSession session, RecipeId id)
    {
        _nav = session.Navigation;
        _id = id;
        var back = Action(Pick("Назад", "Back"), async () =>
        {
            var result = await _nav.GoBackAsync();
            _status.Text = Pick($"Назад · {result}", $"Back · {result}");
        });
        back.IsEnabled = false;
        _nav.Changed += (_, snapshot) => back.IsEnabled = snapshot.CanGoBack;
        _fields.Children.Add(Label(id == RecipeId.ShareUri
            ? Pick("Вкладка заказа и готовая ссылка", "Order tab and generated URI")
            : Pick("Ссылка для проверки", "Link to try")));
        _fields.Children.Add(_uri);
        Configure(session);
        _actions.Children.Add(back);
        Toolbar = new Border
        {
            Padding = new Thickness(14),
            Background = Brush.Parse("#F5F6FF"),
            Child = new StackPanel
            {
                Spacing = 6,
                Children = { _fields, _actions, _hint, _status, _fallback }
            }
        };
    }

    internal Control Toolbar { get; }

    private void Configure(AppShellSession session)
    {
        var links = _nav.Links;
        switch (_id)
        {
            case RecipeId.Route:
                links.MapRoute<int>("/products/{id:int}", (id, token) =>
                    ShowAsync(Pick($"Товар № {id}", $"Product #{id}"), $"Int32 · {id}", token));
                Inputs("/products/42", "/products/abc");
                break;
            case RecipeId.FormLink:
                links.Present(AppShellOverlays.LabAddress, ModalPresentation.Dialog);
                Inputs("shop://address/Market%20Street%2042", "shop://address/Park%20Lane%208");
                _status.Text = Pick("Адрес пока не сохранён", "No address saved");
                break;
            case RecipeId.NestedUrl:
                Inputs("/projects/7/tasks/42", "/projects/8/tasks/42", "/projects/8/tasks/abc");
                break;
            case RecipeId.UnknownLink:
                links.MapRoute<int>("/reports/{id:int}", (id, token) =>
                    ShowAsync(Pick($"Отчёт № {id}", $"Report #{id}"), "/reports", token));
                links.Intercept = (match, _) => ValueTask.FromResult(
                    match.Input is 13 ? DeepLinkDecision.Reject : DeepLinkDecision.Allow);
                Inputs("/archive/17", "/reports/13", "/reports/42");
                ConfigureFallback();
                break;
            case RecipeId.RedirectLoop:
                ConfigureRedirect();
                break;
            case RecipeId.ShareUri:
                ConfigureShare();
                break;
            case RecipeId.MultiFilter:
                links.MapRoute("/catalog", new DeepLinkBinding<string[]>(v => v.GetArray<string>("tag")),
                    (tags, token) => ShowAsync(Pick("Каталог", "Catalog"),
                        Pick($"Метки ({tags.Length})", $"Tags ({tags.Length})") + " · " + string.Join(" / ", tags),
                        token));
                Inputs("/catalog?tag=blue&tag=large", "/catalog?tag=light%20blue");
                break;
            case RecipeId.LinkPreview:
                links.Intercept = (_, _) =>
                {
                    _checks++;
                    return ValueTask.FromResult(DeepLinkDecision.Allow);
                };
                _uri.TextChanged += (_, _) => Preview();
                Inputs("/orders/42", "/missing/42");
                Preview();
                break;
            case RecipeId.ColdLink:
                ConfigureStartup(session);
                return;
            default:
                throw new InvalidOperationException(_id.ToString());
        }

        _actions.Children.Insert(0, Action(Pick("Открыть", "Open"), OpenAsync, true));
    }

    private Task<NavigationResult> ShowAsync(string title, string description, CancellationToken token) =>
        _nav.PushAsync(new ShellPageRequest(Card(title, description), title), cancellationToken: token);

    private void Inputs(string first, params string[] others)
    {
        _uri.Text = first;
        var examples = new WrapPanel();
        foreach (var sample in others.Prepend(first))
        {
            var button = new Button
            {
                Content = new TextBlock { Text = sample, TextWrapping = TextWrapping.Wrap },
                Margin = new Thickness(0, 0, 6, 4)
            };
            button.Click += (_, _) => _uri.Text = sample;
            examples.Children.Add(button);
        }

        _fields.Children.Add(examples);
    }

    private void ConfigureFallback()
    {
        _fallback.Children.Add(Action(Pick("К отчётам", "Go to reports"), async () =>
        {
            _fallback.IsVisible = false;
            _hint.Text = "";
            var result = await _nav.SelectSectionAsync(new ShellSectionId("reports"));
            _status.Text = Pick($"Раздел отчётов · {result}", $"Reports section · {result}");
        }));
        _fallback.Children.Add(Action(Pick("Остаться", "Stay"), () =>
        {
            _fallback.IsVisible = false;
            _hint.Text = "";
            _status.Text = Pick("Переход отменён", "Navigation cancelled");
            return Task.CompletedTask;
        }));
    }

    private void ConfigureRedirect()
    {
        var pass = new CheckBox { Content = Pick("Разрешить открытие /login", "Allow /login") };
        _fields.Children.Add(pass);
        var links = _nav.Links;
        links.MapRoute("/private", (_, token) => ShowAsync(Pick("Кабинет", "Account"), "/private", token));
        links.MapRoute("/login", (_, token) => ShowAsync(Pick("Вход", "Sign in"), "/login", token));
        links.Intercept = (match, _) =>
        {
            _checks++;
            return ValueTask.FromResult(pass.IsChecked == true && match.Pattern == "/login"
                ? DeepLinkDecision.Allow
                : DeepLinkDecision.Redirect(new Uri("/login", UriKind.Relative)));
        };
        _uri.Text = "/private";
        _hint.Text = "/private → /login → /login …";
        pass.IsCheckedChanged += (_, _) => _hint.Text = pass.IsChecked == true
            ? "/private → /login"
            : "/private → /login → /login …";
    }

    private void ConfigureShare()
    {
        var tab = new TextBox
            { Text = "payments", PlaceholderText = Pick("Вкладка (необязательно)", "Tab (optional)") };
        _fields.Children.Insert(1, tab);

        void Generate()
        {
            var input = new LabOrderLink(42, string.IsNullOrWhiteSpace(tab.Text) ? null : tab.Text.Trim());
            Uri uri;
            try
            {
                uri = _nav.Links.CreateUri(AppShellPages.LabOrder, input);
            }
            catch (ArgumentException)
            {
                _uri.Text = "";
                _hint.Text = Pick("Недопустимая вкладка. Введите название без разделителей пути.",
                    "Invalid tab. Enter a name without path separators.");
                return;
            }

            _uri.Text = uri.OriginalString;
            _hint.Text = _nav.Links.TryResolve(uri, out var match) && input.Equals(match.Input)
                ? Pick("Заказ и вкладка совпали", "Order and tab match")
                : Pick("Данные не совпали", "Input differs");
        }

        _uri.IsReadOnly = true;
        tab.TextChanged += (_, _) => Generate();
        Generate();
    }

    private void Preview()
    {
        _hint.Text = TryRead(out var link) && _nav.Links.TryResolve(link, out var match)
            ? Pick($"Шаблон · {match.Pattern}", $"Pattern · {match.Pattern}")
            : Pick("Нет совпадения", "No match");
        _status.Text = $"Intercept · {_checks}";
    }

    private bool TryRead([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Uri? uri) =>
        Uri.TryCreate(_uri.Text?.Trim(), UriKind.RelativeOrAbsolute, out uri) && uri.OriginalString.Length > 0;

    private async Task OpenAsync()
    {
        _fallback.IsVisible = false;
        if (!TryRead(out var uri))
        {
            _status.Text = Pick("Введите ссылку", "Enter a URI");
            return;
        }

        if (_id == RecipeId.FormLink)
        {
            var outcome = await _nav.Links.OpenForResultAsync<string>(uri);
            _hint.Text = outcome.Opening.Status.ToString();
            if (outcome.Form is OverlayResult<string>.Completed saved)
            {
                _status.Text = Pick($"Сохранено · {saved.Value}", $"Saved · {saved.Value}");
            }
            else if (outcome.Form is not null)
            {
                _hint.Text += Pick(" · отменено", " · cancelled");
            }

            return;
        }

        if (_id == RecipeId.RedirectLoop)
        {
            _checks = 0;
        }

        var result = await _nav.Links.OpenDetailedAsync(uri);
        _status.Text = result.Status switch
        {
            DeepLinkStatus.InvalidParameters => Pick("Проверьте параметры ссылки", "Check the link parameters"),
            DeepLinkStatus.RedirectLoop => Pick("Цикл остановлен. Разрешите /login и повторите.",
                "Stopped the loop. Allow /login and try again."),
            DeepLinkStatus.NotFound => Pick("Ссылка не найдена", "Link not found"),
            DeepLinkStatus.Opened => Pick("Страница открыта", "Page opened"),
            _ => Pick("Переход не выполнен", "Navigation failed")
        };
        _status.Text += $" · {result.Status} · {result.Navigation}";
        if (_id is RecipeId.RedirectLoop or RecipeId.LinkPreview)
        {
            _status.Text += $" · Intercept × {_checks}";
        }

        if (_id == RecipeId.UnknownLink)
        {
            _fallback.IsVisible = result.Status == DeepLinkStatus.NotFound;
            _hint.Text = result.Status switch
            {
                DeepLinkStatus.NotFound => Pick("Открыть раздел отчётов?", "Open the reports section?"),
                DeepLinkStatus.Rejected => Pick("Доступ к отчёту закрыт", "Access denied"),
                _ => ""
            };
        }
    }

    private void ConfigureStartup(AppShellSession session)
    {
        Uri? pending = null;
        var ready = false;
        var codec = new LabMemoryCodec();
        var restart = Action(Pick("Запустить", "Start"), async () =>
        {
            ready = false;
            await _nav.ResetSectionAsync(new ShellSectionId("home"));
            var snapshot = await session.CaptureAsync(codec);
            var outcome = await session.RestoreAsync(snapshot, codec);
            if (outcome.Status != NavigationResult.Completed)
            {
                _status.Text = $"RestoreAsync · {outcome.Status}";
                return;
            }

            ready = true;
            _status.Text = Pick("Состояние восстановлено", "State restored");
            if (pending is { } next)
            {
                pending = null;
                var result = await _nav.Links.OpenDetailedAsync(next);
                _status.Text += $" → {next} · {result.Status}";
                _hint.Text = Pick("Буфер пуст", "Buffer empty");
            }
        });
        _uri.Text = "/orders/42";
        _status.Text = Pick("Ожидание запуска", "Waiting for startup");
        _actions.Children.Add(Action(Pick("Передать URI", "Receive URI"), async () =>
        {
            if (!TryRead(out var link))
            {
                _status.Text = Pick("Введите ссылку", "Enter a URI");
                return;
            }

            if (ready)
            {
                var result = await _nav.Links.OpenDetailedAsync(link);
                _status.Text = $"{link} · {result.Status}";
                return;
            }

            pending = link;
            _hint.Text = Pick($"В буфере · {link}", $"Buffered · {link}");
            _status.Text = Pick("Передайте другую ссылку или нажмите «Запустить».",
                "Receive another URI or click Start.");
            _uri.Text = link.OriginalString == "/orders/42" ? "/orders/84" : "/orders/42";
        }, true));
        _actions.Children.Add(restart);
    }

    private Button Action(string caption, Func<Task> execute, bool primary = false)
    {
        var button = new Button { Content = caption, Margin = new Thickness(0, 0, 6, 4) };
        if (primary)
        {
            button.Classes.Add("primary");
        }

        button.Click += async (_, _) =>
        {
            _actions.IsEnabled = false;
            try
            {
                await execute();
            }
            catch (Exception error)
            {
                _status.Text = error.Message;
            }
            finally
            {
                _actions.IsEnabled = true;
            }
        };
        return button;
    }
}
