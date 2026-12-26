'use strict';

// Each case gives the button, the sequence shown after a click and the expected outcome.
const walkthroughs = [
    {
        id: "signup",
        exampleTitle: "Возврат к черновику или новая регистрация|Return to the draft or start a new registration",
        verify: "Начните вторую регистрацию и убедитесь, что поле имени пусто.|Start another signup and check that the name field is empty.",
        context: "Внедрите ShellGroupState<SignupDraft> в обе ViewModel. Вторая команда должна использовать тот же Group.|Inject ShellGroupState<SignupDraft> into both ViewModels. Reuse the same Group in the second command.",
        guide: "di",
        icon: "stack",
        title: "Собрать мастер регистрации с общим состоянием|Share state across registration steps",
        scenario: "Пользователь уже ввёл имя и на следующем экране заполняет адрес. Он возвращается исправить опечатку. Имя должно остаться в поле, но при регистрации другого человека форма должна открыться пустой.|A user enters a name, moves on to the address and returns to fix a typo. Keep the name for this signup but start the next person with an empty form.",
        desc: "ShellPageGroup объединяет шаги одной регистрации. Для следующей регистрации нужна новая группа.|ShellPageGroup groups steps of one signup. Start the next signup with a fresh group.",
        purpose: "Оба шага читают и изменяют один черновик SignupDraft в своей группе.|Both steps read and update the same SignupDraft within their group.",
        steps: "Зарегистрируйте модель черновика как состояние группы. Сохраните options в сценарии и открывайте следующий шаг только по команде пользователя.|Register a draft as group state. Retain options in the workflow and open the next step only on user action.",
        troubleshooting: "Проверьте, что оба шага получают один экземпляр SignupDraft, а не создают его в конструкторе.|Check that both steps receive the same SignupDraft instead of constructing it.",
        code: ["services.AddAppShell(shell => shell.AddGroupState<SignupDraft>());","var options = new PageOptions { Group = new ShellPageGroup() };\nawait nav.PushViewModelAsync<NameViewModel>(options, ct);\n// Next command\nawait nav.PushViewModelAsync<AddressViewModel>(options, ct);","public NameViewModel(ShellGroupState<SignupDraft> state)\n{\n    Draft = state.Value;\n}"],
        cases: [["Вернуться к имени|Back to name",["Address","Name","Ana"],"Имя остаётся в черновике текущей группы.|The current group retains the name."],["Начать заново|Start over",["New group","Name","∅"],"Новая группа получает чистый черновик.|A new group gets an empty draft."]]
    },
    {
        id: "skip-step",
        exampleTitle: "Путь к проверке для электронного и бумажного билета|Steps to review for digital and paper tickets",
        verify: "Пройдите оформление в обе стороны и проверьте отсутствие адреса у электронного билета.|Walk the digital flow both ways and check that shipping never appears.",
        context: "digital определяет способ доставки на момент нажатия «Продолжить».|digital represents the delivery method when Continue is pressed.",
        guide: "navigation",
        icon: "route",
        title: "Пропустить необязательный шаг|Skip an optional step",
        scenario: "Курьеру нужен адрес для доставки бумажного билета. Для электронного он не нужен. Если покупатель выбрал электронный билет, переход от заказа к проверке и обратно должен обходить ввод адреса.|A printed ticket needs a shipping address. An electronic one does not. When a customer chooses digital delivery, skip shipping both on the way to review and on the way back.",
        desc: "Если для электронного билета сразу открыть страницу проверки через PushAsync, ввод адреса не попадёт в стек.|For a digital ticket, call PushAsync with the review page directly. The shipping page never enters the stack.",
        purpose: "Со страницы проверки Back вернёт покупателя к заказу электронного билета или к вводу адреса для бумажного.|From review, Back returns to the order for digital tickets and to the shipping address for printed tickets.",
        steps: "В команде продолжения выберите ViewModel по способу получения. Для обеих ViewModel задайте DataTemplate.|Choose the ViewModel in the continue command based on delivery type. Supply a DataTemplate for each.",
        troubleshooting: "Не открывайте адрес с последующим автоматическим переходом. Он останется в стеке.|Avoid automatically pushing past shipping. That keeps it in the stack.",
        code: ["object next = digital ? new ReviewViewModel() : new ShippingViewModel();\nawait nav.PushAsync(new ShellPageRequest(next), ct);"],
        cases: [["Электронный|Digital",["Ticket","Review","Back → Ticket"],"Кнопка Back возвращает с проверки к заказу, минуя ввод адреса.|Back from review shows the ticket."],["Бумажный|Paper",["Ticket","Shipping","Review"],"Курьерская доставка добавляет адрес в историю.|Courier delivery adds shipping to history."]]
    },
    {
        id: "return-origin",
        exampleTitle: "Куда ведут «Завершить» и «Назад»?|Where do Finish and Back take you?",
        verify: "Задайте разные фильтры в A и B. После сравнения должны сохраниться фильтры B.|Apply different filters to A and B. Expect B’s filters after comparison.",
        context: "Вызывайте PopToAsync, когда покупатель нажмёт «Завершить сравнение». PushAsync завершается сразу после открытия страницы.|Call PopToAsync when the shopper selects “Finish comparison.” PushAsync completes when the page opens.",
        guide: "navigation",
        icon: "stack",
        title: "Вернуться к конкретному экземпляру страницы|Return to an exact page instance",
        scenario: "Покупатель дважды открывал каталог с разными фильтрами и из второго списка ушёл сравнивать товары. По кнопке «Завершить сравнение» ему нужен именно второй список, даже если внутри сравнения он открыл ещё несколько экранов.|A shopper opened two differently filtered catalogs and started comparing products from the second. Finish comparison should return to that exact list even after several more pages.",
        desc: "GetCurrentPageScopeAsync фиксирует экземпляр до перехода. PopToAsync снимает всё над ним.|GetCurrentPageScopeAsync identifies the current instance before navigation. PopToAsync removes pages above it.",
        purpose: "Оба каталога имеют один тип. Сохраните ссылку на второй каталог (B), чтобы вернуться к нему с теми же фильтрами.|Both catalogs use the same page type. A reference to B takes the shopper back to the second set of filters.",
        steps: "Сохраните origin в координаторе сравнения. Передайте его тому же навигатору при завершении.|Store origin in the comparison workflow. Give it to the same navigator on completion.",
        troubleshooting: "Если исходная страница уже удалена, обработайте результат перехода и предложите открыть каталог заново.|If the origin was removed, inspect the outcome and offer to reopen the catalog.",
        code: ["var origin = await nav.GetCurrentPageScopeAsync(ct);\nif (origin is null) return;\nawait nav.PushAsync(new ShellPageRequest(compare), ct);\n// Finish command\nvar result = await nav.PopToAsync(origin, ct);"],
        cases: [["Завершить|Finish",["A","B","Compare → B"],"Фильтры каталога B сохраняются.|Catalog B retains its filters."],["Обычный Back|Regular Back",["B","Compare","Details → Compare"],"Back закрывает страницу деталей и возвращает к сравнению. До каталога B нужен ещё один шаг.|Back closes the details page and returns to the comparison. Press Back again to reach catalog B."]]
    },
    {
        id: "reuse-item",
        exampleTitle: "Повторное открытие того же склада и выбор другого|Reopening the same warehouse or choosing another",
        verify: "Поменяйте количество и повторите сканирование. Проверьте, что значение сохранилось.|Change quantity, scan again and verify the value survives.",
        context: "Если карточка зависит от склада, передавайте склад и в ViewModel. Ключ управляет только поиском страницы.|If warehouse affects the data, supply it to the ViewModel too. The key controls lookup only.",
        guide: "options",
        icon: "layers",
        title: "Вернуться к открытой карточке склада|Reuse an open warehouse record",
        scenario: "Кладовщик меняет количество товара и открывает историю движений. При повторном сканировании того же штрихкода он ожидает увидеть свои правки. Для другого склада карточка с таким же номером должна открыться отдельно.|A warehouse worker edits a quantity and opens the activity log. Scanning the barcode again should bring back those edits. The same product number at another warehouse needs a separate record.",
        desc: "ReuseExisting ищет в стеке страницу по ключу. Учитывайте склад, если номера товаров повторяются.|ReuseExisting looks up a page by key in the stack. Include warehouse identity when product numbers repeat.",
        purpose: "Если ключ совпал, кладовщик вернётся к открытой карточке и увидит введённое количество.|A matching key brings the worker back to the open record with the edited quantity.",
        steps: "При первом и каждом повторном открытии составляйте ключ из идентификаторов склада и товара. Сгенерированная цель Product принимает productId.|Build the key from the warehouse and product IDs on every scan, including the first. The generated Product target takes productId.",
        troubleshooting: "Убедитесь, что ключ сравнивается по значению. Случайный Guid исключает совпадения.|Check value equality. A random Guid defeats reuse.",
        code: ["var options = PageOptions.ReuseExisting((warehouseId, productId));\nawait nav.PushAsync(AppShellPages.Product, productId, options, ct);"],
        cases: [["Тот же склад|Same warehouse",["A/42","Log","A/42"],"Повторный запрос возвращает существующую карточку.|The request returns to the existing record."],["Другой склад|Other warehouse",["A/42","B/42"],"Ключи различны, открывается другая карточка.|Different keys open distinct records."]]
    },
    {
        id: "join-result",
        exampleTitle: "Второй запрос во время открытия страницы и после него|A second request during and after page opening",
        verify: "Проверьте, что при двух одновременных запросах страница создаётся один раз и обе команды получают одного исполнителя.|Run both requests together. Check that the app creates the picker once and both commands receive the same assignee.",
        context: "Для воспроизводимой проверки задержите открытие первой страницы до поступления второго запроса.|For a reproducible check, hold the first page opening until the second call arrives.",
        guide: "options",
        icon: "layers",
        title: "Вернуть один результат двум ожидающим командам|Share a result between two callers",
        scenario: "Две команды одновременно запрашивают исполнителя заявки. Покажем список один раз и вернём выбранного исполнителя обеим командам.|Two commands need an assignee for the same request at the same time. Open the picker once and return the selected assignee to both commands.",
        desc: "С JoinDuplicates вторая команда присоединяется к первому запросу и получает тот же результат. С Ignore она не получит выбранного исполнителя.|With JoinDuplicates, the second command joins the first request and receives the same result. With Ignore, only the first command gets the selection.",
        purpose: "Обе команды ждут именно выбора, а не только окончания перехода.|Both commands await the selection itself rather than just navigation.",
        steps: "Передайте одинаковые ключи двум перекрывающимся вызовам PushForResultAsync. Дождитесь обоих результатов.|Pass matching keys to overlapping PushForResultAsync calls. Await both responses.",
        troubleshooting: "Проверьте, что второй вызов произошёл до завершения ожидающего запроса и использует ту же цель.|Check that the second call overlaps the pending request and uses the same target.",
        code: ["var options = PageOptions.JoinDuplicates((typeof(PickerViewModel), teamId));\nvar first = nav.PushForResultAsync(AppShellPages.Picker, teamId, options, ct);\nvar second = nav.PushForResultAsync(AppShellPages.Picker, teamId, options, ct);\nvar results = await Task.WhenAll(first, second);"],
        cases: [["Одновременно|Overlapping",["A + B","Picker","A = B"],"Оба ожидающих получают общий выбор при совпадении активных запросов.|Matching pending requests share the selection."],["После открытия|After opening",["A","Page ready","B"],"Join действует, пока идёт открытие. Уже открытая страница не объединяет новые запросы.|Join only applies during opening. An already open page does not coalesce new requests."]]
    },
    {
        id: "leave-check",
        exampleTitle: "Когда сервер разрешает выход и когда блокирует его|When the server allows or blocks navigation",
        verify: "Задержите сервис на секунду. До ответа текущий экран не должен меняться.|Delay the service for a second. The current page should stay until it responds.",
        context: "CanLeaveCommand передаёт параметр команды в метод DecideAsync. Обработайте недоступность сервера по правилам приложения.|CanLeaveCommand forwards its parameter to DecideAsync. Apply your own server outage policy.",
        guide: "back",
        icon: "shield",
        title: "Дождаться серверной проверки перед уходом|Wait for server approval before leaving",
        scenario: "Сотрудник заканчивает смену. Только сервер знает, остались ли незакрытые операции. Пока идёт проверка, экран смены должен оставаться видимым. При отказе человек сможет закончить работу и попробовать снова.|A worker is ending a shift. Only the server knows whether anything is outstanding. Keep the shift screen open during the check and let the worker resolve any blockers before retrying.",
        desc: "CanLeaveCommand получает PageLeaveRequest. DecideAsync связывает решение с асинхронной проверкой.|CanLeaveCommand receives a PageLeaveRequest. DecideAsync connects the decision to an asynchronous check.",
        purpose: "Если сервер вернул false, экран смены останется открытым и сотрудник сможет завершить операции.|If the server returns false, the shift page stays open so the worker can finish any outstanding tasks.",
        steps: "Привяжите команду к странице. Метод DecideAsync ниже используйте как обработчик команды. Сервис возвращает Task<bool>.|Bind the command on the page. Use the method below as its handler. The service returns Task<bool>.",
        troubleshooting: "Вызовите DecideAsync у исходного запроса и передайте ему функцию проверки. Повторно вызывать Back из обработчика не нужно.|Use DecideAsync to resolve the original request with the server’s answer. Calling Back in the handler would start another request.",
        code: ["<ContentPage shell:AppShell.CanLeaveCommand=\"{Binding CanLeaveCommand}\" />","public Task DecideAsync(PageLeaveRequest request) =>\n    request.DecideAsync(token => shifts.CanLeaveAsync(shiftId, token));"],
        cases: [["Разрешено|Allowed",["Back","true","Exit"],"После подтверждения переход продолжается.|Approval lets navigation continue."],["Есть операции|Pending work",["Back","false","Shift"],"Страница остаётся открытой.|The page stays open."]]
    },
    {
        id: "section-stacks",
        exampleTitle: "Что открывается при возврате в почту и в настройки?|What reopens in Inbox and Settings?",
        verify: "Повторно выберите настройки и проверьте, что Back из профиля ведёт к настройкам.|Revisit settings and check that Back from profile reveals settings.",
        context: "В примере оба раздела уже существуют, а profile — подготовленное содержимое страницы.|Both sections already exist and profile is prepared page content.",
        guide: "sections",
        icon: "layers",
        title: "Сохранить две независимые истории|Keep two independent histories",
        scenario: "Оператор читает письмо и переходит к настройкам профиля. Ему нужно вернуться к письму, а позже продолжить настройку с того же экрана. Сохраним историю в каждом разделе независимо.|An operator leaves an email to adjust a profile. They want to resume the message and later return to the same settings screen. Keep independent navigation histories.",
        desc: "У каждого раздела свой стек. Выбор раздела сам по себе не добавляет страницу в текущий стек.|Each section owns a stack. Selecting another section does not push a page onto the current one.",
        purpose: "В почте наверху стека остаётся письмо, а в настройках — профиль.|The message stays at the top of the Inbox stack and the profile stays at the top of the Settings stack.",
        steps: "Объявите inbox и settings в оболочке. Из открытого письма выберите настройки, откройте профиль и вернитесь к почте.|Declare inbox and settings in the shell. From a message select settings, open a profile and return to mail.",
        troubleshooting: "Проверьте, что при отказе выбрать настройки команда не открывает профиль в почте.|Verify that a rejected settings switch never pushes the profile into Inbox.",
        code: ["var selected = await session.Navigation.SelectSectionAsync(\n    new ShellSectionId(\"settings\"), ct);\nif (selected != NavigationResult.Completed) return;\n\nawait session.Navigation.PushAsync(new ShellPageRequest(profile), ct);\n// Return command\nawait session.Navigation.SelectSectionAsync(new ShellSectionId(\"inbox\"), ct);"],
        cases: [["Почта|Inbox",["Inbox","Message"],"При возврате снова видно письмо.|Selecting Inbox reveals the message."],["Настройки|Settings",["Settings","Profile"],"Повторный выбор настроек показывает профиль.|Selecting Settings again shows the profile."]]
    },
    {
        id: "typed-range",
        exampleTitle: "Допустимый диапазон дат и ошибка в датах|A valid date range and a start date after the end date",
        verify: "Укажите дату окончания раньше начала и убедитесь, что форма показывает ошибку. Исправьте даты, подтвердите выбор и проверьте часовой пояс в результате.|Enter an end date before the start date and check for a validation error. Correct the dates, confirm and check the time zone in the result.",
        context: "Первый фрагмент задаёт контракт. Второй выполняется на странице выбора, последний — в вызывающей ViewModel.|The first snippet defines the contract. The picker executes the second and the caller executes the last.",
        guide: "results",
        icon: "check",
        title: "Получить диапазон дат и часовой пояс|Return a date range and time zone",
        scenario: "Для отчёта нужны дата начала, дата окончания и часовой пояс. Если сразу записывать каждую правку в отчёт, при отмене часть изменений останется. Проверим даты и часовой пояс и вернём их вместе после подтверждения.|A report needs start and end dates plus a time zone. If each edit updates the report immediately, canceling can leave some changes in place. Validate the dates and time zone, then return all three values together when the user confirms.",
        desc: "Один record объединяет поля. Страница отдаёт его через PageContext только при подтверждении.|A single record groups the fields. PageContext returns it only on confirmation.",
        purpose: "Если отчёту понадобится ещё один параметр, добавьте его в Period.|If the report needs another parameter, add it to Period.",
        steps: "Зарегистрируйте Range с входом int и результатом Period. Передайте идентификатор отчёта, а в ViewModel страницы вызовите CompleteAsync.|Register Range with int input and Period output. Pass the report ID and call CompleteAsync in the page ViewModel.",
        troubleshooting: "Проверьте порядок дат до CompleteAsync. Библиотека не проверяет бизнес-правила периода.|Validate date order before CompleteAsync. The library cannot infer period rules.",
        code: ["public sealed record Period(DateOnly Start, DateOnly End, string Zone);","// PageContext<int, Period> context\nif (end < start || string.IsNullOrWhiteSpace(zone))\n{\n    ShowValidationError();\n    return;\n}\nawait context.CompleteAsync(new Period(start, end, zone));","var answer = await nav.PushForResultAsync(AppShellPages.Range, reportId, ct);\nif (answer is ShellPageResult<Period>.Completed ok)\n{\n    SelectedPeriod = ok.Value;\n}"],
        cases: [["Применить|Apply",["Range","Completed","Period"],"Три поля обновляются вместе.|All three fields update together."],["Неверный диапазон|Invalid range",["Start > End","Validation","Editor"],"Если дата окончания раньше даты начала, редактор остаётся открытым.|The picker stays open until the dates are valid."]]
    },
    {
        id: "four-menus",
        exampleTitle: "Как меняется меню в узком и широком окне?|Menu changes in narrow and wide windows",
        verify: "Проверьте 479, 480, 759, 760, 1079 и 1080 DIP в обоих направлениях.|Test 479, 480, 759, 760, 1079 and 1080 DIP in both directions.",
        context: "Правила задаются на одной оболочке. Ширину боковых вариантов задайте с учётом длины подписей.|Use one shell. Size side menus for the length of their labels.",
        guide: "layouts",
        icon: "panels",
        title: "Переключать меню между четырьмя режимами по ширине|Switch between four menu layouts as the shell resizes",
        scenario: "Окно редактора может занимать весь монитор или узкую колонку. Одного порога мало. В самой узкой области оставим кнопку меню, затем покажем нижнюю панель, полосу значков и при достаточной ширине — разделы с подписями.|An editor can fill a monitor or occupy a narrow column. Start with a menu button, then use a bottom bar, an icon rail and a labeled sidebar as more space becomes available.",
        desc: "Из подходящих правил выбирается наибольший MinWidth. Измеряется доступная ширина оболочки в DIP.|The highest matching MinWidth wins. The shell measures available width in DIP.",
        purpose: "Меню реагирует и на изменение ширины колонки при неизменном размере окна.|The menu adapts even when only its column changes width.",
        steps: "Начните с Drawer без порога. Добавьте три границы в NavigationLayouts. Проверяйте каждую границу с обеих сторон.|Start with a threshold-free Drawer. Add three breakpoints to NavigationLayouts and test both sides of each.",
        troubleshooting: "Проверьте ширину самой оболочки внутри колонок и отключите принудительный выбор меню.|Measure the shell inside its column and clear any pinned menu selection.",
        code: ["<shell:AppShell.NavigationLayouts>\n  <shell:NavigationLayout Menu=\"Drawer\" Placement=\"Left\" />\n  <shell:NavigationLayout MinWidth=\"480\" Menu=\"Bar\" Placement=\"Bottom\" />\n  <shell:NavigationLayout MinWidth=\"760\" Menu=\"Rail\" Placement=\"Left\" Width=\"72\" />\n  <shell:NavigationLayout MinWidth=\"1080\" Menu=\"Sidebar\" Placement=\"Left\" Width=\"220\" />\n</shell:AppShell.NavigationLayouts>"],
        cases: [["Узкая область|Narrow host",["479","Drawer","480 → Bar"],"При ширине 480 DIP боковое меню сменяется нижней панелью.|At 480 DIP destinations move to the bottom."],["Широкая область|Wide host",["760 → Rail","1079 → Rail","1080 → Sidebar"],"При ширине 1080 DIP вместо узкой полосы значков появляется боковое меню с подписями.|At 1080 DIP the icon rail gives way to a sidebar with labels."]]
    },
    {
        id: "right-rail",
        exampleTitle: "Правая панель в свёрнутом и развёрнутом виде|The right rail with and without labels",
        verify: "Сравните ширину страницы до раскрытия и после. В Overlay она не меняется.|Compare page width before and after expansion. Overlay preserves it.",
        context: "Вложите NavigationLayout в AppShell.NavigationLayouts. Оставьте место для узкой полосы и её полей.|Place NavigationLayout inside AppShell.NavigationLayouts. Allow room for the narrow rail and margins.",
        guide: "layouts",
        icon: "panels",
        title: "Разместить плавающий Rail справа|Float a rail on the right",
        scenario: "Слева в конструкторе уже расположена палитра инструментов. Для навигации по проекту остаётся правый край. Сместим туда полосу значков и раскроем подписи поверх страницы, чтобы не сдвигать рабочую область.|A design tool already has a palette on the left. The right edge is free for project navigation. Place the icons there and reveal labels over the page to keep the canvas still.",
        desc: "Placement задаёт край оболочки. IsFloating включает плавающее оформление. ExpansionMode определяет, сдвинется ли страница при раскрытии панели.|Placement sets the edge. IsFloating gives the rail a floating appearance. ExpansionMode determines whether expanding the rail shifts the page.",
        purpose: "В режиме Overlay подписи появляются поверх страницы, а её ширина остаётся прежней.|With Overlay, labels appear over the page and the page keeps its width.",
        steps: "Вставьте правило в NavigationLayouts. Задайте компактную и раскрытую ширину, затем включите кнопку.|Insert the rule in NavigationLayouts. Set both widths and enable the toggle.",
        troubleshooting: "Плавающее оформление само по себе не отключает резервирование места под узкий Rail.|Floating styling alone does not remove the compact rail’s reserved space.",
        code: ["<shell:NavigationLayout Menu=\"Rail\" Placement=\"Right\"\n    IsFloating=\"True\" Margin=\"12\" CornerRadius=\"24\"\n    Width=\"72\" ExpandedWidth=\"240\" ShowExpandButton=\"True\"\n    ExpansionMode=\"Overlay\" />"],
        cases: [["Свернуть|Collapse",["Right","Rail","72 DIP"],"Остаётся компактная полоса с отступом от края.|A compact rail remains inset from the edge."],["Раскрыть|Expand",["Right","Overlay","240 DIP"],"Подписи раскрываются поверх страницы.|Labels expand over the page."]]
    },
    {
        id: "inspector",
        exampleTitle: "Где открываются свойства на телефоне и планшете?|Where do properties open on phones and tablets?",
        verify: "Перейдите с 899 на 900 DIP и проверьте, что выбранная деталь сохранилась.|Resize from 899 to 900 DIP and check the same part stays selected.",
        context: "В широком режиме используется исходное положение Right. В узком правило заменяет его на Bottom.|The wide layout uses the original Right edge. The narrow rule overrides it with Bottom.",
        guide: "drawers",
        icon: "panels",
        title: "Перенести инспектор свойств вниз на телефоне|Move an inspector to the bottom on phones",
        scenario: "Инженер выбирает деталь на чертеже. На планшете её свойства помещаются справа, а на телефоне такая колонка почти не оставит места для самого чертежа. Перенесём свойства вниз и сохраним выбранную деталь.|An engineer selects a part on a drawing. A tablet fits its properties alongside it, but a phone would leave almost no room for the drawing. Move the inspector below and retain the selection.",
        desc: "Drawer.Layouts задаёт, где появится инспектор и как он разместится относительно чертежа. В режиме Split инспектор занимает часть рабочей области, а в режиме Overlay открывается поверх чертежа.|Drawer.Layouts controls where the inspector opens and how much room the drawing gets. Split reserves space for the inspector. Overlay shows it over the drawing.",
        purpose: "В обоих режимах одна и та же привязка IsOpen управляет видимостью инспектора.|The same IsOpen binding controls the inspector’s visibility in both layouts.",
        steps: "Создайте Inspector один раз. Свяжите IsOpen с ViewModel и проверьте, что при смене ширины остаётся выбран тот же объект.|Create Inspector once. Bind IsOpen and check that resizing keeps the same object selected.",
        troubleshooting: "Если панель осталась снизу, задайте Placement=\"Right\" явно в широком правиле.|If the pane stays below, explicitly set Placement=\"Right\" on the wide rule.",
        code: ["<shell:AppShell.Drawers>\n  <DrawerPage x:DataType=\"vm:WorkspaceViewModel\"\n    DrawerPlacement=\"Right\" DrawerLength=\"288\"\n              IsOpen=\"{Binding InspectorOpen, Mode=TwoWay}\">\n    <shell:Drawer.Layouts>\n      <shell:DrawerLayout Placement=\"Bottom\" Length=\"240\"\n                          LayoutBehavior=\"Overlay\" MaxWidth=\"480\" />\n      <shell:DrawerLayout MinWidth=\"900\" LayoutBehavior=\"Split\"\n                          IsResizable=\"True\" ResizeIndicator=\"Auto\" />\n    </shell:Drawer.Layouts>\n    <DrawerPage.Drawer>\n      <views:Inspector />\n    </DrawerPage.Drawer>\n  </DrawerPage>\n</shell:AppShell.Drawers>"],
        cases: [["Телефон|Phone",["420","Bottom","Overlay"],"Панель появляется снизу и не сжимает чертёж.|The sheet covers the bottom without shrinking the drawing."],["Планшет|Tablet",["960","Right","Split"],"Свойства занимают отдельную колонку справа.|Properties occupy a separate right column."]]
    },
    {
        id: "four-edges",
        exampleTitle: "Поиск сверху и заметки снизу|Search at the top and notes at the bottom",
        verify: "Закройте каждую панель жестом и проверьте соответствующий флаг ViewModel.|Dismiss each drawer by gesture and inspect the corresponding ViewModel flag.",
        context: "Свойства Shortcuts, Search, Properties и Notes содержат ViewModel панелей.|Shortcuts, Search, Properties and Notes hold the drawer ViewModels.",
        guide: "drawers",
        icon: "panels",
        title: "Распределить инструменты по четырём сторонам|Assign tools to all four edges",
        scenario: "Диспетчеру нужны поиск, ярлыки, свойства объекта и заметки. Если постоянно показывать все инструменты, таблица перестанет помещаться. Разнесём панели по краям и дадим каждой свою кнопку.|A dispatcher needs search, shortcuts, properties and notes. Showing all four would crowd out the table. Give each tool its own edge and button.",
        desc: "Каждая DrawerPage владеет своим содержимым и флагом IsOpen. Если привязать все панели к одному флагу, команда открытия поиска изменит IsOpen и у остальных панелей.|Each DrawerPage owns its content and IsOpen state. If all drawers share a flag, opening Search changes IsOpen on the other drawers too.",
        purpose: "Команды могут открывать разные инструменты без подмены общего содержимого.|Commands open different tools without replacing shared content.",
        steps: "Объявите панели в Drawers. Команды панели инструментов должны изменять только соответствующее свойство ViewModel.|Declare the drawers together. Have each toolbar command change only its corresponding ViewModel property.",
        troubleshooting: "Задайте DataTemplate для ViewModel содержимого и проверьте обратную запись IsOpen при закрытии.|Provide content ViewModel templates and check IsOpen updates on close.",
        code: ["<shell:AppShell.Drawers>\n  <DrawerPage DrawerPlacement=\"Left\" IsOpen=\"{Binding ShortcutsOpen, Mode=TwoWay}\" Drawer=\"{Binding Shortcuts}\" />\n  <DrawerPage DrawerPlacement=\"Top\" IsOpen=\"{Binding SearchOpen, Mode=TwoWay}\" Drawer=\"{Binding Search}\" />\n  <DrawerPage DrawerPlacement=\"Right\" IsOpen=\"{Binding PropertiesOpen, Mode=TwoWay}\" Drawer=\"{Binding Properties}\" />\n  <DrawerPage DrawerPlacement=\"Bottom\" IsOpen=\"{Binding NotesOpen, Mode=TwoWay}\" Drawer=\"{Binding Notes}\" />\n</shell:AppShell.Drawers>"],
        cases: [["Найти|Find",["SearchOpen","Top","Search"],"Поле поиска появляется над рабочей областью.|Search appears above the workspace."],["Сделать запись|Take notes",["NotesOpen","Bottom","Notes"],"Внизу доступен отдельный редактор.|A separate editor appears at the bottom."]]
    },
    {
        id: "content-shade",
        exampleTitle: "Затемнение содержимого или всей оболочки|Dimming the content or the entire shell",
        verify: "Сравните яркость индикатора при открытом поиске в обоих режимах.|Compare indicator brightness with search open in both modes.",
        context: "Фрагмент помещается в AppShell.Drawers. Для сравнения меняйте только BackdropScope.|Insert this in AppShell.Drawers. Change only BackdropScope for comparison.",
        guide: "drawers",
        icon: "layers",
        title: "Оставить шапку без затемнения|Keep the header undimmed",
        scenario: "Пока диспетчер ищет рейс, ему важно видеть, есть ли связь с сервером. Затемним таблицу за поиском, а индикатор в шапке оставим таким же ярким.|While searching for a flight, a dispatcher needs to see whether the server is online. Dim the table behind search and keep the header indicator bright.",
        desc: "BackdropScope задаёт границы затемнения независимо от размера выдвижной панели.|BackdropScope controls the dimmed area independently of the drawer’s dimensions.",
        steps: "Поместите индикатор в Header оболочки. Откройте панель в режиме Overlay с Drawer.BackdropScope=\"Content\". Затем поменяйте Drawer.BackdropScope на Shell и сравните яркость индикатора.|Place the indicator in the shell header. Open the drawer in Overlay mode with BackdropScope=\"Content\". Then set BackdropScope to Shell and compare the indicator’s brightness.",
        troubleshooting: "Проверьте переопределение BackdropScope в активном DrawerLayout. Цвет фона не определяет доступность ввода.|Check BackdropScope overrides on the current DrawerLayout. Background color does not define input handling.",
        code: ["<DrawerPage DrawerPlacement=\"Top\" DrawerLayoutBehavior=\"Overlay\"\n    shell:Drawer.BackdropScope=\"Content\" DrawerLength=\"180\"\n    IsOpen=\"{Binding SearchOpen, Mode=TwoWay}\">\n  <DrawerPage.Drawer><TextBox PlaceholderText=\"Search\" /></DrawerPage.Drawer>\n</DrawerPage>"],
        cases: [["Content|Content",["Header","Content ↓","Footer"],"Затемняется только область содержимого.|Only the content area dims."],["Shell|Shell",["Header ↓","Content ↓","Footer ↓"],"Для полного затемнения замените Content на Shell.|Replace Content with Shell to dim the entire shell."]]
    },
    {
        id: "more-menu",
        exampleTitle: "Выбор раздела напрямую и через «Ещё»|Selecting a section directly or through More",
        verify: "Выберите девятый раздел через «Ещё» и расширьте окно, пока не станут видны все девять разделов. Девятый должен остаться выделенным.|Choose the ninth section from More. Widen the window until all nine sections are visible and check that the ninth is still highlighted.",
        context: "В Window.Resources объявите шаблон с иконкой и подписью и тему для Button. В AppShell.NavigationLayouts подключите их к нужной раскладке.|Define the icon and label template and the Button theme in Window.Resources. Reference them from the desired entry in AppShell.NavigationLayouts.",
        guide: "layouts",
        icon: "panels",
        title: "Сохранить «Ещё» в собственном меню|Keep More in a custom menu",
        scenario: "В мобильном приложении девять разделов. После изменения оформления меню часть пунктов перестала помещаться. Спрячем лишние в «Ещё», сохранив собственный вид кнопок и выделение выбранного раздела.|A custom phone menu no longer fits all nine sections. Move excess items into More while keeping the button styling and the current selection.",
        desc: "В горизонтальном меню AppShell измеряет кнопку «Ещё» вместе с пунктами. Чем шире подпись, тем меньше разделов может остаться на панели. При выборе скрытого раздела кнопка получает класс active-section.|AppShell measures More alongside the horizontal menu items. A wider caption can leave room for fewer sections. When a hidden section is selected, More gets the active-section class.",
        purpose: "Для штатной панели достаточно свойств NavigationLayout. Блок MenuTemplate в примере нужен только для собственной рамки.|The NavigationLayout properties are sufficient for the built-in bar. The example uses MenuTemplate only to add a custom border.",
        steps: "OverflowButtonContentTemplate получает локализованную подпись из AppShell.NavigationOverflowLabel. Для своего текста задайте OverflowButtonContent. Внутри MenuTemplate оставьте один NavigationItemsPresenter. Если на нём задана тема кнопки, она имеет приоритет над OverflowButtonTheme раскладки.|OverflowButtonContentTemplate receives the localized AppShell.NavigationOverflowLabel. For custom text, set OverflowButtonContent. Keep a single NavigationItemsPresenter inside MenuTemplate. Its button theme takes priority over the layout’s OverflowButtonTheme.",
        troubleshooting: "Проверьте, что внешний ScrollViewer не даёт меню неограниченную ширину.|Make sure an outer ScrollViewer is not offering unlimited width.",
        code: ["<DataTemplate x:Key=\"MoreCaption\" x:DataType=\"x:String\">\n  <StackPanel Spacing=\"4\" HorizontalAlignment=\"Center\">\n    <PathIcon Width=\"18\" Height=\"18\" Data=\"M0,0 H7 V7 H0 Z M11,0 H18 V7 H11 Z M0,11 H7 V18 H0 Z M11,11 H18 V18 H11 Z\" />\n    <TextBlock Text=\"{Binding}\" HorizontalAlignment=\"Center\" />\n  </StackPanel>\n</DataTemplate>\n\n<ControlTheme x:Key=\"MoreButton\" TargetType=\"Button\"\n              BasedOn=\"{StaticResource {x:Type Button}}\">\n  <Setter Property=\"MinHeight\" Value=\"48\" />\n  <Setter Property=\"CornerRadius\" Value=\"16\" />\n</ControlTheme>","<shell:NavigationLayout Menu=\"Bar\" Placement=\"Bottom\"\n    OverflowButtonContentTemplate=\"{StaticResource MoreCaption}\"\n    OverflowButtonTheme=\"{StaticResource MoreButton}\">\n  <shell:NavigationLayout.MenuTemplate>\n    <DataTemplate x:DataType=\"shell:AppShell\">\n      <Border CornerRadius=\"24\" Padding=\"6\">\n        <shell:NavigationItemsPresenter Spacing=\"4\" Distribution=\"SpaceAround\" />\n      </Border>\n    </DataTemplate>\n  </shell:NavigationLayout.MenuTemplate>\n</shell:NavigationLayout>"],
        demo: moreMenuDemo
    },
    {
        id: "section-tree",
        exampleTitle: "Переход к Sales по дереву и по идентификатору|Opening Sales through the tree or by ID",
        verify: "Раскройте обе ветки и сравните ручной и программный переход в Sales.|Expand both levels and compare manual and programmatic selection of Sales.",
        context: "Группы объявлены в ресурсах родительского UserControl, а ShellSection помещён внутрь оболочки.|Groups live in the parent UserControl resources and the ShellSection lives inside the shell.",
        guide: "sections",
        icon: "layers",
        title: "Сгруппировать разделы в дерево|Group sections into a tree",
        scenario: "В длинном меню отчёты разных отделов перемешаны. В меню путь к отчёту выглядит так: Office → Reports → Sales. Прямая ссылка сразу открывает Sales.|Reports from several departments share a long menu. Users can follow Office → Reports → Sales in the menu or open Sales directly from a link.",
        desc: "Parent связывает группы, Group присоединяет конечный раздел к ветке. У раздела остаётся собственный Id.|Parent connects groups. Group attaches a destination to a branch. The destination keeps its own ID.",
        purpose: "Структуру меню можно менять без переименования конечных разделов.|The menu hierarchy can change without renaming destinations.",
        steps: "Объявите родителя до дочерней группы. Назначьте группу разделу Sales и выберите Tree в боковой раскладке.|Declare the parent before the child. Assign Sales to the child and choose Tree in the side layout.",
        troubleshooting: "Проверьте область видимости StaticResource и уникальность идентификаторов разделов.|Check StaticResource scope and unique section IDs.",
        code: ["<UserControl.Resources>\n  <sections:SectionGroup x:Key=\"Office\" Header=\"Office\" />\n  <sections:SectionGroup x:Key=\"Reports\" Header=\"Reports\"\n                         Parent=\"{StaticResource Office}\" />\n</UserControl.Resources>\n<shell:AppShell IsAdaptive=\"False\" NavigationMenu=\"Tree\" TabStripPlacement=\"Left\">\n  <sections:ShellSection Id=\"sales\" Header=\"Sales\"\n                         Group=\"{StaticResource Reports}\">\n    <ContentPage />\n  </sections:ShellSection>\n</shell:AppShell>"],
        cases: [["Раскрыть|Expand",["Office","Reports","Sales"],"Раскрытие группы показывает вложенные пункты, а текущий раздел остаётся открытым.|Expanding a group shows its children and keeps the current section open."],["Перейти по Id|Select by ID",["sales","Sales"],"Для перехода используйте Id листа, а не заголовок родителя.|Use the leaf ID to navigate instead of a parent label."]]
    },
    {
        id: "two-regions",
        exampleTitle: "Переходы в левой и правой колонках|Navigation in the left and right columns",
        verify: "Откройте оба вложения. Закройте правое и проверьте, что левое осталось открытым.|Open both attachments. Close the right one and verify the left stays open.",
        context: "Оба региона должны получить хосты до открытия версий. Объекты oldVersion и newVersion задаёт приложение.|Attach both hosts before opening versions. The app supplies oldVersion and newVersion.",
        guide: "regions",
        icon: "panels",
        title: "Сравнить две версии документа рядом|Compare two document versions side by side",
        scenario: "Юрист сравнивает две редакции договора. В каждой версии к основному тексту приложены свои документы. Когда юрист открывает другое приложение к договору в правой колонке, в левой должен оставаться тот же фрагмент.|A reviewer compares two contract versions, each with its own attachments. When the reviewer opens another attachment on the right, the document on the left should stay at the same position.",
        desc: "Два NavigationRegion дают независимые стеки внутри одной страницы. Каждый NavigationPage подключается к своему региону.|Two NavigationRegion instances provide independent stacks on one page. Bind each NavigationPage to its own region.",
        steps: "Объявите регионы на ViewModel сравнения. Поместите хосты в разные колонки и адресуйте переход нужному региону.|Declare regions on the comparison ViewModel. Put hosts in separate columns and address each operation to its region.",
        troubleshooting: "Не привязывайте один экземпляр региона к обоим хостам. Для восстановления задайте разные RestorationKey.|Avoid sharing one region across both hosts. Use distinct RestorationKey values for restoration.",
        code: ["public NavigationRegion Before { get; } = new();\npublic NavigationRegion After { get; } = new();","<Grid ColumnDefinitions=\"*,*\">\n  <NavigationPage shell:AppShell.Region=\"{Binding Before}\" />\n  <NavigationPage Grid.Column=\"1\" shell:AppShell.Region=\"{Binding After}\" />\n</Grid>","await Before.ReplaceStackAsync(new ShellPageRequest(oldVersion), ct);\nawait After.ReplaceStackAsync(new ShellPageRequest(newVersion), ct);"],
        cases: [["Слева|Left",["Before","v1","A"],"Во второй колонке остаётся v2.|The second column retains v2."],["Справа|Right",["After","v2","B"],"В первой колонке остаётся v1.|The first column retains v1."]]
    },
    {
        id: "busy-dialog",
        exampleTitle: "Как работает Escape во время записи и после неё?|What does Escape do during and after a save?",
        verify: "Во время записи нажмите Escape и вызовите ошибку записи. Повторный Escape должен работать.|Press Escape while saving and simulate failure. Escape should work again.",
        context: "Проверка видит изменения свойства IsSaving после создания формы.|The guard reads changes to IsSaving after form creation.",
        guide: "dismissal",
        icon: "shield",
        title: "Запретить закрытие во время записи|Prevent dismissal during a save",
        scenario: "Сотрудник отправил заявку и нажал Escape до ответа сервера. Если форма исчезнет, он не поймёт, прошла ли запись. Временно запретим закрытие пользователем и вернём эту возможность после ответа.|A clerk presses Escape before the server acknowledges submission. Losing the dialog leaves the outcome unclear. Block user dismissal during the save and allow it again afterward.",
        desc: "CanDismissAsync проверяет попытки пользователя закрыть форму. Программное завершение и закрытие владельца обходят проверку.|CanDismissAsync checks user dismissal attempts. Explicit completion and owner teardown bypass it.",
        purpose: "Если IsSaving равен true, пользователь не сможет закрыть форму клавишей Escape.|While IsSaving is true, pressing Escape leaves the form open.",
        steps: "В конструкторе ViewModel формы назначьте проверку один раз. Читайте текущее IsSaving внутри делегата и сбрасывайте флаг в finally.|Install the guard once in the form ViewModel constructor. Read the current IsSaving inside the delegate and reset it in finally.",
        troubleshooting: "Не назначайте проверку после показа. Для тостов Dismissal недоступен.|Do not install the guard after presentation. Toasts expose no dismissal guard.",
        code: ["if (context.Dismissal is { } guard)\n{\n    guard.CanDismissAsync = _ => ValueTask.FromResult(!IsSaving);\n}"],
        cases: [["Запись|Saving",["Escape","false","Dialog"],"Пока идёт запись, Escape не закрывает форму.|Escape cannot close the dialog while saving is in progress."],["Готово|Idle",["Escape","true","Closed"],"Если Escape разрешён, форма закрывается.|The dialog closes if Escape is enabled."]]
    },
    {
        id: "discard-dialog",
        exampleTitle: "Продолжить ввод или закрыть форму без сохранения?|Keep editing or discard the changes?",
        verify: "Закройте чистую форму, затем изменённую. Только вторая требует подтверждения.|Close clean and dirty forms. Only the latter should prompt.",
        context: "При IsDirty равном false короткое замыкание пропускает обращение к ConfirmAsync.|When IsDirty is false, short-circuit evaluation skips ConfirmAsync.",
        guide: "dismissal",
        icon: "shield",
        title: "Запросить подтверждение перед закрытием формы с правками|Confirm discarding form changes",
        scenario: "В окне доставки покупатель исправил адрес и случайно нажал за пределами формы. Дадим ему выбор между продолжением ввода и выходом без сохранения. Если адрес не менялся, закроем окно сразу.|A customer corrects an address and taps outside the form. Offer to keep editing or discard the changes. Close immediately if nothing changed.",
        desc: "Запрос закрытия умеет показать подтверждение поверх текущей формы. Чистая форма не требует вопроса.|A dismissal request can present a confirmation above its form. An unchanged form needs no prompt.",
        purpose: "При чтении без правок лишний вопрос не появляется.|Read-only visits avoid an unnecessary prompt.",
        steps: "В фабрике содержимого свяжите проверку с IsDirty. Вызывайте ConfirmAsync у самого запроса, чтобы не ждать места за текущим диалогом.|In the content factory check IsDirty. Call ConfirmAsync on the request itself to avoid waiting behind the current modal.",
        troubleshooting: "Кнопка, напрямую вызывающая Complete, не проходит эту проверку. Согласуйте с ней отдельную команду отмены.|A button calling Complete bypasses the guard. Coordinate your own cancel command accordingly.",
        code: ["if (context.Dismissal is { } guard)\n{\n    guard.CanDismissAsync = async request =>\n        !IsDirty || await request.ConfirmAsync(\"Discard changes?\");\n}"],
        cases: [["Продолжить|Keep editing",["Dirty","Confirm → false","Editor"],"Форма остаётся открытой со всеми правками.|The draft remains editable."],["Отбросить|Discard",["Dirty","Confirm → true","Closed"],"После подтверждения форма закрывается без сохранения правок.|Once you confirm, the form closes and discards the edits."]]
    },
    {
        id: "nested-chain",
        exampleTitle: "Создание поставщика и возврат без создания|Creating a supplier or going back without saving",
        verify: "Отмените создание поставщика. Проверьте список и данные исходной заявки.|Cancel supplier creation. Inspect the directory and original request.",
        context: "Первый вызов находится в заявке, второй — в справочнике. Используйте контексты соответствующих ViewModel.|The request owns the first call and the directory owns the second. Use their respective ViewModel contexts.",
        guide: "dialogs",
        icon: "layers",
        title: "Пройти три уровня форм|Navigate three modal levels",
        scenario: "При оформлении заявки сотрудник не нашёл поставщика в справочнике. Он должен создать поставщика, вернуться к списку и только потом подтвердить выбор для заявки. Отмена создания не должна закрывать весь процесс.|A supplier is missing from the directory opened by a request form. Let the operator create one, return to the list and then confirm the selection. Canceling creation should leave the directory open.",
        desc: "Каждый уровень открывает следующий через собственный контекст. Результат возвращается непосредственному родителю.|Each level opens the next through its own context. Results return to the immediate parent.",
        purpose: "Справочник выделяет нового поставщика. В заявку он попадёт после подтверждения.|The directory selects the new supplier. The operator then confirms the choice for the request.",
        steps: "Зарегистрируйте Directory и Supplier как цели с результатом int. В справочнике после создания выберите запись, а подтвердите её отдельным действием.|Register Directory and Supplier with int results. Select a newly created supplier in the directory and confirm it separately.",
        troubleshooting: "Не передавайте контекст заявки редактору в обход справочника. Дочернюю форму открывает верхний уровень.|Do not skip the directory by using the request context. The topmost level opens its child.",
        code: ["var selected = await requestContext.ShowChildAsync(\n    AppShellOverlays.Directory, companyId, ModalPresentation.Dialog, ct);","var created = await directoryContext.ShowChildAsync(\n    AppShellOverlays.Supplier, companyId, ModalPresentation.Dialog, ct);\nif (created is OverlayResult<int>.Completed saved)\n{\n    SelectedId = saved.Value;\n}"],
        cases: [["Создать|Create",["Request","Directory","Supplier → Directory"],"После сохранения ещё можно выбрать другую запись.|Saving still allows a different selection."],["Назад|Back",["Supplier","Directory","Request"],"Закрывайте уровни от верхнего к нижнему.|Close levels from the top down."]]
    },
    {
        id: "gesture-set",
        exampleTitle: "Как Ctrl+W действует на панель и диалог?|What does Ctrl+W do in a sheet and a dialog?",
        verify: "Повторите оба сочетания в диалоге и панели. Отдельно проверьте Escape.|Try both gestures in a dialog and sheet. Test Escape separately.",
        context: "В списке DismissOn перечислены только разрешённые действия. Добавьте Escape, если он также нужен.|DismissOn lists only permitted actions. Include Escape if needed.",
        guide: "dismissal",
        icon: "keyboard",
        title: "Назначить два сочетания для закрытия панелей|Bind two shortcuts for sheet dismissal",
        scenario: "Один и тот же экран используют на ноутбуках и терминалах с разными клавиатурами. Нижнюю панель нужно закрывать двумя привычными сочетаниями, не меняя правила обычных диалогов.|Laptops and terminals use different keyboard conventions. Support both shortcuts for the sheet without changing how regular dialogs close.",
        desc: "Флаг Shortcut разрешает сочетания, а DismissGestures задаёт их список. Back задаётся отдельно.|Shortcut enables gestures while DismissGestures lists them. Back is controlled separately.",
        purpose: "Для отдельных форм обработчики клавиатуры не нужны.|Individual forms need no keyboard handlers for these shortcuts.",
        steps: "Настройте BottomSheet отдельно от обычных диалогов. Оставьте Back для сенсорной навигации.|Configure bottom sheets separately from dialogs. Keep Back for touch navigation.",
        troubleshooting: "Проверьте конфликт с командами окна и перехват сочетания полем ввода.|Check for conflicting window shortcuts and input controls consuming the gesture.",
        code: ["<shell:AppShell.Dialogs>\n  <modals:ModalOptions DismissOn=\"Back, Escape\" />\n</shell:AppShell.Dialogs>\n<shell:AppShell.BottomSheets>\n  <modals:ModalOptions DismissOn=\"Shortcut, Back\">\n    <modals:ModalOptions.DismissGestures>\n      <KeyGesture>Ctrl+W</KeyGesture>\n      <KeyGesture>Ctrl+Shift+F</KeyGesture>\n    </modals:ModalOptions.DismissGestures>\n  </modals:ModalOptions>\n</shell:AppShell.BottomSheets>"],
        cases: [["Ctrl+W|Ctrl+W",["Ctrl+W","Shortcut","Close"],"Ctrl+W запрашивает закрытие нижней панели.|Ctrl+W requests dismissal of the bottom sheet."],["Диалог|Dialog",["Dialog","Ctrl+W","Dialog"],"Комбинация назначена только нижним панелям. Для диалога используйте Escape.|The shortcut belongs only to sheets. Use Escape in a dialog."]]
    },
    {
        id: "sheet-stops",
        exampleTitle: "Как меняется высота панели при движении ручки вверх и вниз?|Dragging the handle up and down",
        verify: "На средней высоте прокрутите тело формы. Высота должна сохраниться.|Scroll the sheet body at the middle stop. Height should stay fixed.",
        context: "Привяжите StopsViewModel к представлению через DataTemplate. ViewModel принимает OverlayContext<RouteInfo, int> и возвращает идентификатор остановки.|Map StopsViewModel to its view using a DataTemplate. It accepts OverlayContext<RouteInfo, int> and returns a stop ID.",
        guide: "sheets",
        icon: "panels",
        title: "Переключать три высоты BottomSheet|Offer three sheet heights",
        scenario: "На карте достаточно увидеть адрес, чтобы сверить точку. Для просмотра остановок нужно больше места, а для всего маршрута — почти весь экран. Дадим одной панели три высоты и сохраним выбор при перетаскивании.|A map needs little space for an address, more for stops and most of the screen for directions. Offer three heights in one sheet and keep the current selection while dragging.",
        desc: "BottomSheetDetents задаёт доли доступной высоты. Пользователь меняет положение панели без повторного открытия.|BottomSheetDetents specifies fractions of available height. The user moves the sheet without reopening it.",
        purpose: "При изменении высоты панели список сохраняет своё состояние.|The list keeps its state when the sheet height changes.",
        steps: "Задайте возрастающие позиции и передайте их при показе. Включите ручку панели и задайте в хосте HandleOnly, чтобы при прокрутке списка панель оставалась на месте.|Pass increasing stops when showing the sheet. Enable the handle and set HandleOnly on the host so scrolling the list leaves the sheet in place.",
        troubleshooting: "Если тело двигает панель, проверьте BottomSheetScrollMode и наличие прокручиваемого содержимого.|If the body moves the sheet, check BottomSheetScrollMode and scrollable content.",
        code: ["var stops = new BottomSheetDetents([0.25, 0.55, 0.9]);\nvar result = await session.BottomSheets.ShowAsync<RouteInfo, int>(\n    route, context => new StopsViewModel(context), stops, ct);"],
        cases: [["Поднять|Raise",["25%","55%","90%"],"На высоте 55 % виден список остановок, на 90 % — почти весь маршрут.|At 55% height the sheet shows the stops. At 90% it shows nearly the whole route."],["Опустить|Lower",["90%","55%","25%"],"При высоте 25 % снова виден адрес. Выбранная остановка сохраняется.|At 25% height the sheet shows the address again and keeps the selected stop."]]
    },
    {
        id: "sheet-width",
        exampleTitle: "Ширина панели при 420 и 1200 DIP|Sheet width in 420 DIP and 1200 DIP windows",
        verify: "Сравните боковые поля на 1200 DIP и проверьте отсутствие обрезки на 420 DIP.|Compare side margins at 1200 DIP and check clipping at 420 DIP.",
        context: "Сохраните действующую привязку Session и содержимое хоста вместо комментария.|Retain the existing Session binding and put your existing shell in place of the comment.",
        guide: "sheets",
        icon: "panels",
        title: "Ограничить ширину формы на планшете|Cap sheet width on tablets",
        scenario: "На телефоне фильтры удобно растянуть от края до края. На планшете из-за этого кнопки оказываются слишком далеко друг от друга. Ограничим ширину панели и выровняем её по центру.|Edge-to-edge filters fit a phone. On a tablet the buttons end up too far apart. Cap the sheet width and center it.",
        desc: "MaxBottomSheetWidth ограничивает ширину панели. Горизонтальное выравнивание определяет её положение, когда окно шире панели.|MaxBottomSheetWidth limits the sheet width. Horizontal alignment determines where the sheet sits when the window is wider.",
        purpose: "Ограничение действует на все панели хоста без копирования стиля в каждую форму.|The cap covers sheets in the host without repeating styles.",
        steps: "Настройте существующий хост окна. Оставьте внутренней форме возможность сужаться.|Configure the existing window host. Let the inner form shrink.",
        troubleshooting: "Проверьте MinWidth полей и убедитесь, что меняете хост сессии, в которой открыта форма.|Check field MinWidth and target the host belonging to the presenting session.",
        code: ["<hosting:AppShellOverlayHost Session=\"{Binding Session}\"\n    MaxBottomSheetWidth=\"640\" BottomSheetHorizontalAlignment=\"Center\">\n  <!-- AppShell -->\n</hosting:AppShellOverlayHost>"],
        cases: [["420 DIP|420 DIP",["420","≤ 420 DIP"],"При ширине окна 420 DIP панель занимает не более 420 DIP. Ограничение в 640 DIP задаёт только максимум.|On a 420 DIP host the sheet fits within 420 DIP. The 640 DIP setting is an upper limit."],["1200 DIP|1200 DIP",["1200","Center","≤ 640 DIP"],"Свободное место распределяется по сторонам.|Remaining space is shared on both sides."]]
    },
    {
        id: "row-popup",
        exampleTitle: "Что происходит с якорем при сортировке и удалении строки?|What happens to the anchor when rows are sorted or a row is removed?",
        verify: "После сортировки откройте соседние строки и сравните идентификаторы.|Edit adjacent rows after sorting and compare IDs.",
        context: "В шаблоне строки DataContext указывает на ViewModel товара. Price — зарегистрированная цель редактора.|The row template binds to the product ViewModel. Price is the registered editor target.",
        guide: "popups",
        icon: "layers",
        title: "Открыть редактор у конкретной строки|Anchor an editor to a specific row",
        scenario: "Сотрудник отсортировал таблицу и нажал цену нужного товара. После сортировки номер строки уже другой. Откроем редактор рядом с нажатой кнопкой и передадим в него идентификатор именно этого товара.|A clerk sorts a table and taps a price. The row number has changed. Open the editor beside the tapped button and pass that product’s ID.",
        desc: "PopupAnchorId связывает кнопку с вызовом Popups. После сортировки идентификатор строки остаётся прежним.|PopupAnchorId links the button to Popups. The row ID stays the same after sorting.",
        purpose: "Перестановка строк не меняет связь кнопки с товаром.|Reordering keeps the button tied to its product.",
        steps: "Объявите Anchor в ViewModel строки и привяжите его внутри шаблона. Передайте тот же Anchor в команду редактирования.|Expose Anchor on the row ViewModel and bind it in the template. Pass that same Anchor to the edit command.",
        troubleshooting: "Для двух строк одного товара используйте идентификатор строки заказа вместо ProductId.|For duplicate products use the order line ID instead of ProductId.",
        code: ["public PopupAnchorId Anchor => new($\"price-{ProductId}\");","<Button Content=\"Edit\" hosting:AppShellOverlayHost.PopupAnchor=\"{Binding Anchor}\"\n        Command=\"{Binding EditCommand}\" />","var reply = await session.Popups.ShowAsync(\n    Anchor, AppShellOverlays.Price, ProductId, ct);"],
        cases: [["Сортировка|Sort",["Row 3","Sort","price-42"],"Товар сохранил ключ независимо от позиции.|The product keeps its key regardless of position."],["Удаление|Remove",["price-42","Unload","AnchorUnavailable"],"Если кнопка исчезла, не применяйте правки к соседу.|If the button disappears, never apply edits to a neighbor."]]
    },
    {
        id: "lost-anchor",
        exampleTitle: "Где открыта форма до и после исчезновения кнопки?|Where does the form appear before and after the button disappears?",
        verify: "Введите текст и уберите кнопку без изменения ширины. Убедитесь, что в нижней панели остался введённый текст.|Enter text and remove the button without resizing. Check that the sheet still shows the text you entered.",
        context: "Задайте DataTemplate для FilterViewModel. Anchors.Filter — общий PopupAnchorId кнопки и формы.|Provide a DataTemplate for FilterViewModel. Anchors.Filter is the PopupAnchorId shared by button and form.",
        guide: "popups",
        icon: "panels",
        title: "Продолжить ввод после исчезновения якоря|Continue editing after anchor loss",
        scenario: "Пользователь редактирует фильтр, когда окно сужается. Кнопка уходит в скрытое меню, и всплывающей форме больше не к чему привязаться. Продолжим ввод в нижней панели, сохранив набранное.|A window shrinks while a filter is being edited. The button moves into an overflow menu, leaving the popup without an anchor. Continue editing in a sheet without losing the text.",
        desc: "AnchoredAdaptive позволяет выбрать нижнюю панель при узком хосте и при исчезновении якоря.|AnchoredAdaptive allows a sheet in narrow hosts and when the anchor disappears.",
        purpose: "Редактор остаётся доступен при перестройке панели команд.|The editor remains accessible when the toolbar changes.",
        steps: "Зарегистрируйте Anchors.Filter на кнопке и откройте форму через Modals. Проверьте потерю якоря отдельно от изменения ширины.|Bind Anchors.Filter to the button and open through Modals. Test anchor loss independently from resizing.",
        troubleshooting: "При прямом вызове Popups переход не настроен. Проверьте FallbackOnAnchorLoss.|A direct Popups call lacks this fallback. Check FallbackOnAnchorLoss.",
        code: ["var display = new ModalPresentation.AnchoredAdaptive(\n    Anchors.Filter, 720, ModalPlacement.BottomSheet,\n    FallbackOnAnchorLoss: true);\nvar answer = await session.Modals.ShowAsync<Filters, Filters>(\n    filters, ctx => new FilterViewModel(ctx), display, ct);"],
        cases: [["Кнопка видна|Visible",["900 DIP","Anchor","Popup"],"На широком экране форма рядом с кнопкой.|On a wide host the form appears beside the button."],["Кнопка убрана|Removed",["900 DIP","Anchor lost","BottomSheet"],"После исчезновения кнопки фильтр открывается в нижней панели даже при ширине 900 DIP. Введённые значения сохраняются.|When the button disappears, the filter moves to a bottom sheet even at 900 DIP. Your entries stay intact."]]
    },
    {
        id: "job-keys",
        exampleTitle: "Какое из двух уведомлений получит обновление?|Which of the two notifications gets the update?",
        verify: "Закройте A и обновите B. Уведомление A не должно появиться заново.|Close A and update B. A should not reappear.",
        context: "Task.WhenAll здесь ждёт закрытия обоих уведомлений. Не используйте его как сигнал завершения экспорта.|Task.WhenAll here awaits both dismissals. It does not signal export completion.",
        guide: "toasts",
        icon: "bell",
        title: "Обновлять два экспорта независимо|Update two exports independently",
        scenario: "Менеджер запустил выгрузку продаж, а следом выгрузку остатков. Если обе задачи пишут в последнее уведомление, прогресс скачет между двумя отчётами. Каждой выгрузке нужна своя строка, даже когда у файлов одинаковые имена.|A manager starts exporting sales, then stock. If both jobs update the latest notice, progress jumps between them. Give each run its own notification even when filenames match.",
        desc: "ToastKey указывает, какое уведомление обновить для этого запуска.|ToastKey identifies which notification to update for a given run.",
        purpose: "Не нужно перебирать видимые тосты и сравнивать текст заголовков.|No need to scan visible notifications or compare titles.",
        steps: "Для каждого запуска создайте свой ключ. Сохраните обе задачи закрытия. Пока оба уведомления открыты, обновляйте каждое по его ключу.|Create a key for each run. Keep both dismissal tasks. While both notifications are open, update each one by its key.",
        troubleshooting: "Не используйте общий ключ для всех запусков одного отчёта.|Avoid sharing one key across runs of the same report.",
        code: ["var a = new ToastKey($\"export-{firstId}\");\nvar b = new ToastKey($\"export-{secondId}\");\nvar first = nav.Toasts.ShowAsync(a, \"Sales\", TimeSpan.FromMinutes(2), ct);\nvar second = nav.Toasts.ShowAsync(b, \"Stock\", TimeSpan.FromMinutes(2), ct);\nawait nav.Toasts.UpdateAsync(b, \"Stock\", progress: 0.7, cancellationToken: ct);\nawait Task.WhenAll(first, second);"],
        cases: [["Первый|First",["A","Sales","—"],"Первый отчёт не получил обновления.|The first report receives no update."],["Второй|Second",["B","Stock","70%"],"Обновлён только складской отчёт.|Only inventory changes."]]
    },
    {
        id: "undo-delete",
        exampleTitle: "Отмена удаления и истечение срока ожидания|Undoing the deletion or letting the timer expire",
        verify: "Удалите две записи и восстановите вторую. Первую проверьте в корзине.|Delete two records and undo the second. Check the first remains in trash.",
        context: "Объект trash отвечает за обратимое удаление. Повторное восстановление одного id должно быть безопасным.|The trash service owns reversible deletion. Restoring one ID twice should be safe.",
        guide: "toasts",
        icon: "bell",
        title: "Отменить удаление из тоста|Undo deletion from a toast",
        scenario: "Пользователь случайно отправил запись в корзину. Возвращать её через отдельный раздел долго. Предложим отмену прямо в уведомлении на восемь секунд и свяжем действие с конкретной удалённой записью.|A record was trashed by mistake. Instead of making the user navigate to Trash, offer an eight-second undo action linked to that specific deletion.",
        desc: "Интерактивный тост возвращает bool. Восстановление по идентификатору выполняет приложение.|An interactive toast returns bool. The app restores by ID.",
        purpose: "Если пользователь пропустит уведомление, он сможет восстановить запись из корзины.|Users who miss the notification can still restore the record from Trash.",
        steps: "Зарегистрируйте Undo с входом id и результатом bool. Кнопка вызывает context.Complete(true).|Register Undo with the ID as input and bool as output. The button calls context.Complete(true).",
        troubleshooting: "Оставьте отдельный доступ к корзине на случай отказа показа.|Keep the trash accessible if presentation fails.",
        code: ["await trash.MoveAsync(id, ct);\nvar reply = await session.Toasts.ShowAsync(\n    AppShellOverlays.Undo, id, TimeSpan.FromSeconds(8), ct);\nif (reply is OverlayResult<bool>.Completed { Value: true })\n{\n    await trash.RestoreAsync(id, ct);\n}"],
        cases: [["Вернуть|Undo",["Trash","true","Restore"],"Возвращается именно удалённая запись.|The deleted record returns."],["Не отвечать|Wait",["Trash","TimedOut","Trash"],"По истечении времени запись остаётся в корзине.|Timeout leaves the record in trash."]]
    },
    {
        id: "toast-input",
        exampleTitle: "Отправка ответа и закрытие без отправки|Sending the reply or closing the toast without sending",
        verify: "Смените активный чат до отправки и проверьте получателя ответа.|Switch chats before sending and verify the recipient.",
        context: "ReplyViewModel возвращает текст ответа, а ChatViewModel отправляет его по исходному chatId.|ReplyViewModel returns the reply text. ChatViewModel sends it using the original chatId.",
        guide: "toasts",
        icon: "bell",
        title: "Ответить на сообщение прямо из тоста|Reply directly from a toast",
        scenario: "Оператор уже заполняет карточку клиента, когда приходит сообщение. Он хочет коротко ответить без перехода в чат. Покажем поле ввода над карточкой и отправим ответ в исходную беседу, даже если активный чат изменится.|A message arrives while an operator fills in customer details. Allow a short reply without switching to chat and route it to the original conversation even if the active chat changes.",
        desc: "Контекст тоста связывает входной идентификатор беседы со строковым результатом.|A toast context connects the conversation ID to a string result.",
        purpose: "Ответ не зависит от того, какой чат открыт к моменту отправки.|The reply is independent of which conversation is active when sending.",
        steps: "Для цели Reply привяжите текстовое поле к Text. Кнопка передаёт непустую строку. Отправляйте ответ только после Completed.|Bind a field to Text in Reply. Submit a nonempty string and send only on Completed.",
        troubleshooting: "Проверьте доступность интерактивного слота и разрешите повторить отправку при сетевой ошибке.|Check interactive capacity and allow retry after network errors.",
        code: ["if (!string.IsNullOrWhiteSpace(Text))\n{\n    context.Complete(Text.Trim());\n}","var reply = await session.Toasts.ShowAsync(\n    AppShellOverlays.Reply, chatId, cancellationToken: ct);\nif (reply is OverlayResult<string>.Completed sent)\n{\n    await chat.SendAsync(chatId, sent.Value, ct);\n}"],
        cases: [["Отправить|Send",["Text","Completed","Send"],"Получатель определяется исходным chatId.|The original chatId determines the recipient."],["Закрыть|Close",["Text","Closed","∅"],"Черновик не отправляется автоматически.|Dismissal does not send the draft."]]
    },
    {
        id: "toast-duration",
        exampleTitle: "Время показа подтверждения и предупреждения|How long confirmations and warnings stay visible",
        verify: "После предупреждения покажите обычное сообщение. Его срок снова три секунды.|After the warning show a normal toast. Expect three seconds again.",
        context: "После создания сессии подключите её к оболочке и хосту до отправки сообщений.|Attach the session to the shell and host before posting.",
        guide: "toasts",
        icon: "bell",
        title: "Показывать предупреждения дольше обычных сообщений|Keep warnings visible longer than routine messages",
        scenario: "Надпись «Сохранено» читается за секунду, а в предупреждении о конфликте нужно успеть прочитать имена файлов. Оставим короткий срок обычным сообщениям и увеличим его только для предупреждений.|Saved takes a moment to read, but a conflict notice includes filenames. Keep normal confirmations brief and give warnings more time.",
        desc: "DefaultToastDuration задаёт время показа уведомлений по умолчанию для этой сессии. Для отдельного сообщения можно указать другое время.|DefaultToastDuration sets how long toasts stay visible by default in this session. You can override it for one message.",
        purpose: "Редкое исключение не меняет время чтения обычных сообщений.|A rare exception leaves normal reading time intact.",
        steps: "Установите короткий срок один раз. В сервисе уведомлений передавайте больший интервал только для предупреждений.|Set a short default once. Pass a longer duration only for warnings in the notification service.",
        troubleshooting: "При замере не держите мышь над тостом, если включена пауза.|Keep the pointer away if hover pausing is enabled.",
        code: ["var session = new AppShellSession { DefaultToastDuration = TimeSpan.FromSeconds(3) };\n// After attaching the host\nsession.Toasts.Notify(\"Saved\");\nsession.Toasts.Notify(\"Version conflict\", TimeSpan.FromSeconds(12));"],
        cases: [["Обычное|Normal",["Saved","Default","3 s"],"Применяется настройка сессии.|The session default applies."],["Важное|Important",["Conflict","Explicit","12 s"],"Остальные уведомления не меняются.|Other notifications keep their defaults."]]
    },
    {
        id: "toast-priority",
        exampleTitle: "Что может вытеснить форма ввода — сообщение или другую форму?|Can an input form replace a notice or another form?",
        verify: "Займите единственный слот формой и добавьте два сообщения. После закрытия первым должно появиться новое.|Fill the only slot with a form and queue two notices. On dismissal expect the newest first.",
        context: "Сначала идут формы ввода, внутри каждой категории — самые новые сообщения. Чтобы показывать сообщения каждой категории в порядке поступления, используйте ToastStackPolicies.InteractiveFirst.|Interactive forms come first, newest within each category. Use ToastStackPolicies.InteractiveFirst for arrival order within categories.",
        guide: "toasts",
        icon: "bell",
        title: "Освободить место для тоста с вводом|Make room for an interactive toast",
        scenario: "На экране уже несколько сообщений о синхронизации, когда приложение просит ответить на вопрос. Нужно освободить место для ввода, не прерывая человека, который уже набирает ответ в другой форме.|Sync notices fill the screen when the app asks a question. Make room for the prompt without interrupting someone typing into another form.",
        desc: "OrderBy определяет порядок показа уведомлений в очереди. canPreempt решает, может ли новое уведомление заменить уже видимое.|OrderBy sets the order of queued notifications. canPreempt determines whether a new notification can replace a visible one.",
        purpose: "Приоритет входящего запроса не должен уничтожать уже введённые данные другой формы.|An incoming request should not displace another form’s input.",
        steps: "Настройте хост до поступления сообщений. Разрешите вытеснять обычные уведомления только интерактивным.|Configure the host before posting. Allow only interactive arrivals to displace ordinary notices.",
        troubleshooting: "Проверьте MaxVisibleInteractiveToasts. Политика не отменяет лимиты хоста.|Check MaxVisibleInteractiveToasts. The policy cannot bypass host limits.",
        code: ["host.ToastStackPolicy = ToastStackPolicies.OrderBy(\n    items => items.OrderByDescending(item => item.IsInteractive)\n        .ThenByDescending(item => item.ArrivalOrder),\n    canPreempt: (incoming, visible) =>\n        incoming.IsInteractive && !visible.IsInteractive);"],
        cases: [["Ожидает ввода|Input needed",["Notice","Interactive","Preempt"],"Обычный тост может уступить место форме.|An ordinary toast may yield its slot."],["Другая форма|Another form",["Interactive","Interactive","Wait"],"Две формы не вытесняют друг друга.|Neither form displaces the other."]]
    },
    {
        id: "toast-point",
        exampleTitle: "Обычное уведомление в стеке и подсказка у линейки|A notice in the stack and a hint beside the ruler",
        verify: "Отправьте обычное сообщение после подсказки. Оно должно попасть в исходный стек.|Send a regular notice after the hint. Expect it in the original stack.",
        context: "Для проверки задайте стек справа, затем отправьте подсказку со смещением от левого края.|Place the default stack on the right, then post a hint offset from the left edge.",
        guide: "toasts",
        icon: "bell",
        title: "Разместить один тост рядом с инструментом|Position a single toast beside a tool",
        scenario: "В редакторе чертежей итог измерения хочется видеть у конца линейки. Если передвинуть туда всю очередь уведомлений, холст перекроют и сообщения о сохранении. Переместим только подсказку с размером.|A drawing tool should show a measurement at the end of the ruler. Moving the whole notification stack there would cover the canvas with save notices too. Position just the measurement hint.",
        desc: "ShowAtAsync задаёт координаты одного сообщения и сохраняет положение общего стека.|ShowAtAsync positions one message without moving the default stack.",
        steps: "Во View определите координаты конца линейки относительно хоста. Для сравнения покажите обычное уведомление и подсказку у конца линейки.|In the view, get the coordinates of the ruler’s endpoint relative to the host. Compare a regular notification with a hint at that point.",
        troubleshooting: "Не передавайте экранные пиксели. Пересчитайте точку после изменения масштаба.|Avoid screen pixels. Recalculate after scaling changes.",
        code: ["session.Toasts.Notify(\"Saved\");\nawait session.Toasts.ShowAtAsync(\n    new Avalonia.Point(24, 96), \"120 mm\", ct);"],
        cases: [["Обычное|Normal",["Notify","Stack"],"Используется расположение стека.|The default stack placement applies."],["Подсказка|Hint",["ShowAtAsync","X 24","Y 96"],"Смещение задано в DIP относительно хоста.|The offset uses host-relative DIP."]]
    },
    {
        id: "first-load",
        exampleTitle: "Загрузка категорий при первом открытии и возврате|Category loading on the first visit and on return",
        verify: "Откройте каталог трижды с одной и той же ViewModel. Убедитесь, что категории успешно загрузились только один раз.|Open the catalog three times with the same ViewModel. Verify that the categories loaded successfully only once.",
        context: "Метод LoadCategoriesAsync принимает CancellationToken и возвращает Task. Привязка находится на корневой странице.|LoadCategoriesAsync takes a CancellationToken and returns a Task. The root page carries the binding.",
        guide: "lifecycle",
        icon: "life",
        title: "Загрузить категории при первом открытии каталога|Load categories when the catalog first opens",
        scenario: "При первом входе в каталог нужно загрузить категории. Пользователь открывает товар и возвращается к списку несколько раз. Не будем заставлять его при каждом возврате ждать один и тот же справочник.|Categories load the first time someone opens the catalog. Browsing products brings them back to the list repeatedly. Let them reuse the categories instead of waiting for the same request every time.",
        desc: "Once действует в пределах одного экземпляра операции. Новая CatalogViewModel регистрирует новую операцию, поэтому категории загрузятся заново.|Once applies to a single operation instance. A new CatalogViewModel registers a new operation, so the categories load again.",
        purpose: "Не нужно запускать асинхронный код без ожидания из конструктора.|Avoid fire-and-forget initialization in the constructor.",
        steps: "Создайте Lifecycle в ViewModel, добавьте операцию в конструкторе и привяжите её владельца к странице.|Create Lifecycle on the ViewModel, register the operation in the constructor and bind the owner to the page.",
        troubleshooting: "Проверьте, что свойство Lifecycle не возвращает новый объект при каждом чтении.|Check that Lifecycle does not create an object on each read.",
        code: ["public ShellLifecycle Lifecycle { get; } = new();\npublic CatalogViewModel()\n{\n    Lifecycle.Once(LoadCategoriesAsync);\n}","<ContentPage x:DataType=\"vm:CatalogViewModel\" shell:AppShell.Lifecycle=\"{Binding Lifecycle}\" />"],
        cases: [["Первый показ|First visit",["Attach","Active","Load"],"Конструктор регистрирует операцию загрузки. Она запускается, когда страница становится активной.|The constructor registers the load operation. It runs when the page becomes active."],["Возврат|Return",["Back","Active","Reuse"],"При возврате та же ViewModel использует уже загруженные данные.|On return, the same ViewModel reuses the data it loaded earlier."]]
    },
    {
        id: "polling",
        exampleTitle: "Что происходит с опросом на активной и скрытой странице?|Polling while the page is active and after it becomes inactive",
        verify: "Проведите два интервала в другом разделе и проверьте отсутствие запросов.|Spend two intervals elsewhere and verify that no new requests start.",
        context: "Первый запрос произойдёт через пять секунд. Для немедленного обновления вызовите RefreshAsync и перед циклом.|The first poll occurs after five seconds. Call RefreshAsync before the loop for an immediate load.",
        guide: "policies",
        icon: "life",
        title: "Остановить опрос скрытой страницы|Stop polling an inactive page",
        scenario: "Экран мониторинга запрашивает состояние оборудования каждые пять секунд. Когда сотрудник переходит в отчёты, опрос продолжает расходовать трафик. Остановим его до возвращения на экран мониторинга.|A monitor polls equipment every five seconds. The requests keep consuming bandwidth after a worker opens reports. Stop polling until the monitor is active again.",
        desc: "Когда страница перестаёт быть активной, WhileActive запрашивает отмену. Операция должна отслеживать токен отмены.|When the page becomes inactive, WhileActive requests cancellation. The operation must handle that request.",
        steps: "Зарегистрируйте PollAsync у привязанного Lifecycle. Передайте токен таймеру и сетевому клиенту.|Register PollAsync on the bound Lifecycle. Pass the token to both timer and client.",
        troubleshooting: "Если опрос продолжается, проверьте передачу ct внутрь RefreshAsync.|If polling continues, check propagation of ct inside RefreshAsync.",
        code: ["Lifecycle.WhileActive(PollAsync);","private async Task PollAsync(CancellationToken ct)\n{\n    using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));\n    while (await timer.WaitForNextTickAsync(ct))\n    {\n        await machines.RefreshAsync(ct);\n    }\n}"],
        cases: [["Активна|Active",["5 s","Refresh","Wait"],"Новый запрос не запускается параллельно предыдущему.|The next refresh waits for the previous one."],["Неактивна|Inactive",["Leave","Cancel","Dispose"],"Выход из метода освобождает таймер.|Leaving the method disposes the timer."]]
    },
    {
        id: "three-operations",
        exampleTitle: "Сколько раз запускаются справочник, сведения об активе и котировки?|How often do the directory, asset details and quotes load?",
        verify: "Сравните три счётчика запуска после переключения разделов.|Compare three invocation counters after switching sections.",
        context: "WhileCurrent управляет обновлением деталей, а WhileActive — потоком котировок. Правила применяются независимо.|WhileCurrent governs detail refresh and WhileActive governs streaming. Each rule acts independently.",
        guide: "policies",
        icon: "life",
        title: "Разделить три операции одной ViewModel|Separate three operations in one ViewModel",
        scenario: "Торговый терминал загружает список инструментов, подробности выбранного актива и поток цен. Если перезапускать всё одновременно, справочник будет загружаться зря. Определим, когда нужна каждая из трёх операций.|A terminal loads an instrument list, selected asset details and streaming prices. Restarting everything together wastes requests. Choose when each of the three operations should run.",
        desc: "Каждая регистрация получает свою политику. Один ShellLifecycle передаёт состояние страницы всем операциям.|Each registration has its own policy. One ShellLifecycle supplies page state to all operations.",
        purpose: "Можно менять режим обновления котировок независимо от загрузки справочника.|Streaming policy can change independently of reference data.",
        steps: "Зарегистрируйте независимые методы на одной ViewModel. Сравните счётчики запусков при повторном входе.|Register independent methods on one ViewModel. Compare invocation counts on reentry.",
        troubleshooting: "Если для загрузки сведений об активе нужен список инструментов, дождитесь загрузки списка в методе, который запрашивает сведения. Порядок регистрации не гарантирует, что список загрузится первым.|If asset details require the instrument list, wait for the list to load in the method that fetches the details. Registering the list first does not guarantee it loads first.",
        code: ["Lifecycle.Once(LoadDirectoryAsync);\nLifecycle.WhileCurrent(RefreshDetailsAsync);\nLifecycle.WhileActive(StreamPricesAsync);"],
        demo: threeOperationsDemo
    },
    {
        id: "selection-refresh",
        exampleTitle: "Загрузка карточки A и переключение на B до ответа|Loading A and switching to B before the response arrives",
        verify: "Задержите ответ A, выберите B и завершите запрос A. Убедитесь, что данные A не появились на экране, а загрузка B началась после завершения A.|Delay the response for A, select B, then let A finish. Check that the page skips the data for A and starts loading B only after A finishes.",
        context: "В начале метода сохраняется идентификатор текущего запроса. Проверка токена защищает от позднего ответа.|The method captures the requested ID first. Checking the token guards against a late response.",
        guide: "restarts",
        icon: "life",
        title: "Обновлять детали при смене выбранного объекта|Reload details when selection changes",
        scenario: "Пользователь выбирает строку A, затем B. Если ответ для A придёт позже, он может заменить данные строки B. Как показать только данные выбранной строки?|A user selects row A, then B. If the response for A arrives last, it can overwrite the details for B. How can we show details only for the selected row?",
        desc: "RestartOn слушает изменение указанного свойства. Новый запуск отменяет прежний.|RestartOn observes the named property. A new run cancels its predecessor.",
        purpose: "Изменение выделения из кода и из интерфейса обрабатывается одинаково.|Programmatic and interactive selection use the same path.",
        steps: "Реализуйте INotifyPropertyChanged. Настройте операцию до Add и проверьте отмену после загрузки.|Implement INotifyPropertyChanged. Configure before Add and check cancellation after loading.",
        troubleshooting: "Поднимайте PropertyChanged для SelectedId при изменении выбора, даже если идентификатор вычисляется.|Raise PropertyChanged for SelectedId on selection changes even for a computed ID.",
        code: ["var details = LifecycleOperation.WhileCurrent(LoadAsync)\n    .RestartOn(this, nameof(SelectedId));\nLifecycle.Add(details);","private async Task LoadAsync(CancellationToken ct)\n{\n    var id = SelectedId;\n    var data = await store.ReadAsync(id, ct);\n    ct.ThrowIfCancellationRequested();\n    Details = data;\n}"],
        cases: [["Выбран A|Select A",["A","Read A","Details A"],"Завершённый запрос заполняет карточку.|A completed read populates the card."],["A → B|A → B",["A","Cancel A","Read B"],"При выборе B запрос A отменяется. Если ответ A всё же придёт, он не изменит карточку B.|Selecting B cancels the request for A. A late response for A cannot overwrite B’s details."]]
    },
    {
        id: "retry-request",
        exampleTitle: "Кнопка повтора после ошибки и после успешной загрузки|The retry button after a failed or successful load",
        verify: "Убедитесь, что после успешной второй попытки кнопка Retry исчезла.|Verify Retry disappears after a successful second attempt.",
        context: "Объявите Prices как доступное для привязки свойство LifecycleOperation и назначьте его в конструкторе.|Expose Prices as a bindable LifecycleOperation property and assign it in the constructor.",
        guide: "restarts",
        icon: "life",
        title: "Повторить запрос после сетевой ошибки|Retry after a network error",
        scenario: "При загрузке цен пропала связь. Пользователь уже выбрал склад и настроил фильтры. Дадим ему повторить только неудачный запрос, сохранив всё остальное на странице.|The network drops while loading prices. The user already picked a warehouse and set filters. Let them retry just the failed request without rebuilding the page.",
        desc: "LifecycleOperation хранит ошибку и предоставляет RetryCommand. Повтор относится к конкретной операции.|LifecycleOperation retains error state and exposes RetryCommand for that operation.",
        purpose: "Сохраняются выбранные фильтры и остальные загруженные данные.|Selected filters and other loaded data survive the retry.",
        steps: "Сохраните операцию в свойстве до регистрации. Свяжите видимость кнопки с HasError.|Store the operation in a property before registration. Bind button visibility to HasError.",
        troubleshooting: "Если метод перехватит исключение и завершится успешно, LifecycleOperation не зарегистрирует ошибку. Обрабатывайте отмену отдельно от сетевых ошибок.|If the method catches the exception and returns normally, LifecycleOperation cannot detect the failure. Handle cancellation separately from network errors.",
        code: ["Prices = LifecycleOperation.Once(LoadPricesAsync);\nLifecycle.Add(Prices);","<Button Content=\"Retry\" IsVisible=\"{Binding Prices.HasError}\"\n        Command=\"{Binding Prices.RetryCommand}\" />"],
        cases: [["Сбой|Failure",["Load","Error","Retry"],"После ошибки кнопка доступна.|The button appears after failure."],["Успех|Success",["Retry","Completed","Prices"],"При успешном ответе кнопка скрывается.|Success hides the button."]]
    },
    {
        id: "page-scope",
        exampleTitle: "Буферы двух редакторов до и после закрытия второго|Editor buffers before and after the second editor closes",
        verify: "Проследите вызовы Dispose при удалении второй страницы. Первый буфер должен остаться доступным.|Track Dispose when removing page two. The first buffer should remain usable.",
        context: "В первом примере настройте окно. Во втором откройте редактор через PushAsync. После удаления страницы дождитесь освобождения её ресурсов через WhenPagesReleasedAsync.|Configure the window in the first example. In the second, open the editor with PushAsync. After removing the page, await WhenPagesReleasedAsync to let cleanup finish.",
        guide: "di",
        icon: "cube",
        title: "Освободить зависимости вместе со страницей|Release scoped dependencies with a page",
        scenario: "В двух редакторах открыты разные документы. У каждого должен быть свой буфер, иначе правки могут смешаться. Освободим буфер при закрытии документа, сохранив его при обычном переключении разделов.|Two open editors need different buffers so their changes stay separate. Release each buffer when its document closes and keep it alive across section switches.",
        desc: "Сгенерированная регистрация страницы использует MapWithPageScope. Фабрика сессии позволяет создать отдельную область DI при открытии.|Generated page registration uses MapWithPageScope. The session factory supplies an independent DI scope per opening.",
        purpose: "AppShell освобождает зависимости при удалении страницы. При переключении разделов они остаются доступны.|AppShell disposes of the dependencies when it removes the page. Switching sections keeps them available.",
        steps: "Зарегистрируйте буфер как Scoped. Внедрите его в EditorViewModel и отметьте EditorPage атрибутом AppShellPage<EditorViewModel>. Используйте сессию из области окна.|Register the buffer as scoped. Inject it into EditorViewModel and mark EditorPage with AppShellPage<EditorViewModel>. Use the session from the window scope.",
        troubleshooting: "Не регистрируйте буфер как Singleton. Переключение раздела не удаляет страницу.|Avoid a singleton buffer. Switching sections does not remove a page.",
        code: ["services.AddScoped<EditorBuffer>();\nservices.AddScoped(sp => new AppShellSession\n{\n    PageScopeFactory = sp.GetRequiredService<IServiceScopeFactory>()\n});\nservices.AddAppShell();","await session.Navigation.PushAsync(AppShellPages.Editor, ct);\n// After the page has been removed\nawait session.WhenPagesReleasedAsync();"],
        cases: [["Открыть дважды|Open twice",["A","Scope 1","B → Scope 2"],"У каждого редактора свой экземпляр EditorBuffer. Правки в A не меняют буфер B.|Each editor has its own EditorBuffer instance. Edits in A leave B’s buffer untouched."],["Закрыть B|Close B",["B","Dispose","A"],"Дождитесь очистки и проверьте, что буфер A доступен.|Wait for cleanup and check that A still has its buffer."]]
    },
    {
        id: "form-constructor",
        exampleTitle: "Создание формы в дизайнере и в приложении|Form creation in the designer and in the app",
        verify: "Подставьте тестовую реализацию IAddressBook и убедитесь, что форма обращается к ней.|Inject a test implementation of IAddressBook and verify that the form calls it.",
        context: "Используйте Microsoft.Extensions.DependencyInjection. Параметры ViewModel формы разрешает сгенерированная регистрация.|Use Microsoft.Extensions.DependencyInjection. Generated registration resolves form ViewModel dependencies.",
        guide: "di",
        icon: "cube",
        title: "Выбрать конструктор формы для DI и дизайнера|Select a form constructor for DI and preview",
        scenario: "Форма адреса должна открываться в дизайнере без запущенного приложения. При работе ей нужна ViewModel с подключённым справочником адресов. Покажем, как оставить конструктор для предпросмотра и явно выбрать другой для DI.|The address form must open in the previewer without a running app. At runtime it needs a ViewModel connected to a directory. Keep a preview constructor and select another one for DI.",
        desc: "ActivatorUtilitiesConstructor явно указывает конструктор представления для активации. Контекст операции передаётся ViewModel вместе с сервисом.|ActivatorUtilitiesConstructor selects the view constructor for activation. The operation context reaches the ViewModel alongside its service.",
        purpose: "Пустой конструктор не требует собирать контейнер в дизайнере.|The parameterless constructor needs no preview-time container.",
        steps: "Повторите схему DeliveryAddressView. Зарегистрируйте IAddressBook перед AddAppShell и примите его в DeliveryAddressViewModel вместе с OverlayContext<string, string>.|Follow DeliveryAddressView. Register IAddressBook before AddAppShell and accept it alongside OverlayContext<string, string> in DeliveryAddressViewModel.",
        troubleshooting: "Не подменяйте DataContext в Loaded. При нескольких конструкторах отметьте только один.|Avoid overriding DataContext in Loaded. Annotate only one constructor.",
        code: ["[AppShellOverlay<DeliveryAddressViewModel>]\npublic sealed partial class DeliveryAddressView : UserControl\n{\n    public DeliveryAddressView() => InitializeComponent();\n\n    [ActivatorUtilitiesConstructor]\n    public DeliveryAddressView(DeliveryAddressViewModel form) : this()\n    {\n        DataContext = form;\n    }\n}","services.AddScoped<IAddressBook, AddressBook>();\nservices.AddAppShell();"],
        cases: [["Дизайнер|Preview",["View","InitializeComponent"],"Дизайнер может создать разметку без сервиса.|The previewer can construct the view without the service."],["Приложение|Runtime",["DI","Form","DataContext"],"Контейнер DI передаёт DeliveryAddressViewModel в конструктор, который назначает её контекстом данных формы.|DI passes DeliveryAddressViewModel to the form constructor, which sets it as the DataContext."]]
    },
    {
        id: "restore-stacks",
        exampleTitle: "Полное и частичное восстановление стеков|Full and partial stack restoration",
        verify: "Сохраните стеки разной глубины и проверьте Back в каждом после восстановления.|Save stacks of different depths and test Back in each after restoration.",
        context: "Сохраните снимок перед закрытием приложения и восстановите его при следующем запуске. Реализуйте ShowRecovery в приложении, чтобы сообщить, какой раздел или регион не восстановился.|Save the snapshot before closing the app and restore it the next time the app starts. Implement ShowRecovery in your app to report restoration errors.",
        guide: "state",
        icon: "stack",
        title: "Восстановить разделы и именованные регионы|Restore sections and named regions",
        scenario: "Перед закрытием пользователь работал в двух разделах, а в области чтения оставил открытое письмо. Сохранить только выбранную вкладку недостаточно. Вернём и вложенные страницы, чтобы Back работал в каждом разделе как раньше.|The user had documents in two sections and an email open in a reading pane. Saving only the selected tab would lose that context. Restore the nested pages and each section’s Back history.",
        desc: "RestoreKey идентифицирует тип страницы, RestorationKey — регион. Один снимок сессии объединяет доступные для восстановления стеки.|RestoreKey identifies a page type and RestorationKey a region. One session snapshot collects eligible stacks.",
        purpose: "Если ключи остаются прежними, при восстановлении можно сопоставить страницы и регионы даже после переименования вкладок.|If the keys stay the same, AppShell can match saved pages and regions even after you rename tabs.",
        steps: "Задайте стабильные Id разделам и RestoreKey каждой восстанавливаемой странице. Подключите регионы к новой оболочке до RestoreAsync. Формат и хранение определяют codec и store приложения.|Assign stable section IDs and a RestoreKey per restorable page. Attach regions to the new shell before RestoreAsync. Your codec and store control format and persistence.",
        troubleshooting: "Не рассчитывайте вернуть открытые диалоги и незавершённые ожидания результата. Проверьте версии ключей и доступность регионов.|Open dialogs and pending result tasks are not restored. Verify key versions and region availability.",
        code: ["public NavigationRegion Reader { get; } = new() { RestorationKey = \"reader\" };","var snapshot = await session.CaptureAsync(codec, ct);\nawait store.SaveAsync(snapshot, ct);","var saved = await store.LoadAsync(ct);\nif (saved is not null)\n{\n    var report = await freshSession.RestoreAsync(saved, codec, ct);\n    if (report.IsPartial) ShowRecovery(report.FailedSection, report.FailedRegion);\n}"],
        cases: [["Все доступны|All available",["Capture","Restore","Reader"],"Переключите оба раздела и проверьте текущие страницы каждого.|Switch between sections and verify each top page."],["Частичный результат|Partial recovery",["Restore","IsPartial","FailedRegion"],"FailedRegion указывает, какой регион не удалось восстановить. Восстановленные страницы остаются открытыми.|FailedRegion identifies the region that failed to restore. Successfully restored pages stay open."]]
    },
    {
        id: "nested-url",
        exampleTitle: "Задача № 42 в проектах 7 и 8|Task 42 in projects 7 and 8",
        verify: "Сравните входные данные двух проектов и попробуйте буквы вместо числового Id.|Compare both project inputs and try letters instead of a numeric ID.",
        context: "В конструкторе TaskViewModel примите PageContext<TaskLink>. Передайте в загрузчик ProjectId и TaskId из Input.|Accept PageContext<TaskLink> in TaskViewModel. Pass ProjectId and TaskId from Input to the loader.",
        guide: "binding",
        icon: "link",
        title: "Открыть вложенный ресурс по составному адресу|Open a nested resource from a compound URL",
        scenario: "В проектах 7 и 8 есть задача № 42. Если в ссылке оставить только номер задачи, уведомление может открыть чужую карточку. Передадим оба идентификатора в ViewModel страницы.|Projects 7 and 8 both have task 42. A link carrying only the task number can open the wrong record. Pass both IDs to the destination ViewModel.",
        desc: "Из двух сегментов пути AppShell создаёт один объект TaskLink. Родительские страницы из URL в стек автоматически не добавляются.|AppShell combines the two path parameters into a single TaskLink. It does not automatically add parent pages to the stack.",
        purpose: "Ссылка однозначно задаёт ресурс даже при совпадении локальных номеров.|The link remains unambiguous when local numbers overlap.",
        steps: "Примите TaskLink в ViewModel через PageContext с соответствующим входом. Объявите атрибуты на странице и откройте относительный URI через Links.|Accept TaskLink as the page context input. Annotate the page and open a relative URI through Links.",
        troubleshooting: "Проверьте совпадение имён параметров и свойств record. Авторизацию ресурса выполняет приложение.|Match segment names to record properties. The app must authorize resource access.",
        code: ["public sealed record TaskLink(int ProjectId, int TaskId);","[AppShellPage<TaskViewModel>]\n[DeepLink(\"/projects/{ProjectId:int}/tasks/{TaskId:int}\")]\npublic partial class TaskPage : ContentPage\n{\n    public TaskPage(TaskViewModel viewModel)\n    {\n        InitializeComponent();\n        DataContext = viewModel;\n    }\n}","var uri = new Uri(\"/projects/7/tasks/42\", UriKind.Relative);\nvar result = await nav.Links.OpenDetailedAsync(uri, ct);"],
        cases: [["Проект 7|Project 7",["7 / 42","TaskLink","Project 7"],"Загружайте задачу по обоим идентификаторам.|Load the task using both IDs."],["Проект 8|Project 8",["8 / 42","TaskLink","Project 8"],"Тот же номер задачи обозначает другой объект.|The same task number identifies a different resource."]]
    },
    {
        id: "unknown-link",
        exampleTitle: "Устаревшая ссылка и отказ в доступе|Outdated link and denied access",
        verify: "Отклоните предложение открыть отчёты. Исходная страница должна остаться на месте.|Decline Reports. The original page should remain in place.",
        context: "OfferReportsAsync спрашивает, открыть ли раздел отчётов. Если пользователь согласится, он увидит последнюю открытую страницу раздела. Это может быть отдельный отчёт.|OfferReportsAsync asks the user whether to open Reports. If they agree, they see the section’s last open page, which may be an individual report.",
        guide: "dispatch",
        icon: "link",
        title: "Предложить альтернативу для устаревшей ссылки|Offer a fallback for an obsolete link",
        scenario: "В старой закладке сохранился адрес отчёта, которого больше нет. Вместо пустого экрана предложим открыть раздел отчётов. Если доступ запрещён, объясним отказ и не будем отправлять пользователя по другому маршруту.|An old bookmark points to a report that no longer exists. Offer to open Reports instead of showing a blank page. If access was denied, explain the refusal and avoid redirecting.",
        desc: "OpenDetailedAsync разделяет статус обработки ссылки и результат навигации. NotFound отличается от запрета доступа.|OpenDetailedAsync distinguishes link status from navigation outcome. NotFound differs from denial.",
        steps: "Предложите раздел отчётов только при NotFound. Проверьте и результат выбора раздела.|Offer Reports only for NotFound. Check the section selection result too.",
        troubleshooting: "Не отправляйте исходный адрес повторно из обработчика неизвестных ссылок. Это создаёт цикл.|Avoid retrying the original URL in the unknown-link handler. That creates a loop.",
        code: ["var result = await nav.Links.OpenDetailedAsync(uri, ct);\nif (result.Status == DeepLinkStatus.NotFound)\n{\n    if (await OfferReportsAsync(ct))\n    {\n        var status = await session.Navigation.SelectSectionAsync(\n            new ShellSectionId(\"reports\"), ct);\n        if (status != NavigationResult.Completed) ExplainNavigation(status);\n    }\n}\nelse if (result.Status != DeepLinkStatus.Opened)\n{\n    Explain(result.Status);\n}"],
        demo: unknownLinkDemo
    }
];

