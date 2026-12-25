'use strict';

// Values are the actual steps in the example, not placeholder nodes.
const vizText=value=>esc(t(value));
const vizName=(id,kind,caption,html)=>`<figure class="viz viz-${kind}" data-diagram="${esc(id)}">
  <figcaption>${vizText(caption)}</figcaption>${html}</figure>`;
function stackPicture(id,title,stacks){
    const panels=stacks.map(([name,...pages])=>`<div><b>${vizText(name)}</b>
      <ol>${pages.map(p=>`<li>${vizText(p)}</li>`).join('')}</ol></div>`).join('');
    return vizName(id,'stacks',title,'<div class="viz-panels">'+panels+'</div><small>'+
        T('Корень внизу. Выделена текущая страница каждого стека.','Root at the bottom. The current page of each stack is highlighted.')+'</small>');
}
function lifetimePicture(id,title,rows){
    const [times,...lanes]=rows;
    const tracks=lanes.map(([key,...bars])=>`<div class="viz-times"><b>${vizText(key)}</b>${bars.map(s=>
        s==='-'?'<span class="idle" aria-label="'+T('Нет работы','Idle')+'">—</span>':
        '<span class="'+(s.startsWith('!')?'stop':s.startsWith('~')?'wait':'run')+'">'+vizText(s.replace(/^[!~]/,''))+'</span>').join('')}</div>`).join('');
    return vizName(id,'time',title,`<div class="viz-scroll" style="--beats:${times.length}">
      <div class="viz-times"><i>→</i>${times.map(k=>'<b>'+vizText(k)+'</b>').join('')}</div>${tracks}</div>`);
}
function dialogPicture(id,title,rows){
    const [[left,right],...messages]=rows;
    return vizName(id,'messages',title,`<div class="viz-ends"><b>${vizText(left)}</b><b>${vizText(right)}</b></div>
        <div class="viz-wire">${messages.map(([direction,body])=>`<div class="${direction}"><span>${vizText(body)}</span></div>`).join('')}</div>`);
}
function ownerPicture(id,title,items){
    const branch=node=>typeof node==='string'?'<span>'+vizText(node)+'</span>':
        `<div><strong>${vizText(node[0])}</strong><ul>${node.slice(1).map(child=>'<li>'+branch(child)+'</li>').join('')}</ul></div>`;
    return vizName(id,'tree',title,branch(items));
}
function routePicture(id,title,rows){
    const [address,...parts]=rows;
    return vizName(id,'uri',title,`<code>${vizText(address)}</code><dl>${parts.map(([field,value])=>
        '<dt>'+vizText(field)+'</dt><dd>'+vizText(value)+'</dd>').join('')}</dl>`);
}
function processPicture(id,title,rows){
    return vizName(id,'steps',title,'<ol>'+rows.map(([name,detail])=>
        '<li><b>'+vizText(name)+'</b><span>'+vizText(detail)+'</span></li>').join('')+'</ol>');
}
function decisionPicture(id,title,rows){
    return vizName(id,'decisions',title,'<dl>'+rows.map(([when,then])=>
        '<dt>'+vizText(when)+'</dt><dd>'+vizText(then)+'</dd>').join('')+'</dl>');
}
function interfacePicture(id,title,rows){
    return vizName(id,'screens',title,'<div class="viz-devices">'+rows.map(([layout,heading,note])=>
        `<div><b>${vizText(heading)}</b><div class="viz-window ${layout}" aria-hidden="true">
            <div class="viz-strip"></div><div class="viz-page"><i></i><i></i><i></i></div><div class="viz-pane"></div>
        </div><span>${vizText(note)}</span></div>`).join('')+'</div>');
}
function linkDispatch(id){
    const redirect=id==='redirect-loop';
    return vizName(id,'dispatch',redirect?'Перенаправление проверяется заново|Redirects reenter resolution':'Путь одного Deep Link|One Deep Link through the router',
        `<div class="viz-router">
          <div class="viz-node"><small>URI</small><b>${redirect?'/login':'/orders/42'}</b></div>
          <div class="viz-node"><b>${T('Разбор адреса','Resolve URI')}</b><small>${T('Шаблон и типы параметров','Pattern and parameter types')}</small></div>
          <aside>NotFound<br>Invalid<wbr>Parameters</aside>
          <div class="viz-node"><b>Intercept</b><small>${T('Проверка доступа','Check access')}</small></div>
          <aside><b>Reject</b><br>Rejected</aside>
          <div class="viz-node ok"><b>Allow</b><small>${redirect?T('Открыть вход','Open login'):T('Открыть страницу или форму','Open page or form')}</small></div>
          <div class="viz-loop"><b>Redirect</b><span>${T('Новый URI возвращается на разбор','Resolve the new URI again')}</span></div>
        </div><small>${redirect?T('Для /login верните Allow. Если снова перенаправлять на вход, после исчерпания лимита вернётся RedirectLoop.','Allow /login itself. Redirecting it back to login exhausts the limit and returns RedirectLoop.'):T('Без Intercept разрешение не требуется. Статус открытия и ответ пользователя — разные результаты.','With no interceptor the matched target opens directly. Opening and user confirmation are distinct outcomes.')}</small>`);
}
function mechanism(item){
    const id=item.id;
    if(id==='dispatch'||id==='redirect-loop')return linkDispatch(id);
    const [draw,title,rows]=diagramPlans[id];
    return draw(id,title,rows);
}

