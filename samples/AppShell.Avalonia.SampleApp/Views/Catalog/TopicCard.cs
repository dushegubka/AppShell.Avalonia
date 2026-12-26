namespace AppShell.Avalonia.SampleApp.Views.Catalog;

using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Layout;
using global::Avalonia.Media;
using global::AppShell.Avalonia.SampleApp.Catalog;
using global::AppShell.Avalonia.SampleApp.Examples;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using static CatalogRows;

using global::Avalonia.Automation;

internal sealed class TopicCard : Button
{
    protected override Type StyleKeyOverride => typeof(Button);

    internal TopicCard(Recipe topic, int count, Action choose)
    {
        Classes.Add("tile");
        Margin = new Thickness(6);
        Padding = new Thickness(16);
        MinHeight = 126;
        var line = new Grid {ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto")};
        var icon = new global::Avalonia.Controls.Shapes.Path
        {
            Data = Geometry.Parse(Symbol(topic.Id)),
            Fill = Accent, Stretch = Stretch.Uniform, Width = 23, Height = 23
        };
        var plate = new Border
        {
            Child = icon, Background = Brush.Parse("#EFEDFF"), CornerRadius = new CornerRadius(10),
            Width = 42, Height = 42
        };
        var number = Label(count.ToString(), 15);
        Grid.SetColumn(number, 2);
        line.Children.Add(plate);
        line.Children.Add(number);
        var title = Label(topic.Group, 17, true);
        Content = new StackPanel
        {
            Spacing = 13, VerticalAlignment = VerticalAlignment.Center, Children = { line, title }
        };
        AutomationProperties.SetName(this, topic.Group);
        Click += (_, _) => choose();
    }

    private static string Symbol(RecipeId id) => id switch
    {
        RecipeId.Rail => "M1,2H23V22H1Z M3,4V20H21V4Z M8,4H10V20H8Z M4,6H7V8H4Z M4,10H7V12H4Z",
        RecipeId.Search => "M1,3H23V21H1Z M3,5V19H21V5Z M15,5H21V19H15Z M5,11H10L8,9L9,8L13,12L9,16L8,15L10,13H5Z",
        RecipeId.Split => "M1,2H11V22H1Z M3,4V20H9V4Z M13,2H23V22H13Z M15,4V20H21V4Z",
        RecipeId.Guard => "M12,1L22,5V11Q21,19 12,23Q3,19 2,11V5Z M12,3L4,6V11Q5,18 12,21Q19,18 20,11V6Z M6,11L8,10L11,13L16,8L18,9L11,16Z",
        RecipeId.Forward => "M2,6H17L14,3L16,1L23,7L16,13L14,11L17,8H2Z M22,16H7L10,13L8,11L1,17L8,23L10,21L7,18H22Z",
        RecipeId.Double => "M0,11H5L9,1L14,18L17,11H24V13H19L14,24L9,7L7,13H0Z",
        RecipeId.View => "M8,3L10,5L3,12L10,19L8,21L0,12Z M16,3L24,12L16,21L14,19L21,12L14,5Z",
        RecipeId.Debounce => "M12,1A11,11 0 1 1 11.99,1Z M12,3A9,9 0 1 0 12.01,3Z M11,6H13V12L18,15L17,17L11,13Z",
        RecipeId.Route => "M7,6L10,3A8,8 0 0 1 21,14L18,17L16,15L19,12A5,5 0 0 0 12,5L9,8Z M17,18L14,21A8,8 0 0 1 3,10L6,7L8,9L5,12A5,5 0 0 0 12,19L15,16Z M7,15L15,7L17,9L9,17Z",
        RecipeId.Restore => "M1,1H18V5H16V3H3V15H5V17H1Z M7,7H23V23H7Z M9,12V21H21V12Z",
        RecipeId.Confirm => "M1,2H23V18H10L4,23V18H1Z M3,4V16H6V19L9,16H21V4Z M6,7H18V9H6Z M6,11H13V13H6Z",
        RecipeId.Filters => "M1,2H23V22H1Z M3,4V11H21V4Z M9,13H15V15H9Z",
        RecipeId.Progress => "M2,1H22V9H2Z M4,3V7H20V3Z M2,12H22V20H2Z M4,14V18H20V14Z",
        RecipeId.Brand => "M3,15L16,2L22,8L9,21L1,23Z M7,14L10,17L19,8L16,5Z",
        _ => "M12,1L24,7L12,13L0,7Z M2,11L12,16L22,11L24,13L12,19L0,13Z M2,17L12,22L22,17L24,19L12,25L0,19Z"
    };
}