function moreMenuDemo(item) {
    scenario(item.id, 'Откройте «Ещё», выберите раздел 9 и расширьте окно.|Open More, choose section 9 and widen the window.',
        () => ({wide: false, expanded: false, selected: 1}),
        (state, action) => {
            if (action === 'more') {
                state.expanded = !state.expanded;
                return;
            }
            if (action === 'wide' || action === 'narrow') state.wide = action === 'wide';
            else state.selected = Number(action);
            state.expanded = false;
        },
        ({wide, expanded, selected}) => {
            const sections = Array.from({length: 9}, (_, index) =>
                button(index + 1, String(index + 1), selected === index + 1));
            const width = row(button('narrow', 'Узкое окно|Narrow window', !wide),
                button('wide', 'Широкое окно|Wide window', wide));
            const bar = wide ? row(...sections) : row(...sections.slice(0, 3),
                button('more', 'Ещё|More', expanded || selected > 3));
            const popup = expanded ? demoCard('Ещё|More', row(...sections.slice(3))) : '';
            const reason = wide
                ? T('Все девять разделов видны на панели. При смене ширины выбранный раздел сохраняется.',
                    'All nine sections fit on the bar. Changing the width preserves the selected section.')
                : T('Первые три раздела видны на панели. Остальные шесть доступны через «Ещё».',
                    'The bar shows the first three sections. More contains the other six.');
            return {
                html: width + demoCard('Раздел ' + selected + '|Section ' + selected, bar) + popup,
                reason, code: item.code[1]
            };
        });
}