const diagramPlans={
    'start':[stackPicture,"История OrderDesk|OrderDesk history",[["Orders","Orders","#42"],["Settings","Settings"]]],
    'shell':[ownerPicture,"Что принадлежит окну|Window ownership",["Window",["AppShellSession","Navigation","NavigationEvents"],["AppShell","Home","Journal"],["AppShellOverlayHost","Dialogs","Toasts"]]],
    'layouts':[interfacePicture,"Раскрытие Rail при разной ширине|Rail expansion across widths",[["rail","Rail","Значки|Icons"],["overlay","< 960 DIP","Поверх страницы|Over the page"],["left","≥ 960 DIP","Место под меню|Menu shares width"]]],
    'sections':[ownerPicture,"Ветка меню и конечный раздел|Menu branch and destination",["AppShell",["Office",["Reports","Sales → ContentPage"]]]],
    'drawers':[interfacePicture,"Режимы Overlay и Split|Overlay and Split modes",[["plain","Закрыто|Closed","Вся ширина|Full width"],["overlay","Overlay","Над страницей|Covers page"],["left","Split","Делит ширину|Shares width"]]],
    'panes':[interfacePicture,"Список и детали рейса|Flight list and details",[["phone","< 700 DIP","Один экран|Single pane"],["left","≥ 700 DIP","Обе области|Two panes"]]],
    'navigation':[stackPicture,"Стек после открытия третьей страницы|Stack after opening the third page",[["До|Before","1","2"],["PushAsync","1","2","3"],["ReplaceAsync","1","3"]]],
    'options':[decisionPicture,"Где найден повторный ключ?|Where does the key match?",[["Выполняется открытие|Opening pending","DuplicatePolicy → Join / Ignore"],["Карточка уже в стеке|Already on stack","Reuse → PopToExisting"],["Совпадений нет|No match","Новый экземпляр|New instance"]]],
    'back':[decisionPicture,"Кто обрабатывает Back на странице?|Who handles Back on the page?",[["CanExecute → true","Команда выполняется. Страница остаётся в стеке.|Run the command and keep the page on the stack."],["CanExecute → false","Запросить обычный возврат. Перед уходом проверить CanLeaveCommand, если он задан.|Continue Back and consult CanLeaveCommand before leaving if present."],["BackHandler не задан|No BackHandler","Обычный возврат с проверкой ухода|Normal Back with a leave check"]]],
    'regions':[stackPicture,"Кто владеет историей?|Which stack owns it?",[["Window","Map"],["Details","Asset","Service history"]]],
    'events':[dialogPicture,"Доставка событий навигации|Navigation event delivery",[["AppShellSession","Подписчик|Subscriber"],["out","PagePushed"],["out","SectionChanged"],["in","Dispose() · отписка|Dispose() · unsubscribe"]]],
    'generator':[processPicture,"Как генератор создаёт адрес AppShellPages.Product|How the generator creates AppShellPages.Product",[["ProductPage","[AppShellPage<ProductViewModel>]"],["PageContext<int>","Генератор определяет вход|Generator infers input"],["AppShellPages.Product","Проверка типа при компиляции|Compile-time type check"],["PushAsync","Создание ViewModel и View|Create ViewModel and view"]]],
    'results':[dialogPicture,"Кто ждёт результат|Who awaits the answer",[["TeamViewModel","PickerViewModel"],["out","PushForResultAsync(teamId)"],["in","CompleteAsync(name) → Completed"],["in","Back → Closed"]]],
    'state':[ownerPicture,"Содержимое снимка|Snapshot contents",["NavigationState",["Sections","Id","Pages"],["PageState","RestoreKey + Version","Input","State"],["Regions","RestorationKey","Pages"]]],
    'lifecycle':[lifetimePicture,"Смена страницы и возврат|Leaving and returning",[["Открытие|Open","Уход|Leave","Возврат|Return"],["Once","Загрузка|Load","-","-"],["WhileActive","Поток|Stream","!Отмена|Cancel","Поток|Stream"]]],
    'policies':[lifetimePicture,"Окно теряет фокус|Window loses focus",[["Фокус|Focused","Нет фокуса|Unfocused","Фокус|Focused"],["IsWindowActive","true","!false","true"],["Preview","Показ|Show","!Стоп|Stop","Показ|Show"]]],
    'restarts':[lifetimePicture,"Перезапуск операции|Restarting an operation",[["Start","Restart","Завершение A|A ends","Новый запуск|New run"],["A","Run","!Cancel","!Stop","-"],["B","-","~Wait","~Wait","Run"]]],
    'links':[routePicture,"Сопоставление URI и цели|Matching a URI to a target",["shop://products/42",["shop","Схема URI|URI scheme"],["products","AppShellPages.Product"],["42","PageContext<int>.Input"]]],
    'binding':[routePicture,"Части адреса в OrderLink|URL parts in OrderLink",["/orders/42/payments?tag=red&tag=large#total",["42","Order = 42"],["payments","Tab"],["tag × 2","Tag = [red, large]"],["#total","Fragment"]]],
    'overlays':[ownerPicture,"Область действия оверлеев|Overlay ownership",["AppShellOverlayHost",["AppShellSession","Окно|Window","Общий тост|Global toast"],["ShellPageScope","Страница|Page","Локальная форма|Local form"]]],
    'dialogs':[dialogPicture,"Вложенный выбор|Nested selection",[["Project","Members"],["out","ShowChildAsync(ids)"],["in","Completed → новые ID|Completed → new IDs"],["in","Closed → прежние ID|Closed → original IDs"]]],
    'dismissal':[decisionPicture,"Проверка условий закрытия|Dismissal checks",[["Нет флага в DismissOn|Trigger disabled","Запрос игнорируется|Ignore trigger"],["CanDismissAsync → false","Оставить форму|Keep open"],["CanDismissAsync → true","Закрыть форму|Dismiss"]]],
    'sheets':[interfacePicture,"Положение нижней панели|Bottom sheet position",[["sheet-low","45%","Краткий вид|Preview"],["sheet-high","85%","Полный список|Full list"]]],
    'popups':[interfacePicture,"Форма фильтра в разных окнах|Filter presentation",[["popup","Широкое окно|Wide host","У кнопки|At anchor"],["sheet-low phone","Узкое окно|Narrow host","Снизу|Bottom sheet"]]],
    'toasts':[lifetimePicture,"Сроки показа независимы|Independent durations",[["0 s","6 s","12 s"],["Saved","Visible","!End","-"],["Backup","Visible","Visible","!End"]]],
    'di':[ownerPicture,"Срок жизни зависимостей|Dependency lifetimes",["App · ServiceProvider",["Window A","Session A","Page scope A"],["Window B","Session B","Page scope B"]]],
    'windows':[stackPicture,"Независимые окна|Independent windows",[["Window A","Documents","Editor"],["Window B","Reports","Q2"]]],
    'aot':[processPicture,"Проверка сборки Native AOT|Native AOT build verification",[["Generator","AppShellPages.g.cs"],["Publish","Native AOT · RID"],["Run","Открыть страницу и получить ответ|Open a page and receive its result"]]],
    'themes':[ownerPicture,"Из чего состоит оформление|What makes up the appearance",["App.axaml",["Resources","Shell.Accent","Shell.Selected"],["ControlTheme","Setters","ControlTemplate"]]],
    'resources':[processPicture,"Поиск ключа ресурса|Looking up a resource",[["View.Resources","Локальное переопределение|Local override"],["Window.Resources","Если ключа нет в View|If absent on the view"],["Application.Resources","Общее значение|Application default"]]],
    'menu-styles':[interfacePicture,"Расположение Bar, Rail и Sidebar|Bar, rail and sidebar placement",[["bar","Bar","Снизу|Bottom"],["rail","Rail","Значки|Icons"],["left","Sidebar","Подписи|Labels"]]],
    'custom-menu':[ownerPicture,"Границы замены шаблонов|Template boundaries",["AppShell",["NavigationLayout","MenuTemplate","NavigationItemsPresenter"],["SelectedSection","ContentPage"]]],
    'surface-styles':[interfacePicture,"Геометрия оверлеев|Overlay geometry",[["dialog","Dialog","По центру|Centered"],["sheet-low","BottomSheet","У края|At the edge"],["notice","Toast","В углу|Corner"]]],
    'performance':[ownerPicture,"Область действия ContainerQuery|ContainerQuery scope",["SearchBar",["Grid.Styles","ContainerQuery"],["Button","Path","TextBlock.caption"]]],
    'toolkit':[dialogPicture,"Доставка заказа 42|Order 42 delivery",[["OrdersViewModel","ShippingViewModel"],["out","ChooseDeliveryCommand → 42"],["in","Pickup → Order 42 · Pickup"],["in","Back → без изменений|Back → unchanged"]]],
    'minimal':[stackPicture,"Вкладка меняется, заказ остаётся|Switch tabs without losing the order",[["Orders","Orders","Order 42"],["Settings","Settings"]]],
    'scope':[lifetimePicture,"Что происходит с подсказкой|Lifetime of a hint",[["Draft","Settings","Pop draft"],["Page toast","Shown","~Owned","!OwnerClosed"]]],
    'rail':[interfacePicture,"Что происходит с шириной страницы|How page width changes",[["rail","Закрыто|Closed","68 DIP"],["overlay","Overlay","68 → 224 DIP"],["left","Inline","68 → 224 DIP"]]],
    'search':[interfacePicture,"Поиск не сдвигает список|Search leaves the list in place",[["plain","Каталог|Catalog","Строка 18|Row 18"],["top","Поиск|Search","Та же позиция|Same offset"]]],
    'fullscreen':[interfacePicture,"Видимость меню на странице|Menu visibility",[["bar","Каталог|Catalog","Панель видна|Bar visible"],["plain","Чертёж|Drawing","Всё место странице|Full page"],["bar","Back","Меню вернулось|Bar restored"]]],
    'lazy':[lifetimePicture,"Когда загружаются отчёты|When reports load",[["Start","Reports","Home","Reports"],["Root","-","Create","~Keep","Reuse"],["Data","-","Load","-","-"]]],
    'secondary':[interfacePicture,"Две оси выбора|Two independent choices",[["dual","Проект A|Project A","Calendar"],["dual","Проект B|Project B","Calendar"]]],
    'split':[interfacePicture,"Выбор без нового уровня|Selection without a push",[["left","Заказ 14|Order 14","Глубина 1|Depth 1"],["left","Заказ 23|Order 23","Глубина 1|Depth 1"]]],
    'mail':[stackPicture,"После выбора письма B|After selecting message B",[["До|Before","A","PDF"],["ReplaceAsync","A","B"],["ReplaceStackAsync","B"]]],
    'guard':[dialogPicture,"Кто решает, можно ли уйти|Who decides whether to leave",[["AppShell","DraftViewModel"],["out","PageLeaveRequest"],["in","Allow · чистый черновик|Allow · unchanged"],["in","DecideAsync · подтверждение|DecideAsync · prompt"]]],
    'selection':[processPicture,"Что меняют два нажатия|What two presses change",[["3 файла|3 files","CanExecute → true"],["Back 1","Снять выделение|Clear selection"],["0 файлов|No files","CanExecute → false"],["Back 2","Закрыть папку|Leave folder"]]],
    'forward':[stackPicture,"Возврат к статье|Reopening an article",[["Push","Contents","Article"],["Back","Contents"],["Forward","Contents","Article"]]],
    'double':[lifetimePicture,"Два нажатия с ключом 42|Two taps with key 42",[["Tap 1","Tap 2","Ready"],["A","Open","Open","Done"],["B","-","~Join","Done"]]],
    'telemetry':[lifetimePicture,"Обработчик занят, очередь на 8 событий|Busy handler with eight waiting slots",[["#1","#2–9","#10"],["Handler","Run #1","Run #1","Run #1"],["Queue","0 / 8","~8 / 8","~8 / 8"],["#10","-","-","!Dropped"]]],
    'view':[processPicture,"Выбор представления готового объекта|View resolution for an instance",[["ReceiptViewModel","A-210"],["AppShellViews","Проверка точного типа|Exact type match"],["ReceiptView","Тот же экземпляр|Same instance"]]],
    'picker':[dialogPicture,"Возврат выбранной даты|Returning the selected date",[["Booking","Calendar"],["out","8 Jul"],["in","Apply → 10 Jul"],["in","Back → 8 Jul"]]],
    'debounce':[lifetimePicture,"Пауза 300 мс после ввода|300 ms after the last edit",[["0 ms","100 ms","250 ms","550 ms"],["Query","K","Ky","Kyo","Kyo"],["Timer","~Wait","~Reset","~Reset","Run"]]],
    'route':[routePicture,"Номер товара в пути|Product ID in a path",["/products/42",["{id:int}","42"],["Product","PageContext<int>"],["abc","Не проходит ограничение int|Fails int constraint"]]],
    'restore':[processPicture,"Восстановление заметки|Restoring a note",[["NoteViewModel","Capture() → Draft"],["TextCodec","Сохранить строку|Encode text"],["RestoreAsync","Создать новый экземпляр|Create new instance"],["Restore(text)","Вставить текст|Apply draft"]]],
    'confirm':[decisionPicture,"Когда удалять черновик?|When to delete a draft?",[["Completed(true)","Удалить|Delete"],["Completed(false)","Оставить|Keep"],["Back / Escape","Оставить|Keep"]]],
    'members':[dialogPicture,"Редактирование списка участников|Editing membership",[["Project","Members"],["out","IDs [1, 3]"],["in","Apply → [1, 3, 5]"],["in","Back → [1, 3]"]]],
    'shortcut':[decisionPicture,"Какие действия разрешены в этом примере|Triggers enabled in this example",[["Ctrl+W","Shortcut → запрос закрытия|Shortcut → request dismissal"],["Back","Back → запрос закрытия|Back → request dismissal"],["Backdrop","Нет флага → оставить|No flag → keep open"]]],
    'filters':[dialogPicture,"Когда обновится каталог|When the catalog refreshes",[["Catalog","BottomSheet"],["out","Filters → copy"],["in","Apply → Completed"],["in","Back → Closed"]]],
    'anchor':[interfacePicture,"Привязка к кнопке|Anchor follows the button",[["popup","Палитра|Palette","Anchors.Color"],["popup phone","После сужения|After resize","Тот же ключ|Same ID"]]],
    'progress':[lifetimePicture,"Обновление тоста по ключу|Updating a toast by key",[["Start","Update","Done"],["ToastKey","Preparing","60%","Done"],["Timeout","~120 s","~Keep","3 s"]]],
    'policy':[lifetimePicture,"Проверка только выбранных сообщений|Evaluate only matching notices",[["Arrival","Worker","Result"],["Review","Match","~Check","Show"],["Muted","Match","~Check","!Dismiss"],["Saved","Show","-","-"]]],
    'service':[ownerPicture,"Зависимости формы сотрудников|People picker dependencies",["PeopleViewModel",["IDirectory","GetPeopleAsync(teamId)"],["OverlayContext","Input → teamId","Complete(id)"]]],
    'reports':[lifetimePicture,"Сколько виден тост в окне отчётов|Report notification duration",[["0 s","4 s","9 s"],["Main","Shown","!End","-"],["Reports","Shown","Shown","!End"]]],
    'aot-check':[processPicture,"Когда проявляется проблема?|Where can a problem appear?",[["Build","Проверить сгенерированные цели|Check generated targets"],["Publish","Проверить IL-предупреждения|Check IL warnings"],["Executable","Навигация и формы|Navigation and forms"]]],
    'form-link':[routePicture,"Адрес из уведомления|Address from the notice",["shop://delivery/42%20Market%20Street",["delivery","DeliveryAddress"],["address","42 Market Street"],["Completed","Применить подтверждённое значение|Apply confirmed input"]]],
    'motion':[lifetimePicture,"Открытие панели сверху|Opening from the top",[["0 ms","120 ms","240 ms"],["Offset Y","~−16","~−8","0"],["Opacity","~0","~0.5","1"]]],
    'position':[interfacePicture,"Один тост и группа|A single toast and the stack",[["notice","ToastCorner","В углу|Corner"],["point","ShowAtAsync","X 24 · Y 180"]]],
    'brand':[ownerPicture,"Ключи двух палитр|Two palettes",["ThemeDictionaries",["Light","Menu.ActiveText · #006557","Menu.ActiveFill · #CFF3E9"],["Dark","Menu.ActiveText · #72E2C7","Menu.ActiveFill · #16483F"]]],
    'menu-design':[interfacePicture,"Меню по ширине оболочки|Menu by shell width",[["bar","< 600","Bar"],["rail","600–899","Rail"],["left","≥ 900","Sidebar"]]],
    'grip':[interfacePicture,"Полоса и область захвата|Handle and hit target",[["grip","Видимая линия|Visible line","HandleBrush"],["hit","Область касания|Touch target","Handle area"]]],
    'checkout':[stackPicture,"Завершение оплаты|Completing checkout",[["До|Before","Basket","Delivery","Payment"],["Completed","Receipt"],["Rejected","Basket","Delivery","Payment"]]],
    'section-return':[processPicture,"Возврат со страницы подписи|Returning from signature settings",[["Request","Исходный раздел|Origin"],["Signature","Настройка в Settings|Inside Settings"],["Back 1","Корень Settings|Settings root"],["Back 2","Request"]]],
    'menu-history':[interfacePicture,"Смена меню при открытой карточке|Change menu while viewing an item",[["bar","719 DIP","Item 17"],["rail","720 DIP","Item 17"]]],
    'document-window':[stackPicture,"Сравнение документов|Comparing documents",[["Window A","Estimate"],["Window B","Contract","Appendix"]]],
    'adaptive-address':[interfacePicture,"Один адрес в двух представлениях|The same address in two presentations",[["sheet-low phone","699 DIP","BottomSheet"],["dialog","700 DIP","Dialog"]]],
    'child-draft':[dialogPicture,"Обновление одной строки адреса|Updating just the address",[["Waybill","AddressBook"],["out","3 позиции · A|3 lines · A"],["in","Completed → 3 × B"],["in","Cancel → 3 × A"]]],
    'toast-hover':[lifetimePicture,"Остаток времени при наведении|Time left under the pointer",[["0 s","1 s","6 s","9 s"],["Hover","4 s","~3 s","3 s","!End"],["Default","4 s","3 s","!End","-"]]],
    'toast-overload':[processPicture,"Один слот и ноль мест ожидания|One visible slot, no waiting space",[["A","Занимает слот|Uses slot"],["B","Запись в журнал|Append to log"],["QueueFull","B не показан|B not shown"],["UnreadCount","+1"]]],
    'signup':[ownerPicture,"Регистрации независимы|Isolated signups",["ShellPageGroup",["Group A","Name: Ana","Address: Ana"],["Group B","Name: ∅"]]],
    'skip-step':[stackPicture,"История при проверке заказа|History on review",[["Digital","Ticket","Review"],["Paper","Ticket","Shipping","Review"]]],
    'return-origin':[stackPicture,"К какому каталогу вернёмся?|Which catalog is retained?",[["До|Before","A","B","Compare","Details"],["Back","A","B","Compare"],["PopTo(B)","A","B"]]],
    'reuse-item':[stackPicture,"Поиск по складу и товару|Lookup by warehouse and product",[["До|Before","A/42","Log"],["A/42","A/42"],["B/42","A/42","Log","B/42"]]],
    'join-result':[dialogPicture,"Один выбор, два ожидающих|One picker, two callers",[["A + B","Picker"],["out","A → Open"],["out","B → Join"],["in","Один ответ для A и B|One answer for A and B"]]],
    'leave-check':[dialogPicture,"Запрос перед выходом|Before leaving",[["Shift","Server"],["out","CanLeaveAsync"],["in","true → Exit"],["in","false → Stay"]]],
    'section-stacks':[stackPicture,"Что хранит каждый раздел|Per-section stacks",[["Inbox","List","Message"],["Settings","Settings","Profile"]]],
    'typed-range':[ownerPicture,"Данные одного ответа|One complete result",["Period","Start","End","Zone"]],
    'four-menus':[interfacePicture,"Четыре диапазона ширины в DIP|Four width ranges in DIP",[["toggle","0–479","Drawer"],["bar","480–759","Bar"],["rail","760–1079","Rail"],["left","1080+","Sidebar"]]],
    'right-rail':[interfacePicture,"Меню справа поверх рабочей области|Right rail over the workspace",[["right-rail","72 DIP","Значки|Icons"],["right-overlay","240 DIP","Названия|Labels"]]],
    'inspector':[interfacePicture,"Свойства выбранной детали|Properties of the selected part",[["sheet-low phone","899 DIP","Bottom · Overlay"],["right","900 DIP","Right · Split"]]],
    'four-edges':[interfacePicture,"Края одной рабочей области|Edges of one workspace",[["left","Left","Ярлыки|Shortcuts"],["top","Top","Поиск|Search"],["right","Right","Свойства|Properties"],["bottom","Bottom","Заметки|Notes"]]],
    'content-shade':[interfacePicture,"Границы затемнения|Backdrop coverage",[["content","Content","Шапка видна|Header clear"],["shade","Shell","Вся оболочка|Entire shell"]]],
    'more-menu':[interfacePicture,"Одна коллекция пунктов|One set of items",[["bar","Широко|Wide","Все видны|All visible"],["more phone","Узко|Narrow","More → 9"]]],
    'section-tree':[ownerPicture,"Путь к продажам|Path to sales",["Office",["Reports","Sales · id=sales"]]],
    'two-regions':[stackPicture,"Стек каждой версии|Stacks by version",[["Before","v1","Appendix A"],["After","v2","Appendix B"]]],
    'busy-dialog':[lifetimePicture,"Можно ли закрыть форму?|Can the form close?",[["Before","Saving","After"],["IsSaving","false","~true","false"],["Escape","Allow","!Block","Allow"]]],
    'discard-dialog':[decisionPicture,"Что делать с правками?|What happens to edits?",[["IsDirty = false","Закрыть без вопроса|Close directly"],["Confirm → false","Продолжить ввод|Keep editing"],["Confirm → true","Отбросить и закрыть|Discard and close"]]],
    'nested-chain':[stackPicture,"Три уровня и возврат|Three levels and a return",[["Выбор|Pick","Request","Directory"],["Создание|Create","Request","Directory","Supplier"],["Cancel","Request","Directory"]]],
    'gesture-set':[decisionPicture,"Какие сочетания принимает форма|Bindings per surface",[["Ctrl+W","BottomSheet"],["Ctrl+Shift+F","BottomSheet"],["Escape","Dialog"],["Back","Обе формы|Both surfaces"]]],
    'sheet-stops':[interfacePicture,"Три положения одной панели|Three positions of one sheet",[["sheet-low","25%","Адрес|Address"],["sheet-mid","55%","Остановки|Stops"],["sheet-high","90%","Маршрут|Route"]]],
    'sheet-width':[interfacePicture,"Где действует ограничение 640 DIP|How the 640 DIP cap applies",[["sheet-low phone","420 DIP","Доступная ширина|Available width"],["bounded","1200 DIP","По центру ≤ 640|Centered ≤ 640"]]],
    'row-popup':[interfacePicture,"Ключ следует за строкой товара|The key follows the product row",[["popup","До сортировки|Before sorting","price-42"],["row","После сортировки|After sorting","price-42"]]],
    'lost-anchor':[interfacePicture,"Кнопка исчезает из дерева|Anchor removal",[["popup","900 DIP","Popup"],["sheet-low","900 DIP","Fallback → BottomSheet"]]],
    'job-keys':[lifetimePicture,"Два параллельных экспорта|Concurrent exports",[["Start","Update B","Close A"],["Sales","Start","Running","!End"],["Stock","Start","70%","70%"]]],
    'undo-delete':[decisionPicture,"Что произойдёт с записью?|What happens to the record?",[["Completed(true)","Restore(id)"],["TimedOut · 8 s","Остаётся в корзине|Stays in trash"],["QueueFull","Восстановление из корзины|Restore from trash"]]],
    'toast-input':[dialogPicture,"Ответ без смены чата|Reply without changing chat",[["Chat #7","Reply"],["out","chatId = 7"],["in","Completed(text) → Send(7)"],["in","Closed → без отправки|Closed → no send"]]],
    'toast-duration':[lifetimePicture,"Переопределение времени показа|Overriding toast duration",[["0 s","3 s","12 s"],["Saved","Shown","!End","-"],["Conflict","Shown","Shown","!End"]]],
    'toast-priority':[decisionPicture,"Когда можно уступить место?|When can a toast yield?",[["Notice → Input","Можно вытеснить|Can preempt"],["Input → Input","Сохранить текущий ввод|Protect ongoing input"],["Input → Notice","Очередь или отказ|Queue or reject"]]],
    'toast-point':[interfacePicture,"Размещение подсказки|Hint location",[["notice","Saved","Общий стек|Shared stack"],["point","120 mm","X 24 · Y 96"]]],
    'first-load':[lifetimePicture,"Три посещения каталога|Three visits",[["Visit 1","Visit 2","Visit 3"],["Once","Load","~Keep","~Keep"]]],
    'polling':[lifetimePicture,"Опрос с интервалом 5 секунд|Five-second polling",[["0 s","5 s","Leave","10 s"],["Timer","~Wait","Read","!Cancel","-"],["Page","Active","Active","Hidden","Hidden"]]],
    'three-operations':[lifetimePicture,"Переход на другую страницу того же раздела|Another page in the same section",[["Start","Push","Back"],["Once","Load","-","-"],["WhileCurrent","Read","!Cancel","Read"],["WhileActive","Stream","!Cancel","Stream"]]],
    'selection-refresh':[lifetimePicture,"Быстрая смена записи|Fast selection change",[["Select A","Select B","A late","B done"],["A","Read","!Cancel","!Ignore","-"],["B","-","~Wait","Read","Show"]]],
    'retry-request':[lifetimePicture,"Повтор после сбоя|Retry after failure",[["Load","Error","Retry","Done"],["Prices","Read","!Offline","Read","Shown"],["RetryCommand","-","Enabled","-","-"]]],
    'page-scope':[ownerPicture,"Владение буферами редакторов|Who owns each editor buffer?",["Window scope",["Scope A","Editor A","Buffer A"],["Scope B","Editor B","Buffer B"]]],
    'form-constructor':[decisionPicture,"Кто создаёт представление?|Who creates the view?",[["Preview","DeliveryAddressView()"],["DI","DeliveryAddressView(viewModel)"],["DataContext","DeliveryAddressViewModel"]]],
    'restore-stacks':[ownerPicture,"Дерево снимка окна|Window snapshot tree",["Window",["Documents","Document A"],["Inbox","Reader → Message"]]],
    'nested-url':[routePicture,"Две части одного ключа|Two parts of one key",["/projects/7/tasks/42",["7","ProjectId"],["42","TaskId"],["TaskLink","Project 7 · Task 42"]]],
    'unknown-link':[decisionPicture,"Что предложить по статусу|Choose a response by status",[["NotFound","Предложить Reports|Offer Reports"],["Rejected","Объяснить отказ|Explain denial"],["Opened","Оставить открытый экран|Keep destination"]]],
    'account-switch':[stackPicture,"Смена компании|Company switch",[["Company A","A","Report"],["Rejected","A","Report"],["Completed","B"]]],
    'hidden-guard':[stackPicture,"Отказ скрытого редактора|A hidden editor refuses",[["До|Before","Root","Editor","Preview"],["Rejected","Root","Editor","Preview"],["Completed","Next"]]],
    'latest-selection':[lifetimePicture,"Пока Reader занят|While Reader is busy",[["A","B","C","Ready"],["A","~Wait","!Cancel","-","-"],["B","-","~Wait","!Cancel","-"],["C","-","-","~Wait","Open"]]],
    'forward-branch':[stackPicture,"После возврата из B|After returning from B",[["До Back|Before Back","A","B"],["Push C","A","C"],["Отказ C|C rejected","A"]]],
    'modal-queue':[lifetimePicture,"Одно место в очереди|One waiting slot",[["Invoice","Print?","Send?","Close"],["Invoice","Open","Open","Open","!End"],["Print","-","~Queued","~Queued","Open"],["Send","-","-","!QueueFull","-"]]],
    'parent-visible':[interfacePicture,"Счёт под диалогом ставки|Invoice under the rate picker",[["dialog","Invoice","Сумма|Total"],["nested","KeepVisible","Ставка|Rate"]]],
    'presentation-fallback':[processPicture,"Повтор только при неподдерживаемом показе|Retry only for unsupported presentation",[["BottomSheet","Родитель открыт|Parent open"],["KeepVisible","UnsupportedPresentation"],["Hide","Повторить один раз|Retry once"]]],
    'toast-owners':[lifetimePicture,"Закрытие страницы и окна|Page and window closure",[["Editor","Back","Close window"],["Hint","Shown","!OwnerClosed","-"],["Backup","Shown","Shown","!HostClosed"]]],
    'window-focus':[lifetimePicture,"Переключение между окнами|Window focus changes",[["A","B","A"],["Stream A","On","!Off","On"],["Stream B","!Off","On","!Off"]]],
    'manual-refresh':[lifetimePicture,"Два независимых условия|Two independent conditions",[["Start","Off","Leave","Return","On"],["IsActive","true","true","!false","true","true"],["AutoRefresh","true","!false","!false","!false","true"],["Feed","Run","!Stop","-","-","Run"]]],
    'state-mismatch':[decisionPicture,"Как читать RestoreResult|Reading RestoreResult",[["VersionMismatch","До применения, стек сохранён|Before applying, stack intact"],["IsPartial","Часть страниц открыта|Some pages opened"],["Completed","Восстановление завершено|Restoration complete"]]],
    'account-keys':[ownerPicture,"Одинаковый номер, разные ключи|Same number, distinct keys",["DocumentId",["Account A","17 → A/17"],["Account B","17 → B/17"]]],
    'back-region':[stackPicture,"Куда уйдёт Back после Reader.Activate()|Back after Reader.Activate()",[["Preview","A","File A"],["Reader","B","File B"],["Reader · Back","B"]]],
    'queue-retry':[processPicture,"Условия повторного перехода|Retry conditions",[["QueueFull","Сохранить ID|Keep ID"],["Confirm","Пользователь согласен|User agrees"],["SelectedId == id","Выбор не изменился|Still selected"],["PushAsync","Одна попытка|One retry"]]],
    'after-navigation':[decisionPicture,"Где произошёл сбой?|When did it fail?",[["До замены|Before replacement","Прежний корень|Old root"],["NavigatedTo","Возможен новый корень|New root may be active"],["CurrentPage == report","Повторить загрузку внутри отчёта|Reload data in place"]]],
    'cancel-wait':[lifetimePicture,"Устаревший запрос|Withdrawing a stale prompt",[["Edit","Send?","Delete","Close"],["Editor","Open","Open","Open","!End"],["Prompt","-","~Queued","!Cancelled","-"]]],
    'popup-swap':[interfacePicture,"Переход к другому якорю|Change popup anchor",[["popup","Rename","Имя|Name"],["row","Color","Цвет|Color"]]],
    'owner-dialog':[lifetimePicture,"Срок запроса на согласование|Approval request lifetime",[["Order 7","Approve?","Remove"],["Scope","Live","Live","!Closed"],["Dialog","-","~Queued","!OwnerClosed"]]],
    'policy-duration':[lifetimePicture,"Срок политики и срок сессии|Policy versus session duration",[["0 s","3 s","12 s"],["Saved","Session","!End","-"],["Review","Policy","Shown","!End"]]],
    'share-uri':[routePicture,"Сборка ссылки из OrderLink|Build a URI from OrderLink",["/orders/42/payments",["Id","42"],["Tab","payments"],["Без Tab|Without Tab","/orders/42"]]],
    'multi-filter':[routePicture,"Два значения в одном массиве|Two values in one array",["/catalog?tag=blue&tag=large",["tag[0]","blue"],["tag[1]","large"],["GetArray<string>","[\"blue\", \"large\"]"]]],
    'link-preview':[processPicture,"Вставка ссылки до перехода|Before following a link",[["Uri.TryCreate","Преобразовать текст|Parse text"],["TryResolve","Проверить шаблон и вход|Validate pattern and input"],["PreviewPattern","Показать назначение|Display destination"],["OpenDetailedAsync","Только после команды пользователя|Only on user action"]]],
    'pause-modal':[lifetimePicture,"Сколько форм остаётся открыто?|How many modals remain?",[["0","1","2","1","0"],["Prices","Run","!Stop","-","-","Run"]]],
    'window-drafts':[dialogPicture,"Закрытие трёх черновиков|Closing three drafts",[["Window","Dialog"],["out","Closing → Cancel = true"],["in","Confirm + та же ревизия → Close|Confirm + same revision → Close"],["in","Правки изменились → остаться|New edits → stay"]]],
    'editor-handoff':[lifetimePicture,"Кто может записывать изменения при каждом значении Epoch|Which window can save at each Epoch value",[["Start","Detach","Close B"],["Owner","A","B","A"],["Epoch","0","1","2"],["A · 0","Write","!Denied","!Denied"]]],
    'selection-rollback':[lifetimePicture,"Что видно слева и справа|What the list and editor show",[["Start","Click B","Stay"],["SelectedItem","A","~B","A"],["Current","A","A","A"]]],
    'cold-link':[lifetimePicture,"Ссылка до готовности окна|Link before startup finishes",[["URI A","URI B","Ready"],["Restore","Load","Load","Done"],["Pending","~A","~B","Open B"]]],
    'edit-conflict':[dialogPicture,"Повтор с новой версией|Retry with an updated version",[["Editor","Server"],["out","Save(v4)"],["in","Conflict(v5)"],["out","Confirm → Save(v5)"],["in","Saved(v6) / Conflict"]]],
    'resume-wizard':[processPicture,"Восстановление после подтверждения|Resume from a checkpoint",[["Address","Ввод адреса|Enter address"],["CommitAsync","Сохранить Next = Payment|Persist Next = Payment"],["Restart","LoadAsync"],["Payment","Новая форма без черновика|Fresh form without the draft"]]],
    'autosave-back':[lifetimePicture,"Один запрос сохранения|One shared save",[["Timer","Back","Done"],["Write v1","Saving","Saving","Saved"],["Back","-","~Wait","Allow"]]],
    'dependent-lists':[lifetimePicture,"Закрытие выбора города|Closing a city picker",[["City A","City B","Close","Reply A"],["A","Load","!Cancel","-","!Ignore"],["B","-","Load","!Cancel","-"]]]
};

