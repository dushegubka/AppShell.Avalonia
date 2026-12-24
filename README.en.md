[![AppShell.Avalonia](https://raw.githubusercontent.com/dushegubka/AppShell.Avalonia/main/.github/banner.svg)](https://dushegubka.github.io/AppShell.Avalonia/#/en/)

[Русский](README.md) · **English**　 · 　[Documentation](https://dushegubka.github.io/AppShell.Avalonia/#/en/docs)　 · 　[Course](https://dushegubka.github.io/AppShell.Avalonia/#/en/course)　 · 　[Handbook](https://dushegubka.github.io/AppShell.Avalonia/#/en/handbook)　 · 　[API](https://dushegubka.github.io/AppShell.Avalonia/#/en/api)

[![Build and test](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml) [![Release](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/release.yml/badge.svg)](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/release.yml) [![NuGet](https://img.shields.io/nuget/v/Dushegubka.AppShell.Avalonia?color=245bed)](https://www.nuget.org/packages/Dushegubka.AppShell.Avalonia) [![MIT](https://img.shields.io/badge/license-MIT-42567a)](https://github.com/dushegubka/AppShell.Avalonia/blob/main/LICENSE)

AppShell управляет навигацией в приложениях на Avalonia. У каждого раздела своя история, у каждого окна своя сессия. При изменении ширины окна можно заменить нижнее меню боковой панелью без пересоздания открытой страницы.

AppShell manages navigation in Avalonia apps. Each section keeps its own history and each window has its own session. When the window grows, a bottom bar can become a sidebar without recreating the open page.

[Quick start](https://dushegubka.github.io/AppShell.Avalonia/#/en/docs/start) · [SampleApp](https://github.com/dushegubka/AppShell.Avalonia/tree/main/samples/AppShell.Avalonia.SampleApp) · [Source](https://github.com/dushegubka/AppShell.Avalonia/tree/main/src/AppShell.Avalonia) · [Source generator](https://github.com/dushegubka/AppShell.Avalonia/tree/main/src/AppShell.Avalonia.Generators) · [Releases](https://github.com/dushegubka/AppShell.Avalonia/releases)

## Features

| Task | AppShell support |
| --- | --- |
| Adaptive UI | 15 menu types, custom templates and drawers on all four edges |
| Navigation | Nested regions, Back and Forward, stack replacement and leave guards |
| Data exchange | Typed inputs and results for pages and forms |
| Forms and notifications | Nested dialogs, bottom sheets, anchored popups and actionable toasts |
| Returning to the app | Deep Links and snapshot restoration for opted-in pages |

Use plain C#, CommunityToolkit.Mvvm or another MVVM framework. DI is optional. The package includes a source generator for Native AOT. Input support covers mouse, keyboard, touch and pen.

## Installation

```sh
dotnet add package Dushegubka.AppShell.Avalonia
```

Before the first release, build the local package from the repository root and add the `artifacts/packages` directory as a NuGet source.

```sh
dotnet pack src/AppShell.Avalonia -c Release -o artifacts/packages
```

## Two-section navigation

In **App.axaml** add the dictionary to Application.Resources and the theme to Application.Styles.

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

Place this inside a window or the root UserControl.

```xml
<s:AppShell xmlns:s="using:AppShell.Avalonia.Controls"
            xmlns:nav="using:AppShell.Avalonia.Controls.Sections">
    <s:AppShell.NavigationLayouts>
        <s:NavigationLayout MinWidth="0" Menu="Bar" Placement="Bottom" />
        <s:NavigationLayout MinWidth="800" Menu="Sidebar" Placement="Left" />
    </s:AppShell.NavigationLayouts>
    <nav:ShellSection Id="orders" Header="Orders">
        <ContentPage><TextBlock Text="Order list" /></ContentPage>
    </nav:ShellSection>
    <nav:ShellSection Id="settings" Header="Settings">
        <ContentPage><TextBlock Text="Profile settings" /></ContentPage>
    </nav:ShellSection>
</s:AppShell>
```

Choose Settings and widen the window to 800 DIP. The menu moves to the left and Settings stays open.

## Run the sample and tests

```sh
dotnet run --project samples/AppShell.Avalonia.SampleApp
dotnet test AppShell.Avalonia.slnx -c Release
```

The [CI report](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml) shows results by project in each run summary. Download the `test-results` artifact for detailed TRX reports.
