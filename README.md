[![AppShell.Avalonia](https://raw.githubusercontent.com/dushegubka/AppShell.Avalonia/main/.github/banner.svg)](https://dushegubka.github.io/AppShell.Avalonia/#/ru/)

**Русский** · [English](https://github.com/dushegubka/AppShell.Avalonia/blob/main/README.en.md)　 · 　[Документация](https://dushegubka.github.io/AppShell.Avalonia/#/ru/docs)　 · 　[Курс](https://dushegubka.github.io/AppShell.Avalonia/#/ru/course)　 · 　[Handbook](https://dushegubka.github.io/AppShell.Avalonia/#/ru/handbook)　 · 　[API](https://dushegubka.github.io/AppShell.Avalonia/#/ru/api)

[![Build and test](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/dushegubka/AppShell.Avalonia/actions/workflows/ci.yml) [![Release](https://img.shields.io/github/v/release/dushegubka/AppShell.Avalonia?label=Release&color=245bed&cacheSeconds=300)](https://github.com/dushegubka/AppShell.Avalonia/releases/latest) [![NuGet](https://img.shields.io/nuget/v/Dushegubka.AppShell.Avalonia?label=NuGet&color=245bed&cacheSeconds=300)](https://www.nuget.org/packages/Dushegubka.AppShell.Avalonia) [![MIT](https://img.shields.io/badge/license-MIT-42567a)](https://github.com/dushegubka/AppShell.Avalonia/blob/main/LICENSE)

**AppShell.Avalonia** — библиотека навигации для приложений на Avalonia 12 и .NET 11. Она управляет переходами между страницами, историей навигации, адаптивными меню, диалогами и выдвижными панелями. Поддерживает двустороннюю передачу типизированных данных между страницами и формами.

## Возможности

| Функция | Как это работает |
| --- | --- |
| Адаптивное меню | Вы задаёте вид и расположение меню для разных диапазонов ширины. При смене раскладки открытая страница не пересоздаётся. |
| История переходов | У каждого раздела своя история. При возврате в раздел открывается та же страница. |
| Вложенная навигация | На одной странице можно разместить несколько областей и переключать страницы в каждой из них независимо. |
| Управление переходами | Страница может обработать команду «Назад», запросить подтверждение перед уходом или отменить переход. |
| Deep Links | AppShell сопоставляет URI с шаблоном, преобразует параметры в нужные типы и открывает страницу или форму. |
| Восстановление навигации | Приложение может сохранить историю переходов для страниц с `RestoreKey` и восстановить её при следующем запуске. Хранилище выбираете вы. |
| Диалоги и нижние панели | Одну форму можно показывать в диалоге или на нижней панели в зависимости от доступной ширины. При смене режима введённые данные сохраняются. |
| Выдвижные панели | Панели открываются с любой из четырёх сторон. Каждая может перекрывать содержимое или сдвигать его. |
| Уведомления и всплывающие окна | Можно настроить длительность и порядок показа уведомлений, а всплывающее окно привязать к элементу интерфейса. |
| Жизненный цикл | Для каждой асинхронной операции можно задать условия запуска, отмены и перезапуска при смене страницы или изменении данных. |

Внешний вид можно полностью изменить через ресурсы, стили и шаблоны контролов. AppShell поддерживает клавиатуру, мышь, сенсорный ввод и стилус.

Библиотека работает с CommunityToolkit.Mvvm, другими MVVM-библиотеками и обычными классами C#. Контейнер внедрения зависимостей (DI) необязателен. Поддерживается Native AOT.

[SampleApp · Windows x64 · JIT / Native AOT](https://github.com/dushegubka/AppShell.Avalonia/releases/latest)

## Установка

```sh
dotnet add package Dushegubka.AppShell.Avalonia
```

## Меню с двумя разделами

В **App.axaml** добавьте словарь ресурсов в `Application.Resources`, а тему — в `Application.Styles`.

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

Добавьте `AppShell` в окно или корневой `UserControl`.

```xml
<s:AppShell xmlns:s="using:AppShell.Avalonia.Controls"
            xmlns:nav="using:AppShell.Avalonia.Controls.Sections">
    <s:AppShell.NavigationLayouts>
        <s:NavigationLayout MinWidth="0" Menu="Bar" Placement="Bottom" />
        <s:NavigationLayout MinWidth="800" Menu="Sidebar" Placement="Left" />
    </s:AppShell.NavigationLayouts>
    <nav:ShellSection Id="home" Header="Главная">
        <ContentPage><TextBlock Text="Главная страница" /></ContentPage>
    </nav:ShellSection>
    <nav:ShellSection Id="settings" Header="Настройки">
        <ContentPage><TextBlock Text="Настройки приложения" /></ContentPage>
    </nav:ShellSection>
</s:AppShell>
```

`MinWidth` задаёт минимальную ширину самого `AppShell` в логических пикселях (DIP). При ширине меньше 800 DIP меню находится снизу, от 800 DIP — слева. Если изменить ширину, пока открыты «Настройки», этот раздел останется выбранным.

## Запуск примера и тестов

```sh
dotnet run --project samples/AppShell.Avalonia.SampleApp
dotnet test AppShell.Avalonia.slnx -c Release
```