// The API already contains navigation examples. Show only links derived from
// this type's own .NET metadata here, never a generic copy of the guide figure.
function apiDiagram(type,names){
    const special=apiPictures[type.id];
    if(special)return special[0](type.id,special[1],special[2]);
    const heading=esc(nameOf(type));
    function chips(items){
        return '<div class="viz-chips">'+items.join('')+'</div>';
    }
    function member(i,text){
        return go('api/'+type.id+'/m-'+i,esc(text));
    }
    if(type.kind==='enum'){
        const values=names.members.map((s,i)=>[i,s.split(' = ')]).sort((a,b)=>Number(a[1][1])-Number(b[1][1]));
        return vizName(type.id,'values',type.name.split('.').at(-1)+' · '+T('значения','values'),
            chips(values.map(([i,[key,value]])=>member(i,key+' = '+value))));
    }
    const variants=topics.filter(t=>t.name.startsWith(type.name+'.'));
    if(variants.length){
        return vizName(type.id,'variants',T('Варианты результата','Result variants'),
            '<b>'+heading+'</b>'+chips(variants.map(v=>go(typeLink(v),esc(v.name.split('.').at(-1))))));
    }
    const unique=[];
    const fields=[];
    const methods=[];
    const events=[];
    for(const [i,s] of names.members.entries()){
        if(!s.startsWith('public ')||s.includes(' operator '))continue;
        const key=memberName(s);
        if(!key||unique.includes(key)||key===nameOf(type).split('<')[0]||
            ['Equals','ToString','GetHashCode','Deconstruct','Clone'].includes(key))continue;
        unique.push(key);
        const target=s.includes(' event ')?events:s.includes('(')?methods:fields;
        target.push(member(i,key));
    }
    const rows=[[T('Данные','Data'),fields],[T('Вызовы','Calls'),methods],[T('События','Events'),events]].filter(([,v])=>v.length);
    if(!rows.length){
        const derived=window.apiIndex.filter(a=>a!==type&&a.signature.split(' : ')[1]?.includes('AppShell.Avalonia.'+type.name));
        return derived.length?vizName(type.id,'variants',T('Реализации','Implementations'),'<b>'+heading+'</b>'+
            chips(derived.map(a=>go('api/'+a.id,esc(nameOf(a)))))):'';
    }
    const style=type.kind==='record'?'record':type.kind==='interface'?'interface':'members';
    return vizName(type.id,style,T('Карта API','API map')+' · '+nameOf(type),rows.map(([label,links])=>
        '<div class="viz-member"><b>'+label+'</b>'+chips(links.slice(0,6))+(links.length>6?'<small>+'+(links.length-6)+'</small>':'')+'</div>').join(''));
}
const apiPictures={
    'Navigation.DeepLinks.DeepLinkBinding-1':[dialogPicture,'DeepLinkBinding<T>',[
        ['DeepLinkValues','T'],['out','read(values)'],['in','write(values, input) · опционально|write(values, input) · optional']]],
    'Navigation.DeepLinks.DeepLinkConverterAttribute-1':[processPicture,'DeepLinkConverterAttribute',[
        ['URI','Значение параметра|Parameter value'],['TConverter','Преобразование из строки|Parse text'],['T','Поле входных данных|Input field']]],
    'Navigation.Groups.ShellPageGroup':[ownerPicture,'ShellPageGroup',['PageOptions.Group',['ShellGroupState<T>','Step 1','Step 2']]],
    'Navigation.Registration.AppShellViewAttribute-1':[processPicture,'AppShellViewAttribute',[
        ['TViewModel','Уже созданный экземпляр|Existing instance'],['AppShellViews','Точное совпадение типа|Exact type match'],['View','DataContext']]],
    'Overlays.Registration.ShellOverlayTarget-2':[dialogPicture,'ShellOverlayTarget<TInput, TResult>',[
        ['ShowAsync','OverlayContext'],['out','TInput'],['in','Completed(TResult)'],['in','Closed(Reason)']]],
    'Themes.ShellTheme':[ownerPicture,'ShellTheme',['Application.Styles',['ShellTheme','Button','TextBox','ScrollViewer']]],
    'Lifecycle.LifecyclePolicy':[decisionPicture,'LifecycleState → bool',[
        ['true','Операция разрешена|Operation allowed'],['false','Операция запрещена|Operation blocked']]]
};
function courseDiagram(id){
    const [draw,title,rows]=coursePictures[id];
    return draw('course-'+id,title,rows);
}
const coursePictures={
    shell:[stackPicture,'Три раздела PocketLedger|PocketLedger sections',[['Home','Balance'],['Journal','List','Groceries'],['Family','Budget']]],
    context:[ownerPicture,'Одна книга для двух окон|One book for two windows',['App · LedgerStore',['MainScope','AppShellSession','HomeViewModel'],['BoardWindow','BoardShell','Members']]],
    di:[ownerPicture,'Границы DI в PocketLedger|PocketLedger DI scopes',['App · root provider','LedgerStore · Singleton',['MainScope','AppShellSession A','HomeViewModel','MainView'],['OpenShellWindowAsync','AppShellSession B','BoardWindow']]],
    toolkit:[processPicture,'Нажатие Open journal|Pressing Open journal',[['Button.Command','JournalCommand'],['RelayCommand','HomeViewModel.Journal()'],['INavigator','SelectSectionAsync("journal")']]],
    resize:[interfacePicture,'Ширина PocketLedger в DIP|PocketLedger width in DIP',[['bar phone','420','Bar'],['rail','720','Rail'],['left','1080','Sidebar']]],
    finish:[ownerPicture,'Что меняет MenuTemplate|What MenuTemplate changes',['AppShell',['Sidebar','WORKSPACE','NavigationItemsPresenter'],['Content','Journal','Receipt']]],
    receipt:[dialogPicture,'Открытие Groceries|Opening Groceries',[['EntryRowViewModel','AppShell'],['out','PushAsync · Entry #3'],['in','NavigationResult.Completed']]],
    stack:[stackPicture,'Возврат к одному чеку|Back to a specific receipt',[['Explain','Journal','Receipt','Account'],['Compare','Journal','Receipt','Account','Member'],['PopTo','Journal','Receipt']]],
    result:[dialogPicture,'Данные между страницами|Data across the page boundary',[['HomeViewModel','ComposeViewModel'],['out','ComposeRequest · Expense'],['in','Completed → Entry'],['in','Back → Closed']]],
    guard:[decisionPicture,'Можно ли закрыть редактор?|Can the editor close?',[['Save → _accepting','Allow'],['Пусто|Empty','Allow'],['Правки|Edits','ConfirmAsync → true / false']]],
    reader:[stackPicture,'Смена покупки в Family|Changing the purchase in Family',[['Journal','List','Receipt #1'],['Reader · Alex','Groceries','Account'],['Reader · Sam','Metro pass']]],
    sheet:[interfacePicture,'Панель изменения лимита|Monthly limit sheet',[['sheet-low phone','48%','Limit'],['sheet-high phone','80%','Limit'],['bounded','Windows','≤ 480 DIP']]],
    popup:[interfacePicture,'Выбор участника|Member filter',[['popup phone','Everyone','Filter'],['plain phone','Sam','Metro pass']]],
    search:[lifetimePicture,'Поиск заметки|Filtering notes',[['0 ms','100 ms','350 ms','Receipt'],['Query','M','Me','Me','~Me'],['Search','~Wait','~Reset','Run','!Off']]],
    links:[processPicture,'Из Home в Journal и обратно|From Home to Journal and back',[['/entry/3','Groceries'],['Journal','Receipt #3'],['Back 1','Journal'],['Back 2','Home']]],
    bookmark:[routePicture,'Какие данные восстанавливаются|What is restored',['workspace.json + book.json',['entry','RestoreKey'],['3','Entry.Id'],['ReceiptViewModel','Groceries']]],
    windows:[ownerPicture,'Какие данные обновляет каждый источник|What each source updates',['PocketLedger',['LedgerStore.Changed','HomeViewModel.Total','BoardWindow.Remaining'],['Session A · PagePushed','HomeViewModel.Opened']]]
};
