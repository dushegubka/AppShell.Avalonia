using AppShell.Avalonia.SampleApp.Catalog;
using AppShell.Avalonia.SampleApp.Examples;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Input.Platform;
using static AppShell.Avalonia.SampleApp.Localization.Strings;

namespace AppShell.Avalonia.SampleApp.Views.Catalog;

internal sealed partial class ExampleView : UserControl, IAsyncDisposable
{
    private readonly Recipe _item;
    private readonly bool _gallery;
    private bool _csharp;

    internal ExampleView(Handbook book, Recipe item, bool gallery, bool showCode = false)
    {
        InitializeComponent();
        _item = item;
        _gallery = gallery;
        _csharp = item.Xaml.Length == 0;
        Breadcrumb.Text = (gallery ? Pick("Галерея", "Gallery") : Pick("Рецепты", "Recipes")) + "  /  " + item.Group;
        Caption.Text = item.Title;
        Instruction.Text = item.Description;
        Explanation.Text = item.Explanation;
        DetailsTitle.Text = item.Title;
        OpenDemo.Content = Pick("Открыть демо", "Open demo");
        FirstTab.Content = gallery ? Pick("Пример", "Example") : Pick("Демо", "Demo");
        SecondTab.Content = gallery ? "XAML" : Pick("Код", "Code");
        ThirdTab.Content = gallery ? "C#" : Pick("Разбор", "Explanation");
        Markup.IsEnabled = item.Xaml.Length > 0;
        CSharp.IsEnabled = item.Code.Length > 0;
        SecondTab.IsEnabled = !gallery || Markup.IsEnabled;
        ThirdTab.IsEnabled = !gallery || CSharp.IsEnabled;
        ToolTip.SetTip(ReturnButton, Pick("Назад", "Back"));
        ToolTip.SetTip(ResetButton, Pick("Сбросить", "Reset"));
        ToolTip.SetTip(ExpandButton, Pick("Развернуть", "Expand"));
        ToolTip.SetTip(CollapseButton, Pick("Свернуть", "Collapse"));
        SetFavorite(book.IsSaved(item.Id));
        SaveButton.Click += (_, _) => SetFavorite(book.Toggle(item.Id));
        ReturnButton.Click += (_, _) => BackRequested?.Invoke(this, EventArgs.Empty);
        ResetButton.Click += async (_, _) =>
        {
            var previous = Demo.Content;
            Demo.Content = RecipeFactory.Create(item.Id);
            await ReleaseAsync(previous);
        };
        ExpandButton.Click += (_, _) => SetExpanded(true);
        CollapseButton.Click += (_, _) => SetExpanded(false);
        FirstTab.Click += (_, _) => SelectTab(FirstTab);
        SecondTab.Click += (_, _) => SelectTab(SecondTab);
        ThirdTab.Click += (_, _) => SelectTab(ThirdTab);
        Markup.Click += (_, _) => ShowSource(false);
        CSharp.Click += (_, _) => ShowSource(true);
        CopyButton.Click += async (_, _) => await CopyAsync();
        OpenDemo.Click += (_, _) => SelectTab(FirstTab);
        SizeChanged += (_, args) => Adapt(args.NewSize);
        Demo.Content = RecipeFactory.Create(item.Id);
        SelectTab(showCode ? (SecondTab.IsEnabled ? SecondTab : ThirdTab) : FirstTab);
    }

    public event EventHandler? BackRequested;

    private void SetFavorite(bool saved)
    {
        FavoriteIcon.Data = Geometry.Parse(_gallery
            ? "M11,1 L14,8 22,9 16,15 17,22 11,18 4,22 6,15 1,9 8,8 Z"
            : "M3,1 H18 V21 L10.5,16 3,21 Z");
        FavoriteIcon.Fill = saved ? FavoriteIcon.Stroke : null;
        ToolTip.SetTip(SaveButton, saved
            ? Pick("Удалить из избранного", "Remove from favorites")
            : Pick("Добавить в избранное", "Add to favorites"));
    }

    private void SelectTab(Button tab)
    {
        FirstTab.Classes.Set("current", tab == FirstTab);
        SecondTab.Classes.Set("current", tab == SecondTab);
        ThirdTab.Classes.Set("current", tab == ThirdTab);
        Frame.IsVisible = tab == FirstTab;
        Details.IsVisible = !_gallery && tab == ThirdTab;
        Source.IsVisible = !Frame.IsVisible && !Details.IsVisible;
        ResetButton.IsVisible = ExpandButton.IsVisible = Frame.IsVisible;
        if (Source.IsVisible)
        {
            ShowSource(_gallery ? tab == ThirdTab : _csharp);
        }

        Adapt(Bounds.Size);
    }

    private void ShowSource(bool csharp)
    {
        _csharp = csharp;
        Languages.IsVisible = !_gallery;
        Markup.Classes.Set("primary", !csharp);
        CSharp.Classes.Set("primary", csharp);
        Snippet.Text = csharp ? _item.Code : _item.Xaml;
        CodeScroll.Offset = default;
        CopyButton.Content = Pick("Копировать", "Copy");
    }

    private void SetExpanded(bool expanded)
    {
        Heading.IsVisible = !expanded;
        CollapseButton.IsVisible = expanded;
        Adapt(Bounds.Size);
    }

    private void Adapt(Size size)
    {
        var narrow = size.Width < 580;
        var shortPage = size.Height < 490;
        Page.Margin = CollapseButton.IsVisible ? default :
            narrow || shortPage ? new Thickness(10, 4, 10, 10) : new Thickness(26, 12, 26, 22);
        Tabs.Width = Math.Clamp(size.Width - 20, 0, 318);
        Caption.FontSize = narrow || shortPage ? 21 : 31;
        Caption.MaxLines = shortPage ? 1 : 3;
        Instruction.IsVisible = !_gallery && !shortPage;
        OpenDemo.IsVisible = !Frame.IsVisible && !shortPage && narrow;
    }

    public ValueTask DisposeAsync()
    {
        var current = Demo.Content;
        Demo.Content = null;
        return ReleaseAsync(current);
    }

    private static ValueTask ReleaseAsync(object? demo)
    {
        if (demo is IAsyncDisposable asyncDisposable)
        {
            return asyncDisposable.DisposeAsync();
        }

        (demo as IDisposable)?.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task CopyAsync()
    {
        var snippet = Snippet.Text;
        try
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is not null)
            {
                await clipboard.SetTextAsync(snippet ?? string.Empty);
                if (Snippet.Text == snippet)
                {
                    CopyButton.Content = Pick("Скопировано", "Copied");
                }

                return;
            }
        }
        catch (Exception)
        {
            // Clipboard access may be restricted by the browser.
        }

        CopyButton.Content = Pick("Нет доступа", "Unavailable");
        Snippet.SelectAll();
    }
}
