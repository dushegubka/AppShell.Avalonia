# AppShell.Avalonia

**Русский** · [English](https://github.com/dushegubka/AppShell.Avalonia/blob/main/README.en.md)　 | 　**Avalonia 12** · **.NET 11** · [MIT](https://github.com/dushegubka/AppShell.Avalonia/blob/main/LICENSE)

AppShell управляет навигацией в приложениях на Avalonia. У каждого раздела своя история, у каждого окна своя сессия. При изменении ширины окна можно заменить нижнее меню боковой панелью без пересоздания открытой страницы.

[SampleApp](https://github.com/dushegubka/AppShell.Avalonia/tree/main/samples/AppShell.Avalonia.SampleApp) · [Исходный код](https://github.com/dushegubka/AppShell.Avalonia/tree/main/src/AppShell.Avalonia) · [Генератор](https://github.com/dushegubka/AppShell.Avalonia/tree/main/src/AppShell.Avalonia.Generators)

## Возможности

| Задача | Возможности AppShell |
| --- | --- |
| Адаптивный интерфейс | 15 видов меню, собственные шаблоны, панели с четырёх сторон |
| Навигация | Вложенные области, Back и Forward, замена стека, проверка несохранённых изменений |
| Обмен данными | Типизированные параметры и результаты страниц и форм |
| Формы и уведомления | Вложенные диалоги, BottomSheet, Popup и тосты с действиями |
| Возврат в приложение | Deep Links и восстановление отмеченных страниц из снимка |

Можно использовать обычный C#, CommunityToolkit.Mvvm или другую MVVM-библиотеку. DI необязателен. Пакет включает генератор исходного кода для Native AOT. Поддерживаются мышь, клавиатура, сенсорный ввод и перо.

## Установка

```sh
dotnet add package Dushegubka.AppShell.Avalonia
```

До первой публикации соберите локальный пакет из корня репозитория и укажите каталог `artifacts/packages` как источник NuGet.

```sh
dotnet pack src/AppShell.Avalonia -c Release -o artifacts/packages
```

## Меню с двумя разделами

В **App.axaml** добавьте словарь в Application.Resources и тему в Application.Styles.

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceInclude Source="avares://AppShell.Avalonia/Themes/AppShellTheme.axaml" />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
<Application.Styles>
    <ShellTheme xmlns="using:AppShell.Avalonia.Themes" />
</Application.Styles>
```

Вставьте в содержимое окна или корневого UserControl.

```xml
<s:AppShell xmlns:s="using:AppShell.Avalonia.Controls"
            xmlns:nav="using:AppShell.Avalonia.Controls.Sections">
    <s:AppShell.NavigationLayouts>
        <s:NavigationLayout MinWidth="0" Menu="Bar" Placement="Bottom" />
        <s:NavigationLayout MinWidth="800" Menu="Sidebar" Placement="Left" />
    </s:AppShell.NavigationLayouts>
    <nav:ShellSection Id="orders" Header="Заказы">
        <ContentPage><TextBlock Text="Список заказов" /></ContentPage>
    </nav:ShellSection>
    <nav:ShellSection Id="settings" Header="Настройки">
        <ContentPage><TextBlock Text="Настройки профиля" /></ContentPage>
    </nav:ShellSection>
</s:AppShell>
```

Выберите «Настройки» и расширьте окно до 800 DIP. Меню переместится влево, а настройки останутся открытыми.

## Запуск примера и тестов

```sh
dotnet run --project samples/AppShell.Avalonia.SampleApp
dotnet test AppShell.Avalonia.slnx -c Release
```
