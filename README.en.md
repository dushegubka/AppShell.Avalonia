[![AppShell.Avalonia](https://raw.githubusercontent.com/dushegubka/AppShell.Avalonia/main/.github/banner.svg)](https://dushegubka.github.io/AppShell.Avalonia/#/en/)

[Русский](README.md) · **English**　 · 　[Documentation](https://dushegubka.github.io/AppShell.Avalonia/#/en/docs)　 · 　[Course](https://dushegubka.github.io/AppShell.Avalonia/#/en/course)　 · 　[Handbook](https://dushegubka.github.io/AppShell.Avalonia/#/en/handbook)　 · 　[API](https://dushegubka.github.io/AppShell.Avalonia/#/en/api)

[![Build and test](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml) [![Release](https://img.shields.io/github/v/release/dushegubka/AppShell.Avalonia?label=Release&color=245bed&cacheSeconds=300)](https://github.com/dushegubka/AppShell.Avalonia/releases/latest) [![NuGet](https://img.shields.io/nuget/v/Dushegubka.AppShell.Avalonia?label=NuGet&color=245bed&cacheSeconds=300)](https://www.nuget.org/packages/Dushegubka.AppShell.Avalonia) [![MIT](https://img.shields.io/badge/license-MIT-42567a)](https://github.com/dushegubka/AppShell.Avalonia/blob/main/LICENSE)

Adaptive menus, navigation and forms for Avalonia. Open pages from a ViewModel and receive typed results.

- Independent of MVVM frameworks
- Compatible with CommunityToolkit.Mvvm
- Dependency injection (DI) support
- Touch and stylus support
- Native AOT support
- Fully customizable appearance through resources, styles and control templates

[SampleApp · Windows x64 · JIT / Native AOT](https://github.com/dushegubka/AppShell.Avalonia/releases/latest)

## Installation

```sh
dotnet add package Dushegubka.AppShell.Avalonia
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
