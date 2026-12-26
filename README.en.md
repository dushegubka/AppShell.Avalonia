[![AppShell.Avalonia](https://raw.githubusercontent.com/dushegubka/AppShell.Avalonia/main/.github/banner.svg)](https://dushegubka.github.io/AppShell.Avalonia/#/en/)

[Русский](README.md) · **English**　 · 　[Documentation](https://dushegubka.github.io/AppShell.Avalonia/#/en/docs)　 · 　[Course](https://dushegubka.github.io/AppShell.Avalonia/#/en/course)　 · 　[Handbook](https://dushegubka.github.io/AppShell.Avalonia/#/en/handbook)　 · 　[API](https://dushegubka.github.io/AppShell.Avalonia/#/en/api)

[![Build and test](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml) [![Release](https://img.shields.io/github/v/release/dushegubka/AppShell.Avalonia?label=Release&color=245bed&cacheSeconds=300)](https://github.com/dushegubka/AppShell.Avalonia/releases/latest) [![NuGet](https://img.shields.io/nuget/v/Dushegubka.AppShell.Avalonia?label=NuGet&color=245bed&cacheSeconds=300)](https://www.nuget.org/packages/Dushegubka.AppShell.Avalonia) [![MIT](https://img.shields.io/badge/license-MIT-42567a)](https://github.com/dushegubka/AppShell.Avalonia/blob/main/LICENSE)

**AppShell.Avalonia** is a navigation library for applications built with Avalonia 12 and .NET 11. Define sections and menus in XAML. From a ViewModel, you can open a page or form, pass data to it, and `await` the result. The compiler checks both the input and result types.

## Features

| Feature | How it works |
| --- | --- |
| Adaptive menus | Choose the menu type and placement for each width range. AppShell switches layouts without recreating the current page. |
| Navigation history | Each section keeps its own history. Returning to a section brings you back to the same page. |
| Nested navigation | A page can contain multiple regions. You can navigate within each region independently. |
| Back handling and navigation guards | A page can handle Back, ask for confirmation before leaving, or cancel navigation. |
| Deep Links | AppShell matches a URI to a template, converts the parameters to the expected types, and opens a page or form. |
| State restoration | Your app can save navigation history for pages with a `RestoreKey` and restore it on the next launch. You choose where to store the snapshot. |
| Dialogs and bottom sheets | The same form can appear in a dialog or a bottom sheet depending on the available width. Switching between them preserves user input. |
| Drawers | Drawers can open from any of the four edges. Each drawer can overlay the content or push it aside. |
| Toasts and popups | Set how long toasts stay visible and the order in which they appear. Anchor a popup to a control. |
| Page lifecycle | Choose when each asynchronous operation starts, stops, or restarts as users navigate or data changes. |

You can fully customize the appearance through resources, styles, and control templates. AppShell supports keyboard, mouse, touch, and stylus input.

AppShell works with CommunityToolkit.Mvvm, other MVVM libraries, or plain C# classes. A dependency injection (DI) container is optional. The library supports Native AOT.

[SampleApp · Windows x64 · JIT / Native AOT](https://github.com/dushegubka/AppShell.Avalonia/releases/latest)

## Installation

```sh
dotnet add package Dushegubka.AppShell.Avalonia
```

## Two-section navigation

In **App.axaml**, add the resource dictionary to `Application.Resources` and the theme to `Application.Styles`.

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

Add `AppShell` to a window or the root `UserControl`.

```xml
<s:AppShell xmlns:s="using:AppShell.Avalonia.Controls"
            xmlns:nav="using:AppShell.Avalonia.Controls.Sections">
    <s:AppShell.NavigationLayouts>
        <s:NavigationLayout MinWidth="0" Menu="Bar" Placement="Bottom" />
        <s:NavigationLayout MinWidth="800" Menu="Sidebar" Placement="Left" />
    </s:AppShell.NavigationLayouts>
    <nav:ShellSection Id="home" Header="Home">
        <ContentPage><TextBlock Text="Home page" /></ContentPage>
    </nav:ShellSection>
    <nav:ShellSection Id="settings" Header="Settings">
        <ContentPage><TextBlock Text="Application settings" /></ContentPage>
    </nav:ShellSection>
</s:AppShell>
```

`MinWidth` refers to the width of the `AppShell` control itself, measured in device-independent pixels (DIP). Below 800 DIP the menu appears at the bottom. At 800 DIP or wider it moves to the left. If **Settings** is open when the layout changes, it stays selected.

## Run the sample and tests

```sh
dotnet run --project samples/AppShell.Avalonia.SampleApp
dotnet test AppShell.Avalonia.slnx -c Release
```
