'use strict';

const featureGroups = [
    ['panels','Меню и разделы|Menus and sections',[
        ['docs/layouts','15 видов меню и пороги ширины|15 menu types and breakpoints','NavigationLayouts NavigationLayout TabStripPlacement'],
        ['docs/sections','Разделы и группы|Sections and groups','ShellSection SectionGroup SelectSectionAsync'],
        ['handbook/section-tree','Дерево разделов|Section tree','NavigationNode'],
        ['handbook/rail','Раскрывающийся Rail|Expandable rail'],
        ['handbook/right-rail','Плавающее меню справа|Floating rail on the right'],
        ['handbook/secondary','Второе меню в шапке|Secondary header menu'],
        ['api/Controls.NavigationLabels','Подписи пунктов меню|Menu item labels'],
        ['handbook/lazy','Загрузка раздела при первом открытии|Load sections on first use'],
        ['handbook/fullscreen','Страницы без меню|Full-screen pages']
    ]],
    ['windows','Выдвижные панели|Drawers',[
        ['docs/drawers','Настройка Drawer в XAML|Drawer setup in XAML','DrawerLayout'],
        ['handbook/four-edges','Панели с четырёх сторон|Drawers on all four sides'],
        ['handbook/search','Поиск поверх содержимого|Search over the current page'],
        ['handbook/inspector','Смена стороны при сужении окна|Reposition drawers on resize'],
        ['handbook/content-shade','Область затемнения|Backdrop coverage','BackdropScope'],
        ['api/Controls.DrawerResizeIndicator','Ручка изменения размера|Resize handle visibility'],
        ['api/Controls.DrawerLayout','Размеры и режимы по ширине окна|Size and display rules by width'],
        ['handbook/motion','Анимации открытия и закрытия|Open and close transitions','KeyFrameTransition IPageTransition']
    ]],
    ['palette','Оформление|Styling',[
        ['docs/themes','Темы и шаблоны контролов|Themes and control templates'],
        ['docs/resources','Все ключи ресурсов|Resource key reference'],
        ['handbook/brand','Светлая и тёмная палитры|Light and dark palettes'],
        ['docs/menu-styles','Стили навигационного меню|Navigation menu styles'],
        ['docs/custom-menu','Своё меню через MenuTemplate|Custom menus with MenuTemplate'],
        ['handbook/more-menu','Текст, иконка и оформление кнопки «Ещё» в меню|More menu button text, icon and theme','NavigationLayout.OverflowButtonContent'],
        ['handbook/menu-history','Смена шаблона без потери истории|Keep history across menu changes'],
        ['docs/surface-styles','Стили форм, панелей и тостов|Form, sheet and toast styles','ToastTemplate DialogTemplate BottomSheetTemplate']
    ]],
    ['layers','Стек страниц|Page stack',[
        ['docs/navigation','Открытие и замена страниц|Push and replace pages','PushAsync ReplaceAsync INavigator'],
        ['api/Navigation.Pages.ShellPageTransitions','Анимации перехода и возврата|Forward and back transitions'],
        ['handbook/section-stacks','Отдельная история каждого раздела|Independent section histories'],
        ['handbook/return-origin','Возврат к экземпляру страницы|Pop to a specific page instance','PopToAsync'],
        ['handbook/checkout','Замена стека за один переход|Replace a stack in one transition','ReplaceStackAsync'],
        ['handbook/forward','Переход вперёд после Back|Reopen a page with Forward','GoForwardAsync'],
        ['handbook/forward-branch','Сброс ветки Forward|When forward history is cleared'],
        ['handbook/signup','Общее состояние шагов мастера|Shared state across wizard steps','ShellPageGroup'],
        ['handbook/skip-step','Пропуск необязательного шага|Skip an optional step']
    ]],
    ['shield','Back и защита данных|Back and leave guards',[
        ['docs/back','Порядок обработки Back|Back handling order','назад GoBackAsync'],
        ['handbook/selection','Команда Back активной страницы|Active page Back command','назад BackCommand'],
        ['handbook/section-return','Возврат в предыдущий раздел|Return to the previous section'],
        ['handbook/guard','Подтверждение ухода из редактора|Confirm leaving an editor','CanLeaveCommand'],
        ['handbook/leave-check','Асинхронная проверка перед уходом|Async leave checks','CanLeaveAsync'],
        ['handbook/hidden-guard','Проверка скрытых страниц|Leave guards on hidden pages'],
        ['handbook/autosave-back','Ожидание автосохранения|Wait for autosave on Back'],
        ['handbook/selection-rollback','Отмена выбора при запрете перехода|Undo selection after a blocked move']
    ]],
    ['blocks','Вложенная навигация|Nested navigation',[
        ['docs/regions','Регионы со своими стеками|Regions with their own stacks','NavigationRegion'],
        ['docs/panes','Список и детали на узком и широком экране|Adaptive list and detail','NavigationPane'],
        ['handbook/split','Две панели через SplitView|Two panes with SplitView'],
        ['handbook/mail','Открытие в соседней области|Open in an adjacent region'],
        ['handbook/two-regions','Два документа рядом|Side-by-side documents'],
        ['handbook/back-region','Back в активной области|Back in the active region'],
        ['handbook/latest-selection','Отмена устаревшего перехода|Cancel a superseded navigation'],
        ['api/Navigation.DeepLinks.RegionDeepLinks','Deep Links внутри региона|Deep Links within a region']
    ]],
    ['flow','Запросы и события|Requests and events',[
        ['docs/options','Правила повторного открытия|Repeat navigation policies','PageOptions DuplicatePolicy'],
        ['handbook/double','Защита от двойного нажатия|Handle double taps'],
        ['handbook/reuse-item','Возврат к уже открытой странице|Reuse an open page'],
        ['handbook/account-keys','Ключи повторного использования|Page reuse keys'],
        ['handbook/join-result','Один результат для двух вызовов|Share a pending result'],
        ['handbook/queue-retry','Лимит очереди переходов|Navigation queue limits','QueueFull'],
        ['docs/events','Типизированные события навигации|Typed navigation events','INavigationEvents'],
        ['handbook/telemetry','Фоновые обработчики событий|Background event handlers'],
        ['handbook/after-navigation','Ошибка после перехода|Recover after a navigation error']
    ]],
    ['link','Deep Links',[
        ['docs/links','Открытие страницы по URI|Open a page by URI','DeepLinkAttribute'],
        ['handbook/form-link','Открытие формы по ссылке|Open a form from a link'],
        ['docs/binding','Типизированные параметры и URI|Typed parameters and URI creation','DeepLinkParameter'],
        ['handbook/share-uri','Генерация ссылки по шаблону|Generate a link from a template','CreateUri'],
        ['handbook/nested-url','Составные пути в URI|Multi-segment URI paths'],
        ['handbook/multi-filter','Несколько фильтров в одной ссылке|Multiple filters in one link'],
        ['handbook/link-preview','Проверка ссылки до перехода|Preview a match before navigation'],
        ['docs/dispatch','Доступ, ошибки и результат|Access checks, errors and results'],
        ['handbook/redirect-loop','Защита от циклов перенаправления|Redirect loop protection'],
        ['handbook/cold-link','Запуск приложения по ссылке|Cold start from a link']
    ]],
    ['stack','Окна и восстановление|Windows and restoration',[
        ['docs/windows','Независимые сессии окон|Independent window sessions','OpenShellWindowAsync'],
        ['handbook/reports','Настройки по типу окна|Options per window type'],
        ['handbook/document-window','Документ в отдельном окне|Open a document in a new window'],
        ['handbook/editor-handoff','Передача документа другому окну|Move a document to another window'],
        ['handbook/window-drafts','Проверка черновиков при закрытии|Check drafts before closing'],
        ['docs/state','Снимок навигации и формат данных|Navigation snapshots and codecs','CaptureAsync RestoreAsync IRestorable IStateCodec'],
        ['handbook/restore-stacks','Восстановление разделов и регионов|Restore sections and regions'],
        ['handbook/restore','Сохранение состояния страницы|Save page state'],
        ['handbook/state-mismatch','Снимки старых версий|Handle older snapshots']
    ]],
    ['life','Жизненный цикл|Lifecycle',[
        ['docs/lifecycle','Состояния страницы|Page lifecycle states','ShellLifecycle LifecycleOperation'],
        ['docs/policies','Условия запуска операций|Operation run policies'],
        ['handbook/first-load','Загрузка при первом показе|Load on first appearance'],
        ['docs/restarts','Перезапуск по ключу и отмена|Keyed restarts and cancellation'],
        ['handbook/debounce','Поиск с задержкой ввода|Debounced search'],
        ['handbook/selection-refresh','Перезапуск при изменении свойства|Restart on property changes','RestartOn'],
        ['handbook/retry-request','Повтор операции после ошибки|Retry a failed operation','RetryCommand'],
        ['handbook/three-operations','Несколько операций во ViewModel|Multiple operations per ViewModel'],
        ['handbook/pause-modal','Пауза под модальной формой|Pause behind a modal'],
        ['handbook/window-focus','Пауза в неактивном окне|Pause in an inactive window']
    ]],
    ['docs','Диалоги и формы|Dialogs and forms',[
        ['docs/dialogs','Параметры и результат формы|Form input and result','OverlayResult OverlayContext'],
        ['handbook/confirm','Встроенное подтверждение|Built-in confirmation'],
        ['handbook/nested-chain','Вложенные формы|Nested forms'],
        ['handbook/parent-visible','Видимость родительской формы|Parent form visibility','ParentModalVisibility ShowChildAsync'],
        ['docs/dismissal','Способы и условия закрытия|Dismissal triggers and guards','CanDismissAsync DismissOn'],
        ['handbook/busy-dialog','Запрет закрытия во время записи|Prevent dismissal while saving'],
        ['handbook/shortcut','Свои сочетания клавиш|Custom keyboard shortcuts','DismissGestures'],
        ['handbook/modal-queue','Очередь диалогов и BottomSheet|Dialog and bottom sheet queue'],
        ['handbook/cancel-wait','Отмена ожидающей формы|Cancel a queued form']
    ]],
    ['phone','BottomSheet и Popup|Bottom sheets and popups',[
        ['docs/sheets','Размер и прокрутка BottomSheet|Bottom sheet sizing and scrolling'],
        ['handbook/sheet-stops','Несколько высот панели|Multiple sheet heights','BottomSheetDetents'],
        ['handbook/sheet-width','Максимальная ширина на планшете|Maximum width on tablets','MaxBottomSheetWidth BottomSheetHorizontalAlignment'],
        ['handbook/grip','Ручка для перетаскивания|Custom drag handle'],
        ['handbook/adaptive-address','Смена BottomSheet на диалог|Switch between sheet and dialog','ModalPresentation Adaptive'],
        ['docs/popups','Привязка Popup к элементу|Anchor a popup to a control','PopupAnchorId'],
        ['handbook/row-popup','Редактирование у строки списка|Edit next to a list item'],
        ['handbook/popup-swap','Замена открытого Popup|Replace an open popup'],
        ['handbook/lost-anchor','Смена формы при потере якоря|Fallback when an anchor disappears','AnchoredAdaptive']
    ]],
    ['bell','Уведомления|Toasts',[
        ['docs/toasts','Время показа и размер стека|Duration and stack size','тосты DefaultToastDuration'],
        ['handbook/progress','Обновление прогресса по ключу|Update progress by key','ToastKey UpdateAsync'],
        ['handbook/undo-delete','Действие из уведомления|Toast actions'],
        ['handbook/toast-input','Ответ прямо из тоста|Inline replies'],
        ['handbook/toast-priority','Приоритет и вытеснение|Priority and preemption'],
        ['handbook/policy','Фильтрация в фоне|Background filtering','ToastStackPolicy IToastPlanPolicy'],
        ['handbook/toast-hover','Пауза при наведении|Pause on hover'],
        ['handbook/position','Положение стека на экране|Position the toast stack','ShowAtAsync'],
        ['handbook/toast-owners','Тосты страницы и окна|Page and window ownership'],
        ['handbook/policy-duration','Время показа по политике|Duration per policy'],
        ['handbook/toast-overload','Заполнение очереди|Queue overflow'],
        ['api/Overlays.Toasts.ToastSwipeDirection','Смахивание тоста|Swipe to dismiss']
    ]],
    ['brackets','ViewModel и генератор|ViewModels and generation',[
        ['docs/generator','Генерация адресов страниц и форм|Generated page and form targets','AppShellPages AppShellPage'],
        ['handbook/view','Связь ViewModel и View без DI|Map ViewModels to views without DI','PushViewModelAsync AppShellView'],
        ['docs/toolkit','CommunityToolkit.Mvvm','RelayCommand ObservableProperty'],
        ['docs/results','Типизированный результат страницы|Typed page results','PushForResultAsync ShellPageResult PageContext CompleteAsync'],
        ['handbook/typed-range','Составной результат выбора|Return a structured selection'],
        ['handbook/child-draft','Результат дочерней формы|Child form results'],
        ['docs/aot','Native AOT и диагностика|Native AOT and diagnostics'],
        ['handbook/owner-dialog','Отмена при закрытии владельца|Cancel when the owner closes']
    ]],
    ['cube','Сервисы и зависимости|Services and dependencies',[
        ['docs/shell','Оболочка и сессия|Shell and session'],
        ['handbook/minimal','Запуск без контейнера DI|Start without a DI container'],
        ['docs/di','Внедрение зависимостей|Dependency injection'],
        ['handbook/page-scope','Своя область действия DI для каждой страницы|DI scope per page','MapWithPageScope'],
        ['handbook/scope','Время жизни операций страницы|Page-bound operation lifetimes','GetCurrentPageScopeAsync'],
        ['docs/overlays','Хост и сервисы оверлеев|Overlay host and services'],
        ['handbook/service','Передача сервисов в форму|Inject services into forms'],
        ['handbook/form-constructor','Конструктор для DI и дизайнера|Constructors for DI and preview'],
        ['docs/performance','Производительность интерфейса|UI performance','ContainerQuery']
    ]]
];
