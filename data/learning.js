'use strict';
const learningTracks=[
  {
    "title": "Первое приложение|Your first app",
    "desc": "Соберите окно с двумя разделами. Откройте страницу, вернитесь назад и проверьте историю.|Build a two-section window, open a page and check how Back changes its history.",
    "ids": [
      "start",
      "shell",
      "sections",
      "navigation",
      "back"
    ]
  },
  {
    "title": "Интерфейс для разных экранов|Adapt to screen size",
    "desc": "Подберите меню, добавьте выдвижную панель и решите, где нужна отдельная история.|Choose a menu, add a drawer and decide where a separate history belongs.",
    "ids": [
      "layouts",
      "drawers",
      "panes",
      "regions"
    ]
  },
  {
    "title": "Данные и результаты|Data and results",
    "desc": "Свяжите ViewModel с представлением, передайте аргумент и обработайте результат или отмену.|Map a ViewModel to a view, pass input and handle a result or cancellation.",
    "ids": [
      "generator",
      "results",
      "options",
      "state"
    ]
  },
  {
    "title": "Жизненный цикл|Lifecycle",
    "desc": "Определите, когда запускать, отменять и повторять работу на странице.|Choose when page operations start, stop and run again.",
    "ids": [
      "lifecycle",
      "policies",
      "restarts"
    ]
  },
  {
    "title": "Deep Links|Deep Links",
    "desc": "Разберите URI, проверьте права доступа и обработайте результат перехода.|Trace a URI from the entry point through authorization to the navigation result.",
    "ids": [
      "links",
      "binding",
      "dispatch"
    ]
  },
  {
    "title": "Формы и уведомления|Forms and notifications",
    "desc": "Выберите способ показа, передайте данные и определите условия закрытия.|Choose how to present content, pass data and control dismissal.",
    "ids": [
      "overlays",
      "dialogs",
      "dismissal",
      "sheets",
      "popups",
      "toasts"
    ]
  },
  {
    "title": "Оформление|Styling",
    "desc": "Перейдите от замены цвета к собственной разметке меню и форм.|Go from overriding a color to designing your own menus and forms.",
    "ids": [
      "themes",
      "resources",
      "menu-styles",
      "custom-menu",
      "surface-styles"
    ]
  },
  {
    "title": "Интеграция и проверка|Integration and verification",
    "desc": "Настройте зависимости и окна, проследите за переходами и проверьте сборку.|Configure services and windows, observe navigation and verify the build.",
    "ids": [
      "toolkit",
      "di",
      "windows",
      "events",
      "performance",
      "aot"
    ]
  }
];
const lessons={
    'start': {"question":"Как открыть заказ и вернуться к списку по кнопке «Назад»?|How do I open an order and use Back to return to the list?","check":"Вернитесь в Orders. Сначала видна карточка № 42, после Back — список. Если сразу открылся список, проверьте, где создаётся оболочка.|Switch back to Orders. Order #42 should still be open. Back should reveal the list. If the list appears immediately, check where the shell is created."},
    'shell': {"question":"Какие сервисы принадлежат окну, а какие — странице?|What belongs to the window and what belongs to a page?","check":"Откройте второе окно и смените в нём раздел. Если первое окно тоже изменилось, проверьте, не передали ли вы одну сессию обоим окнам.|Open a second window and change its section. If the first one also changes, check whether you passed the same session to both."},
    'layouts': {"question":"Как сменить меню и сохранить введённые данные?|How can I switch menus without losing edits?","check":"Введите текст, сузьте окно до смены меню, затем расширьте его до возврата прежнего меню. Проверьте ширину самой оболочки, если новое меню появляется раньше или позже ожидаемого.|Enter some text, narrow the window until the menu changes, then widen it until the original menu returns. Check the shell’s actual width if the menu switches earlier or later than expected."},
    'sections': {"question":"Каким пунктам нужна собственная история?|Which destinations need a separate history?","check":"Раскройте группу, затем выберите вложенный пункт. Раскрытие показывает варианты, а выбор меняет активный раздел. Проверьте возврат в предыдущий раздел.|Expand a group, then choose a child. Expanding reveals options. Selecting changes the active section. Return to the previous section to check its history."},
    'drawers': {"question":"Должна ли открытая панель сдвигать страницу?|Should an open drawer move the page?","check":"Отметьте положение кнопки на странице. В Overlay оно сохраняется, в Split странице остаётся меньше места. Проверьте также закрытие по Back.|Watch a button on the page. It stays put in Overlay and gets less space in Split. Also try closing the drawer with Back."},
    'panes': {"question":"Как показать выбранный объект на узком экране?|How can a narrow screen show the selected item?","check":"Выберите элемент, сузьте окно и вернитесь к списку. Расширьте окно и убедитесь, что приложение сохранило выбор в ViewModel.|Choose an item, narrow the window and return to the list. Widen it again and verify that the ViewModel still holds the selection."},
    'navigation': {"question":"Что останется в истории после перехода?|What stays in history after navigation?","check":"Пройдите три экрана и вернитесь к первому за один переход. Убедитесь, что выбран именно нужный экземпляр страницы, особенно если её открывали дважды.|Visit three pages and return directly to the first. Verify the destination instance, especially when the same page type appears twice."},
    'options': {"question":"Что произойдёт при двух запросах на открытие одного экрана?|What happens when two requests open the same screen?","check":"Отправьте два запроса до завершения первого, затем повторите после открытия. Отдельно проверяйте объединение запросов и поиск уже открытой страницы.|Issue two requests before the first completes, then repeat after it opens. Check in-flight joining and reuse of an existing page separately."},
    'back': {"question":"Кто обрабатывает Back и как запретить выход со страницы?|Who handles Back and how can a page block navigation?","check":"Попробуйте выйти из изменённой формы и выберите «Остаться». Проверьте, что форма и данные на месте. Затем повторите с разрешением на выход.|Try leaving a dirty form and choose Stay. Check that the form and edits are intact. Repeat and allow leaving."},
    'regions': {"question":"Когда вложенной области нужен отдельный стек?|When should a region get its own stack?","check":"Откройте вложенный экран справа и вернитесь назад. Если закрылась вся страница, проверьте, к какому навигатору обращается команда.|Open a nested page on the right and go back. If the whole page closes, check which navigator the command uses."},
    'events': {"question":"Как узнать о завершённых переходах конкретного окна?|How can I observe completed navigation in one window?","check":"Сравните событие с текущим состоянием после двух быстрых переходов. Для истории используйте данные самого события, поскольку текущая страница уже могла смениться.|Compare an event with the current state after two rapid transitions. Use the event data for history because the current page may have changed again."},
    'generator': {"question":"Что создаёт генератор и как выбрать способ открытия?|What does the generator create and how do I open a page?","check":"Соберите проект и проверьте сгенерированный адрес. Если его нет, проверьте проект с атрибутом и сообщения генератора в выводе сборки.|Build the project and look for the generated target. If missing, inspect the project containing the attribute and the generator diagnostics."},
    'results': {"question":"Как передать значение на страницу и дождаться ответа?|How do I pass input to a page and await a result?","check":"Откройте список исполнителей и подтвердите выбор. Откройте список снова и нажмите Back. У задачи должен остаться исполнитель, выбранный в первый раз.|Choose a task owner and confirm. Open the picker again and press Back. The task should still show the owner you just chose."},
    'state': {"question":"Что можно восстановить в новой сессии?|What can a fresh session restore?","check":"Сохраните снимок и создайте новое окно. Проверьте ключи страниц, порядок стека и значения полей. Открытые формы и ожидание результата в снимок не входят.|Capture a snapshot and create a fresh window. Check page keys, stack order and form fields. Open overlays and pending results are outside the snapshot."},
    'lifecycle': {"question":"Почему загрузка может продолжаться после ухода со страницы?|Why can work continue after a page loses focus?","check":"Сравните смену раздела, открытие диалога и удаление страницы. Для каждой операции проверьте, какое условие запуска вы выбрали и когда приходит отмена.|Compare switching sections, opening a dialog and removing the page. Check the start condition and cancellation point of each operation."},
    'policies': {"question":"Как задать для каждой операции условия запуска и остановки?|How do I set start and stop conditions for each operation?","check":"Включите две операции с разными условиями. Откройте другой раздел и вернитесь. Сравните счётчики запусков обеих операций.|Start two operations with different conditions. Switch sections and return. Compare their run counts."},
    'restarts': {"question":"Как обновлять данные после изменения ключа?|How do I refresh data when a key changes?","check":"Быстро поменяйте запрос три раза. Проверьте, что результат старого запроса не заменяет последний и отмена обрабатывается внутри загрузчика.|Change the query three times quickly. Verify that an older result cannot overwrite the latest one and that the loader handles cancellation."},
    'links': {"question":"Как связать внешний адрес с экраном внутри приложения?|How do I connect an external address to an in-app destination?","check":"Сначала проверьте сопоставление без перехода. Затем откройте тот же URI через выбранную сессию. Регистрацию системного обработчика проверяйте отдельно.|Match the URI without navigating first. Then open it through the intended session. Test OS link registration separately."},
    'binding': {"question":"Как собрать URI из параметров и прочитать их из ссылки?|How do I build a URI from typed parameters and read them back?","check":"Сформируйте адрес со значением, содержащим пробел, и разберите его обратно. Повторите с отсутствующим обязательным параметром.|Generate a URI from a value containing a space and parse it again. Repeat with a required parameter missing."},
    'dispatch': {"question":"Как проверить доступ и перенаправить пользователя до открытия страницы?|How do I check access and redirect the user before opening a page?","check":"Проверьте отдельно неизвестный адрес, отказ в доступе и отказ текущей страницы. Каждому исходу нужна своя реакция приложения.|Test an unknown URI, denied access and a veto from the current page separately. Decide how the app should respond to each."},
    'overlays': {"question":"Кто показывает форму и где она появится?|Which host presents the form and where does it appear?","check":"Откройте форму из второго окна. Если она видна в первом, проверьте, что вызывающий код и нужный хост используют одну сессию.|Open a form from the second window. If it appears in the first, check that the caller and intended host share a session."},
    'dialogs': {"question":"Как передать данные в форму и дождаться решения?|How do I supply form input and wait for a decision?","check":"Подтвердите дочерний выбор, затем отмените родительскую форму. Проверьте, что приложение применяет изменения только после подтверждения родителя.|Confirm a child selection and cancel its parent. Verify that the application commits changes only after the parent accepts."},
    'dismissal': {"question":"Как разрешить одни способы закрытия и заблокировать другие?|How do I allow only certain ways to dismiss a form?","check":"Проверьте Escape, фон и Back по отдельности. Для разрешённого действия повторите тест с отказом в проверке закрытия.|Try Escape, backdrop and Back independently. For an allowed trigger, repeat with the dismissal guard returning a veto."},
    'sheets': {"question":"Как задать размер и разделить прокрутку и перетаскивание?|How do I size a sheet and separate scrolling from dragging?","check":"Откройте длинную форму на телефоне. Прокрутите содержимое, потяните ручку, затем откройте клавиатуру и проверьте доступность кнопки подтверждения.|Open a long form on a phone. Scroll its body, drag the handle, then open the keyboard and check that the confirmation button stays reachable."},
    'popups': {"question":"Как привязать форму к кнопке и что делать при потере якоря?|How do I anchor a popup and handle a missing anchor?","check":"Откройте попап и уберите кнопку из дерева. Если включён FallbackOnAnchorLoss, убедитесь, что форма переместилась в нижнюю панель. Верните кнопку и проверьте, что форма осталась в панели.|Open the popup and remove its button from the tree. With FallbackOnAnchorLoss enabled, verify that the form moves into a bottom sheet. Restore the button and check that the form stays in the sheet."},
    'toasts': {"question":"Как ограничить число видимых уведомлений и обновить одно из них?|How do I limit the number of visible toasts and update one of them?","check":"Заполните стек обычными сообщениями, добавьте запрос ввода и обновите прогресс по ключу. Проверьте, сколько мест занято и кто ждёт показа.|Fill the stack with regular messages, add an input request and update progress by key. Check occupied slots and pending requests."},
    'di': {"question":"Когда нужно создавать и освобождать зависимости страницы?|When should page dependencies be created and released?","check":"Откройте страницу, перейдите дальше и вернитесь. Затем удалите страницу из стека и проверьте освобождение её области зависимостей.|Open a page, navigate further and return. Then remove the page from the stack and verify that its dependency scope is released."},
    'windows': {"question":"Как дать каждому окну свою сессию и независимую историю переходов?|How do I give each window its own session and navigation history?","check":"Откройте в двух окнах разные разделы. Закройте одно окно и выполните переход в оставшемся. Проверьте независимость сервисов и подписок.|Choose different sections in two windows. Close one and navigate in the other. Check that services and subscriptions remain independent."},
    'aot': {"question":"Как проверить, что страницы и формы открываются после публикации с Native AOT?|How do I check that pages and forms open after publishing with Native AOT?","check":"Запустите опубликованный исполняемый файл. Проверьте открытие страницы, создание формы через DI и обработку Deep Links.|Start the published binary. Test opening a page, resolving a form through DI and handling Deep Links."},
    'themes': {"question":"Когда достаточно кисти, а когда нужен шаблон?|When is a brush enough and when do I need a template?","check":"Сначала измените один ресурс окна и переключите тему. Если требуется другой состав элементов, переходите к шаблону нужной части.|Override one window resource and switch themes first. If you need a different element structure, use a template for the relevant part."},
    'resources': {"question":"Где Avalonia ищет значение ключа?|Where does Avalonia look for a resource key?","check":"Переопределите один ключ только в первом окне. Сравните, как выглядит один и тот же элемент в обоих окнах. Проверьте оба варианта темы и тип значения.|Override a key in the first window only. Compare the same control in both windows. Check both theme variants and the value type."},
    'menu-styles': {"question":"Как оформить пункты меню, выделить выбранный пункт и изменить фон меню?|How do I style menu items, highlight the selected item and change the menu background?","check":"Проверьте активный пункт, фокус клавиатуры, наведение и переполнение при смене ширины. Сравните светлую и тёмную темы.|Check the active item, keyboard focus, hover and overflow while resizing. Compare light and dark themes."},
    'custom-menu': {"question":"Как заменить компоновку и сохранить навигацию?|How can I change the layout and keep navigation working?","check":"Откройте страницу с черновиком и измените ширину. Проверьте сохранение выбора, клавиатурный фокус и доступ к скрытым пунктам.|Open a draft and resize the window. Verify selection, keyboard focus and access to hidden items."},
    'surface-styles': {"question":"Как поменять оформление формы и сохранить её поведение?|How do I reskin a form without changing its behavior?","check":"После изменения шаблона попробуйте закрыть форму клавиатурой, коснитесь фона и проверьте ручку пальцем. Фокус должен вернуться к инициатору.|After changing a template, try keyboard dismissal, tap the backdrop and test the handle with a finger. Focus should return to the opener."},
    'performance': {"question":"Почему изменение ширины или переход может вызвать паузу?|Why might resizing or switching sections cause a pause?","check":"Повторите один и тот же переход в Release до и после локализации стилей. Сравните объём памяти, выделенной в UI-потоке, и время до завершения раскладки. Проверьте, что на границе действительно меняется меню.|Repeat the same Release transition before and after scoping styles. Compare the bytes allocated on the UI thread and the time until layout completes. Verify that the breakpoint really switches menus."}
};

