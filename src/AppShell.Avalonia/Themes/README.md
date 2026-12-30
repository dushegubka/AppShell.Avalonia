# Подключение сторонней темы к AppShell

В `App.axaml` сохраните тему приложения. В `Application.Resources` подключите один словарь AppShell. Удалите отдельные импорты `Navigation.axaml`, `Drawers.axaml`, `SectionGroups.axaml` и `OverlayTheme.axaml`, если они нужны были только оболочке.

```xml
<Application.Resources>
  <ResourceDictionary>
    <ResourceDictionary.MergedDictionaries>
      <ResourceInclude Source="avares://AppShell.Avalonia/Themes/AppShellTheme.axaml" />
    </ResourceDictionary.MergedDictionaries>
    <SolidColorBrush x:Key="AppShell.Brush.Accent" Color="#3155CE" />
    <SolidColorBrush x:Key="AppShell.Brush.Selected" Color="#203155CE" />
    <x:Double x:Key="AppShell.Size.TouchTargetSize">48</x:Double>
    <x:Double x:Key="AppShell.Size.RailWidth">80</x:Double>
    <CornerRadius x:Key="AppShell.Radius.Overlay">14</CornerRadius>
  </ResourceDictionary>
</Application.Resources>
```

Словарь задаёт шаблоны навигации, страниц, DrawerPage и AppShellOverlayHost. Обычные TabControl, TabItem, Button, TextBox и SplitView на странице продолжают получать стили приложения. Если вы переходите с отдельных словарей и использовали их неявные темы вкладок, теперь у них есть имена `AppShell.NavigationTabs` и `AppShell.NavigationTab`.

Для самостоятельного приложения можно дополнительно подключить `<ShellTheme xmlns="using:AppShell.Avalonia.Themes" />` в `Application.Styles`. Это полноценная тема со своей палитрой и неявными стилями стандартных контролов. При интеграции с другой библиотекой оставьте её оформление окна, полей и других элементов, а цвета AppShell задайте ресурсами.

## Меню

В таблице у всех ключей префикс `AppShell.`. Значения имеют тип `ControlTheme`. Задайте их до создания меню в ресурсах приложения, окна или конкретной оболочки. Для смены цвета во время работы используйте `DynamicResource` внутри темы.

| Ключ | TargetType | Что меняет |
| --- | --- | --- |
| `NavigationRow` | Button | Строка пункта в иерархическом меню |
| `NavigationGroup` | Button | Родительский пункт. По умолчанию используется NavigationRow |
| `NavigationCategory` | Button | Верхний уровень MegaMenu. Для группы без этого ключа используется NavigationGroup, затем NavigationRow |
| `NavigationIndicator` | Border | Индикатор активной строки в стандартном шаблоне NavigationRow |
| `NavigationBadge` | ContentPresenter | Значок или счётчик раздела |
| `NavigationBack` | Button | Возврат на предыдущий уровень подменю |
| `PageBackButton` | Button | Возврат к предыдущей странице в стеке NavigationPage |
| `NavigationSearch` | TextBox | Поле поиска в Launcher |
| `NavigationOverflow` | Button | Кнопка «Ещё». Сначала проверяются OverflowButtonTheme у NavigationItemsPresenter и NavigationLayout, затем этот ресурс и NavigationButton |
| `NavigationButton`, `RailToggleTheme` | Button | Базовая кнопка меню и кнопка раскрытия Rail |
| `NavigationRadialButton`, `NavigationRadialFlyout` | Button, FlyoutPresenter | Кнопка и всплывающая часть радиального меню |

При возврате из раскладки со своим оформлением кнопка «Ещё» получает именованную тему. Для проверки наличия собственного оформления читайте `OverflowButtonTheme` у раскладки или презентера. Свойство `Button.Theme` может быть заполнено и у стандартной кнопки.

Пример для `AppShell.Resources`. Группа сохраняет стандартную разметку и управление с клавиатуры. У активной группы выделяется текст, у раскрытой меняется фон.

```xml
<ControlTheme x:Key="AppShell.NavigationGroup" TargetType="Button"
              BasedOn="{StaticResource AppShell.NavigationRow}">
  <Style Selector="^.active">
    <Setter Property="Foreground" Value="{DynamicResource AppShell.Brush.Accent}" />
  </Style>
  <Style Selector="^.branch.expanded">
    <Setter Property="Background" Value="{DynamicResource AppShell.Brush.Selected}" />
  </Style>
</ControlTheme>
```