function threeOperationsDemo(item) {
    scenario(item.id, 'Перейдите в другой раздел и вернитесь. Затем сверните и разверните приложение.|Switch sections and return. Then send the app to the background and bring it back.',
        () => ({current: true, background: false, details: 1, prices: 1}),
        (state, action) => {
            const wasActive = state.current && !state.background;
            if (action === 'leave') state.current = false;
            if (action === 'return' && !state.current) {
                state.current = true;
                state.details++;
            }
            if (action === 'background') state.background = true;
            if (action === 'foreground') state.background = false;
            if (!wasActive && state.current && !state.background) state.prices++;
        },
        ({current, background, details, prices}) => {
            const controls = background
                ? row(button('foreground', 'Развернуть приложение|Bring app to foreground'))
                : row(current ? button('leave', 'В другой раздел|Switch sections') : button('return', 'К активу|Return to asset'),
                    button('background', 'Свернуть приложение|Send app to background'));
            const counts = demoCard('Число запусков|Start counts',
                `<div>Once · ${T('Справочник','Directory')}: 1</div>
                 <div>WhileCurrent · ${T('Сведения об активе','Asset details')}: ${details}</div>
                 <div>WhileActive · ${T('Котировки','Quotes')}: ${prices}</div>`);
            let reason = T('Страница актива текущая. Справочник загружается один раз, сведения и котировки запускаются при каждом возврате в раздел.',
                'The asset page is current. The directory loads once. Details and quotes restart each time you return to the section.');
            if (!current) reason = T('Вы в другом разделе. Запрос сведений и поток котировок получили сигнал отмены. При возврате оба запустятся снова.',
                'You switched sections. The details request and quote stream received cancellation signals. Both restart when you return.');
            else if (background) reason = T('Приложение в фоне. Страница остаётся текущей, поэтому запрос сведений может продолжаться. Поток котировок получил сигнал отмены.',
                'The app is in the background. The page is still current, so the details request can continue. The quote stream received a cancellation signal.');
            return {html: controls + counts, reason, code: item.code[0]};
        });
}