const searchButton = `<Button AutomationProperties.Name="Search">
  <StackPanel Orientation="Horizontal" Spacing="6">
    <Path Data="M12,7 A5,5 0 1 1 2,7 A5,5 0 1 1 12,7 M11,11 L16,16"
          Stroke="{DynamicResource Shell.Text}" StrokeThickness="2" />
    <TextBlock Classes="caption" Text="Search" />
  </StackPanel>
</Button>`;
const localSearchBar = `<DockPanel>
  <Grid DockPanel.Dock="Top">
    <Grid.Styles>
      <ContainerQuery Name="SearchBar" Query="max-width:480">
        <Style Selector="TextBlock.caption">
          <Setter Property="IsVisible" Value="False" />
        </Style>
      </ContainerQuery>
    </Grid.Styles>
    <Grid Container.Name="SearchBar" Container.Sizing="Width">
      ${searchButton.replaceAll('\n','\n      ')}
    </Grid>
  </Grid>
  <ListBox />
</DockPanel>`;
const classSearchBar = `<Grid SizeChanged="ResizeSearch">
  <Grid.Styles>
    <Style Selector="Grid.compact TextBlock.caption">
      <Setter Property="IsVisible" Value="False" />
    </Style>
  </Grid.Styles>
  ${searchButton.replaceAll('\n','\n  ')}
</Grid>`;
const resizeHandler = `// MainWindow.axaml.cs · using Avalonia.Controls
private void ResizeSearch(object? sender, SizeChangedEventArgs args)
{
    if (sender is Grid bar && args.WidthChanged)
    {
        bar.Classes.Set("compact", args.NewSize.Width <= 480);
    }
}`;
guides.push({
    id:'performance',group:7,
    title:'Производительность интерфейса|UI performance',
    desc:'При изменении ширины AppShell выбирает подходящее меню. Время этого перехода зависит и от того, сколько элементов Avalonia приходится заново подключать к стилям.|On resize, AppShell selects the matching menu. The cost also depends on how many controls Avalonia has to reconnect to styles.',
    behaviorTitle:'Откуда берётся пауза|Where the pause comes from',
    behavior:'Контейнер в Avalonia сообщает о смене размера. Правило `ContainerQuery` проверяет ширину или высоту этого контейнера и активирует стили. Место объявления правила определяет, в какой части дерева оно доступно. Имя контейнера указывает, чей размер отслеживается.|An Avalonia container reports size changes. A `ContainerQuery` checks its width or height and activates styles. Where you declare the rule determines its scope. The container name tells Avalonia which size to observe.~Профилирование SampleApp на Avalonia 12 показало, что при отсоединении элементов от визуального дерева снимается множество обработчиков `WidthChanged`. При удалении обработчиков среда .NET многократно копировала список делегатов. Страницы сохранялись, а временных выделений всё равно было много.|A trace of SampleApp on Avalonia 12 showed that detaching controls removed many `WidthChanged` event handlers. The .NET runtime repeatedly copied the delegate list during removal. Page instances survived, yet temporary allocations were high.',
    purpose:'Если правило меняет только шапку, ограничьте его деревом шапки. Для выбора вида меню достаточно `NavigationLayouts`. Второй набор тех же порогов в стилях усложнит диагностику.|If the rule affects only the header, scope it to that subtree. Use `NavigationLayouts` for menu selection. Duplicating the same breakpoints in styles makes troubleshooting harder.',
    exampleTitle:'Как сузить область действия правила|Narrowing the scope of a rule',
    scenario:'В широком окне рядом со значком поиска есть подпись. На телефоне нужен только значок. Сравните, где можно разместить правило, чтобы оно касалось только строки поиска.|In a wide window a search icon has a label. On a phone only the icon is needed. Compare where to place the rule so that only the search bar needs it.',
    sections:[
        ['Локальное правило в XAML|A local XAML rule','Вставьте этот фрагмент в окно приложения с подключённой `ShellTheme`, как в быстром старте. Иконка берёт цвет из ресурса `Shell.Text`. У внешнего Grid находятся стили, а вложенная панель SearchBar задаёт измеряемую ширину. Список остаётся за пределами области действия правила. Проверьте ширину по обе стороны от 480 DIP. Кнопка сохраняет доступное имя при скрытой подписи.|Place this fragment in an app window with `ShellTheme` enabled as in the quick start. The icon uses the `Shell.Text` brush. The outer grid owns the styles and the inner SearchBar panel provides the measured width. The list is outside the rule’s scope. Test on both sides of 480 DIP. The button keeps its accessible name when the label is hidden.',localSearchBar],
        ['Если у страницы много порогов|When a page has many breakpoints','Если в профиле всё ещё много подписок, обработайте `SizeChanged` на одном контейнере и переключайте класс. Следите за шириной области содержимого. Боковое меню и отступы могут оставить странице меньше места, чем ширина окна. Это альтернативный вариант предыдущего примера.|If profiling still shows many subscriptions, handle `SizeChanged` on a single container and toggle a class. Measure the content area. A sidebar and padding can leave the page narrower than the window. This is an alternative to the previous example.',[classSearchBar,resizeHandler]],
        ['Как сравнить два варианта|How to compare two versions','Соберите приложение в конфигурации Release и запустите его без отладчика. Сначала меняйте ширину внутри одной раскладки, затем пересеките порог в обе стороны. Проверьте фактическое значение `NavigationMenu`. Для переходов между разделами измеряйте первое открытие и повторные отдельно.|Build the app in Release mode and run it without a debugger. Resize within one layout first, then cross the breakpoint in both directions. Check the actual `NavigationMenu` value. Measure first visits separately from repeat visits.~В SampleApp для Windows x64 на .NET 11 медиана за 40 переходов между 1039 и 1040 DIP снизилась с 92,16 до 16,27 мс, а выделения UI-потока — с 285,1 до 1,12 МБ. Сравнивались версии a4a81a0 и 58d258b. В результат вошли также исправления повторного подключения меню в AppShell.|In the Windows x64 SampleApp on .NET 11, the median of 40 crossings between 1039 and 1040 DIP fell from 92.16 to 16.27 ms. UI-thread allocations fell from 285.1 to 1.12 MB. Revisions a4a81a0 and 58d258b also differ in how AppShell attaches menus.~Измеряли время до завершения раскладки и байты, выделенные за эту операцию. Для оценки вывода кадра и удерживаемой памяти нужны отдельные измерения. Числа относятся к этому примеру и этому окружению.|The measurements cover time through layout and bytes allocated during the operation. Frame presentation and retained memory require separate measurements. These numbers apply to this sample and environment.']
    ]
});