- `.active` отмечает текущий раздел или ветку с этим разделом. `.branch` означает наличие дочерних пунктов. `.expanded` отражает раскрытие ветки. Эти состояния независимы.
- `.compact` обозначает компактное представление. Для отдельных видов меню доступны `.tabs`, `.tile`, `.application`, `.category`, `.radial`, `.dock`, `.step`, `.inline`, `.tree-node`, `.accordion`.
- Для кнопки переполнения `.active-section` означает, что текущий раздел находится внутри меню «Ещё». Для обычной вкладки используйте `:selected`.
- При полной замене шаблона NavigationRow предусмотрите место для индикатора и значка. Поддержку состояний предоставляет AppShell.

## Палитра и размеры

Сначала AppShell ищет семантический ключ, затем прежний ключ. Для каждого имени действует обычный поиск ресурсов Avalonia от контрола к корню. Чтобы переопределить глобальный семантический ключ в окне, используйте в окне то же имя. Удаление локального значения возвращает ближайшее доступное значение с учётом текущей темы. Явные Width и ExpandedWidth раскладки имеют приоритет над размерами Rail и Sidebar.

Цвета задаются кистями `IBrush`. В таблице приведены значения Light и Dark для ShellTheme. Интеграционный словарь не устанавливает приложению палитру ShellTheme. Если тема приложения не предоставляет прежний ресурс, задайте нужный ключ явно.

| AppShell.Brush.* | Прежний ресурс | Light / Dark |
| --- | --- | --- |
| Surface | Shell.Surface | #FFFFFF / #1B2236 |
| Text | Shell.Text | #1B2643 / #F2F5FF |
| Control | Shell.Control | #F5F7FC / #272F47 |
| Edge | Shell.Edge | #CCD4E7 / #48546B |
| Hover | Shell.Hover | #E8EDFC / #33415C |
| Selected | Shell.Selected | #D8E1FF / #314D81 |
| Muted | Shell.Muted | #687892 / #AABAD5 |
| Accent | Shell.Accent | #465ADC / #AAC0FF |
| ForegroundAccent | SystemControlForegroundAccentBrush | #465ADC / #AAC0FF |
| NavigationScrim | AppShell.NavigationScrimBrush | #66000000 |
| OverlayScrim | AppShell.Overlay.ScrimBrush | #80000000 |
| OverlaySurface | AppShell.Overlay.SurfaceBrush, затем SystemControlBackgroundAltHighBrush | #FFFFFF / #1B2236 |
| BottomSheetSurface | AppShell.Overlay.BottomSheetSurfaceBrush, затем SystemControlBackgroundAltHighBrush | #FFFFFFFF / #FF242424 |
| BottomSheetHandle | AppShell.Overlay.BottomSheetHandleBrush | #FF9B9EA7 / #FF777B83 |

| Ключ | Тип | Значение по умолчанию | Прежний ресурс |
| --- | --- | --- | --- |
| AppShell.Size.TouchTargetSize | double | 48 в ShellTheme | Shell.TouchTargetSize |
| AppShell.Size.NavigationItemSpacing | double | 6 | AppShell.NavigationItemSpacing |
| AppShell.Size.RailWidth | double | 96 | AppShell.RailWidth |
| AppShell.Size.SidebarWidth | double | 232 | AppShell.SidebarWidth |
| AppShell.Size.DrawerHandleSize | double | 48 | AppShell.DrawerHandleSize |
| AppShell.Size.DrawerFloatingMargin | Thickness | 12 | AppShell.DrawerFloatingMargin |
| AppShell.Size.Padding | Thickness | 16 | AppShell.Overlay.Padding |
| AppShell.Size.DialogMargin | Thickness | 16 | AppShell.Overlay.DialogMargin |
| AppShell.Size.DialogMaxWidth | double | 480 | AppShell.Overlay.DialogMaxWidth |
| AppShell.Size.ToastMargin | Thickness | 12, только при привязке к углу | AppShell.Overlay.ToastMargin |
| AppShell.Size.ToastSpacing | double | 8 | AppShell.Overlay.ToastSpacing |
| AppShell.Size.BottomSheetLength | double | 280, в пределах высоты области | AppShell.Overlay.BottomSheetLength |
| AppShell.Radius.DrawerFloating | CornerRadius | 16 | AppShell.DrawerFloatingRadius |
| AppShell.Radius.Overlay | CornerRadius | 8 | AppShell.Overlay.CornerRadius |
| AppShell.Radius.BottomSheet | CornerRadius | 16,16,0,0 | AppShell.Overlay.BottomSheetCornerRadius |

## Переходы

Ключи `AppShell.Motion.*` считываются в области соответствующего контрола. Чтобы одна настройка действовала на соседние AppShell и AppShellOverlayHost, задайте её на их общем предке или в окне. Настройка дочерней оболочки не меняет соседнюю. Для перехода в отдельном окне используйте ресурсы этого окна.

