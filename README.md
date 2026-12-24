[![AppShell.Avalonia](https://raw.githubusercontent.com/dushegubka/AppShell.Avalonia/main/.github/banner.svg)](https://dushegubka.github.io/AppShell.Avalonia/#/ru/)

**Русский** · [English](https://github.com/dushegubka/AppShell.Avalonia/blob/main/README.en.md)　 · 　[Документация](https://dushegubka.github.io/AppShell.Avalonia/#/ru/docs)　 · 　[Курс](https://dushegubka.github.io/AppShell.Avalonia/#/ru/course)　 · 　[Handbook](https://dushegubka.github.io/AppShell.Avalonia/#/ru/handbook)　 · 　[API](https://dushegubka.github.io/AppShell.Avalonia/#/ru/api)

[![Build and test](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml) [![Release](https://img.shields.io/github/v/release/dushegubka/AppShell.Avalonia?label=Release&color=245bed&cacheSeconds=300)](https://github.com/dushegubka/AppShell.Avalonia/releases/latest) [![NuGet](https://img.shields.io/nuget/v/Dushegubka.AppShell.Avalonia?label=NuGet&color=245bed&cacheSeconds=300)](https://www.nuget.org/packages/Dushegubka.AppShell.Avalonia) [![MIT](https://img.shields.io/badge/license-MIT-42567a)](https://github.com/dushegubka/AppShell.Avalonia/blob/main/LICENSE)

Адаптивные меню, навигация и формы для Avalonia. Открывайте страницы из ViewModel и получайте типизированные результаты.

- Без привязки к MVVM-библиотеке
- Совместимость с CommunityToolkit.Mvvm
- Поддержка внедрения зависимостей (DI)
- Сенсорное управление и поддержка стилуса
- Поддержка Native AOT
- Полная настройка внешнего вида через ресурсы, стили и шаблоны контролов

[SampleApp · Windows x64 · JIT / Native AOT](https://github.com/dushegubka/AppShell.Avalonia/releases/latest)

## Установка

```sh
dotnet add package Dushegubka.AppShell.Avalonia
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

В [отчёте CI](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml) откройте нужный запуск. В Summary указаны результаты по каждому тестовому проекту. Подробные отчёты TRX доступны в артефакте `test-results`.
