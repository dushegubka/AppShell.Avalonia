'use strict';

const screens={
    'policy-duration':[
        ["notify-both","После Show both видны оба тоста.|Both notices are visible after Show both."],
        ["notify-long","Saved исчезает через 3 секунды, а Review requested — через 12.|Saved disappears after 3 seconds and Review requested after 12."]
    ],
    'toolkit':[
        ["toolkit-empty","Введите номер заказа|Enter an order number"],
        ["toolkit-ready","Заказ 42, выбор доступен|Order 42, selection enabled"],
        ["toolkit-choice","Выбор доставки|Delivery options"],
        ["toolkit-courier","Выбран курьер|Courier selected"],
        ["toolkit-pickup","Выбран самовывоз|Pickup selected"]
    ],
    'rail':[
        ["iris-inline","Раскрытое меню Inline оставляет место странице.|The expanded inline menu shares space with the page."],
        ["iris-overlay","В режиме Overlay разделы показаны поверх документа.|Overlay draws the menu above the document."]
    ],
    'search':[
        ["iris-search","Поиск открыт поверх документа. Видны границы панели и затемнение.|The search drawer covers the document. Note the panel bounds and dimmed background."]
    ],
    'filters':[
        ["panel-filters","На широком экране панель Filters ограничена 640 DIP. Над полем ввода видна ручка.|On a wide screen Filters is capped at 640 DIP. The handle sits above the input."],
        ["iris-narrow","При ширине 560 DIP панель фильтров занимает всю ширину окна.|At 560 DIP the filters span the width of the window."]
    ],
    'mail':[
        ["iris-message","В области чтения открыто письмо Weekend trip.|The reading pane shows the selected message, Weekend trip."],
        ["iris-attachment","После перехода из письма видно вложение с деталями поездки.|The itinerary attachment is open in the reader."]
    ],
    'debounce':[
        ["iris-success","После паузы во вводе под полем появился результат Kyoto.|After a pause in typing the Kyoto result appeared below the input."]
    ],
    'restarts':[
        ["iris-retry","После ошибки поиска доступна кнопка Retry.|A failed city search enables Retry."]
    ],
    'lifecycle':[
        ["life-first","При первом показе все три счётчика равны 1.|Each operation has run once on the first visit."],
        ["life-return","После перехода в Documents и обратно Once остался на 1. WhileActive и WhileCurrent выросли до 2.|After a trip to Documents and back, Once stays at 1. WhileActive and WhileCurrent rise to 2."]
    ],
    'restore':[
        ["history-draft-before","До сохранения снимка в редакторе набран текст «Review notes · Saturday train, 09:20».|Before capture, the draft reads “Review notes · Saturday train, 09:20”."],
        ["history-draft-after","После восстановления в новой сессии редактор показывает тот же текст.|After restoration in a new session the editor shows the same text."]
    ],
    'forward':[
        ["history-forward-enabled","После Back письмо закрыто и кнопка Forward доступна.|After Back the message is closed and Forward is available."],
        ["history-forward-reopened","Forward снова открывает Weekend trip.|Forward reopens Weekend trip."]
    ],
    'form-link':[
        ["iris-delivery","Форма адреса доставки открылась с заполненным полем.|The delivery form opened with a prefilled field."]
    ],
    'shortcut':[
        ["iris-dialog","Форма переименования открыта поверх раздела Documents. Кнопка Open document видна на заднем плане.|The rename dialog overlays Documents. The Open document button remains visible behind it."]
    ],
    'anchor':[
        ["panel-popup","Поле Document name открыто над пунктом Rename in popup. Этот пункт служит якорем.|Document name opens above Rename in popup, the control that anchors the editor."]
    ],
    'popups':[
        ["panel-popup","Поле Document name открыто над пунктом Rename in popup. Этот пункт служит якорем.|Document name opens above Rename in popup, the control that anchors the editor."],
        ["panel-narrow-editor","В узком окне тот же редактор имени открывается в нижней панели.|In a narrow window the same name editor opens in a bottom sheet."]
    ],
    'scope':[
        ["toast-scope-before","Страница Editor показывает уведомление Editing draft.|The Editor page displays Editing draft."],
        ["toast-scope-after","Back удалил страницу. Её тост закрылся с причиной OwnerClosed.|Back removed the page. Its toast closed with OwnerClosed."]
    ],
    'toasts':[
        ["iris-toast","Поле ввода в тосте над текущей страницей.|An interactive toast with an input field over the page."]
    ],
    'position':[
        ["toast-corner","Без заданных координат Queued находится в правом верхнем углу.|Without explicit coordinates Queued appears in the upper right corner."],
        ["toast-stack","Точка отсчёта стека перенесена в (24, 72) DIP.|The stack starts at (24, 72) DIP."],
        ["toast-point","Queued остаётся в (24, 72). Для Synced задана отдельная точка (24, 180).|Queued stays at (24, 72). Synced has its own position at (24, 180)."]
    ],
    'surface-styles':[
        ["panel-filters","На широком экране панель Filters ограничена 640 DIP. Над полем ввода видна ручка.|On a wide screen Filters is capped at 640 DIP. The handle sits above the input."]
    ],
    'reports':[
        ["windows-main","В главном окне открыт раздел Documents. После сохранения на экране появилось уведомление.|The main window shows Documents and a save notification."],
        ["windows-main-after","Через пять секунд уведомление главного окна исчезло. Срок показа — четыре секунды.|Five seconds later the main window’s four-second toast is gone."],
        ["windows-report","В этот же момент путь к файлу ещё виден. Для ReportsWindow задано девять секунд.|At the same moment the path is still visible. ReportsWindow uses a nine-second duration."]
    ],
    'windows':[
        ["windows-main","В главном окне открыт раздел Documents. После сохранения на экране появилось уведомление.|The main window shows Documents and a save notification."],
        ["windows-report","Во втором окне открыт отчёт Document review. В уведомлении виден путь к файлу.|The second window shows Document review and the exported file path."]
    ],
    'lazy':[
        ["iris-report","Отчёт о доставке в разделе Reports.|Delivery details in the Reports section."]
    ],
    'minimal':[
        ["history-minimal-open","В Documents открыт Project notes.|Project notes is open in Documents."],
        ["history-minimal-settings","Выбран раздел Settings. Документ остаётся в стеке Documents.|Settings is selected. The document remains on the Documents stack."],
        ["history-minimal-open","После возврата в Documents виден прежний документ.|Returning to Documents shows the same document."]
    ],
    'start':[
        ["orders","Orders · Начальная страница с кнопкой заказа|Orders · Start page with the order button"],
        ["order42","Orders · Открытая карточка заказа № 42|Orders · Order #42 details"],
        ["settings","Settings · Настройки приложения|Settings · Application settings"]
    ],
    'layouts':[
        ["iris-rail","Rail оставляет видимыми значки разделов.|Rail keeps section icons visible."],
        ["iris-bar","Bar размещает основные разделы у нижнего края.|Bar places the main sections at the bottom."],
        ["iris-drawer","Drawer раскрыт у правого края.|Drawer opens on the right."],
        ["iris-tabs","Tabs в верхней части окна.|Tabs at the top."],
        ["iris-page","Sidebar показывает значки вместе с названиями.|Sidebar displays icons and labels."]
    ],
    'sections':[
        ["iris-expanded","В боковой панели раскрыта группа разделов.|An expanded group in the sidebar."]
    ],
    'secondary':[
        ["iris-secondary","Внизу выбран Section. Переключатель работает внутри области с собственным списком вкладок.|Section is selected at the bottom. This switcher has its own set of tabs."]
    ],
    'guard':[
        ["iris-page","Перед выходом из редактора можно проверить, есть ли несохранённые изменения.|Before leaving the editor, you can check for unsaved changes."]
    ],
    'adaptive-address':[
        ["iris-adaptive","Адрес доставки в нижней панели узкого окна.|The delivery address in a narrow window’s bottom sheet."],
        ["iris-delivery","Форма адреса доставки открылась с заполненным полем.|The delivery form opened with a prefilled field."]
    ],
    'toast-hover':[
        ["iris-notice","В SampleApp наведите указатель на уведомление справа внизу, чтобы приостановить таймер.|In SampleApp, hover over the notification at the bottom right to pause its timer."]
    ],
    'members':[
        ["iris-meeting","Родительская форма встречи до открытия списка участников.|The meeting form before opening participant selection."],
        ["iris-participants","Выбор участников во вложенном диалоге.|Selecting participants in a child dialog."]
    ],
    'child-draft':[
        ["parent-before","До выбора адреса в накладной три позиции и адрес 18 Garden Road.|Before opening the picker the waybill lists three items and 18 Garden Road."],
        ["parent-book","Адресная книга открыта из накладной.|The waybill opens the address book."],
        ["parent-before","При отмене адрес остаётся 18 Garden Road. Все три позиции сохранены.|On cancellation the address remains 18 Garden Road and all three items are intact."],
        ["parent-changed","При подтверждении меняется только адрес на 42 Maple Street.|On confirmation only the address changes to 42 Maple Street."]
    ],
    'menu-history':[
        ["iris-bar","Bar размещает основные разделы у нижнего края.|Bar places the main sections at the bottom."],
        ["iris-rail","Rail оставляет видимыми значки разделов.|Rail keeps section icons visible."]
    ],
    'section-stacks':[
        ["history-forward-branch","В Inbox открыто Design review.|Design review is open in Inbox."],
        ["history-profile","Во втором разделе открыт профиль, а не корневая страница настроек.|The second section shows the profile page above the settings root."],
        ["history-forward-branch","При возврате в Inbox по-прежнему открыто Design review.|Returning to Inbox shows Design review again."],
        ["history-profile","Повторный выбор Settings возвращает к профилю.|Selecting Settings again returns to the profile."]
    ],
    'four-menus':[
        ["iris-rail","Rail оставляет видимыми значки разделов.|Rail keeps section icons visible."],
        ["iris-page","Sidebar показывает значки вместе с названиями.|Sidebar displays icons and labels."]
    ],
    'section-tree':[
        ["life-tree","Раскрыты Examples и Workflows. В дереве выбран Travel, справа открыта его страница.|Examples and Workflows are expanded. Travel is selected and its page is open on the right."]
    ],
    'busy-dialog':[
        ["flow-busy-dialog","Попытка закрытия отклонена. Пока идёт сохранение, форма остаётся на экране.|The dismissal was blocked. The form stays open while saving."]
    ],
    'discard-dialog':[
        ["flow-address-before","Адрес изменён. Перед закрытием формы изменения ещё не сохранены.|The edited address has not been saved when the user requests dismissal."],
        ["flow-discard-dialog","На время подтверждения редактор скрыт. Отказ вернёт к введённому адресу.|The editor is hidden while you confirm. Cancelling returns to the edited address."]
    ],
    'nested-chain':[
        ["parent-request","1. В заявке ещё не выбран поставщик.|1. No supplier is selected on the request."],
        ["parent-directory","2. Из заявки открыли справочник поставщиков.|2. The request opens the supplier directory."],
        ["parent-new","3. Из справочника открыли форму создания Northwind Studio.|3. The directory opens a form to create Northwind Studio."],
        ["parent-selected","4. Новый поставщик выбран в справочнике.|4. The new supplier is selected in the directory."],
        ["parent-returned","5. После подтверждения Northwind Studio указан в заявке.|5. After confirmation the request lists Northwind Studio."]
    ],
    'sheet-stops':[
        ["panel-tall-25","Панель Filters занимает 25% высоты того же окна.|Filters occupies 25% of the same window height."],
        ["panel-tall-55","Панель Filters занимает 55% высоты того же окна.|Filters occupies 55% of the same window height."],
        ["panel-tall-90","Панель Filters занимает 90% высоты того же окна.|Filters occupies 90% of the same window height."]
    ],
    'toast-duration':[
        ["toast-explicit-before","Для Saved задано 3 секунды, для Version conflict — 12.|Saved lasts 3 seconds and Version conflict lasts 12."],
        ["toast-explicit-after","Через 4 секунды на экране остаётся только Version conflict.|After 4 seconds only Version conflict is still visible."]
    ],
    'toast-point':[
        ["iris-position","Координаты тоста отсчитываются от левого верхнего угла.|Toast coordinates start at the upper left."]
    ],
    'retry-request':[
        ["iris-retry","Первый поиск Kyoto завершился ошибкой. Доступна кнопка Retry.|The first search for Kyoto failed. Retry is available."],
        ["iris-success","Повтор с тем же запросом Kyoto вернул результат.|Retrying the same search for Kyoto returned a result."]
    ],
    'restore-stacks':[
        ["history-draft-before","До сохранения снимка в редакторе набран текст «Review notes · Saturday train, 09:20».|Before capture, the draft reads “Review notes · Saturday train, 09:20”."],
        ["history-forward-reopened","После запуска новой сессии в Inbox снова открыто письмо Weekend trip, которое было выбрано при сохранении.|The new session reopens Weekend trip in Inbox, the message selected at capture time."],
        ["history-forward-enabled","Back возвращает к списку писем. Forward доступна.|Back returns to the inbox and Forward is available."],
        ["history-draft-after","После восстановления в новой сессии редактор показывает тот же текст.|After restoration in a new session the editor shows the same text."]
    ],
    'hidden-guard':[
        ["history-editor-before","В редакторе договора № 42 изменён срок поставки.|The delivery date has changed in the editor for contract #42."],
        ["history-preview-blocked","Поверх редактора открыт предпросмотр. Замена стека требует решения по черновику.|The preview covers the editor. Replacing the stack requires a decision on the draft."],
        ["history-preview-rejected","После отмены замены на экране остаётся предпросмотр.|After cancelling the replacement the preview stays open."],
        ["history-editor-after","Back возвращает к редактору с прежним текстом.|Back reveals the editor with the previous draft intact."]
    ],
    'latest-selection':[
        ["iris-message","В области чтения открыто письмо Weekend trip.|The reading pane shows the selected message, Weekend trip."]
    ],
    'forward-branch':[
        ["history-forward-enabled","После Back письмо закрыто и кнопка Forward доступна.|After Back the message is closed and Forward is available."],
        ["history-forward-branch","Вместо Forward выбрали Design review. Теперь предыдущая ветка недоступна.|Selecting Design review instead of Forward clears the previous branch."]
    ],
    'modal-queue':[
        ["flow-modal-queue","Запрос печати ждёт в очереди. При отправке копии приложение получило QueueFull.|Printing is queued. Sending a copy returned QueueFull."]
    ],
    'parent-visible':[
        ["parent-KeepVisible","KeepVisible. За списком ставок видны счёт № 1048 и сумма $1,240.00.|KeepVisible. Invoice #1048 and its $1,240.00 total remain visible behind the picker."],
        ["parent-Hide","Hide. Родительская форма скрыта. Сумма указана в самом окне выбора ставки.|Hide. The invoice is hidden. The rate picker shows the amount itself."]
    ],
    'toast-owners':[
        ["toast-owners-before","Select a line принадлежит странице, Backup complete — окну.|The page owns Select a line. The window owns Backup complete."],
        ["toast-owners-after","После Back остаётся только Backup complete.|After Back only Backup complete remains."]
    ],
    'pause-modal':[
        ["flow-pause-modal","Пока открыт диалог подтверждения заказа, обновление цен приостановлено.|Live prices pause while the order confirmation is open."]
    ],
};
screens['motion']=screens['search'];
screens['drawers']=screens['search'];
screens['four-edges']=screens['search'];
screens['sheets']=screens['filters'];
screens['grip']=screens['filters'];
screens['sheet-width']=screens['filters'];
screens['first-load']=screens['lifecycle'];
screens['three-operations']=screens['lifecycle'];
screens['state']=screens['restore'];
screens['dispatch']=screens['form-link'];
screens['form-constructor']=screens['form-link'];
screens['dialogs']=screens['shortcut'];
screens['dismissal']=screens['shortcut'];
screens['toast-input']=screens['toasts'];

function gallery(id){
    const photos=screens[id];
    if(!photos)return '';
    const html=photos.map(([name,caption],i)=>{
        const src='assets/screens/'+name+'.png';
        const label=T(`Открыть снимок ${i+1} из ${photos.length} в новой вкладке`,`Open screenshot ${i+1} of ${photos.length} in a new tab`);
        return `<figure><a href="${src}" target="_blank" rel="noopener" aria-label="${label}"><img src="${src}" alt="" loading="lazy"></a>
           <figcaption>${esc(t(caption))}</figcaption></figure>`;
    }).join('');
    const orderDesk=['start','policy-duration','toolkit'].includes(id);
    const heading=orderDesk?'OrderDesk · Windows':T('Пример AppShell · Windows','AppShell example · Windows');
    return `<section class="captures"><h2>${heading}</h2><div>${html}</div></section>`;
}
