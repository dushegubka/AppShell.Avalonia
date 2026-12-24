'use strict';
recipes.push(...[
    {
        "id": "checkout",
        "guide": "navigation",
        "icon": "stack",
        "title": "Завершить оплату и убрать предыдущие шаги|Finish checkout and clear earlier steps",
        "scenario": "Покупатель завершил оформление заказа и получил чек. Обычная стрелка Back могла бы снова показать форму оплаты с уже заполненными данными. Уберём из истории завершённые шаги и оставим чек отправной точкой для дальнейшей работы.|A customer has paid and is viewing a receipt. A normal Back could reopen a prefilled payment form. Remove completed steps and let the receipt become the starting point for the next action.",
        "desc": "ReplaceStackAsync заменяет весь стек выбранного раздела одной корневой страницей.|ReplaceStackAsync replaces the selected section’s entire stack with a single root page.",
        "behavior": "Сначала страницы разрешают уход. При отказе даже одной страницы исходная цепочка остаётся на месте.|Pages must allow navigation first. A single refusal preserves the original stack.",
        "purpose": "Обычный ReplaceAsync заменил бы только последний шаг. Корзина и доставка остались бы в истории.|ReplaceAsync would replace just the last step. The basket and shipping pages would remain in history.",
        "steps": "Сохраните номер прошедшего платежа. Подготовьте ViewModel чека и передайте её навигатору раздела. Разделяйте результат оплаты и результат перехода.|Store the settled payment ID. Build a receipt ViewModel and pass it to the section navigator. Track payment and navigation outcomes separately.",
        "exampleTitle": "Показать чек|Show the receipt",
        "sections": [
            [
                "Показать чек|Show the receipt",
                "Для ReceiptViewModel задайте DataTemplate с представлением чека. Передайте ей уже полученный идентификатор. После Completed проверьте, что Back не возвращает к доставке.|Define a DataTemplate that renders ReceiptViewModel as a receipt. Give it the existing ID. After Completed, check that Back cannot reopen shipping.",
                "var receipt = new ShellPageRequest(new ReceiptViewModel(paymentId));\nvar result = await nav.ReplaceStackAsync(receipt, ct);"
            ],
            [
                "Обработать отказ|Handle a refusal",
                "Запретите уход с одного из шагов. Покажите ссылку на готовый чек и повторяйте только навигацию. ShowReceiptLink — действие вашего интерфейса.|Block leaving one step. Offer a link to the existing receipt and retry only navigation. ShowReceiptLink is your own UI action.",
                "if (result == NavigationResult.Rejected)\n{\n    ShowReceiptLink(paymentId);\n}"
            ]
        ],
        "troubleshooting": "Если обработчик NavigatedTo выбросил исключение, новая страница уже может быть корневой. Проверьте текущую страницу перед повтором.|If NavigatedTo throws, the new page may already be the root. Check the current page before retrying."
    },
    {
        "id": "section-return",
        "guide": "back",
        "icon": "route",
        "title": "Вернуться из настроек в исходный раздел|Return from settings to the originating section",
        "scenario": "Для отправки заявки требуется подпись. Пользователь открывает её параметры в разделе настроек и хочет вернуться к недописанной заявке. Сначала ему нужно пройти назад историю настроек, а с её первого экрана попасть в исходный раздел.|Submitting a request requires a signature. The user opens signature settings and wants to resume the draft. Back should retrace Settings first and return to the request from its root.",
        "desc": "PageOptions задаёт обратный путь для конкретного межсекционного перехода.|PageOptions controls the return path for one cross-section navigation.",
        "behavior": "Section указывает раздел назначения. ReturnToPreviousSectionOnBack запоминает, откуда открыли страницу.|Section selects the destination. ReturnToPreviousSectionOnBack remembers where the page was opened from.",
        "purpose": "Так одна и та же настройка доступна из разных рабочих процессов без жёсткой ссылки на заявку.|The same setting can serve multiple workflows without a hardcoded link to a request.",
        "steps": "Задайте разделу идентификатор settings. Создайте запрос из текущего раздела и включите возврат только для этого перехода.|Give the destination the ID settings. Create a request in the current section and enable return for this transition only.",
        "exampleTitle": "Открыть настройки из заявки|Open settings from a request",
        "sections": [
            [
                "Открыть настройки из заявки|Open settings from a request",
                "Задайте DataTemplate для SignatureViewModel. Первый Back снимает страницу подписи. Если под ней есть ещё страницы, пройдите их до корня настроек. Следующий Back вернёт к заявке. Вызывайте PushAsync до ручного переключения разделов, пока источник ещё активен.|Define a DataTemplate for SignatureViewModel. The first Back pops the signature page. Pop any earlier pages until you reach the settings root. The next Back returns to the request. Call PushAsync while the source is still active, before any manual section switch.",
                "var request = new ShellPageRequest(new SignatureViewModel())\n{\n    Options = new PageOptions\n    {\n        Section = new ShellSectionId(\"settings\"),\n        ReturnToPreviousSectionOnBack = true\n    }\n};\nawait nav.PushAsync(request, ct);"
            ],
            [
                "Проверить обычный переход|Compare regular navigation",
                "Откройте настройки без флага. Back теперь работает с историей настроек. Сравните с первым вариантом на той же исходной заявке.|Open settings without the flag. Back now follows the settings history. Compare it with the first option from the same request.",
                "await nav.PushAsync(new ShellPageRequest(new SignatureViewModel())\n{\n    Options = new PageOptions { Section = new ShellSectionId(\"settings\") }\n}, ct);"
            ]
        ],
        "troubleshooting": "Проверьте точное совпадение Id раздела и убедитесь, что Back сначала не обрабатывает открытая форма.|Check that the section ID matches exactly and that an open form is not consuming Back first."
    },
    {
        "id": "menu-history",
        "guide": "layouts",
        "icon": "panels",
        "title": "Сменить собственное меню на Rail без потери истории|Switch a custom menu to Rail without losing history",
        "scenario": "Человек открыл товар на телефоне и повернул устройство. Места стало больше, и нижнее меню можно заменить боковым. Важно, чтобы карточка не закрылась, а первый Back по-прежнему вернул к каталогу.|A shopper rotates the phone while reading product details. There is now room for a side menu. The product should stay open and a single Back should still lead to the catalog.",
        "desc": "NavigationLayouts выбирает компоновку по ширине оболочки. MenuTemplate меняет представление меню одного варианта.|NavigationLayouts chooses a layout from shell width. MenuTemplate customizes the menu for one layout.",
        "behavior": "Оба варианта обращаются к одним разделам. Смена шаблона меню не требует повторного PushAsync.|Both layouts use the same sections. Changing the menu template requires no extra PushAsync.",
        "purpose": "Если создавать по оболочке для каждой ширины, придётся самостоятельно переносить текущий раздел и стеки.|Separate shells per width would require transferring the selection and stacks yourself.",
        "steps": "Объявите шаблон Compact в ресурсах окна. Поместите оба правила на один AppShell. Укажите порог в DIP и оставьте коллекцию разделов общей.|Declare Compact in window resources. Put both rules on one AppShell. Set a DIP threshold and keep one collection of sections.",
        "exampleTitle": "До 720 DIP|Below 720 DIP",
        "sections": [
            [
                "До 720 DIP|Below 720 DIP",
                "Вставьте штатный презентер в собственную рамку. Он оставляет оболочке создание пунктов и обработку переполнения.|Put the built-in presenter inside a custom border. The shell still creates the items and handles overflow.",
                "<DataTemplate x:Key=\"Compact\">\n  <Border CornerRadius=\"20\" Padding=\"8\" Background=\"#5444CB\">\n    <shell:NavigationItemsPresenter />\n  </Border>\n</DataTemplate>"
            ],
            [
                "От 720 DIP|At 720 DIP and above",
                "Откройте карточку при ширине 719 DIP. Увеличьте ширину до 720 и нажмите Back. Должен открыться каталог, без второй копии карточки.|Open an item at 719 DIP. Resize to 720 and press Back. Expect the catalog without a duplicate item page.",
                "<shell:AppShell.NavigationLayouts>\n  <shell:NavigationLayout Menu=\"Bar\" Placement=\"Bottom\"\n      MenuTemplate=\"{StaticResource Compact}\" />\n  <shell:NavigationLayout MinWidth=\"720\" Menu=\"Rail\"\n      Placement=\"Left\" Width=\"72\" />\n</shell:AppShell.NavigationLayouts>"
            ]
        ],
        "troubleshooting": "Если при переходе границы теряется черновик, проверьте, где создаются сессия и страницы. Не создавайте их в обработчике изменения размера.|If a draft disappears at the boundary, check where the session and pages are created. Keep creation out of resize handlers."
    },
    {
        "id": "document-window",
        "guide": "windows",
        "icon": "desktop",
        "title": "Открыть второй документ в независимом окне|Open another document in an independent window",
        "scenario": "Для сверки сметы и договора бухгалтеру приходится постоянно переключаться между документами. Откроем договор рядом. Переход к приложению договора и закрытие второго окна не должны менять положение в смете.|An accountant keeps switching between an estimate and a contract. Open the contract alongside the estimate. Navigating its appendix or closing its window should leave the estimate in place.",
        "desc": "ShellWindows создаёт окно по запросу приложения и передаёт ему собственную сессию.|ShellWindows creates a window from an application request and passes a dedicated session to it.",
        "behavior": "Окно связывает свою оболочку с полученной сессией. Общим может оставаться хранилище документов.|The window binds its shell to the supplied session. Both windows can still share a document store.",
        "purpose": "У каждого окна своя история. Закрытие договора не требует возвращать смету к сохранённой странице.|Each window owns its history. Closing the contract requires no navigation in the estimate window.",
        "steps": "В слое представления задайте фабрику DocumentWindow. Второй аргумент конструктора используйте как Session внутреннего AppShell. Передавайте идентификатор документа вместо готового контрола.|Define a DocumentWindow factory in the presentation layer. Use the second constructor argument as the inner AppShell session. Pass a document ID rather than an existing control.",
        "exampleTitle": "Создать окно|Create the window",
        "sections": [
            [
                "Создать окно|Create the window",
                "В этом примере идентификатор — Guid. Конструктор DocumentWindow создаёт представление документа. Сессия возвращается сразу после открытия.|Here the identifier is a Guid. The DocumentWindow constructor builds the document view. The session is returned when the window opens.",
                "var windows = new ShellWindows<Guid>(\n    (id, session) => new DocumentWindow(id, session));\nvar contract = windows.Open(contractId, out var closed);"
            ],
            [
                "Дождаться закрытия|Wait for closure",
                "Откройте вложение во втором окне. Проверьте Back в обоих окнах по отдельности. Если после закрытия нужно обновить список, дождитесь closed в асинхронном методе.|Open the appendix in the second window. Test Back in each window independently. Await closed in an async method if the list needs a refresh after closure.",
                "await closed;\nawait ReloadDocumentListAsync();"
            ]
        ],
        "troubleshooting": "Если окна переключаются вместе, проверьте, не привязаны ли обе оболочки к одной сессии из корневого контейнера. Для мобильного приложения используйте отдельную страницу.|If both windows navigate together, check whether both shells bind to the same root session. Use a separate page on mobile."
    },
    {
        "id": "adaptive-address",
        "guide": "dialogs",
        "icon": "panels",
        "title": "Показать одну форму в Dialog и BottomSheet|Use one form in a dialog and a bottom sheet",
        "scenario": "Адрес редактируют и на телефоне, и на компьютере. На телефоне поля удобнее разместить снизу, а на широком экране — в компактном диалоге. Если пользователь растянет окно во время ввода, уже набранная строка должна сохраниться.|People edit an address on phones and desktops. A sheet suits a narrow screen and a compact dialog suits a wide one. Resizing mid-edit must preserve the typed text.",
        "desc": "ModalPresentation.Adaptive связывает две формы показа с одним порогом ширины в DIP.|ModalPresentation.Adaptive associates two presentation modes with a width threshold in DIP.",
        "behavior": "IModalService получает одну зарегистрированную форму и начальный адрес. Оболочка выбирает способ показа, а вызывающий код получает одинаковый тип результата.|IModalService receives one registered form and the original address. The shell selects a presentation while the caller receives the same result type.",
        "purpose": "Одна ViewModel отвечает за ввод и проверку адреса. Правила валидации не расходятся между двумя версиями интерфейса.|A single ViewModel handles input and validation. Validation rules stay consistent across both presentations.",
        "steps": "Зарегистрируйте DeliveryAddress с входом и результатом string, как в SampleApp. Передайте политику в вызов Modals и обновляйте адрес только после подтверждения.|Register DeliveryAddress with string input and output as in SampleApp. Pass the policy to Modals and update the address only on confirmation.",
        "exampleTitle": "Открыть форму при 699 DIP|Open the form at 699 DIP",
        "sections": [
            [
                "Открыть форму при 699 DIP|Open the form at 699 DIP",
                "Первый режим после порога применяется к узкой области. При 699 DIP форма появится снизу. В отдельном прогоне отмените ввод и убедитесь, что исходный адрес сохранился.|The first placement after the threshold applies to narrow hosts. At 699 DIP the form slides up. Cancel and check that the original address survives.",
                "var mode = new ModalPresentation.Adaptive(\n    700, ModalPlacement.BottomSheet, ModalPlacement.Dialog);\nvar result = await session.Modals.ShowAsync(\n    AppShellOverlays.DeliveryAddress, address, mode);"
            ],
            [
                "Подтвердить при 700 DIP|Confirm at 700 DIP",
                "Введите адрес и, не закрывая форму, увеличьте ширину AppShellOverlayHost с 699 до 700 DIP. Проверьте, что введённый текст сохранился. На границе открывается диалог. Подтверждённая строка приходит в Completed независимо от размещения.|Type an address and resize AppShellOverlayHost from 699 to 700 DIP with the form open. Check that the input survives. At the threshold a dialog opens. Either placement returns the confirmed string in Completed.",
                "if (result is OverlayResult<string>.Completed accepted)\n{\n    address = accepted.Value;\n}"
            ]
        ],
        "troubleshooting": "Если при любой ширине появляется диалог, проверьте, что вызываете Modals с политикой Adaptive. Прямой вызов Dialogs уже фиксирует способ показа.|If every width opens a dialog, check that you call Modals with Adaptive. Calling Dialogs directly fixes the presentation."
    },
    {
        "id": "child-draft",
        "guide": "dialogs",
        "icon": "layers",
        "title": "Сохранить черновик при выборе адреса из справочника|Keep a draft while choosing a saved address",
        "scenario": "В накладной уже три позиции. Оператор открывает справочник адресов и решает ничего не менять. По возвращении должны сохраниться и прежний адрес, и все строки накладной.|A waybill already has three items. The operator browses the address book and changes nothing. On return, the original address and all three items must remain.",
        "desc": "Дочерняя форма открывается через контекст текущей формы. Её результат относится только к выбору адреса.|The current form context opens a child form. Its result represents the address selection alone.",
        "behavior": "Hide временно скрывает родителя. KeepVisible оставляет его на экране. В обоих случаях родительский черновик продолжает существовать.|Hide temporarily conceals the parent. KeepVisible leaves it on screen. Both preserve the parent draft.",
        "purpose": "При отмене выбора достаточно сохранить прежний адрес. Закрывать накладную и собирать её заново не нужно.|Canceling selection keeps the previous address. The waybill stays open throughout.",
        "steps": "Сопоставьте сгенерированные цели Waybill и AddressBook в настройке окна. В команде родительской ViewModel передайте текущий адрес как строку и дождитесь результата.|Map generated Waybill and AddressBook targets in window setup. In the parent ViewModel command pass the current address as a string and await the selection.",
        "exampleTitle": "Скрыть накладную|Hide the waybill",
        "sections": [
            [
                "Скрыть накладную|Hide the waybill",
                "Для длинного справочника освободите место. Для KeepVisible обе формы должны быть фиксированными Dialog, а шаблон хоста должен содержать презентер родительской формы. Иначе вернётся UnsupportedPresentation. Настройка относится к этой паре форм.|Give a long directory more room. KeepVisible requires two fixed dialogs and a parent presenter in the host template. Otherwise expect UnsupportedPresentation. This setting applies to this pair of forms.",
                "session.Forms.Present(AppShellOverlays.Waybill,\n    AppShellOverlays.AddressBook, ModalPresentation.Dialog,\n    ParentModalVisibility.Hide);"
            ],
            [
                "Применить только выбранный адрес|Apply only the selected address",
                "Укажите количество товара и откройте справочник. Сначала отмените выбор, затем выберите другой адрес. В обоих случаях количество должно сохраниться.|Enter a quantity and open the directory. Cancel once, then choose a different address. The quantity should survive both attempts.",
                "var result = await _context.ShowChildAsync(\n    AppShellOverlays.AddressBook, Address, ct);\nif (result is OverlayResult<string>.Completed chosen)\n{\n    Address = chosen.Value;\n}"
            ]
        ],
        "troubleshooting": "Если адрес изменяется даже после отмены, проверьте, не редактирует ли дочерняя форма общий объект напрямую. Передайте копию изменяемых данных.|If canceling still changes the address, check for shared mutable data. Give the child a copy to edit."
    },
    {
        "id": "toast-hover",
        "guide": "toasts",
        "icon": "bell",
        "title": "Дать время прочитать уведомление|Give people time to read a notification",
        "scenario": "После экспорта появляется уведомление с длинным путём к файлу. Оно исчезает, пока человек читает вторую строку. Дадим ему возможность задержать сообщение наведением, не увеличивая время показа остальных уведомлений.|An export shows a long file path that disappears halfway through reading. Let the reader pause this message by hovering without extending the duration of all notices.",
        "desc": "PauseToastsOnHover управляет временем показа истекающих уведомлений в конкретном хосте.|PauseToastsOnHover controls timed notifications within one host.",
        "behavior": "При наведении отсчёт приостанавливается. Когда указатель покидает уведомление, расходуется оставшееся время.|Hovering pauses the countdown. Leaving the notification resumes the remaining time.",
        "purpose": "Пауза позволяет дочитать сообщение без увеличения времени показа всех остальных уведомлений.|Readers gain extra time without extending the duration of every other notification.",
        "steps": "Включите флаг на существующем хосте. Покажите тост на четыре секунды. Через секунду наведите мышь и удерживайте её пять секунд.|Enable the flag on the existing host. Show a four-second toast. After a second, hover for five seconds.",
        "exampleTitle": "Включить паузу в окне|Enable hover pause",
        "sections": [
            [
                "Включить паузу в окне|Enable hover pause",
                "По умолчанию флаг выключен. Измените открывающий тег существующего хоста, сохранив его содержимое и привязку Session.|The flag defaults to false. Update the existing host opening tag, retaining its content and Session binding.",
                "<hosting:AppShellOverlayHost Session=\"{Binding Session}\"\n    PauseToastsOnHover=\"True\">\n  <!-- AppShell -->\n</hosting:AppShellOverlayHost>"
            ],
            [
                "Проверить остаток времени|Check the remaining time",
                "После ухода указателя тост должен оставаться видимым примерно три секунды. Повторите без паузы и сравните время закрытия.|After the pointer leaves, expect about three more seconds of visibility. Disable pausing and compare dismissal times.",
                "await session.Toasts.ShowAsync(filePath, TimeSpan.FromSeconds(4), ct);"
            ]
        ],
        "troubleshooting": "На сенсорном экране наведение недоступно. Оставьте путь к файлу в истории экспорта, чтобы его можно было найти и после закрытия тоста.|Touchscreens lack mouse hover. Keep the path in export history so it remains accessible after dismissal."
    },
    {
        "id": "toast-overload",
        "guide": "toasts",
        "icon": "bell",
        "title": "Сохранить сообщение при переполнении очереди|Keep a message when the toast queue fills up",
        "scenario": "После синхронизации сразу несколько задач сообщают об ошибках. Когда очередь уведомлений полна, одна из них может остаться незамеченной. Сохраним каждую ошибку в журнале и покажем счётчик пропущенных сообщений.|Several jobs report errors after sync. A full notification queue can hide one of them. Record every error in the log and count notices the user missed.",
        "desc": "MaxVisibleToasts ограничивает число видимых уведомлений. MaxPendingToasts отдельно ограничивает очередь ожидания.|MaxVisibleToasts limits visible notifications. MaxPendingToasts separately limits the waiting queue.",
        "behavior": "Когда новый тост нельзя ни показать, ни поставить в очередь, ShowAsync возвращает OverlayDismissal.QueueFull.|When a new toast cannot be shown or queued, ShowAsync returns OverlayDismissal.QueueFull.",
        "purpose": "Приложение может показать счётчик непрочитанных ошибок. Пользователь сам откроет журнал, когда закончит работу.|The app can display an unread error count. Users can inspect the log after finishing their current task.",
        "steps": "Сначала внесите ошибку в журнал приложения. Затем запросите уведомление и отдельно обработайте отказ. Для проверки оставьте одно место без очереди.|Write the error to the application log first. Then request a toast and handle rejection separately. Test with one slot and no waiting queue.",
        "exampleTitle": "Занять единственное место|Occupy the only slot",
        "sections": [
            [
                "Занять единственное место|Occupy the only slot",
                "Задайте эти значения существующему хосту. Покажите обычный длительный тост и до его закрытия отправьте второй обычный тост из другой команды.|Set these values on the existing host. Display a long timed toast and trigger another ordinary toast from a separate command before the first closes.",
                "host.MaxVisibleToasts = 1;\nhost.MaxPendingToasts = 0;"
            ],
            [
                "Обработать QueueFull|Handle QueueFull",
                "Errors и UnreadCount принадлежат приложению. После отказа в журнале должна быть одна запись. Не отправляйте ещё один тост об отказе в ту же очередь.|Errors and UnreadCount belong to the app. Expect one log entry after rejection. Avoid posting a rejection notice to the same full queue.",
                "Errors.Add(message);\nvar reason = await session.Toasts.ShowAsync(\n    message, TimeSpan.FromSeconds(6), ct);\nif (reason == OverlayDismissal.QueueFull)\n{\n    UnreadCount++;\n}"
            ]
        ],
        "troubleshooting": "Если вы дождались завершения первого ShowAsync, место уже освободилось. Для получения причины используйте ShowAsync вместо Notify.|Awaiting the first ShowAsync before the second call frees the slot. Use ShowAsync instead of Notify to observe dismissal reasons."
    }
]);