function unknownLinkDemo(item) {
    scenario(item.id, 'Откройте старую ссылку и решите, переходить ли в отчёты. Сравните с отказом в доступе.|Open the outdated link and decide whether to switch to Reports. Compare this with an access denial.',
        () => ({step: 'start'}),
        (state, action) => { state.step = action; },
        ({step}) => {
            const reports = step === 'accept';
            const screen = demoCard('Текущая страница|Current page', reports ? T('Отчёты','Reports') : T('Главная','Home'));
            const links = row(button('obsolete', 'Старая ссылка|Outdated link'), button('denied', 'Нет доступа|Access denied'));
            let html = screen + links;
            let reason = T('Обе ссылки открываются с главной страницы.', 'Both links start on Home.');
            if (step === 'obsolete') {
                html = screen + demoCard('NotFound · Открыть раздел отчётов?|NotFound · Open Reports?',
                    row(button('accept', 'Открыть отчёты|Open Reports'), button('decline', 'Остаться|Stay here')));
                reason = T('Отчёт не найден. Пока вы выбираете ответ, открыта главная страница.',
                    'The report was not found. Home stays open while you decide.');
            } else if (step === 'decline') {
                reason = T('После NotFound вы отклонили предложение. Приложение не вызывало SelectSectionAsync. Вы остались на главной.',
                    'You declined the offer after NotFound. The app skipped SelectSectionAsync and stayed on Home.');
            } else if (reports) {
                html = screen + timeline(['NotFound', 'SelectSectionAsync', 'Completed']) +
                    row(button('start', 'На главную|Return to Home'));
                reason = T('Вы приняли предложение. Переход в раздел отчётов завершился успешно.','You accepted the offer. The app switched to Reports successfully.');
            } else if (step === 'denied') {
                reason = T('Rejected · У вас нет доступа к отчёту. Приложение оставило главную страницу открытой и не предлагало другой маршрут.',
                    'Rejected · You do not have access to this report. Home stays open and the app offers no other route.');
            }
            return {html, reason, code: item.code[0]};
        });
}

for (const item of [...walkthroughs,...advancedRecipes]) {
    recipes.push({
        ...item,
        behavior: null,
        sections: [
            ['Реализация|Implementation', item.context, item.code],
            ['Проверка результата|Verify the outcome', item.verify]
        ]
    });
    if (item.demo) {
        item.demo(item);
    } else {
        choices(item.id, '',
            item.cases.map(([label, trace, note]) => [label, trace, item.code[0], note]));
    }
    labs[item.id].codeInArticle = true;
}
