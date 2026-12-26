'use strict';

const expert4 = [
    {
        id: "form-cascade",
        guide: "dialogs",
        icon: "layers",
        title: "Передать правку через четыре вложенные формы|Pass an edit through four nested forms",
        hint: "В карточке получателя измените имя и нажмите «Отмена». Проверьте прежнее имя, затем повторите и подтвердите все шаги.|Edit the recipient name and choose Cancel. Check the original name, then repeat and confirm every step.",
        scenario: "В заказе № 204 получатель Анна. Оператор открывает доставку, карточку получателя и редактор имени. Он может применить новое имя в карточке, но отменить оформление целиком. В этом случае в заказе должна остаться Анна.|Anna is the recipient of order #204. An operator opens delivery settings, the recipient card and a name editor. Applying a name to the card and then cancelling checkout should leave Anna on the order.",
        desc: "У каждого шага свой OverlayContext и локальная копия имени. ShowChildAsync скрывает родительскую форму, пока открыта дочерняя, и возвращает результат на один уровень вверх.|Each step has an OverlayContext and a local copy of the name. ShowChildAsync hides the parent while its child is open and returns the result one level up.",
        purpose: "Строку можно безопасно передавать как снимок значения. Если форма редактирует изменяемый объект, передайте копию всех редактируемых полей. Иначе отмена оставит изменения в общей записи.|A string works as a snapshot. For a mutable object, copy all editable fields first. Otherwise cancellation can leave changes in the shared record.",
        behavior: null,
        steps: "Подключите оболочку и AppShellOverlayHost к одной сессии. Из диалога заказа откройте нижнюю панель доставки, из неё карточку, затем диалог ввода. При возврате обновляйте только черновик вызвавшей формы.|Connect the shell and AppShellOverlayHost to one session. From the order dialog open a delivery bottom sheet, then the recipient card and finally the input dialog. On return update only the calling form’s draft.",
        exampleTitle: "Проверьте последовательность|Try the sequence",
        places: ["FormCascadeDemo.cs · Delivery", "FormCascadeDemo.cs · Step", "FormCascadeDemo.cs · OrderPage"],
        sections: [
            ["Привяжите карточку к странице заказа|Anchor the card to the order page", "В OrderPage вызовите AppShellOverlayHost.SetPopupAnchor(recipient, _recipientAnchor) для подписи на основной странице. Она остаётся на месте, когда нижняя панель скрывается. При ширине хоста меньше 240 DIP или потере привязки карточка откроется в диалоге.|In OrderPage call AppShellOverlayHost.SetPopupAnchor(recipient, _recipientAnchor) on the underlying page label. It stays in place when the sheet hides. If the host is narrower than 240 DIP or loses the anchor, the card opens in a dialog.", `var placement = new ModalPresentation.AnchoredAdaptive(_recipientAnchor, 240, ModalPlacement.Dialog,
    FallbackOnAnchorLoss: true);`],
            ["Верните имя на один уровень|Return the name one level", "В начале Step возьмите draft из parent.Input. При открытии дочерней формы передайте текущее значение. Только Completed заменяет черновик и подпись. Кнопка подтверждения вызывает parent.Complete(draft), а отмена вызывает parent.Cancel().|Initialize draft from parent.Input in Step. Pass its current value to the child. Only Completed updates the draft and label. Confirmation calls parent.Complete(draft) and cancellation calls parent.Cancel().", `var result = await parent.ShowChildAsync<string, string>(draft, child, placement);
if (result is OverlayResult<string>.Completed selected)
{
    draft = selected.Value;
    name.Text = $"{field} · {draft}";
}`],
            ["Запишите результат заказа|Commit the order result", "Сохранённое имя принадлежит странице. В обработчике «Оформить доставку» дождитесь завершения верхнего диалога. Здесь же обновите подпись получателя.|The page owns the saved name. In the Prepare delivery handler wait for the outermost dialog to finish. Update the recipient label here.", `var result = await _session.Modals.ShowAsync<string, string>(savedName, Order, ModalPresentation.Dialog);
if (result is OverlayResult<string>.Completed order)
{
    savedName = order.Value;
    recipient.Text = Pick($"Получатель · {savedName}", $"Recipient · {savedName}");
    status.Text = Pick("Заказ оформлен. Откройте его снова и проверьте имя.",
        "Order placed. Reopen it to check the name.");
}`],
            ["Проверьте отмену на двух уровнях|Test cancellation at two levels", "Пройдите от «Оформить доставку» через «Способ получения» и «Карточка получателя» к «Изменить имя». Введите «Ирина» и отмените ввод. В карточке останется Анна. Повторите, примените имя, подтвердите получателя и доставку. Отмените заказ и проверьте Анну на странице. В следующий раз нажмите «Оформить заказ» и снова откройте заказ. В нём должна быть Ирина.|Choose Prepare delivery, Delivery method, Recipient card and Edit name. Enter Iris and cancel editing. The card still shows Anna. Repeat, apply the name and confirm the recipient and delivery. Cancel the order and verify Anna on the page. Next time choose Place order and reopen the order. It should show Iris."]
        ],
        states: [
            ["Получатель · Анна|Recipient · Anna", "На странице показано сохранённое имя.|The page shows the saved name.", [["Оформить доставку|Prepare delivery",1]]],
            ["Заказ · Анна|Order · Anna", "Диалог получил копию имени.|The dialog received a copy of the name.", [["Способ получения|Delivery method",2],["Отмена|Cancel",0]]],
            ["Курьер · Анна|Courier · Anna", "Откройте карточку из нижней панели.|Open the card from the bottom sheet.", [["Карточка получателя|Recipient card",3],["Отмена|Cancel",1]]],
            ["Карточка · Анна|Card · Anna", "В редакторе замените имя на «Ирина».|Change the name to Iris in the editor.", [["Изменить имя|Edit name",4],["Отмена|Cancel",2]]],
            ["Ввод · Ирина|Input · Iris", "Новое имя есть только в поле ввода. Отмена вернёт карточку Анны.|Only the input field holds the new name. Cancelling returns to Anna’s card.", [["Применить имя|Apply name",5],["Отмена|Cancel",3]]],
            ["Карточка · Ирина|Card · Iris", "У курьера ещё указана Анна.|The courier details still show Anna.", [["Подтвердить получателя|Confirm recipient",6],["Отмена|Cancel",2]]],
            ["Курьер · Ирина|Courier · Iris", "Черновик доставки принял новое имя. Заказ ждёт ответа.|The delivery draft accepted the new name. The order is waiting.", [["Подтвердить доставку|Confirm delivery",7],["Отмена|Cancel",1]]],
            ["Черновик · Ирина|Order draft · Iris", "Отмена здесь отбросит все подтверждённые правки этого заказа.|Cancelling here discards all edits confirmed within this order.", [["Оформить заказ|Place order",8],["Отмена|Cancel",0]]],
            ["Получатель · Ирина|Recipient · Iris", "Страница получила Completed и обновила имя в заказе.|The page received Completed and updated the order.", []]
        ],
        troubleshooting: "Если после отмены осталось новое имя, найдите первую запись в savedName. Она должна происходить только при завершении заказа. Если карточка всегда открывается диалогом, проверьте ширину хоста и совпадение PopupAnchorId на подписи и в Delivery.|If the new name survives cancellation, locate the first write to savedName. It should happen only when the order completes. If the card always opens as a dialog, check the host width and compare the PopupAnchorId on the label with the one in Delivery."
    },
    {
        id: "account-isolation",
        guide: "state",
        icon: "shield",
        title: "Сохранить отдельные черновики при смене аккаунта|Keep drafts separate when switching accounts",
        hint: "Откройте черновик Анны и введите текст. Перейдите к Борису и обратно. Проверьте текст Анны и её счётчик.|Open Anna’s draft and type a note. Switch to Boris and back. Check Anna’s text and notification count.",
        scenario: "Анна закрепила письмо, начала ответ и отправила напоминание. Борис открывает свои входящие в том же окне. У него должен быть свой список и нулевой счётчик. Когда Анна вернётся, ей нужен открытый черновик со всем текстом.|Anna pinned a message, started a reply and sent a reminder. Boris opens his inbox in the same window. He should see his own list and a zero count. When Anna returns, her draft should still be open with its text intact.",
        desc: "Для каждого аккаунта создайте отдельную область зависимостей. Из неё получите AppShellSession для навигации и уведомлений, а также AccountMailbox для подсчёта отправок. У каждого аккаунта своя оболочка и свой AppShellOverlayHost.|Create a dependency injection scope for each account. Resolve AppShellSession for navigation and notifications and AccountMailbox for the sent count. Each account gets its own shell and AppShellOverlayHost.",
        purpose: "Текст хранит TextBox на странице черновика, закрепление хранит страница списка. Чтобы сохранить обе страницы при переключении, держите оба представления в дереве. Пример работает в памяти до закрытия демонстрации.|The draft TextBox holds the text and the inbox page holds the pin. Keep both workspaces in the tree to retain those pages across switches. The demo keeps data in memory until it closes.",
        behavior: null,
        steps: "В Start вызовите CreateWorkspace дважды, по разу для Анны и Бориса. Поместите оба хоста в одну ячейку Grid. Кнопки переключения разместите над ними, чтобы они оставались доступны в обоих аккаунтах.|In Start call CreateWorkspace twice, once for Anna and once for Boris. Put both hosts in the same Grid cell. Place the switch buttons above the hosts so they remain available in either account.",
        exampleTitle: "Проверьте последовательность|Try the sequence",
        places: ["AccountIsolationDemo.cs · Start", "AccountIsolationDemo.cs · CreateWorkspace", "AccountIsolationDemo.cs · Switch"],
        sections: [
            ["Зарегистрируйте счётчик на одну область|Scope the counter to one account", "В демонстрации один контейнер обслуживает оба аккаунта. Регистрация AddScoped даёт каждому окружению свой экземпляр AccountMailbox. В AccountMailbox.cs метод RecordReminder увеличивает Sent на единицу.|The demo uses a single container for both accounts. AddScoped gives each workspace its own AccountMailbox. In AccountMailbox.cs, RecordReminder increments Sent by one.", `var registrations = new ServiceCollection();
registrations.AddAppShellSession();
registrations.AddScoped<AccountMailbox>();
_services = registrations.BuildServiceProvider(validateScopes: true);`],
            ["Свяжите страницы и уведомления с одной сессией|Use the same session for pages and notifications", "Передайте полученную сессию в Inbox, Shell и AppShellOverlayHost одного аккаунта. Кнопка «Уведомить» вызывает session.Toasts.Notify и mailbox.RecordReminder. Обе зависимости нужно получать из области текущего аккаунта.|Pass the resolved session to the same account’s Inbox, Shell and AppShellOverlayHost. Notify calls session.Toasts.Notify and mailbox.RecordReminder. Resolve both dependencies from that account’s scope.", `var scope = services.CreateAsyncScope();
_scopes.Add(scope);
var session = scope.ServiceProvider.GetRequiredService<AppShellSession>();
var mailbox = scope.ServiceProvider.GetRequiredService<AccountMailbox>();`],
            ["Меняйте видимость только при переключении|Switch by changing visibility", "Локальная функция Switch меняет видимый хост и выделяет кнопку. Оба стека страниц живут до выхода из примера. В DetachedFromVisualTree пример освобождает каждую область через DisposeAsync, затем освобождает контейнер.|The local Switch function selects the visible host and highlights its button. Both page stacks live until the demo closes. In DetachedFromVisualTree the demo awaits DisposeAsync on each scope before disposing the provider.", `anna.IsVisible = showAnna;
boris.IsVisible = !showAnna;
annaButton.Classes.Set("primary", showAnna);
borisButton.Classes.Set("primary", !showAnna);`],
            ["Сравните оба аккаунта|Compare the accounts", "У Анны нажмите «Закрепить», откройте черновик, введите «Для Анны» и нажмите «Уведомить». Проверьте имя в уведомлении. У Бориса счётчик равен нулю, письмо можно закрепить. Создайте его черновик с другим текстом. Вернитесь к Анне, отмените удаление и проверьте текст. Затем подтвердите удаление. У Анны появится «Открепить», у Бориса останется его черновик.|As Anna choose Pin, open a draft, type For Anna and select Notify. Check the name in the notification. Boris starts with zero sent and a Pin button. Create his draft with different text. Switch back to Anna, cancel discarding and check the text. Then confirm discarding. Anna should see Unpin and Boris should retain his draft."]
        ],
        states: [
            ["Анна · Входящие|Anna · Inbox", "Закрепите письмо «План встречи».|Pin the meeting agenda.", [["Закрепить|Pin",1]]],
            ["Анна · Письмо закреплено|Anna · Message pinned", "Откройте черновик и введите «Для Анны».|Open the draft and type For Anna.", [["Открыть черновик|Open draft",2]]],
            ["Анна · Для Анны|Anna · For Anna", "Отправьте напоминание из активной сессии.|Send a reminder from the active session.", [["Уведомить|Notify",3]]],
            ["Анна · Отправлено 1|Anna · Sent 1", "Уведомление адресовано Анне. Переключитесь, оставив черновик открытым.|The reminder names Anna. Switch accounts with her draft open.", [["Борис|Boris",4]]],
            ["Борис · Отправлено 0|Boris · Sent 0", "Входящие Бориса без закрепления. Откройте черновик и введите «Для Бориса».|Boris’s inbox has no pin. Open a draft and type For Boris.", [["Открыть черновик|Open draft",5]]],
            ["Борис · Для Бориса|Boris · For Boris", "Вернитесь к Анне, оставив текст Бориса в поле ввода.|Switch to Anna with Boris’s text still in the field.", [["Анна|Anna",6]]],
            ["Анна · Для Анны|Anna · For Anna", "Снова открыта страница Анны. Счётчик по-прежнему равен единице.|Anna’s page is open again. Her sent count is still one.", [["Удалить черновик|Discard draft",7]]],
            ["Удалить этот черновик?|Discard this draft?", "Диалог принадлежит сессии Анны. Отмена оставит текст на экране.|Anna’s session owns the dialog. Cancelling leaves her text on screen.", [["Отмена|Cancel",6],["Удалить|Discard",8]]],
            ["Анна · Входящие|Anna · Inbox", "Кнопка «Открепить» показывает, что список сохранил состояние.|The Unpin button shows that the inbox retained its state.", [["Борис|Boris",9]]],
            ["Борис · Для Бориса|Boris · For Boris", "Удаление черновика Анны сохранило страницу и текст Бориса.|Discarding Anna’s draft left Boris’s page and text intact.", []]
        ],
        troubleshooting: "Если счётчик общий, проверьте регистрацию AccountMailbox и источник ServiceProvider. Если уведомления видны в другом аккаунте, сравните Session у оболочки и её хоста. Если пропадает текст, проверьте, не создаёт ли Switch страницы заново.|For a shared count, check the AccountMailbox registration and which ServiceProvider resolves it. For misplaced reminders, compare Session on the shell and its host. For missing text, check whether Switch recreates the pages."
    },
    {
        id: "concurrent-requests",
        guide: "regions",
        icon: "link",
        title: "Обработать ссылку и щелчок по заявке одновременно|Handle a link and a ticket click at the same time",
        hint: "Откройте ссылку, выберите заявку 73 и отмените ссылку. Из заявки 73 вернитесь сразу к списку.|Open the link, choose ticket 73 and cancel the link. Go back from ticket 73 directly to the list.",
        scenario: "Пока по ссылке /tickets/42 загружается заявка, оператор нажимает кнопку в списке. Повторный выбор 42 должен открыть одну карточку. Если выбрана 73, она должна открыться даже при отмене ссылки.|While /tickets/42 loads, the operator clicks a ticket in the list. Selecting 42 again should open a single card. Ticket 73 should still open if the operator cancels the link.",
        desc: "Оба запроса проходят через один NavigationRegion. Регион получает ключ заявки до запуска фабрики страницы. Политика Ignore позволяет пропустить повтор уже во время загрузки.|Both requests use one NavigationRegion. The region gets the ticket key before the page factory runs. The Ignore policy can skip a duplicate while loading is still in progress.",
        purpose: "Ключ описывает саму заявку. Если включить в него источник перехода, ссылка и кнопка получат разные ключи для одной карточки.|The key identifies a ticket. Including the source would give the link and button different keys for the same card.",
        behavior: null,
        steps: "Откройте список в корне региона. В примере TaskCompletionSource задерживает создание карточки 42 до решения оператора. Это позволяет воспроизвести оба порядка завершения без таймера.|Start with the list at the region root. A TaskCompletionSource holds ticket 42 until the operator decides how to proceed. This makes the outcomes reproducible without a timer.",
        exampleTitle: "Проверьте последовательность|Try the sequence",
        places: ["ConcurrentRequestsDemo.cs · ConcurrentRequestsDemo", "ConcurrentRequestsDemo.cs · OpenTicketAsync", "ConcurrentRequestsDemo.cs · ClickTicketAsync"],
        sections: [
            ["Направьте оба запроса в один метод|Route both requests through one method", "Зарегистрируйте маршрут один раз. В OpenLinkAsync передайте адрес и токен ссылки в _reader.Links.OpenDetailedAsync. Ограничение int даёт тот же тип идентификатора, что и у кнопки.|Register the route once. In OpenLinkAsync pass the URI and the link token to _reader.Links.OpenDetailedAsync. The int constraint gives the route the same ID type as the button.", `_reader.Links.MapRoute<int>("/tickets/{id:int}", (id, ct) => OpenTicketAsync(id, ct));`],
            ["Задайте ключ до загрузки|Assign the key before loading", "В инициализаторе ShellPageRequest задайте параметры для PushAsync. Внутри фабрики заявки 42 вызов await _ready.Task.WaitAsync(token) прерывает ожидание по токену запроса. Для другой заявки ожидания нет.|Set the PushAsync options in the ShellPageRequest initializer. In the factory for ticket 42, await _ready.Task.WaitAsync(token) observes request cancellation. Other tickets skip that wait.", `Options = new PageOptions
{
    Key = new ShellPageKey(id),
    DuplicatePolicy = ShellPageDuplicatePolicy.Ignore
}`],
            ["Разделите отмену и результаты|Keep cancellation and results separate", "Кнопка запускает самостоятельный переход. В примере он получает CancellationToken.None. Для страницы с ограниченным сроком жизни можно передать её собственный токен. Покажите NavigationResult рядом с кнопкой, а результат ссылки рядом с адресом.|The button starts an independent request. The demo passes CancellationToken.None. A page with a bounded lifetime can supply its own token. Display NavigationResult beside the button and the link outcome beside the URI.", `result = await OpenTicketAsync(id, CancellationToken.None);`],
            ["Проверьте историю|Check the history", "Откройте ссылку, выберите 42 и нажмите «Продолжить». Проверьте Ignored у кнопки и Opened у ссылки. Вернитесь к списку. Повторите с 73. Теперь два шага назад покажут 42 и список. В третьем запуске с 73 отмените ссылку. Одного шага назад должно хватить до списка.|Open the link, select 42 and choose Continue. Check for Ignored on the button request and Opened on the link. Go back to the list. Repeat with 73. Two back steps now reveal 42 and the list. On a third run with 73, cancel the link. A single back step should reach the list."]
        ],
        states: [
            ["Список заявок|Ticket list", "Откройте /tickets/42 и оставьте загрузку в ожидании.|Open /tickets/42 and leave the load pending.", [["Открыть ссылку|Open link",1]]],
            ["Загрузка заявки 42|Loading ticket 42", "Выберите заявку, пока фабрика первой страницы ждёт решения.|Choose a ticket while the first page factory waits for a decision.", [["Открыть заявку 42|Open ticket 42",2],["Открыть заявку 73|Open ticket 73",3]]],
            ["Пользователь · Ignored|User · Ignored", "Запрос по ссылке уже занял ключ 42. Второй экземпляр не создаётся.|The link request already holds key 42. No second instance is created.", [["Продолжить|Continue",4],["Отменить ссылку|Cancel link",6]]],
            ["Заявка 73 ждёт|Ticket 73 waits", "У второго запроса свой ключ. Решите, добавлять ли 42 в историю.|The second request has its own key. Decide whether to include 42 in the history.", [["Продолжить|Continue",5],["Отменить ссылку|Cancel link",7]]],
            ["Заявка 42|Ticket 42", "Ссылка получила Opened. Под карточкой остался список.|The link returned Opened. The list sits directly below the card.", [["На страницу назад|Back one page",0]]],
            ["Заявка 73 после 42|Ticket 73 after 42", "Ссылка получила Opened, кнопка — Completed. Вернитесь к первой карточке.|The link returned Opened and the button returned Completed. Go back to the first card.", [["На страницу назад|Back one page",4]]],
            ["Остался список|Still on the list", "Ссылка отменена, а повтор уже пропущен. Для открытия нужен новый запрос.|The link was cancelled and the duplicate was already ignored. Opening the ticket requires a fresh request.", [["Открыть ссылку|Open link",1]]],
            ["Заявка 73 после списка|Ticket 73 after the list", "Ссылка отменена. Кнопка получила Completed. В истории нет заявки 42.|The link was cancelled. The button returned Completed. Ticket 42 is absent from history.", [["На страницу назад|Back one page",0]]]
        ],
        troubleshooting: "Если отмена ссылки снимает и второй переход, проверьте токен в ClickTicketAsync. Если повтор открывает вторую карточку, сравните типы ключей и экземпляры региона в обоих обработчиках.|If cancelling the link also cancels the next request, inspect the token in ClickTicketAsync. If duplicates open a second card, compare the key types and region instances used by both handlers."
    }
];
