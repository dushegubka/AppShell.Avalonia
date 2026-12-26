namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

using global::Avalonia.Controls;
using static global::AppShell.Avalonia.SampleApp.Localization.Strings;
using global::Avalonia.Styling;
using global::AppShell.Avalonia.Navigation.Registration;
using Microsoft.Extensions.DependencyInjection;

internal static class StateLabsFactory
{
    internal static Control Create(RecipeId id)
    {
        var host = new ThemeVariantScope { RequestedThemeVariant = ThemeVariant.Light };
        StateLab? active = null;
        host.AttachedToVisualTree += (_, _) =>
        {
            var services = new ServiceCollection()
                .AddScoped<StaffDirectory>()
                .AddScoped<EditorLease>()
                .AddAppShell();
            if (id == RecipeId.PageScope)
            {
                services.AddAppShellSession(pages =>
                    pages.MapWithPageScope<ScopeEditor, ContentPage>((provider, editor) =>
                        ScopePage(editor, provider.GetRequiredService<EditorLease>())));
            }

            active = new StateLab(id, services.BuildServiceProvider(validateScopes: true));
            host.Child = new Border
                { Background = global::Avalonia.Media.Brushes.White, ClipToBounds = true, Child = active.Layout };
        };
        host.DetachedFromVisualTree += async (_, _) =>
        {
            var previous = active;
            active = null;
            host.Child = null;
            if (previous is not null)
            {
                await previous.DisposeAsync();
            }
        };
        return host;
    }

    private static ContentPage ScopePage(ScopeEditor editor, EditorLease fromFactory) => new()
    {
        DataContext = editor,
        Header = Pick("Редактор", "Editor"),
        Content = LabUi.Panel(
            LabUi.Heading(Pick("Область страницы", "Page scope")),
            LabUi.Label($"ViewModel · #{editor.Lease.Id}\nMapWithPageScope · #{fromFactory.Id}"),
            LabUi.Label(ReferenceEquals(editor.Lease, fromFactory)
                ? Pick("Один сервис для модели и страницы", "The model and page share a service")
                : Pick("Разные экземпляры сервиса", "Different service instances")),
            new TextBox { PlaceholderText = Pick("Введите текст и закройте страницу", "Type here and close the page") })
    };
}
