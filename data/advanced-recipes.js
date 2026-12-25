'use strict';
const advancedRecipes = [
    {
        id: "account-switch",
        exampleTitle: "История при разрешённой и отклонённой смене аккаунта|Page history when an account switch succeeds or is rejected",
        guide: "navigation",
        icon: "shield",
        title: "Сменить аккаунт в рабочем разделе|Change accounts in a workspace",
        scenario: "Пользователь просматривает отчёт компании A и выбирает компанию B. История раздела всё ещё содержит документы A. Если хотя бы одна страница запрещает уход, сохраним историю и оставим компанию A выбранной.|A user switches from company A’s report to company B. The section history still contains A’s documents. If any page blocks navigation, keep the current history and leave company A selected.",
        desc: "ReplaceStackAsync заменяет стек одного раздела. Решение о смене пользователя и доступе к данным принимает приложение.|ReplaceStackAsync replaces one section stack. The application controls user identity and data access.",
        purpose: "Отказ редактора можно обработать до переключения выбранного аккаунта.|An editor can refuse before the account selector commits the change.",
        steps: "Подготовьте целевую страницу с явным идентификатором компании. Дождитесь перехода и обновите переключатель только при успехе.|Prepare the destination with an explicit company ID. Update the account selector only on success.",
        context: "Workspace — зарегистрированная страница с входом companyId. Этот пример рассчитан на один рабочий стек.|Workspace is registered with companyId input. This example covers a single workspace stack.",
        code: ["var result = await nav.ReplaceStackAsync(AppShellPages.Workspace, companyId, ct);\nif (result == NavigationResult.Completed)\n{\n    SelectedCompany = companyId;\n}\nelse\n{\n    ShowSwitchStatus(result);\n}"],
        cases: [["Разрешить|Allow",["A","B","Root B"],"После смены компании кнопка Back не вернёт к отчёту A.|After the switch, Back can no longer reopen company A’s report."],["Отказать|Refuse",["A","Rejected","A"],"Переключатель по-прежнему показывает компанию A.|Company A stays selected."]],
        verify: "После успешной замены проверьте Back и Forward. Повторите проверку, когда редактор запрещает уход со страницы.|Check Back and Forward after replacement. Repeat the test with the editor blocking navigation.",
        troubleshooting: "При Rejected старый стек сохранён. Если NavigatedTo выбросил исключение, сначала сверьте выбранную компанию с фактическим корнем, как в рецепте «Восстановиться после ошибки NavigatedTo». Замена не очищает другие разделы, кеши и снимки. При выходе завершайте старую сессию.|Rejected preserves the old stack. If NavigatedTo throws, reconcile the selected company with the actual root as in “Recover from a NavigatedTo failure”. Replacement leaves other sections, caches and snapshots intact. End the old session on logout."
    },
    {
        id: "hidden-guard",
        exampleTitle: "Переход с несохранёнными и сохранёнными правками|Navigation with unsaved and saved edits",
        guide: "navigation",
        icon: "shield",
        title: "Проверить, разрешает ли скрытый редактор замену стека|Check whether a hidden editor allows stack replacement",
        scenario: "Редактор договора скрыт под предпросмотром. Пока сотрудник смотрит документ, автосохранение обнаруживает конфликт. При открытии нового договора нужна проверка и скрытого редактора, иначе его правки пропадут вместе со старой историей.|A contract editor is hidden behind a preview when autosave detects a conflict. Opening another contract must check the hidden editor too or its changes could disappear with the old history.",
        desc: "Перед заменой стека AppShell проверяет страницы от верхней до корневой. При первом отказе проверка прекращается, а стек остаётся прежним.|Before replacing the stack, AppShell checks each page from the top down to the root. If a page blocks navigation, AppShell stops checking and leaves the stack intact.",
        purpose: "Один обработчик на предпросмотре не знает о черновике под ним.|A guard on the preview alone cannot account for the underlying draft.",
        steps: "Откройте предпросмотр, пока IsDirty равен false. Затем имитируйте конфликт в редакторе и запросите замену стека.|Open the preview while IsDirty is false. Then simulate a conflict in the editor and request stack replacement.",
        context: "В примере editor и preview — разные представления. В реальном приложении проверьте результаты обоих открытий.|editor and preview are separate views. Check both opening results in production.",
        code: ["draft.IsDirty = false;\nShellPageRequest edit = new ShellPageContent(editor,\n    CanLeaveAsync: token => ValueTask.FromResult(!draft.IsDirty));\nif (await nav.PushAsync(edit, ct) != NavigationResult.Completed) return;\nif (await nav.PushAsync(new ShellPageRequest(preview), ct) != NavigationResult.Completed) return;\ndraft.IsDirty = simulateConflict;\nvar status = await nav.ReplaceStackAsync(new ShellPageRequest(next), ct);"],
        cases: [["Есть правки|Dirty",["Preview","Editor","Rejected"],"Предпросмотр остаётся сверху.|Preview remains on top."],["Сохранено|Saved",["Preview","Editor","Root","Next"],"Если корень разрешит уход, останется новая страница.|If the root agrees, only the new page remains."]],
        verify: "После отказа нажмите Back и проверьте, что редактор и его текст сохранились.|After refusal press Back and inspect the editor text.",
        troubleshooting: "Если IsDirty был true с самого начала, проверка заблокирует уже открытие предпросмотра. Измените состояние после его появления.|If IsDirty was true from the start, the guard prevents the preview itself from opening. Change state after the preview appears.",
        photo: "page"
    },
    {
        id: "latest-selection",
        exampleTitle: "Выбор письма A и быстрое переключение с A на B|Selecting message A and switching quickly from A to B",
        guide: "regions",
        icon: "mail",
        title: "Отменить переход в регионе при выборе другого письма|Cancel pending navigation when the reader selects another message",
        scenario: "Пользователь открыл письмо A и сразу выбрал B. Правая колонка пока занята предыдущим переходом. Когда она освободится, нужно показать последнее выбранное письмо, не открывая по очереди все промежуточные.|A reader opens message A and immediately selects B. The right pane is still busy. When it becomes available, show the latest selection without walking through every intermediate one.",
        desc: "Каждый выбор получает собственный токен. Новый вызов отменяет предыдущее ожидание, а ReplaceStackAsync заменяет и открытые вложения.|Each selection owns a token. The next cancels the previous wait and ReplaceStackAsync replaces attachments too.",
        purpose: "В finally обнуляйте _pending, только если он всё ещё ссылается на current.|In finally, clear _pending only if it still refers to current.",
        steps: "Вызывайте OpenAsync из команд выбора на UI-потоке. Передавайте токен и в асинхронную загрузку данных, если она выполняется отдельно.|Invoke OpenAsync from selection commands on the UI thread. Propagate cancellation to any separate data load.",
        context: "Reader — подключённый NavigationRegion. Такой порядок используется в InboxViewModel в SampleApp.|Reader is an attached NavigationRegion. SampleApp uses this ordering in InboxViewModel.",
        code: ["private CancellationTokenSource? _pending;\n\nprivate async Task OpenAsync(MailMessage message)\n{\n    using var current = new CancellationTokenSource();\n    var previous = _pending;\n    _pending = current;\n    try\n    {\n        previous?.Cancel();\n        var status = await Reader.ReplaceStackAsync(AppShellPages.Message, message, current.Token);\n        if (!current.IsCancellationRequested) ShowStatus(status);\n    }\n    catch (OperationCanceledException) when (current.IsCancellationRequested)\n    {\n        // Superseded selection\n    }\n    finally\n    {\n        if (ReferenceEquals(_pending, current)) _pending = null;\n    }\n}"],
        cases: [["Один выбор|One selection",["A","Reader A"],"Показывается выбранное письмо.|The selected message opens."],["Быстрая смена|Fast switching",["A","B","Cancel A","Reader B"],"При успешном переходе в области останется B.|After a successful switch the region shows B."]],
        verify: "Задержите загрузку A. Выберите B, затем C и проверьте итоговый идентификатор.|Delay A. Select B then C and inspect the final ID.",
        troubleshooting: "Отмена не откатывает уже завершённый переход. При отказе B сверяйте выбор с фактическим содержимым.|Cancellation does not undo a committed transition. If B is refused, reconcile selection with actual content.",
        photo: "message"
    },
    {
        id: "forward-branch",
        exampleTitle: "История Forward после успешного и отклонённого перехода|Forward history after successful and rejected navigation",
        guide: "navigation",
        icon: "route",
        title: "Проверить, когда новый переход очищает историю Forward|Check when a new page clears Forward history",
        scenario: "Из статьи A читатель перешёл в B и вернулся назад. Стрелка «Вперёд» снова ведёт в B. Что произойдёт, если он откроет C? Разберём отдельно успешное открытие и отказ страницы покинуть A.|A reader opens B from A and goes back. Forward now points to B. What happens when they open C instead? Compare a successful navigation with a refusal to leave A.",
        desc: "Успешное новое открытие отбрасывает прежнюю ветку. Отклонённая попытка её сохраняет.|A successful new push discards the old branch. A refused attempt preserves it.",
        purpose: "Кнопка может читать CanGoForward своего стека без отдельного журнала приложения.|The button can read its stack’s CanGoForward without maintaining an application log.",
        steps: "Включите ForwardLimit у раздела. Откройте две зарегистрированные страницы с сохраняемым входом и вернитесь к первой.|Enable ForwardLimit on the section. Open two registered pages with retainable input and go back to the first.",
        context: "Пример начинается в B. Третья карточка открывается с идентификатором 3.|Start on B. The third item uses ID 3.",
        code: ["if (await nav.GoBackAsync(ct) != NavigationResult.Completed) return;\nvar before = nav.CanGoForward;\nvar status = await nav.PushAsync(AppShellPages.Product, 3, ct);\nvar after = nav.CanGoForward;"],
        cases: [["Успех|Success",["A → B","A","C","false"],"После открытия C команда «Вперёд» больше не ведёт к B.|After C opens, Forward no longer leads to B."],["Отказ|Refusal",["A → B","A","Rejected","true"],"Можно повторно открыть B через GoForwardAsync.|GoForwardAsync can reopen B."]],
        verify: "После Back убедитесь, что before равен true. При успешном открытии C значение after должно быть false, при отказе — true.|Check that before is true after Back. Expect after to be false if C opens and true if navigation is rejected.",
        troubleshooting: "Для произвольного готового контрола может не быть способа повторного создания. Используйте сгенерированную цель.|An existing control may lack a recreation path. Use a generated target.",
        photo: "inbox"
    },
    {
        id: "modal-queue",
        exampleTitle: "Очередь с одним свободным местом и полная очередь|One free slot and a full queue",
        guide: "dialogs",
        icon: "layers",
        title: "Ограничить очередь диалогов и панелей|Bound the modal queue",
        scenario: "Пока оператор правит накладную, приложение запрашивает подтверждение печати и отправки копии. Оба вопроса нельзя показывать одновременно. Оставим в очереди один, а для второго предложим ручное действие.|While an invoice is being edited, printing and sending a copy both need approval. Avoid stacking the prompts. Queue one and offer a manual action for the other.",
        desc: "MaxPendingModals ограничивает ожидающие корневые формы. Активная форма и её дочерние формы не занимают эти места.|MaxPendingModals caps waiting root forms. The active form and its children do not consume those slots.",
        purpose: "Оператор увидит один следующий запрос вместо длинной цепочки устаревших подтверждений.|The operator sees one follow-up instead of a chain of stale prompts.",
        steps: "Установите лимит в хосте. Сравните результат двух запросов из независимых команд при открытой форме.|Set the host limit. Compare two independent commands while another form is open.",
        context: "ConfirmDetailedAsync сохраняет причину отказа. Обычный ConfirmAsync вернул бы false.|ConfirmDetailedAsync preserves rejection details. ConfirmAsync would return false.",
        code: ["host.MaxPendingModals = 1;\nvar next = session.Dialogs.ConfirmDetailedAsync(\"Print invoice?\", ct);\nvar extra = await session.Dialogs.ConfirmDetailedAsync(\"Send copy?\", ct);\nif (extra is OverlayResult<bool>.Closed(OverlayDismissal.QueueFull))\n{\n    OfferManualSend();\n}\nawait next;"],
        cases: [["Первый|First",["Active","Waiting","Print"],"Вопрос о печати появится, когда закроется текущая форма.|The print prompt appears after the current dialog closes."],["Следующий|Next",["Active + Waiting","QueueFull"],"Приложение предлагает отправить копию позже.|The app offers manual sending later."]],
        verify: "Пока накладная открыта, запросите печать, затем отправку копии. Убедитесь, что второй запрос вернул QueueFull, а после закрытия накладной открылся диалог печати.|With the invoice open, request printing and then sending a copy. Check that the second request returns QueueFull and that closing the invoice opens the print prompt.",
        troubleshooting: "Не ожидайте next внутри обработчика, который сам должен закрыть текущую форму. Для зависимого запроса используйте ShowChildAsync.|Never await next in the handler responsible for closing the active form. Use ShowChildAsync for dependent input.",
        photo: "dialog"
    },
    {
        id: "parent-visible",
        exampleTitle: "Применение новой ставки и закрытие формы без изменений|Applying a new rate and closing the form without changes",
        guide: "dialogs",
        icon: "layers",
        title: "Оставить счёт на экране при выборе ставки|Keep the invoice visible while selecting a rate",
        scenario: "Бухгалтер выбирает налоговую ставку и сверяется с итоговой суммой на счёте. Если полностью скрыть счёт, придётся запоминать цифры. Оставим его видимым за окном выбора, пока ввод принимает только верхняя форма.|An accountant checks an invoice total while choosing a tax rate. Hiding the invoice forces them to memorize the number. Keep it visible behind the picker while only the top dialog accepts input.",
        desc: "KeepVisible сохраняет представление родителя позади дочернего диалога. Ввод получает верхняя форма.|KeepVisible keeps the parent behind the child dialog. The top form receives input.",
        purpose: "Пользователь сверяет расчёт без повторного открытия счёта.|The user can check the calculation without reopening the invoice.",
        steps: "Откройте обе формы как фиксированные Dialog. Передайте дочерней форме копию суммы и примените только подтверждённую ставку.|Use fixed dialogs for both forms. Pass the child a copy of the total and apply only a confirmed rate.",
        context: "InvoicesViewModel.EditAsync открывает счёт, а InvoiceViewModel.ChooseRateAsync — диалог выбора ставки. Rate возвращает decimal.|InvoicesViewModel.EditAsync opens the invoice. InvoiceViewModel.ChooseRateAsync opens the rate picker. Rate returns a decimal.",
        code: ["await session.Modals.ShowAsync(AppShellOverlays.Invoice, invoiceId, ModalPresentation.Dialog, ct);","var rate = await context.ShowChildAsync(AppShellOverlays.Rate, Total,\n    ModalPresentation.Dialog, ParentModalVisibility.KeepVisible, ct);\nif (rate is OverlayResult<decimal>.Completed chosen) Rate = chosen.Value;"],
        cases: [["Применить|Apply",["Invoice","Rate","Completed"],"Итог пересчитывается в родительской ViewModel.|The parent ViewModel recalculates the total."],["Закрыть|Dismiss",["Invoice","Rate","Closed"],"Текущая ставка сохраняется.|The current rate stays unchanged."]],
        verify: "Нажмите Back при выборе ставки. Должен закрыться только дочерний диалог.|Press Back in the rate picker. Only the child should close.",
        troubleshooting: "Нужен презентер родительского диалога в шаблоне хоста. Адаптивное размещение не считается фиксированным Dialog.|The host template needs a parent presenter. Adaptive placement is not a fixed dialog.",
        photo: "participants"
    },
    {
        id: "presentation-fallback",
        exampleTitle: "Неподдерживаемый режим показа и отмена открытия формы|Unsupported presentation and cancelled form opening",
        guide: "dialogs",
        icon: "panels",
        title: "Повторить открытие справочника, временно скрыв накладную|Retry the address picker with the waybill hidden",
        scenario: "На компьютере справочник открывается поверх видимой накладной. На телефоне накладная уже открыта снизу, и показать обе формы так же нельзя. Откроем справочник с временно скрытой накладной, но не станем повторять запрос, если пользователь сам его отменил.|A desktop directory can sit over a visible waybill. On a phone the waybill is already a sheet, so that presentation is unavailable. Retry with the parent hidden only when the mode is unsupported, never after user cancellation.",
        desc: "При UnsupportedPresentation диалог не открылся в выбранном режиме. Если пользователь закрыл уже открытый диалог, повторять запрос не нужно.|UnsupportedPresentation means the dialog could not open in the requested mode. If the user dismisses an open dialog, skip the retry.",
        purpose: "Только при этом отказе допустимо автоматически сменить размещение без повторного вопроса.|Only this rejection justifies automatically switching presentation here.",
        steps: "Подготовьте вход до запроса. Для повторной попытки используйте тот же контекст и Hide.|Prepare input before requesting. Reuse the context with Hide for one retry.",
        context: "В примере выбор адреса возвращает строку. Второй результат тоже требует проверки.|The picker returns a string. Inspect the second result too.",
        code: ["var target = AppShellOverlays.AddressBook;\nvar answer = await context.ShowChildAsync(target, Address,\n    ModalPresentation.Dialog, ParentModalVisibility.KeepVisible, ct);\nif (answer is OverlayResult<string>.Closed(OverlayDismissal.UnsupportedPresentation))\n{\n    answer = await context.ShowChildAsync(target, Address,\n        ModalPresentation.Dialog, ParentModalVisibility.Hide, ct);\n}\nif (answer is OverlayResult<string>.Completed ok) Address = ok.Value;"],
        cases: [["Нет поддержки|Unsupported",["KeepVisible","UnsupportedPresentation","Hide"],"Вторая попытка временно скрывает родителя.|The second attempt temporarily hides the parent."],["Отмена|Cancel",["Dialog","Cancelled","Stop"],"Приложение не открывает отменённую форму заново.|The canceled form does not reopen."]],
        verify: "Сравните число попыток для фиксированного диалога и панели. При пользовательской отмене повторов нет.|Count attempts for a fixed dialog and a sheet. Cancellation must never retry.",
        troubleshooting: "Не подменяйте этим обработчиком OwnerInactive. У такого запроса больше нет активного родителя.|Do not apply this fallback to OwnerInactive. That request lacks an active parent."
    },
    {
        id: "toast-owners",
        exampleTitle: "Уведомления при закрытии страницы и окна|Notifications when a page or window closes",
        guide: "toasts",
        icon: "bell",
        title: "Разделить уведомления страницы и окна|Separate page and window notifications",
        scenario: "Во время редактирования на экране появились подсказка о выделении и сообщение о завершении резервной копии. При закрытии документа первая уже бесполезна, а второе всё ещё важно. Разделим их по владельцам.|An editor shows a selection hint and a backup completion notice. Once the document closes, only the backup notice matters. Give each notice the right owner.",
        desc: "Уведомление ShellPageScope.Toasts закрывается при удалении страницы. Уведомление session.Toasts может оставаться на экране до закрытия окна или истечения таймера.|Removing the page dismisses its ShellPageScope.Toasts notification. A session.Toasts notification can stay visible until the window closes or the timer expires.",
        purpose: "Оба сообщения используют одну область показа с разными владельцами.|Both notices share a display host but have different owners.",
        steps: "Получите scope перед началом задачи. Для общих сообщений используйте сессию именно этого окна.|Capture the page scope before starting work. Use the same window’s session for general messages.",
        context: "Задайте MaxVisibleToasts не меньше 2. Покажите второе уведомление, пока первое ещё видно.|Set MaxVisibleToasts to at least 2. Show the second toast while the first is still visible.",
        code: ["var owner = await nav.GetCurrentPageScopeAsync(ct);\nif (owner is null) return;\nvar duration = TimeSpan.FromSeconds(30);\nowner.Toasts.Notify(\"Select a line\", duration);\nsession.Toasts.Notify(\"Backup complete\", duration);"],
        cases: [["Удалить страницу|Remove page",["Pop","Hint ends","Backup"],"Подсказка исчезает вместе со страницей. Сообщение о резервной копии может остаться до конца показа.|The hint disappears with the page. The backup notice can stay until its timeout."],["Закрыть окно|Close window",["Close","HostClosed"],"Хост больше не показывает ни одно сообщение.|Neither notice has a host anymore."]],
        verify: "Откройте редактор поверх корня, вызовите обе команды и вернитесь по Back до истечения таймера.|Push an editor, trigger both messages and press Back before timeout.",
        troubleshooting: "Переключение вкладки не равнозначно удалению страницы. Проверяйте именно снятие со стека.|Switching tabs differs from removal. Test an actual pop.",
        photo: "notice"
    },
    {
        id: "window-focus",
        exampleTitle: "Поток данных до и после переключения с окна A на B|Data stream before and after focus moves from window A to B",
        guide: "policies",
        icon: "life",
        title: "Приостановить поток в фоновом окне|Pause streaming in a background window",
        scenario: "В двух окнах открыты видеопотоки с датчиков. При переключении между окнами страницы остаются открытыми, поэтому оба потока продолжают работать. Оставим получение кадров только у активного окна.|Two windows display sensor video. Switching windows leaves both pages open, so both streams may keep running. Receive frames only in the active window.",
        desc: "StreamAsync получает кадры, только пока IsActive и IsWindowActive равны true.|StreamAsync receives frames only while both IsActive and IsWindowActive are true.",
        purpose: "Переключение окон может оставить выбранный раздел прежним.|Changing windows can leave the same section selected.",
        steps: "Создайте операцию в каждой ViewModel и добавьте в привязанный Lifecycle.|Create an operation per ViewModel and add it to the bound Lifecycle.",
        context: "Передайте токен StreamAsync источнику кадров.|Forward the StreamAsync token to the frame source.",
        code: ["var stream = LifecycleOperation.Create(StreamAsync)\n    .While(s => s.IsActive && s.IsWindowActive);\nLifecycle.Add(stream);"],
        cases: [["Окно A|Window A",["A active","A streaming"],"Поток A получает данные.|A receives frames."],["Окно B|Window B",["B active","Cancel A","Start B"],"Окно B начинает получать кадры. Приложение запрашивает остановку потока в окне A.|Window B starts receiving frames. The app asks the stream in window A to stop."]],
        verify: "Переключитесь из окна A в B и обратно. Убедитесь, что счётчик кадров растёт только в активном окне.|Switch from window A to B and back. Check that only the active window’s frame count increases.",
        troubleshooting: "Проверьте, что у окон разные экземпляры ViewModel.|Check for separate ViewModel instances."
    },
    {
        id: "manual-refresh",
        exampleTitle: "Отключение и повторное включение опроса|Turning polling off and back on",
        guide: "policies",
        icon: "life",
        title: "Отключить опрос из настроек|Toggle polling from settings",
        scenario: "Чтобы прочитать старое сообщение, пользователь выключает обновление ленты. Если он сменит раздел и вернётся, лента не должна самопроизвольно запуститься. Учтём и видимость страницы, и положение переключателя.|A reader pauses the feed to read an old message. Visiting another section and returning should not resume it automatically. Respect both page activity and the user’s switch.",
        desc: "ReevaluateOn проверяет условие While при изменении свойства.|ReevaluateOn checks While when the property changes.",
        purpose: "Опрос выполняется, только пока IsActive и AutoRefresh равны true.|Polling runs only while both IsActive and AutoRefresh are true.",
        steps: "Реализуйте INotifyPropertyChanged и вызывайте PropertyChanged при изменении AutoRefresh.|Implement INotifyPropertyChanged and raise PropertyChanged when AutoRefresh changes.",
        context: "Зарегистрируйте операцию один раз при создании ViewModel.|Register the operation once when creating the ViewModel.",
        code: ["var feed = LifecycleOperation.Create(ReadFeedAsync)\n    .While(s => s.IsActive && AutoRefresh)\n    .ReevaluateOn(this, nameof(AutoRefresh));\nLifecycle.Add(feed);","<ToggleSwitch IsChecked=\"{Binding AutoRefresh, Mode=TwoWay}\" />"],
        cases: [["Выключить|Disable",["true","false","Cancel"],"Отменяется опрос.|Polling is canceled."],["Включить|Enable",["false","true","IsActive"],"Скрытая страница дождётся активации.|An inactive page waits for activation."]],
        verify: "Отключите опрос и дважды смените раздел. Запросов быть не должно.|Disable polling and switch sections twice. Expect no requests.",
        troubleshooting: "Проверьте имя свойства и передачу токена в ReadFeedAsync.|Check the property name and cancellation propagation."
    },
    {
        id: "redirect-loop",
        exampleTitle: "Перенаправление с исключением для страницы входа и без него|Redirects with and without a login page exemption",
        guide: "dispatch",
        icon: "link",
        title: "Остановить цикл перенаправлений Deep Links|Stop redirect loops",
        scenario: "Пользователь открывает защищённую ссылку без авторизации. Вместо нужной страницы приложение показывает вход, но та же проверка отправляет экран входа на самого себя. Прервём этот цикл и предусмотрим ошибку для других зацикленных адресов.|A signed-out user opens a protected link. The app directs them to login, but the same check sends login back to itself. Prevent that loop and handle cycles between other destinations.",
        desc: "Intercept вызывается и для нового адреса. Лимит перенаправлений приводит к RedirectLoop.|Intercept runs for each redirect. Exhausting the limit yields RedirectLoop.",
        purpose: "Исключение для входа устраняет цикл заранее.|Exempting login prevents recursion.",
        steps: "Зарегистрируйте /login и защищённый путь. Для входа верните Allow.|Register /login and a protected route. Allow login directly.",
        context: "ShowLinkError показывает ошибку без новых переходов.|ShowLinkError displays an error without navigating.",
        code: ["nav.Links.Intercept = (match, token) =>\n    ValueTask.FromResult(match.Pattern == \"/login\" || IsSignedIn\n        ? DeepLinkDecision.Allow\n        : DeepLinkDecision.Redirect(new Uri(\"/login\", UriKind.Relative)));\nvar result = await nav.Links.OpenDetailedAsync(uri, ct);\nif (result.Status == DeepLinkStatus.RedirectLoop) ShowLinkError();"],
        cases: [["Пропустить проверку для входа|Exempt login page",["Private","Login","Allow"],"Откроется один экран входа.|One login screen opens."],["Без исключения|No exemption",["Login","Login","RedirectLoop"],"Цикл завершится отказом.|The loop ends in rejection."]],
        verify: "Настройте два маршрута, которые перенаправляют друг на друга. Откройте один из них и убедитесь, что по достижении лимита вернулся RedirectLoop.|Set up two routes that redirect to each other. Open either route and verify that the result is RedirectLoop when the redirect limit is reached.",
        troubleshooting: "Сравнивайте зарегистрированный Pattern, а не адрес с подставленными параметрами.|Compare the registered Pattern rather than a populated URI."
    },
    {
        id: "state-mismatch",
        exampleTitle: "Совместимый и устаревший снимки|Compatible and outdated snapshots",
        guide: "state",
        icon: "stack",
        title: "Обработать снимок старой версии|Handle an older snapshot",
        scenario: "После обновления приложения для открытия счёта нужны новые данные. В сохранённой сессии их ещё нет. Вместо загрузки несовместимого экрана определим проблемную страницу и предложим начать с чистого состояния.|A new release needs additional invoice data that an old session lacks. Identify the incompatible page and offer a fresh start instead of opening a broken screen.",
        desc: "RestoreVersion отмечает версию страницы. RestoreResult сообщает о несовпадении.|RestoreVersion identifies the page version. RestoreResult reports mismatches.",
        purpose: "При несовпадении версий декодирование завершается с VersionMismatch до изменения стеков. Если версии совпали, но восстановилась лишь часть страниц, проверьте IsPartial.|If the versions differ, decoding reports VersionMismatch before any stack changes. If the versions match but only some pages reopen, check IsPartial.",
        steps: "Оставьте RestoreKey прежним и измените версию при несовместимых изменениях.|Keep RestoreKey stable and bump the version for incompatible changes.",
        context: "Атрибут относится к странице. Второй блок выполняется в новой сессии.|Annotate the page. Run the second snippet in a fresh session.",
        code: ["[AppShellPage<InvoiceViewModel>(RestoreKey = \"invoice\", RestoreVersion = 2)]\npublic partial class InvoicePage : ContentPage\n{\n    public InvoicePage(InvoiceViewModel viewModel) => DataContext = viewModel;\n}","var report = await session.RestoreAsync(saved, codec, ct);\nif (report.VersionMismatch)\n{\n    OfferFreshStart(report.FailedKey);\n}\nelse if (report.IsPartial)\n{\n    RecoverPartial(report.FailedSection, report.FailedRegion);\n}\nelse if (report.Status != NavigationResult.Completed)\n{\n    ReportError(report);\n}"],
        cases: [["Совместимо|Compatible",["v2","v2","Restore"],"Версия страницы в снимке совпадает с зарегистрированной версией. Восстановление продолжается.|The saved page version matches the registered version, so restoration can proceed."],["Старый снимок|Old snapshot",["v1","v2","VersionMismatch"],"Проверьте FailedKey. Стеки остались без изменений.|Inspect FailedKey. The stacks remain unchanged."]],
        verify: "Загрузите снимок версии 1 при версии 2 с тем же ключом. Проверьте, что HasChanges и IsPartial равны false.|Load a version 1 snapshot with version 2 under the same key. Verify both HasChanges and IsPartial are false.",
        troubleshooting: "Если вы изменили RestoreKey, AppShell может не найти регистрацию страницы по старому ключу.|If you change RestoreKey, AppShell may fail to find the page registration under the old key."
    },
    {
        id: "account-keys",
        exampleTitle: "Переход в другой аккаунт и возврат к открытой карточке|Switching accounts and returning to an open record",
        guide: "options",
        icon: "layers",
        title: "Изолировать карточки двух аккаунтов|Isolate records by account",
        scenario: "Бухгалтер сравнивает документы № 17 из двух организаций. Если искать открытую страницу только по номеру, вместо второго документа появится первый. Будем различать карточки по организации и номеру вместе.|An accountant compares document 17 in two companies. Looking up an open page by number alone would bring back the wrong one. Match both company and document number.",
        desc: "По ключу навигатор ищет открытую карточку. По входным данным страница загружает документ.|The navigator uses the key to find an open page. The page uses its input to load the document.",
        purpose: "Для ключа и для входных данных страницы используйте один DocumentId с идентификатором организации и номером документа.|Include the company and document number in both the key and the page input.",
        steps: "Объявите адрес документа как тип со сравнением по значению.|Define a document address with value equality.",
        context: "Document принимает PageContext<DocumentId>.|Document receives PageContext<DocumentId>.",
        code: ["public readonly record struct DocumentId(Guid Account, int Number);","var id = new DocumentId(accountId, 17);\nvar options = PageOptions.ReuseExisting(id);\nvar result = await nav.PushAsync(AppShellPages.Document, id, options, ct);"],
        cases: [["A → B|A → B",["A/17","B/17","New"],"Другой аккаунт получает отдельную карточку.|Another account gets a separate page."],["B → A|B → A",["B/17","A/17","Reuse"],"Если карточка A/17 ещё в стеке, открывается тот же экземпляр.|If A/17 is still on the stack, the app reuses that page."]],
        verify: "Проверьте содержимое при одинаковых отображаемых названиях компаний.|Compare content when company display names match.",
        troubleshooting: "Ключ не заменяет проверку прав при загрузке.|A key cannot grant access to data."
    },
    {
        id: "back-region",
        exampleTitle: "Back в активной области Reader или Preview|Back with Reader or Preview active",
        guide: "regions",
        icon: "panels",
        title: "Передать Back нужной колонке|Direct Back to a specific column",
        scenario: "Сотрудник открыл по вложению в каждой колонке. Как сделать так, чтобы кнопка «Назад» в общей шапке закрыла правое вложение, даже если слева в фоне загрузился другой файл?|A reviewer has attachments open on both sides. A shared Back button should close the one on the right. How do you target that pane without letting a background load steal priority?",
        desc: "Activate выбирает регион для общего Back.|Activate selects the region for shared Back.",
        purpose: "Фоновая загрузка может не менять приоритет области.|A background push can leave routing priority unchanged.",
        steps: "Задайте ActivateRegion при открытии и вызовите Activate по команде выбора.|Set ActivateRegion when opening and call Activate on explicit selection.",
        context: "Здесь Reader подключён. Команда возврата выполняется отдельно, когда в области есть история.|Reader is attached. Run the back command separately while it has history.",
        code: ["var options = new PageOptions { ActivateRegion = false };\nawait Reader.PushAsync(AppShellPages.Document, id, options, ct);","Reader.Activate();\nvar result = await session.Navigation.GoBackAsync(ct);"],
        cases: [["Активировать|Activate",["Reader","Back","Pop"],"Если в истории Reader есть предыдущая страница, Back возвращает к ней.|If Reader has a previous page, Back returns to it."],["Оставить Preview активным|Keep Preview active",["Preview","Background push","Preview"],"Открытие само не активирует Reader.|The push itself does not activate Reader."]],
        verify: "Сравните Current.CurrentPageId в обеих областях до и после Back.|Compare Current.CurrentPageId in both regions around Back.",
        troubleshooting: "При NoHistory запрос Back может перейти на уровень выше. Если страница запрещает уход, Back останавливается.|If the region returns NoHistory, Back may continue at the next level. If the page blocks navigation, Back stops there."
    },
    {
        id: "queue-retry",
        exampleTitle: "Повтор перехода при прежнем выборе и отмена при новом|Retrying the same selection or cancelling after a new one",
        guide: "options",
        icon: "stack",
        title: "Повторить переход после перегрузки|Retry navigation after saturation",
        scenario: "После серии быстрых переходов последняя заявка не открылась. Пока приложение предлагало повтор, сотрудник уже выбрал другую строку. Повторять запрос можно только в том случае, если выбранная заявка осталась прежней.|A burst of navigation requests leaves the last ticket unopened. While the app offers a retry the user selects another row. Retry only if the original ticket is still selected.",
        desc: "QueueFull означает, что достигнут лимит запросов в очереди или незавершённых очисток.|QueueFull means the queue is full or too many cleanup operations are still pending.",
        purpose: "Если повторный запрос тоже вернул QueueFull, остановитесь.|If the retry also returns QueueFull, stop.",
        steps: "Запомните идентификатор до запроса. После подтверждения сверьте выбор.|Retain the ID before requesting. Recheck selection after confirmation.",
        context: "OfferRetryAsync возвращает решение пользователя. Вызывайте вне обработчика ухода.|OfferRetryAsync returns a user decision. Run outside a leave guard.",
        code: ["var id = SelectedId;\nvar status = await nav.PushAsync(AppShellPages.Ticket, id, ct);\nif (status == NavigationResult.QueueFull && await OfferRetryAsync(ct) && SelectedId == id)\n{\n    status = await nav.PushAsync(AppShellPages.Ticket, id, ct);\n}\nReport(status);"],
        cases: [["Выбор не изменился|Same selection",["QueueFull","Confirm","Retry"],"После подтверждения приложение ещё один раз пытается открыть ту же заявку.|After confirmation the app tries once more to open the same request."],["Новый выбор|Changed selection",["QueueFull","B","Stop"],"Старая карточка не откроется.|The obsolete request is not reopened."]],
        verify: "Смените выбор во время вопроса и посчитайте обращения к навигатору.|Change selection during the prompt and count navigator calls.",
        troubleshooting: "WhenPagesReleasedAsync ожидает очистки, но не гарантирует место в очереди.|WhenPagesReleasedAsync waits for cleanup but cannot guarantee queue capacity."
    },
    {
        id: "after-navigation",
        exampleTitle: "Ошибка до и после замены корневой страницы|Failure before and after root page replacement",
        guide: "navigation",
        icon: "shield",
        title: "Восстановиться после ошибки NavigatedTo|Recover from a NavigatedTo failure",
        scenario: "При открытии отчёта произошла ошибка, но заголовок нового экрана уже виден. Если сразу повторить переход, можно открыть отчёт ещё раз. Сначала определим, какая страница действительно находится в стеке и что требуется повторить.|A report failed to load, yet the new page title is already visible. Retrying navigation may open the report twice. First identify the committed page and decide what actually needs retrying.",
        desc: "Если NavigatedTo выбросит исключение после замены корня, прежний стек не восстановится.|If NavigatedTo throws after the root changes, the navigator does not restore the previous stack.",
        purpose: "Безусловный повтор может заново создать открытую страницу.|An unconditional retry could recreate an open page.",
        steps: "Сохраните ссылку на страницу и при известной ошибке проверьте фактический корень.|Keep the page reference and check the actual root on a known failure.",
        context: "Этот код работает во View. host — текущий NavigationPage. ReportLoadException определяет приложение.|This view code uses the current NavigationPage as host. ReportLoadException is app-defined.",
        code: ["var report = new ReportPage();\ntry\n{\n    var result = await nav.ReplaceStackAsync(new ShellPageRequest(report), ct);\n    ShowStatus(result);\n}\ncatch (ReportLoadException error)\n{\n    if (!ReferenceEquals(host.CurrentPage, report)) throw;\n    report.ShowRetry(error);\n}"],
        cases: [["До замены|Before commit",["Guard","Error","Old root"],"Старый корень доступен.|The old root remains."],["После замены|After commit",["Report","NavigatedTo","Retry"],"Повторите загрузку данных внутри открытого отчёта.|Retry data loading inside the visible report."]],
        verify: "В тесте вызовите исключение из NavigatedTo и проверьте CurrentPage и StackDepth.|Throw from NavigatedTo in a test and inspect CurrentPage and StackDepth.",
        troubleshooting: "По возможности вынесите ввод-вывод в Lifecycle и предоставьте RetryCommand.|Move fallible I/O into Lifecycle where possible and expose RetryCommand."
    },
    {
        id: "cancel-wait",
        exampleTitle: "Удаление запроса из очереди и ожидание подтверждения|Removing a queued request or waiting for confirmation",
        guide: "dialogs",
        icon: "layers",
        title: "Снять устаревший диалог из очереди|Withdraw a queued dialog",
        scenario: "Вопрос об отправке документа ждёт, пока человек закроет другую форму. За это время документ удалили. Уберём из очереди только устаревший вопрос, не прерывая работу с текущей формой.|A send confirmation waits behind another form. The document is deleted before that form closes. Withdraw only the obsolete prompt and leave the active form alone.",
        desc: "Токен привязан к запросу, поэтому отмена ожидания не закрывает соседнюю форму.|Cancellation belongs to one request and leaves the unrelated modal intact.",
        purpose: "После освобождения очереди пользователь не увидит устаревший вопрос.|A stale prompt will not appear once the queue clears.",
        steps: "Свяжите срок запроса с токеном документа. Проверьте подробный результат.|Link the request to document lifetime. Inspect the detailed result.",
        context: "При удалении документа сервис документов отменяет documentRemoved. Сохраните источник токена до завершения ожидания.|The document service cancels documentRemoved on deletion. Keep the token source alive until completion.",
        code: ["using var pending = CancellationTokenSource.CreateLinkedTokenSource(ct, documentRemoved);\nvar answer = await session.Dialogs.ConfirmDetailedAsync(\"Send document?\", pending.Token);\nif (answer is OverlayResult<bool>.Completed { Value: true })\n{\n    await SendIfPresentAsync(id, pending.Token);\n}"],
        cases: [["Удалить|Delete",["Queued","Cancelled","Skip"],"Ожидание заканчивается без отправки.|Waiting ends without sending."],["Оставить|Keep",["Queued","Visible","Confirm"],"Отправка требует явного согласия.|Sending needs explicit approval."]],
        verify: "Откройте блокирующий диалог и отмените второй запрос до закрытия первого.|Open a blocking dialog and cancel the second request before closing the first.",
        troubleshooting: "Перед отправкой заново проверьте наличие документа. Удаление могло совпасть с ответом.|Recheck document existence before sending. Deletion can race with confirmation."
    },
    {
        id: "popup-swap",
        exampleTitle: "Открытие Popup с доступным и недоступным якорем|Opening a popup with and without an available anchor",
        guide: "popups",
        icon: "panels",
        title: "Переключиться между двумя независимыми Popup|Switch between two standalone popups",
        scenario: "Пользователь открыл редактор названия и, не сохраняя правки, нажал кнопку выбора цвета. Решим, что делать с первым редактором, если второй открылся, и что изменится, если кнопка цвета исчезла с экрана.|A user opens the name editor and taps the color picker without saving. Compare what happens to the first editor when the picker opens and when its anchor disappears.",
        desc: "При открытии второго самостоятельного Popup прежний закрывается с Dismissed. Нужен доступный якорь.|Opening another standalone popup dismisses the previous one with Dismissed. The new anchor must be available.",
        steps: "Назначьте кнопкам разные PopupAnchorId. Не дожидайтесь закрытия первого перед вызовом второго.|Assign distinct PopupAnchorId values. Open the second before awaiting the first dismissal.",
        context: "Выполняйте блоки в разных командах. Вторая команда не должна ждать завершения первой. Название и цвет в примере имеют тип string.|Run the snippets in separate commands. The second must not await the first. Name and color are strings here.",
        code: ["var name = await nav.Popups.ShowAsync(\n    nameAnchor, AppShellOverlays.Rename, title, ct);\nif (name is OverlayResult<string>.Completed saved)\n{\n    Title = saved.Value;\n}","var color = await nav.Popups.ShowAsync(\n    colorAnchor, AppShellOverlays.Color, currentColor, ct);\nif (color is OverlayResult<string>.Closed(OverlayDismissal.AnchorUnavailable))\n{\n    ShowMissingAnchor();\n}\nelse if (color is OverlayResult<string>.Completed chosen)\n{\n    CurrentColor = chosen.Value;\n}"],
        cases: [["Два якоря|Both anchors",["Name","Color","Dismissed"],"Редактор названия закрывается с результатом Dismissed. Неподтверждённое название не применяется.|The name editor closes with Dismissed. The unconfirmed name is discarded."],["Нет якоря|Missing anchor",["Color","AnchorUnavailable"],"Кнопка выбора цвета исчезла. Палитра не открывается, цвет остаётся прежним.|The color button is gone, so the picker stays closed and the color stays the same."]],
        verify: "Уберите вторую кнопку перед повтором. Проверяйте ответы независимо, поскольку первый Popup может остаться открытым.|Remove the second button on retry. Inspect both tasks independently because the first may stay open.",
        troubleshooting: "Для активного модального Popup действует другая защита. Новый запрос может получить Replaced.|An active modal popup has different protection. The new request can receive Replaced."
    },
    {
        id: "owner-dialog",
        exampleTitle: "Удаление владельца формы и подтверждение заказа|Removing the form owner or approving the request",
        guide: "dialogs",
        icon: "layers",
        title: "Отменить запрос на согласование при удалении страницы заказа|Cancel an approval request when the order page is removed",
        scenario: "Сервис запросил согласование заказа. Пока вопрос ждал ответа, сотрудник закрыл карточку и открыл следующий заказ. Запрос от старой карточки нужно завершить, чтобы ответ не применился к новой.|A service asks for order approval. While the prompt is pending, the operator closes the order and opens another. End the old request so a late answer cannot approve a different order.",
        desc: "Сервис страницы связывает запрос со сроком жизни конкретного экземпляра.|The page service ties the request to that specific instance.",
        purpose: "Смена текущего заказа не должна направить старый ответ новому документу.|A stale answer must never target a newly selected order.",
        steps: "Получите scope до ожидания и сохраните id. Отправляйте подтверждение через owner.Dialogs.|Capture the scope and ID before waiting. Use owner.Dialogs for confirmation.",
        context: "Для демонстрации держите другую форму открытой, пока запрос ожидает.|Keep another modal open while this request waits.",
        code: ["var owner = await nav.GetCurrentPageScopeAsync(ct);\nif (owner is null) return;\nvar id = OrderId;\nvar reply = await owner.Dialogs.ConfirmDetailedAsync(\"Approve order?\", ct);\nif (reply is OverlayResult<bool>.Completed { Value: true })\n{\n    await ApproveAsync(id, ct);\n}"],
        cases: [["Удаление|Removal",["Owner removed","OwnerClosed"],"Заявка не утверждается.|No approval is sent."],["Подтверждение|Confirmation",["Visible","true","Approve"],"Приложение утверждает заказ по идентификатору, который сохранило до открытия диалога.|The app approves the order using the ID captured before the dialog opened."]],
        verify: "Удалите страницу владельца программно при ожидании и убедитесь, что ApproveAsync не вызван.|Remove the owning page programmatically during the wait and check that ApproveAsync never runs.",
        troubleshooting: "Back может закрыть сначала саму форму. Для проверки OwnerClosed нужно фактическое удаление владельца.|Back may close the dialog first. OwnerClosed requires actual owner removal."
    },
    {
        id: "policy-duration",
        exampleTitle: "Время показа по политике и по настройкам сессии|Display duration set by policy or by the session",
        guide: "toasts",
        icon: "bell",
        title: "Задать срок для тостов одной политики|Set a duration for one toast policy",
        scenario: "Сообщение о сохранении достаточно показать на три секунды. В уведомлении о проверке есть подробности, которые читают дольше. Назначим двенадцать секунд всем сообщениям этой категории, не передавая время при каждой отправке.|A save confirmation needs three seconds. Review notifications contain details that take longer to read. Give that category twelve seconds by default without passing a duration on every call.",
        desc: "Для текстового тоста без явного интервала применяется defaultDuration подходящей политики либо срок сессии.|A text toast with no explicit duration uses a matching policy default or the session default.",
        purpose: "Укажите ключ категории, чтобы выбрать политику для уведомления.|Use the category key to select the notification policy.",
        steps: "В OrderDesk из быстрого старта добавьте словарь OverlayTheme рядом с AppShellTheme. Замените содержимое Window хостом и оболочкой из второго фрагмента. В третьем фрагменте задайте политику до первого показа.|In the OrderDesk quick start, merge OverlayTheme next to AppShellTheme. Replace the Window content with the second snippet’s host and shell. Configure the policy before the first notification as shown in the third snippet.",
        context: "Первые два блока — XAML. В MainWindow.axaml добавьте префикс hosting из подсказки. В классе MainWindow замените старый конструктор и уберите OpenOrder. Окно владеет созданной здесь сессией.|The first two blocks are XAML. Add the hosting prefix from Setup to MainWindow.axaml. Replace the constructor in MainWindow and remove OpenOrder. The window owns the session created here.",
        code: ["<ResourceInclude Source=\"avares://AppShell.Avalonia/Themes/OverlayTheme.axaml\" />","<hosting:AppShellOverlayHost x:Name=\"host\" MaxVisibleToasts=\"2\">\n  <shell:AppShell x:Name=\"Shell\">\n    <sections:ShellSection Id=\"review\" Header=\"Review\">\n      <ContentPage Header=\"Review\">\n        <StackPanel Margin=\"24\" Spacing=\"12\">\n          <TextBlock Text=\"Notification timers\" FontSize=\"24\" />\n          <TextBlock Text=\"Saved · 3 s     Review requested · 12 s\" />\n          <Button Content=\"Show both\" Click=\"ShowBoth\" />\n        </StackPanel>\n      </ContentPage>\n    </sections:ShellSection>\n  </shell:AppShell>\n</hosting:AppShellOverlayHost>","private readonly ToastKey _review = new(\"review\");\nprivate readonly AppShellSession _session = new()\n{\n    DefaultToastDuration = TimeSpan.FromSeconds(3)\n};\n\npublic MainWindow()\n{\n    InitializeComponent();\n    host.Session = Shell.Session = _session;\n    host.ToastStackPolicy = ToastStackPolicies.Custom(\n        appliesTo: item => item.Key == _review,\n        defaultDuration: TimeSpan.FromSeconds(12),\n        decide: (snapshot, token) => new ToastStackPlan(\n            snapshot.Items.Select(item => item.Id).ToArray(), []));\n    Closed += async (_, _) => await _session.DisposeAsync();\n}\n\nprivate async void ShowBoth(object? sender, RoutedEventArgs e)\n{\n    var audit = _session.Toasts.ShowAsync(_review, \"Review requested\");\n    _session.Toasts.Notify(\"Saved\");\n    await audit;\n}"],
        cases: [["Проверка|Review",["review","Policy","12 s"],"Для уведомлений review действует отдельное правило показа на 12 секунд.|The review policy keeps this notification visible for 12 seconds."],["Сохранение|Save",["Saved","Session","3 s"],"Для сообщения Saved нет отдельного правила, поэтому действуют стандартные 3 секунды сессии.|Saved has no matching policy, so the session default of 3 seconds applies."]],
        verify: "Передайте явные пять секунд в ShowAsync и проверьте приоритет над политикой.|Pass five seconds explicitly to ShowAsync and check it overrides the policy.",
        troubleshooting: "Здесь показаны только текстовые уведомления. Для тостов с полем ввода проверьте длительность отдельно.|This example covers text notifications only. Check the duration separately for toasts with an input field.",
    },
    {
        id: "share-uri",
        exampleTitle: "Ссылка на заказ с указанием вкладки и без неё|Order links with and without a tab name",
        guide: "binding",
        icon: "link",
        title: "Поделиться ссылкой на вкладку заказа|Share a link to an order tab",
        scenario: "Коллега просит показать оплату заказа № 42. Если отправить ссылку только на заказ, ему придётся искать нужную вкладку. Соберём адрес из текущей карточки так, чтобы открылась сразу оплата.|A colleague asks about payment for order 42. A link to the order alone leaves them searching for the tab. Build a link that opens the payment view directly.",
        desc: "CreateUri строит адрес из зарегистрированного шаблона и типизированного входа. Имя выбирает вариант ссылки.|CreateUri formats a registered pattern with typed input. The name selects the link variant.",
        purpose: "Для создания и разбора ссылки используется один шаблон.|The same route pattern is used to build and parse the link.",
        steps: "Добавьте атрибуты на существующую OrderPage. Передайте OrderLink в сгенерированную цель при создании адреса.|Annotate the existing OrderPage. Pass OrderLink to its generated target when building the address.",
        context: "OrderViewModel принимает PageContext<OrderLink>. Интерпретация Tab остаётся в приложении.|OrderViewModel accepts PageContext<OrderLink>. The app interprets Tab.",
        code: ["public sealed record OrderLink(int Id, string? Tab = null);","[AppShellPage<OrderViewModel>]\n[DeepLink(\"/orders/{id:int}/{tab?}\", Name = \"details\")]\npublic partial class OrderPage : ContentPage\n{\n    public OrderPage(OrderViewModel viewModel) => DataContext = viewModel;\n}","var input = new OrderLink(42, \"payments\");\nvar uri = nav.Links.CreateUri(AppShellPages.Order, input, \"details\");\nif (nav.Links.TryResolve(uri, out var match) && match.Input is OrderLink parsed)\n{\n    Preview(parsed.Id, parsed.Tab);\n}"],
        cases: [["С вкладкой|With tab",["42 + payments","/orders/42/payments"],"Из адреса приложение получает номер заказа 42 и имя вкладки payments.|The URL resolves to order 42 and the payments tab."],["Без вкладки|No tab",["42","/orders/42"],"Приложение выбирает начальную вкладку.|The app chooses the default tab."]],
        verify: "Сравните исходный и восстановленный OrderLink для обоих вариантов.|Compare original and parsed OrderLink for both variants.",
        troubleshooting: "Относительный URI работает внутри приложения. Внешний запуск требует настройки платформы.|A relative URI works internally. External activation requires platform setup."
    },
    {
        id: "multi-filter",
        exampleTitle: "Одна и две метки в параметрах ссылки|One or two tags in the query string",
        guide: "binding",
        icon: "link",
        title: "Восстановить несколько фильтров из одной ссылки|Restore multiple filters from one link",
        scenario: "Покупатель сохранил ссылку на синие вещи большого размера. Если прочитать только одну метку из адреса, выдача окажется слишком широкой. Вернём в фильтр оба выбранных значения.|A shopper bookmarked large blue items. Reading only one tag would broaden the results. Restore both filter values from the link.",
        desc: "Все значения параметра tag попадают в один массив. Если прочитать только первое значение, часть фильтра потеряется.|All values of the tag parameter go into one array. Taking only the first loses a filter.",
        purpose: "Одинаковое имя параметра сохраняет значения без собственного формата с разделителями.|The same parameter name carries multiple values without a custom delimiter.",
        steps: "Задайте типизированный вход с массивом и привяжите его через DeepLinkBinding к зарегистрированному пути.|Use typed array input and bind it to a route with DeepLinkBinding.",
        context: "OpenCatalogAsync получает массив строк и токен. Результат метода — Task<NavigationResult>.|OpenCatalogAsync takes a string array and token and returns Task<NavigationResult>.",
        code: ["nav.Links.MapRoute(\"/catalog\",\n    new DeepLinkBinding<string[]>(values => values.GetArray<string>(\"tag\")),\n    (tags, token) => OpenCatalogAsync(tags, token));","var link = new Uri(\"/catalog?tag=blue&tag=large\", UriKind.Relative);\nvar result = await nav.Links.OpenDetailedAsync(link, ct);"],
        cases: [["Одна метка|One tag",["tag=blue","[blue]"],"Получен массив из одного элемента.|One array item is returned."],["Две метки|Two tags",["blue + large","[blue, large]"],"Оба значения переданы обработчику.|Both values reach the handler."]],
        verify: "Проверьте размер массива и порядок элементов. Затем попробуйте метку с пробелом в кодировке URI.|Check array size and order. Then try a URI-encoded tag containing a space.",
        troubleshooting: "При ошибке проверьте типизированный binding и настройку дубликатов для одиночных параметров.|If parsing fails, check the typed binding and duplicate rules for scalar parameters."
    },
    {
        id: "link-preview",
        exampleTitle: "Адрес по шаблону и неизвестный путь|A matching URI and an unknown path",
        guide: "links",
        icon: "search",
        title: "Проверить ссылку до перехода|Preview a link without navigating",
        scenario: "Когда пользователь вставляет ссылку, покажите, какой экран откроется. Если адрес неизвестен, отключите кнопку открытия.|When someone pastes a URL, preview the destination and disable Open for unknown links.",
        desc: "Matches проверяет, подходит ли адрес под шаблон и можно ли разобрать параметры. TryResolve также возвращает сведения о найденном маршруте.|Matches checks whether the URI fits a route pattern and its parameters can be parsed. TryResolve also returns details about the route.",
        purpose: "Предварительная проверка не добавляет страницу в историю и не запускает Intercept.|Preview neither adds history nor invokes Intercept.",
        steps: "Преобразуйте строку в Uri, покажите шаблон совпадения и запускайте переход только отдельной командой.|Parse the text as a Uri, preview the matched pattern, and navigate only on a separate command.",
        context: "Сбрасывайте прежний результат при каждом редактировании, включая пустую строку.|Clear stale results on every edit including empty text.",
        code: ["PreviewPattern = null;\nif (Uri.TryCreate(text, UriKind.RelativeOrAbsolute, out var uri) &&\n    nav.Links.TryResolve(uri, out var match))\n{\n    PreviewPattern = match.Pattern;\n}","var outcome = await nav.Links.OpenDetailedAsync(confirmedUri, ct);"],
        cases: [["Совпадение|Match",["Uri","Pattern","Preview"],"Приложение показывает шаблон маршрута, не открывая страницу.|The app shows the matching route pattern without opening the page."],["Неизвестный путь|Unknown path",["Uri","false","Clear"],"Кнопка отключается до исправления адреса.|Disable Open until the link is corrected."]],
        verify: "Сравните CurrentPageId до и после ввода и проверьте счётчик Intercept.|Compare CurrentPageId before and after typing and count Intercept calls.",
        troubleshooting: "Совпадение не даёт прав доступа. Повторно проверяйте адрес и разрешения при открытии.|A match grants no access. Check the URI and permissions during navigation."
    },
    {
        id: "pause-modal",
        exampleTitle: "Остановка потока при открытии формы и перезапуск после закрытия|Stopping the stream when a form opens and restarting it when it closes",
        guide: "policies",
        icon: "life",
        title: "Остановить обновление под модальной формой|Pause refresh under a modal",
        scenario: "Во время подтверждения сделки цена под диалогом продолжает меняться. Приостановим обновление экрана до закрытия последней формы. Перед отправкой заявки приложение по-прежнему проверит цену на сервере.|The price behind a confirmation keeps changing. Pause the display until the last modal closes. The app still has to recheck the price on the server before submitting.",
        desc: "While проверяет активность и наличие модальной формы. Фокус окна проверяется отдельно.|While checks activity and modal presence independently of window focus.",
        purpose: "Не нужно вручную останавливать и перезапускать подписку в каждой команде диалога.|Individual dialog commands need no explicit pause and resume logic.",
        steps: "Привяжите ShellLifecycle к странице. Запускайте обновление, только когда страница активна и все модальные формы закрыты.|Bind ShellLifecycle to the page. Run the refresh only while the page is active and no modal is open.",
        context: "В обработчике проверьте токен после сетевого ожидания, чтобы отбросить запоздалый результат.|Check the token after awaiting the network to discard stale results.",
        code: ["var prices = LifecycleOperation.Create(StreamAsync)\n    .While(s => s.IsActive && !s.HasModalOverlay);\nLifecycle.Add(prices);","private async Task StreamAsync(CancellationToken ct)\n{\n    await foreach (var price in market.ReadAsync(ct))\n    {\n        ct.ThrowIfCancellationRequested();\n        Price = price;\n    }\n}"],
        cases: [["Открыть форму|Open modal",["Active","Modal","Cancel"],"Операция получает отмену.|The operation receives cancellation."],["Закрыть форму|Close modal",["No modal","Active","Restart"],"После закрытия последней формы активная страница возобновляет поток.|After the last modal closes the active page resumes streaming."]],
        verify: "Откройте дочернюю форму и закройте только её. Проверьте, что при видимом родителе поток ещё приостановлен.|Open a child and close only the child. Verify streaming stays paused while the parent remains.",
        troubleshooting: "Заморозка отображения не фиксирует цену на сервере. Перед сделкой проверьте актуальные условия.|Pausing display does not lock a server price. Revalidate terms before submitting.",
        photo: "dialog"
    }
];
// Each workflow links to existing recipes instead of copying their code.
const workflows = [
    {
        title:'Смена аккаунта с открытым черновиком|Switch accounts with an unsaved draft',
        task:'В компании A открыт договор с правками. В компании B есть договор с тем же номером. Смените компанию, сохранив возможность отказаться от перехода.|Company A has a draft open. Company B has a contract with the same number. Let the user switch companies or decline to leave.',
        ids:['account-keys','hidden-guard','account-switch','after-navigation'],
        place:'Views/WorkspaceView.axaml.cs · SwitchAsync',
        note:'Здесь один стек, а обработчики переходов не открывают другие страницы. После замены CurrentPage совпадает с новым корнем. Остальные разделы и данные сессии изолируйте отдельно.|This example uses one stack and handlers that never push another page. After replacement CurrentPage is the new root. Isolate other sections and session data separately.',
        code:`var target = new WorkspacePage(companyId);
try
{
    var status = await nav.ReplaceStackAsync(
        new ShellPageRequest(target), ct);
    if (status != NavigationResult.Completed)
    {
        Explain(status);
    }
}
finally
{
    if (ReferenceEquals(host.CurrentPage, target))
    {
        SelectedCompany = companyId;
    }
}`,
        check:'Откажитесь от перехода, затем разрешите его и вызовите ошибку в NavigatedTo. В обоих случаях сравните выбранную компанию с фактическим корнем.|Refuse once, then allow the switch and trigger a NavigatedTo failure. Check the selected company against the actual root after each attempt.'
    },
    {
        title:'Две области с независимой историей|Two regions with independent histories',
        task:'Пока справа открывается вложение, пользователь выбирает другой документ слева. Отмените устаревший запрос и направьте Back в нужную область.|A user selects another document while an attachment opens on the right. Cancel the stale request and route Back to the intended region.',
        ids:['latest-selection','queue-retry','back-region','forward-branch'],
        place:'ViewModels/InboxViewModel.cs · OpenAsync → try',
        note:'Замените вызов ReplaceStackAsync внутри try из первого рецепта этим блоком. Сохраните catch для отмены и finally для очистки. У обеих областей задайте ForwardLimit больше нуля.|Replace the ReplaceStackAsync call inside the first recipe’s try block. Keep its cancellation catch and cleanup finally. Set ForwardLimit above zero in each region.',
        code:`var status = await Reader.ReplaceStackAsync(
    AppShellPages.Message, message, current.Token);
if (current.IsCancellationRequested) return;

if (status == NavigationResult.Completed)
{
    Reader.Activate();
}
else if (status == NavigationResult.QueueFull)
{
    OfferRetry(message);
}
else
{
    Explain(status);
}`,
        check:'Задержите первый запрос и быстро выберите три документа. Справа должен остаться только последний. Теперь откройте в каждой области по типизированной странице через PushAsync. Проверьте Back и Forward отдельно в каждой области.|Delay the first request and select three documents rapidly. Only the last should remain on the right. Now push a typed page in each region with PushAsync. Test Back and Forward independently.'
    },
    {
        title:'Согласование заявки с очередью диалогов|Approval with queued dialogs',
        task:'Заявка открыта, в очереди ждёт подтверждение отправки. Дайте выбрать ставку в дочерней форме, даже если на узком экране родителя приходится скрыть.|A submission confirmation is queued behind a request. Let users choose a rate in a child form even when the parent must be hidden on a narrow screen.',
        ids:['modal-queue','parent-visible','presentation-fallback','cancel-wait'],
        place:'ViewModels/InvoicesViewModel.cs · SendAsync + InvoiceViewModel.cs · SelectRateAsync',
        note:'Выбор ставки запускает команда формы. Запрос отправки из окна ждёт своей очереди. Не ждите его внутри открытой формы.|The form command opens the rate picker. The window’s submission prompt waits in the queue. Do not await it inside the open form.',
        code:`// Window command
var send = await session.Dialogs.ConfirmDetailedAsync(
    "Send invoice?", invoiceLifetime);
if (send is OverlayResult<bool>.Completed { Value: true })
{
    await SendIfValidAsync(invoiceId, invoiceLifetime);
}

// Separate command inside the invoice
var visibility = fixedDialog && hasParentPresenter
    ? ParentModalVisibility.KeepVisible
    : ParentModalVisibility.Hide;
var rate = await context.ShowChildAsync(
    AppShellOverlays.Rate, Total,
    ModalPresentation.Dialog, visibility, ct);
if (rate is OverlayResult<decimal>.Completed chosen)
{
    Rate = chosen.Value;
}`,
        check:'Отмените ожидающую отправку при открытом выборе ставки. После закрытия обеих форм устаревший вопрос не должен появиться.|Cancel the pending submission while choosing a rate. No stale prompt should appear after closing both forms.'
    },
    {
        title:'Закрытие редактора с активными формами|Close an editor with active forms',
        task:'На странице есть два Popup, подтверждение и уведомление о сохранении. Решите, какие операции завершить вместе со страницей, а какие оставить окну.|An editor owns two popup actions, a confirmation and a save notice. Decide which operations end with the page and which belong to the window.',
        ids:['popup-swap','owner-dialog','toast-owners','policy-duration'],
        place:'ViewModels/EditorViewModel.cs · ConfirmSaveAsync',
        note:'Привяжите подтверждение к странице, а сообщение об успешной записи — к окну. После закрытия редактора оно останется видимым.|Scope the confirmation to the page and the success notice to the window so it can outlive the editor.',
        code:`var id = DocumentId;
var page = await nav.GetCurrentPageScopeAsync(ct);
if (page is null) return;

var result = await page.Dialogs.ConfirmDetailedAsync(
    "Save changes?", ct);
if (result is OverlayResult<bool>.Completed { Value: true })
{
    await SaveAsync(id, ct);
    session.Toasts.Notify("Saved");
}`,
        check:'Удалите страницу до ответа. Записи и тоста Saved быть не должно. Во втором прогоне подтвердите запись и закройте редактор после появления тоста. Уведомление останется в окне.|Remove the page before answering. Nothing should be written and no Saved toast should appear. Then confirm a save and close the editor after the toast appears. The window retains the notice.'
    },
    {
        title:'Восстановление рабочего места с фоновыми задачами|Restore a workspace with background tasks',
        task:'После обновления откройте два окна мониторинга. Запускайте поток только в активном окне, пока пользователь разрешает обновления и нет модальной формы.|After an upgrade, open two monitoring windows. Stream only in the active one while refresh is enabled and no modal is open.',
        ids:['state-mismatch','window-focus','manual-refresh','pause-modal'],
        place:'ViewModels/MonitorViewModel.cs · MonitorViewModel()',
        note:'После восстановления зарегистрируйте одну операцию в каждой ViewModel. AutoRefresh уведомляет об изменениях через INotifyPropertyChanged.|After restoration, register one operation per ViewModel. AutoRefresh raises INotifyPropertyChanged notifications.',
        code:'var feed = LifecycleOperation.Create(StreamAsync)\n    .While(s => s.IsActive && s.IsWindowActive &&\n                !s.HasModalOverlay && AutoRefresh)\n    .ReevaluateOn(this, nameof(AutoRefresh));\nLifecycle.Add(feed);',
        check:'Используйте одну операцию на окно. При выключенном AutoRefresh смена фокуса и закрытие диалога не должны перезапускать поток.|Register one operation per window. When AutoRefresh is off, focus changes and dialog dismissal must not restart it.'
    },
    {
        title:'Deep Links с фильтрами и входом в аккаунт|Deep Links with filters and sign-in',
        task:'Поделитесь адресом отфильтрованного каталога. Получателю нужно увидеть назначение ссылки до входа, а после входа открыть каталог с теми же фильтрами.|Share a filtered catalog link. Preview its destination before login, then reopen the catalog with the same filters after login.',
        ids:['share-uri','multi-filter','link-preview','redirect-loop'],
        place:'Views/CatalogPage.axaml.cs + Services/CatalogLinks.cs · Share / OpenAsync',
        note:'Для создания и открытия ссылки используйте один и тот же сгенерированный маршрут. CatalogViewModel получает PageContext<CatalogInput>. Ручной MapRoute из второго рецепта — отдельный вариант для чтения. Не добавляйте его для того же пути.|Use the same generated registration at both ends. CatalogViewModel receives PageContext<CatalogInput>. The second recipe’s manual MapRoute is a read-only alternative. Do not register both for this path.',
        code:`public sealed record CatalogInput(string[] Tag);

[AppShellPage<CatalogViewModel>]
[DeepLink("/catalog")]
public partial class CatalogPage : ContentPage
{
    public CatalogPage(CatalogViewModel viewModel) => DataContext = viewModel;
}

// Sender
var link = nav.Links.CreateUri(AppShellPages.Catalog,
    new CatalogInput(["blue", "large"]));

// Recipient
if (!nav.Links.TryResolve(uri, out var match) ||
    !ReferenceEquals(match.Target, AppShellPages.Catalog) ||
    match.Input is not CatalogInput) return;
if (!IsSignedIn && !await SignInAsync(ct)) return;

var result = await nav.Links.OpenDetailedAsync(uri, ct);
if (result.Status != DeepLinkStatus.Opened)
{
    Explain(result.Status);
}`,
        check:'После входа проверьте оба фильтра. При отмене входа каталог не должен открыться. Проверку прав выполняйте в Intercept при реальном переходе.|Check both filters after sign-in. Canceling login should leave the catalog closed. Authorize the actual navigation in Intercept.'
    }
];