| Суффикс | Тип | Действие при отсутствии ключа |
| --- | --- | --- |
| Enabled | bool | Движение разрешено |
| Duration | TimeSpan | Верхняя панель использует AppShell.TopDrawerSlideDuration (240 мс), Rail использует AppShell.RailTransitionDuration (180 мс), изменение высоты занимает 180 мс |
| Easing | Easing | SineEaseInOut для верхней панели, CubicEaseOut для Rail, LinearEasing для высоты |
| PageTransition | IPageTransition | Без эффекта при смене разделов и переходах через навигатор |
| DrawerTransition | IPageTransition | Встроенное движение панели |
| DialogTransition, BottomSheetTransition, PopupTransition, ToastTransition | IPageTransition | Без дополнительного эффекта хоста |

```csharp
// После создания окна
window.Resources["AppShell.Motion.Duration"] = TimeSpan.FromMilliseconds(200);
window.Resources["AppShell.Motion.DialogTransition"] = dialogTransition;
window.Resources["AppShell.Motion.PageTransition"] = pageTransition;

// Переключатель «Уменьшить движение» в этом окне
window.Resources["AppShell.Motion.Enabled"] = false;
window.Resources.Remove("AppShell.Motion.Enabled");
```

`Enabled=false` или неположительная длительность прерывает текущие эффекты и отключает новые. Удаление переопределения возвращает настройки следующего уровня. При положительной длительности пользовательский `IPageTransition` сам определяет тайминг и кривую. Он должен учитывать токен отмены, в том числе при развороте. Для XAML-анимаций есть `KeyFrameTransition`, для панели — `DrawerSlide`.

- `AppShell.PageTransition` задаёт эффект смены разделов. Для навигации внутри стека сначала проверяются `PageOptions.Transitions`, затем локальный `NavigationPage.PageTransition`, затем ресурс. Явный null в паре переходов отключает соответствующее направление. Вызов напрямую на штатном NavigationPage подчиняется самой Avalonia.
- Локальный `Drawer.Transition` и переход текущей раскладки имеют приоритет над ресурсом. Стили для внутренних элементов pane и reserve не нужны.
- Для отдельного хоста задайте `DialogTransition`, `BottomSheetTransition`, `PopupTransition` или `ToastTransition` на `AppShellOverlayHost`. Для адаптивной формы используется эффект её текущего представления. При входе хост передаёт в `Start` только `to`, при выходе — только `from`. Хост может прервать выход при замене формы или отсоединении.
- После разрешения на закрытие приложение получает результат и управление до окончания декоративного выхода. Выходящая поверхность не принимает ввод. Созданный для неё DI scope освобождается после отсоединения View. Если guard отклоняет закрытие, выход не запускается.
- При замене всего шаблона хоста сохраните `ContentPresenter` с именем `DialogPresenter` и привязками к `Dialog` и `DialogTemplate`. У отдельной подложки укажите `Modal.IsBackdrop="True"`. Не назначайте этот признак общей сетке с содержимым страницы. Для нижней панели сохраните `PART_BottomSheetDrawer`. При замене только шаблона содержимого эти части предоставляет AppShell.

## Освобождение разделов

По умолчанию действует `SectionRetention.KeepAlive`. Для тяжёлого раздела задайте `ReleaseOnLeave` и фабрику `RootPageRequest`. После подтверждённой смены раздела AppShell освобождает его стек и связанные ресурсы. При возврате фабрика создаёт новый корень. Если уход отклонён, страница остаётся прежней. Для заранее созданного содержимого сохраняется прежнее поведение.

```csharp
var search = new ShellSection
{
    Id = "search",
    Header = "Поиск",
    Retention = SectionRetention.ReleaseOnLeave,
    RootPageRequest = new ShellPageRequest(_ => ValueTask.FromResult(
        new ShellPageContent(new SearchPage { DataContext = new SearchViewModel() })))
};

// Только если SearchViewModel реализует IRestorable<Filters>
search.KeepState<Filters>(static page => (SearchViewModel)page.DataContext!);
```

`KeepState<TState>` сохраняет результат `Capture()` корневой ViewModel в текущей сессии. Верните только данные, без ссылок на контролы и сервисы. На следующем открытии AppShell вызывает `Restore(state)` до подключения нового корня. Замена фабрики или селектора сбрасывает восстановление. История вложенных страниц и незавершённые результаты в этот снимок не входят. Для сохранения между запусками используйте `AppShellSession.CaptureAsync` и `RestoreAsync`.

При использовании сгенерированного `AddAppShell()` создайте DI scope на окно и получите из него `AppShellSession`. Укажите одну сессию у AppShell и его AppShellOverlayHost. Для зарегистрированных страниц и оверлеев фабрика scope берётся из контейнера. Если фабрика корня создаёт собственный scope вручную, передайте его в `ShellPageContent.Lifetime`.
