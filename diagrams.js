'use strict';

// Values are the actual steps in the example, not placeholder nodes.
const vizText=value=>esc(t(value));
const vizName=(id,kind,caption,html)=>`<figure class="viz viz-${kind}" data-diagram="${esc(id)}">
  <figcaption>${vizText(caption)}</figcaption>${html}</figure>`;
function stackPicture(id,title,stacks){
    const panels=stacks.map(([name,...pages])=>`<div><b>${vizText(name)}</b>
      <ol>${pages.map((page,i)=>i===pages.length-1
        ?`<li aria-current="page">${vizText(page)}<span>${T('Текущая','Current')}</span></li>`
        :`<li>${vizText(page)}</li>`).join('')}</ol></div>`).join('');
    return vizName(id,'stacks',title,'<div class="viz-panels">'+panels+'</div><small>'+
        T('Корень каждого стека внизу.','The root of each stack is at the bottom.')+'</small>');
}
function lifetimePicture(id,title,rows){
    const [times,...lanes]=rows;
    const headings=times.map(time=>`<th scope="col">${vizText(time)}</th>`).join('');
    const tracks=lanes.map(([key,...bars])=>{
        const cells=bars.map((bar,i)=>{
            const state=bar==='-'?'idle':bar.startsWith('!')?'stop':bar.startsWith('~')?'wait':'run';
            const text=bar==='-'?T('Нет работы','Idle'):vizText(bar.replace(/^[!~]/,''));
            return `<td class="${state}"><span aria-hidden="true">${vizText(times[i])}</span>${text}</td>`;
        }).join('');
        return `<tr><th scope="row">${vizText(key)}</th>${cells}</tr>`;
    }).join('');
    return vizName(id,'time',title,`<div class="viz-scroll"><table class="viz-times" aria-label="${vizText(title)}">
      <thead><tr><th scope="col">${T('Операция','Operation')}</th>${headings}</tr></thead>
      <tbody>${tracks}</tbody></table></div>`);
}
function dialogPicture(id,title,rows){
    const [[left,right],...messages]=rows;
    const arrows=messages.map(([direction,body],index)=>{
        const [from,to]=direction==='out'?[left,right]:[right,left];
        const alternative=direction==='alt'&&index>0&&messages[index-1][0]==='alt';
        const label=alternative?`<b class="viz-or">${T('или','or')}</b>`:'';
        const route=T(`От ${vizText(from)} к ${vizText(to)}`,`From ${vizText(from)} to ${vizText(to)}`);
        return `<div class="${direction}">${label}<span class="sr">${route}. </span><span>${vizText(body)}</span></div>`;
    }).join('');
    return vizName(id,'messages',title,`<div class="viz-ends"><b>${vizText(left)}</b><b>${vizText(right)}</b></div>
        <div class="viz-wire">${arrows}</div>`);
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
    if(id==='redirect-loop'){
        return vizName(id,'dispatch','Гость открывает защищённый адрес|A guest opens a protected URI',
            `<div class="viz-routes">
              <div><b>${T('Для /login есть исключение','With a /login exemption')}</b>
                <ol>
                  <li>Intercept · ${T('защищённый URI','protected URI')}</li>
                  <li>Redirect → /login</li>
                  <li>Intercept · /login</li>
                  <li class="ok">Allow · ${T('открывается страница входа','the login page opens')}</li>
                </ol>
              </div>
              <div><b>${T('Без исключения для /login','Without a /login exemption')}</b>
                <ol>
                  <li>Intercept · ${T('защищённый URI','protected URI')}</li>
                  <li>Redirect → /login</li>
                  <li>Intercept · /login → Redirect<br>${T('Повтор до исчерпания лимита','Repeat until the limit is reached')}</li>
                  <li class="stop">RedirectLoop · ${T('переход отклонён','navigation rejected')}</li>
                </ol>
              </div>
            </div>`);
    }
    return vizName(id,'dispatch','Путь одного Deep Link|One Deep Link through the router',
        `<div class="viz-router">
          <div class="viz-node"><small>URI</small><b>/orders/42</b></div>
          <div class="viz-node"><b>${T('Разбор адреса','Resolve URI')}</b><small>${T('Шаблон и типы параметров','Pattern and parameter types')}</small></div>
          <aside>NotFound<br>Invalid<wbr>Parameters</aside>
          <div class="viz-node"><b>Intercept</b><small>${T('Проверка доступа','Check access')}</small></div>
          <aside><b>Reject</b><br>Rejected</aside>
          <div class="viz-node ok"><b>Allow</b><small>${T('Открыть страницу или форму','Open page or form')}</small></div>
          <div class="viz-loop"><b>Redirect</b><span>${T('Новый URI возвращается на разбор','Resolve the new URI again')}</span></div>
        </div><small>${T('Без Intercept разрешение не требуется. Статус открытия и ответ пользователя — разные результаты.','With no interceptor the matched target opens directly. Opening and user confirmation are distinct outcomes.')}</small>`);
}
function mechanism(item){
    const id=item.id;
    if(id==='dispatch'||id==='redirect-loop')return linkDispatch(id);
    const [draw,title,rows]=diagramPlans[id];
    return draw(id,title,rows);
}

const diagramPlans={
    'start':[stackPicture,"История разделов OrderDesk|OrderDesk section history",[["Orders","Orders","Order #42"],["Settings","Settings"]]],
    'shell':[ownerPicture,"Как оболочка и хост используют одну сессию|How the shell and host share a session",["Window",["AppShellSession","Navigation","NavigationEvents"],["AppShellOverlayHost","Session = session",["AppShell","Session = session"]]]],
    'layouts':[interfacePicture,"Раскрытие Rail с 68 до 224 DIP|Expanding the rail from 68 to 224 DIP",[["rail","Свёрнуто|Collapsed","Меню занимает 68 DIP|Menu reserves 68 DIP"],["rail-overlay","Overlay · < 960 DIP","Меню 224 DIP над страницей, отступ 68 DIP|224 DIP menu over the page, 68 DIP reserved"],["rail-inline","Inline · ≥ 960 DIP","Меню занимает 224 DIP, страница уже на 156 DIP|224 DIP reserved, page narrows by 156 DIP"]]],
    'sections':[ownerPicture,"Группы и раздел продаж|Menu groups and the sales section",["AppShell",["Office",["Reports",["Sales","ContentPage"]]]]],
    'drawers':[interfacePicture,"Режимы Overlay и Split|Overlay and Split modes",[["plain","Закрыто|Closed","Вся ширина|Full width"],["overlay","Overlay","Над страницей|Covers page"],["left","Split","Делит ширину|Shares width"]]],
    'panes':[interfacePicture,"Список рейсов и сведения о рейсе|Flight list and details",[["phone","< 700 DIP","Одна область|Single pane"],["left","≥ 700 DIP","Обе области|Two panes"]]],
    'navigation':[stackPicture,"Открытие страницы 3 из стека 1 → 2|Opening page 3 from stack 1 → 2",[["До перехода|Before","1","2"],["PushAsync","1","2","3"],["ReplaceAsync","1","3"]]],
    'options':[decisionPicture,"Две проверки PushAsync без результата страницы|Two checks for a push without a page result",[["1 · Совпадающий запрос ещё выполняется|1 · A matching request is pending","DuplicatePolicy · Allow по умолчанию, Join, Ignore или Reject|DuplicatePolicy · Allow by default, Join, Ignore or Reject"],["2 · Запрос дошёл до стека|2 · The request reaches the stack","Reuse · AlwaysPush по умолчанию, ReuseCurrent для вершины, PopToExisting для всего стека|Reuse · AlwaysPush by default, ReuseCurrent for the top, PopToExisting for the whole stack"]]],
    'back':[decisionPicture,"Кто обрабатывает Back на странице?|Who handles Back on the page?",[["BackHandler.CanExecute(null) → true","Команда выполняется. Переход по стеку не запрашивается.|Run the command without requesting a stack pop."],["BackHandler.CanExecute(null) → false","Обычный возврат с проверкой CanLeaveCommand, если она задана.|Continue Back and consult CanLeaveCommand before leaving if present."],["BackHandler не задан|No BackHandler","Обычный возврат с проверкой ухода|Normal Back with a leave check"]]],
    'regions':[stackPicture,"Какой стек хранит историю переходов?|Which stack owns the navigation history?",[["Окно|Window","Карта|Map"],["Details","Оборудование|Asset","История работ|Service history"]]],
    'events':[dialogPicture,"Срок подписки listener на PagePushed|Lifetime of the PagePushed listener",[["AppShellSession","Подписчик|Subscriber"],["in","Subscribe<PagePushed>(OnPageOpened) → listener"],["out","PagePushed → OnPageOpened"],["in","listener.Dispose() · отписка от PagePushed|listener.Dispose() · unsubscribe from PagePushed"]]],
    'generator':[processPicture,"От объявления ProductPage до открытия страницы|From the ProductPage declaration to navigation",[["ProductPage","[AppShellPage<ProductViewModel>]"],["PageContext<int>","Генератор определяет тип входа при сборке|Generator infers input at build time"],["AppShellPages.Product","Компилятор проверяет тип аргумента|Compiler checks the argument type"],["PushAsync","При переходе AppShell создаёт ViewModel и View|AppShell creates the ViewModel and view during navigation"]]],
    'results':[dialogPicture,"Возможные ответы на запрос выбора|Possible outcomes of a picker request",[["Вызывающая команда|Caller","AppShell · PickerViewModel"],["out","PushForResultAsync(AppShellPages.Picker, teamId, ct)"],["alt","Выбор имени → Completed.Value = name|Name selected → Completed.Value = name"],["alt","Back → Closed без значения|Back → Closed without a value"],["alt","Страница не открылась → NotOpened.Reason|Page failed to open → NotOpened.Reason"]]],
    'state':[ownerPicture,"Разделы и вложенные стеки в снимке|Sections and nested stacks in a snapshot",["NavigationState","ActiveSection",["Sections[Id]",["PageState","RestoreKey","Version","Input","State","GroupId",["Regions[RestorationKey]","PageState"]]]]],
    'lifecycle':[lifetimePicture,"Возврат после успешной загрузки профиля|Returning after the profile loads successfully",[["Открытие|Open","Уход|Leave","Возврат|Return"],["Once","Загрузка|Loading","Загрузка|Loading","Готово|Loaded"],["WhileActive","Поток цен|Price stream","!Запрос отмены|Cancel requested","Новый поток|New stream"]]],
    'policies':[lifetimePicture,"Фокус окна на активной странице без диалога|Focus changes on an active page with no dialog",[["Фокус|Focused","Нет фокуса|Unfocused","Фокус|Focused"],["IsWindowActive","true","!false","true"],["Предпросмотр|Preview","Показ|Show","!Стоп|Stop","Показ|Show"]]],
    'restarts':[lifetimePicture,"Когда начинается следующая попытка|When the next attempt starts",[["Старт|Start","Перезапуск|Restart","Завершение A|A ends","Новый запуск|New run"],["A","Работа|Running","!Запрос отмены|Cancel requested","!Остановка|Stopped","-"],["B","-","~Ожидание|Waiting","~Ожидание|Waiting","Запуск|Start"]]],
    'links':[routePicture,"Как шаблон shop://products/{id:int} открывает товар|How shop://products/{id:int} opens a product",["shop://products/42",["shop","Схема URI|URI scheme"],["shop://products/{id:int}","AppShellPages.Product"],["42","PageContext<int>.Input"]]],
    'binding':[routePicture,"Части адреса в OrderLink|URL parts in OrderLink",["/orders/42/payments?Tag=red&Tag=large#total",["42","Order = 42"],["payments","Tab = payments"],["Tag × 2","Tag = [red, large]"],["#total","Fragment = total"]]],
    'overlays':[ownerPicture,"Кому принадлежат диалог и уведомление в примере|Who owns the example dialog and toast",["AppShellOverlayHost",["AppShellSession","session.Dialogs.ShowAsync"],["ShellPageScope","owner?.Toasts.Notify"]]],
    'dialogs':[dialogPicture,"Как проект получает список участников|How a project receives the member list",[["Project · сохраняет SelectedIds при отмене|Project · keeps SelectedIds on cancellation","Members"],["out","ShowChildAsync(AppShellOverlays.Members, SelectedIds.ToArray(), ct)"],["alt","Подтверждение → Completed.Value с выбранными ID|Confirm → Completed.Value with selected IDs"],["alt","Back → Closed без значения|Back → Closed without a value"]]],
    'dismissal':[decisionPicture,"Проверка запроса на закрытие редактора|Checking an editor dismissal request",[["Способ отсутствует в DismissOn|Trigger missing from DismissOn","Игнорировать запрос|Ignore request"],["Способ разрешён, CanDismissAsync → false|Trigger enabled, CanDismissAsync → false","Оставить редактор открытым|Keep the editor open"],["Способ разрешён, CanDismissAsync → true|Trigger enabled, CanDismissAsync → true","Закрыть редактор|Dismiss the editor"]]],
    'sheets':[interfacePicture,"Две высоты нижней панели фильтров|Two filter sheet heights",[["sheet-45","45%","Краткий вид|Preview"],["sheet-high","85%","Полный список|Full list"]]],
    'popups':[interfacePicture,"Где открываются фильтры при доступной кнопке Filters|Where filters open when the Filters button is available",[["popup","≥ 720 DIP","У кнопки Filters|At the Filters button"],["sheet-low phone","< 720 DIP","Нижняя панель|Bottom sheet"]]],
    'toasts':[lifetimePicture,"Два уведомления без пауз при наведении|Two toasts without hover pauses",[["0 с|0 s","6 с|6 s","12 с|12 s"],["Saved","На экране|Visible","!Закрыто|Closed","-"],["Backup finished","На экране|Visible","На экране|Visible","!Закрыто|Closed"]]],
    'di':[ownerPicture,"Области DI для двух окон|DI scopes for two windows",["ServiceProvider",["Окно A|Window A","Сессия A|Session A","Область страницы A|Page scope A"],["Окно B|Window B","Сессия B|Session B","Область страницы B|Page scope B"]]],
    'windows':[stackPicture,"Какая страница остаётся в каждом окне|Which page remains in each window",[["MainWindow","Home","Note 42"],["ReportsWindow","Reports","Q2"]]],
    'aot':[processPicture,"Проверка сборки Native AOT|Native AOT build verification",[["Сборка|Build","AppShellPages.g.cs"],["Публикация|Publish","Native AOT · win-x64"],["Проверка|Verify","Открыть страницу и получить результат|Open a page and receive its result"]]],
    'themes':[ownerPicture,"Где объявлены кисти, стиль кнопки и шаблон пункта|Where the brushes, button style and item template are declared",["Примеры оформления|Styling examples",["Window.Resources","Shell.Accent","Shell.Hover"],["StackPanel.Styles",["Button.action","Background = Shell.Selected"],["Button.action:pointerover","Background = Shell.Hover"]],["AppShell",["NavigationItemTemplate","Section.Icon","Section.Header"]]]],
    'resources':[processPicture,"Поиск ключа ресурса|Looking up a resource",[["View.Resources","Локальное переопределение|Local override"],["Window.Resources","Если ключа нет в View|If absent on the view"],["Application.Resources","Общее значение|Application default"]]],
    'menu-styles':[interfacePicture,"Расположение Bar, Rail и Sidebar|Placement of Bar, Rail and Sidebar",[["bar","Bar","Снизу|Bottom"],["rail","Rail","Значки|Icons"],["left","Sidebar","Подписи|Labels"]]],
    'custom-menu':[ownerPicture,"Шаблон одной раскладки или всей оболочки|Template for one layout or the entire shell",["AppShell",["NavigationLayout",["MenuTemplate","NavigationItemsPresenter"]],["ControlTemplate",["DockPanel","ItemsControl","ContentPresenter → SelectedSection"]]]],
    'surface-styles':[interfacePicture,"Расположение форм и уведомлений|Form and notification placement",[["dialog","Dialog","По центру|Centered"],["sheet-low","BottomSheet","У нижнего края|Bottom edge"],["notice","Toast","В углу|Corner"]]],
    'performance':[ownerPicture,"Где объявлен ContainerQuery и какой Grid он измеряет|Where ContainerQuery is declared and which Grid it measures",["Внешний Grid|Outer Grid",["Grid.Styles","ContainerQuery · Name=SearchBar"],["Grid · Container.Name=SearchBar","Container.Sizing=Width",["Button",["StackPanel","Path","TextBlock.caption"]]]]],
    'toolkit':[dialogPicture,"Выбор доставки для заказа 42|Choosing delivery for order 42",[["OrdersViewModel","ShippingViewModel"],["out","PushForResultAsync(AppShellPages.Shipping, number, ct)"],["alt","Pickup → Status = Order 42 · Pickup"],["alt","Back → Closed, Status не меняется|Back → Closed, Status stays unchanged"]]],
    'minimal':[processPicture,'Возврат к заказу без DI|Returning to an order without DI',[
        ['Orders · PushAsync','Открыт заказ № 42.|Order #42 is open.'],
        ['Settings','Видны настройки. В стеке Orders остаётся заказ № 42.|Settings is visible. Order #42 remains on the Orders stack.'],
        ['Orders','Показывается прежняя карточка без повторного PushAsync.|The same order appears without another PushAsync.']]],

    'scope':[lifetimePicture,"Когда закрывается уведомление страницы|When a page toast closes",[["Черновик|Draft","Настройки|Settings","Закрытие страницы|Pop the draft page"],["Тост страницы|Page toast","Показан|Shown","~Владелец в стеке|Owner on stack","!OwnerClosed"]]],
    'rail':[interfacePicture,"Ширина Rail и место для страницы|Rail width and space for the page",[["rail","Свёрнуто|Collapsed","Меню занимает 68 DIP|Menu takes 68 DIP"],["rail-overlay","Overlay · < 960 DIP","Меню 224 DIP, ширина страницы прежняя|224 DIP menu, same page width"],["rail-inline","Inline · ≥ 960 DIP","Меню 224 DIP, страница уже на 156 DIP|224 DIP menu, page 156 DIP narrower"]]],
    'search':[interfacePicture,"Поиск не сдвигает список|Search leaves the list in place",[["plain","Каталог|Catalog","Строка 18|Row 18"],["top","Поиск|Search","Та же позиция|Same offset"]]],
    'fullscreen':[interfacePicture,"Видимость меню на странице|Menu visibility",[["bar","Каталог|Catalog","Панель видна|Bar visible"],["plain","Чертёж|Drawing","Всё место странице|Full page"],["bar","Back","Меню вернулось|Bar restored"]]],
    'lazy':[lifetimePicture,"Когда загружаются отчёты|When reports load",[["Запуск|Startup","Reports","Главная|Home","Reports"],["Корневая страница|Root page","-","Создание|Create","~В стеке|In stack","Повторный показ|Reuse"],["Данные|Data","-","Загрузка|Load","-","-"]]],
    'secondary':[interfacePicture,"Смена проекта при открытом календаре|Switching projects with the calendar open",[["dual","Проект A|Project A","Календарь|Calendar"],["dual","Проект B|Project B","Календарь|Calendar"]]],
    'split':[interfacePicture,"Выбор без нового уровня|Selection without a push",[["left","Заказ 14|Order 14","Глубина 1|Depth 1"],["left","Заказ 23|Order 23","Глубина 1|Depth 1"]]],
    'mail':[stackPicture,"Два способа открыть письмо B|Two ways to open message B",[["До выбора|Before selection","Письмо A|Message A","Tickets.pdf"],["ReplaceAsync","Письмо A|Message A","Письмо B|Message B"],["ReplaceStackAsync","Письмо B|Message B"]]],
    'guard':[dialogPicture,"Как черновик отвечает на запрос об уходе|How a draft handles a leave request",[["AppShell","DraftViewModel"],["out","PageLeaveRequest"],["alt","Allow · нет несохранённых правок|Allow · no unsaved changes"],["alt","DecideAsync · есть правки, спросить о выходе|DecideAsync · unsaved changes, ask before leaving"]]],
    'selection':[processPicture,"Два нажатия Back в папке|Two Back presses in a folder",[["Выделено 3 файла|3 files selected","CanExecute → true"],["Back · 1","Снять выделение|Clear selection"],["Нет выделения|None selected","CanExecute → false"],["Back · 2","Закрыть папку|Leave folder"]]],
    'forward':[stackPicture,"Повторное открытие статьи через Forward|Reopening an article with Forward",[["PushAsync","Оглавление|Contents","Статья 42|Article 42"],["Back","Оглавление|Contents"],["Forward","Оглавление|Contents","Статья 42|Article 42"]]],
    'double':[lifetimePicture,"Два нажатия для товара 42|Two taps on product 42",[["Нажатие 1|Tap 1","Нажатие 2|Tap 2","Результат|Result"],["Запрос A|Request A","Загрузка|Loading","Загрузка|Loading","Готово|Done"],["Запрос B|Request B","-","~Ожидание A|Waiting for A","Готово|Done"]]],
    'telemetry':[lifetimePicture,"Обработчик занят, очередь на 8 событий|Busy handler with eight waiting slots",[["#1","#2–9","#10"],["Обработчик|Handler","Событие 1|Event 1","Событие 1|Event 1","Событие 1|Event 1"],["Очередь|Queue","0 / 8","~8 / 8","~8 / 8"],["#10","-","-","!Пропущено|Dropped"]]],
    'view':[processPicture,"Как AppShellViews находит представление чека|How AppShellViews resolves the receipt view",[["ReceiptViewModel","A-210"],["AppShellViews","Проверка точного типа|Exact type match"],["ReceiptView","Получает исходную ReceiptViewModel|Receives the original ReceiptViewModel"]]],
    'picker':[dialogPicture,"Как выбор в календаре меняет дату брони|How the calendar updates the booking date",[["Бронь · при Closed остаётся 8 июля|Booking · keeps 8 Jul on Closed","Календарь|Calendar"],["out","Открыть с датой 8 июля|Open with 8 Jul"],["alt","Применить → Completed · 10 июля|Apply → Completed · 10 Jul"],["alt","Back → Closed · без даты|Back → Closed · no date"]]],
    'debounce':[lifetimePicture,"Пауза 300 мс после ввода|300 ms after the last edit",[["0 мс|0 ms","100 мс|100 ms","250 мс|250 ms","550 мс|550 ms"],["Query","K","Ky","Kyo","Kyo"],["Таймер|Timer","~Ожидание|Wait","~Сброс|Reset","~Сброс|Reset","Поиск|Search"]]],
    'route':[routePicture,"Как AppShell проверяет номер товара|How AppShell validates a product ID",["/products/42",["{id:int}","42"],["Product","PageContext<int>"],["/products/abc","abc не соответствует int|abc fails the int constraint"]]],
    'restore':[processPicture,"Как черновик попадает в новую заметку|Restoring the draft in a new note instance",[["NoteViewModel","Capture() → Draft"],["TextCodec","Закодировать текст|Encode text"],["RestoreAsync","Создать новую NoteViewModel|Create a new NoteViewModel"],["Restore(text)","Применить черновик|Apply draft"]]],
    'confirm':[decisionPicture,"Когда удалять черновик?|When to delete a draft?",[["Completed(true)","Удалить|Delete"],["Completed(false)","Оставить|Keep"],["Back / Escape","Оставить|Keep"],["Closed · QueueFull","Оставить и вызвать ShowBusyState()|Keep and call ShowBusyState()"]]],
    'members':[dialogPicture,"Состав проекта после закрытия формы|Project members after the picker closes",[["Проект · при Closed остаются [1, 3]|Project · keeps [1, 3] on Closed","Участники|Members"],["out","Копия списка [1, 3]|Copy of IDs [1, 3]"],["alt","Применить → Completed · [1, 3, 5]|Apply → Completed · [1, 3, 5]"],["alt","Back → Closed · без списка|Back → Closed · no IDs"]]],
    'shortcut':[decisionPicture,"Какие действия запрашивают закрытие формы|Which actions request dismissal",[["Ctrl+W","Shortcut → проверка закрытия|Shortcut → dismissal check"],["Back","Back → проверка закрытия|Back → dismissal check"],["CloseButton","Кнопка закрытия → проверка|Close button → dismissal check"],["Фон|Backdrop","Форма остаётся открытой|Form stays open"]]],
    'filters':[dialogPicture,"Когда обновятся фильтры каталога|When catalog filters change",[["Каталог|Catalog","BottomSheet"],["out","Копия фильтров|Copy of current filters"],["alt","Применить → Completed · новые фильтры|Apply → Completed · new filters"],["alt","Back → Closed · фильтры прежние|Back → Closed · filters unchanged"]]],
    'anchor':[interfacePicture,"Палитра у одной и той же кнопки Color|Palette placement at the same Color button",[["popup","Широкое окно|Wide window","Под кнопкой · Anchors.Color|Below button · Anchors.Color"],["popup phone","Узкое окно|Narrow window","Над кнопкой · Anchors.Color|Above button · Anchors.Color"]]],
    'progress':[lifetimePicture,"Один тост с ключом export-{jobId}|One toast with the key export-{jobId}",[["Начало|Start","Обновление|Update","Завершение|Finish"],["Текст|Text","Preparing","Exporting","Done"],["Прогресс|Progress","-","60%","-"],["Срок показа|Duration","~120 с|120 s","~Прежний|Unchanged","3 с|3 s"]]],
    'policy':[lifetimePicture,"Какие тосты проходят фоновую проверку|Which toasts are checked in the background?",[["Поступление|Arrival","Фоновая задача|Worker","Результат|Result"],["review","Совпадение|Match","~Проверка|Check","ShowInOrder"],["muted","Совпадение|Match","~Проверка|Check","!Dismiss"],["Без ключа|Unkeyed","Нет совпадения|No match","-","~Обычная очередь, пока нет места|Normal queue while slots are full"]]],
    'service':[ownerPicture,"Что получает форма выбора сотрудника|What the people picker receives",["PeopleViewModel",["IDirectory","GetPeopleAsync(teamId, ct)"],["OverlayContext<int, int>","Input → teamId","Complete(id)"]]],
    'reports':[lifetimePicture,"Срок показа тостов в двух окнах|Toast duration in two windows",[["0 с|0 s","4 с|4 s","9 с|9 s"],["Главное окно|Main window","Показан|Visible","!Закрыт|Dismissed","-"],["ReportsWindow","Показан|Visible","Показан|Visible","!Закрыт|Dismissed"]]],
    'aot-check':[processPicture,"Проверки при сборке, публикации и запуске|Checks at build, publish and launch",[["Сборка|Build","Проверить сгенерированные цели|Check generated targets"],["Публикация|Publish","Проверить предупреждения IL|Check IL warnings"],["Запуск|Launch","Проверить навигацию и формы|Test navigation and forms"]]],
    'form-link':[routePicture,"Как адрес из ссылки попадает в форму|How the link supplies the form address",["shop://delivery/42%20Market%20Street",["delivery","DeliveryAddress"],["address","42 Market Street"],["Completed","Применить подтверждённое значение|Apply confirmed input"]]],
    'motion':[lifetimePicture,"Смещение и прозрачность панели при открытии|Drawer offset and opacity while opening",[["0 мс|0 ms","120 мс|120 ms","240 мс|240 ms"],["Смещение по Y|Y offset","~−16","~−8","0"],["Opacity","~0","~0,5|0.5","1"]]],
    'position':[interfacePicture,"Положение стопки и отдельного тоста|Stack and individual toast positions",[["notice-top-right","ToastCorner · TopRight","Без ToastStackPosition|No ToastStackPosition"],["stack-point","ToastStackPosition","Вся стопка · (24, 72) DIP|Entire stack · (24, 72) DIP"],["point","ShowAtAsync","Один тост · (24, 180) DIP|One toast · (24, 180) DIP"]]],
    'brand':[ownerPicture,"Кисти пунктов меню в двух темах|Menu item brushes in both themes",["ThemeDictionaries",["Light","Shell.Accent · #086659","Shell.Selected · #D8F4EB"],["Dark","Shell.Accent · #6EDAC5","Shell.Selected · #183D38"]]],
    'menu-design':[interfacePicture,"Меню при разной ширине окна в DIP|Menu by window width in DIP",[["bar","Ширина < 600|Width < 600","Bar"],["rail","600 ≤ ширина < 900|600 ≤ width < 900","Rail"],["left","Ширина ≥ 900|Width ≥ 900","Sidebar"]]],
    'grip':[interfacePicture,"Видимая линия и область захвата панели|Visible line and sheet drag target",[["grip","Видимая линия|Visible line","Border · 48 × 5 DIP"],["hit","Область захвата|Drag target","Thumb · высота 48 DIP|Thumb · 48 DIP high"]]],
    'checkout':[stackPicture,"Стек после попытки открыть чек|Stack after trying to open the receipt",[["До перехода|Before navigation","Корзина|Basket","Доставка|Delivery","Оплата|Payment"],["Completed","Чек|Receipt"],["Rejected","Корзина|Basket","Доставка|Delivery","Оплата|Payment"]]],
    'section-return':[processPicture,"Возврат к заявке, если в настройках был только корень|Returning to the request when Settings started at its root",[["Заявка|Request","Исходный раздел|Original section"],["Подпись|Signature","ReturnToPreviousSectionOnBack = true"],["Back 1","Корень настроек|Settings root"],["Back 2","Исходная заявка|Original request"]]],
    'menu-history':[interfacePicture,"Карточка товара при смене меню|Item details across a menu change",[["bar","Ширина < 720 DIP|Width < 720 DIP","Товар 17|Item 17"],["rail","Ширина ≥ 720 DIP|Width ≥ 720 DIP","Товар 17|Item 17"]]],

    'document-window':[stackPicture,"Сравнение документов|Comparing documents",[["Окно A|Window A","Смета|Estimate"],["Окно B|Window B","Договор|Contract","Приложение|Appendix"]]],
    'adaptive-address':[interfacePicture,"Один адрес в двух представлениях|The same address in two presentations",[["sheet-low phone","699 DIP","BottomSheet"],["dialog","700 DIP","Dialog"]]],
    'child-draft':[dialogPicture,"Три позиции остаются в накладной при выборе и отмене|The waybill keeps all three items after selection or cancellation",[["Накладная · 3 позиции|Waybill · 3 items","Справочник адресов|Address book"],["out","Address = A"],["alt","Выбор B · Completed(B) → адрес B|Choose B · Completed(B) → address B"],["alt","Отмена → остаётся адрес A|Cancel → keep address A"]]],
    'toast-hover':[lifetimePicture,"Сколько времени осталось до закрытия?|Time remaining before dismissal",[["0 с|0 s","1 с|1 s","4 с|4 s","6 с|6 s","9 с|9 s"],["С паузой|Hover pause","4 с|4 s","~3 с|3 s","~3 с|3 s","3 с|3 s","!Закрыт|Closed"],["Без паузы|No pause","4 с|4 s","3 с|3 s","!Закрыт|Closed","-","-"]]],
    'toast-overload':[processPicture,"Один слот и ноль мест ожидания|One visible slot, no waiting space",[["A","Занимает слот|Uses slot"],["B","Запись B в журнал|Log B"],["QueueFull","B не показан|B not shown"],["UnreadCount","+1"]]],
    'signup':[ownerPicture,"Регистрации независимы|Isolated signups",["Регистрации|Signups",["Группа A|Group A","Шаг имени · Ana|Name step · Ana","Шаг адреса · имя Ana|Address step · name Ana"],["Группа B|Group B","Шаг имени · пусто|Name step · empty"]]],
    'skip-step':[stackPicture,"История при проверке заказа|History on review",[["Электронный|Digital","Заказ|Order","Проверка|Review"],["Бумажный|Paper","Заказ|Order","Доставка|Shipping","Проверка|Review"]]],
    'return-origin':[stackPicture,"Какая страница откроется после возврата?|Which page opens on return?",[["До|Before","A","B","Сравнение|Compare","Детали|Details"],["Back","A","B","Сравнение|Compare"],["PopToAsync(B)","A","B"]]],
    'reuse-item':[stackPicture,"Поиск по складу и товару|Lookup by warehouse and product",[["До|Before","A/42","Журнал|Log"],["A/42","A/42"],["B/42","A/42","Журнал|Log","B/42"]]],
    'join-result':[dialogPicture,"Один выбор, два ожидающих|One picker, two callers",[["A + B","Выбор|Picker"],["out","A открывает страницу|A opens the page"],["out","B ждёт вместе с A|B joins A"],["in","Один ответ для A и B|One answer for A and B"]]],
    'leave-check':[dialogPicture,"Запрос перед выходом|Before leaving",[["Смена|Shift","Сервер|Server"],["out","CanLeaveAsync"],["alt","true → выйти|true → leave"],["alt","false → остаться|false → stay"]]],
    'section-stacks':[stackPicture,"Что хранит каждый раздел|Per-section stacks",[["Входящие|Inbox","Список|List","Письмо|Message"],["Настройки|Settings","Настройки|Settings","Профиль|Profile"]]],
    'typed-range':[ownerPicture,"Данные одного ответа|One complete result",["Period","Start","End","Zone"]],
    'four-menus':[interfacePicture,"Ширина окна W в DIP и тип меню|Menu type by window width W in DIP",[["toggle","0 ≤ W < 480","Drawer"],["bar","480 ≤ W < 760","Bar"],["rail","760 ≤ W < 1080","Rail"],["left","W ≥ 1080","Sidebar"]]],
    'right-rail':[interfacePicture,"Меню справа поверх рабочей области|Right rail over the workspace",[["right-rail","72 DIP","Значки|Icons"],["right-overlay","240 DIP","Подписи поверх страницы|Labels over the page"]]],
    'inspector':[interfacePicture,"Свойства выбранной детали|Properties of the selected part",[["sheet-low phone","899 DIP","Bottom · Overlay"],["right","900 DIP","Right · Split"]]],
    'four-edges':[interfacePicture,"Края одной рабочей области|Edges of one workspace",[["left","Слева|Left","Ярлыки|Shortcuts"],["top","Сверху|Top","Поиск|Search"],["right","Справа|Right","Свойства|Properties"],["bottom","Снизу|Bottom","Заметки|Notes"]]],
    'content-shade':[interfacePicture,"Границы затемнения|Backdrop coverage",[["content","Content","Шапка видна|Header clear"],["shade","Shell","Вся оболочка|Entire shell"]]],
    'more-menu':[interfacePicture,"Одна коллекция пунктов|One set of items",[["bar","Широко|Wide","Пункт 9 на панели|Item 9 on the bar"],["more phone","Узко|Narrow","Ещё → 9|More → 9"]]],
    'section-tree':[ownerPicture,"Путь к продажам|Path to sales",["Office",["Reports","Sales · id=sales"]]],
    'two-regions':[stackPicture,"Стек каждой версии|Stacks by version",[["Слева · Before|Left · Before","v1","Приложение A|Appendix A"],["Справа · After|Right · After","v2","Приложение B|Appendix B"]]],
    'busy-dialog':[lifetimePicture,"Закроет ли Escape форму?|Will Escape close the dialog?",[["До записи|Before","Запись|Saving","После|After"],["IsSaving","false","~true","false"],["Escape","Закрыть|Allow","!Запрет|Block","Закрыть|Allow"]]],
    'discard-dialog':[decisionPicture,"Что делать с правками?|What happens to edits?",[["IsDirty = false","Закрыть без вопроса|Close directly"],["Confirm → false","Продолжить ввод|Keep editing"],["Confirm → true","Отбросить и закрыть|Discard and close"]]],
    'nested-chain':[stackPicture,"Три уровня и возврат|Three levels and a return",[["Выбор|Pick","Заявка|Request","Справочник|Directory"],["Создание|Create","Заявка|Request","Справочник|Directory","Поставщик|Supplier"],["Отмена|Cancel","Заявка|Request","Справочник|Directory"]]],
    'gesture-set':[decisionPicture,"Как закрыть диалог и нижнюю панель с клавиатуры?|Which keys dismiss a dialog or a bottom sheet?",[["Ctrl+W","BottomSheet"],["Ctrl+Shift+F","BottomSheet"],["Escape","Dialog"],["Back","Обе формы|Both surfaces"]]],
    'sheet-stops':[interfacePicture,"Три положения одной панели|Three positions of one sheet",[["sheet-low","25%","Адрес|Address"],["sheet-mid","55%","Остановки|Stops"],["sheet-90","90%","Маршрут|Route"]]],
    'sheet-width':[interfacePicture,"Где действует ограничение 640 DIP|How the 640 DIP cap applies",[["sheet-low phone","420 DIP","Доступная ширина|Available width"],["bounded","1200 DIP","По центру ≤ 640 DIP|Centered ≤ 640 DIP"]]],
    'row-popup':[interfacePicture,"Ключ следует за строкой товара|The key follows the product row",[["popup","До сортировки|Before sorting","price-42"],["row","После сортировки|After sorting","price-42"]]],
    'lost-anchor':[interfacePicture,"Кнопка исчезает из дерева|Anchor removal",[["popup","900 DIP","Popup"],["sheet-low","900 DIP","Без якоря → BottomSheet|Anchor lost → BottomSheet"]]],
    'job-keys':[lifetimePicture,"Уведомления о двух параллельных экспортах|Notifications for concurrent exports",[["Начало|Start","Обновить B|Update B","Закрыть A|Close A"],["A · Sales","Старт|Start","В работе|Running","!Закрыт|Closed"],["B · Stock","Старт|Start","70%","70%"]]],
    'undo-delete':[decisionPicture,"Что произойдёт с записью?|What happens to the record?",[["Completed(true)","RestoreAsync(id)"],["TimedOut · 8 с|TimedOut · 8 s","Остаётся в корзине|Stays in trash"],["QueueFull","Остаётся в корзине, вернуть можно вручную|Stays in trash until manually restored"]]],
    'toast-input':[dialogPicture,"Ответ в исходный чат|Reply to the original chat",[["Чат №7|Chat #7","Ответ|Reply"],["out","chatId = 7"],["alt","Отправить · Completed(text) → чат №7|Send · Completed(text) → chat #7"],["alt","Закрыть → без отправки|Close → no send"]]],
    'toast-duration':[lifetimePicture,"Переопределение времени показа|Overriding toast duration",[["0 с|0 s","3 с|3 s","12 с|12 s"],["Сохранено|Saved","Видно|Shown","!Скрыто|Hidden","-"],["Конфликт версий|Version conflict","Видно|Shown","Видно|Shown","!Скрыто|Hidden"]]],
    'toast-priority':[decisionPicture,"Уже видно → поступило|Visible toast → incoming toast",[["Видно сообщение → поступила форма|Notice visible → form arrives","Форма может вытеснить сообщение|The form can replace the notice"],["Видна форма → поступила форма|Form visible → form arrives","Текущая форма остаётся|The current form stays"],["Видна форма → поступило сообщение|Form visible → notice arrives","Сообщение ждёт или получает отказ|The notice waits or is rejected"]]],
    'toast-point':[interfacePicture,"Размещение подсказки|Hint location",[["notice","Сохранено|Saved","Общий стек|Shared stack"],["point-96","120 мм|120 mm","X 24 · Y 96"]]],
    'first-load':[lifetimePicture,"Три посещения каталога|Three visits",[["Вход 1|Visit 1","Вход 2|Visit 2","Вход 3|Visit 3"],["Once","Загрузка|Load","Из памяти|Reuse","Из памяти|Reuse"]]],
    'polling':[lifetimePicture,"Опрос с интервалом 5 секунд|Five-second polling",[["0 с|0 s","5 с|5 s","Уход|Leave","10 с|10 s"],["Таймер|Timer","~Ждать|Wait","Запрос|Read","!Отмена|Cancel","-"],["Страница|Page","Активна|Active","Активна|Active","Скрыта|Hidden","Скрыта|Hidden"]]],
    'three-operations':[lifetimePicture,"Переход на другую страницу того же раздела|Another page in the same section",[["Старт|Start","Переход|Push","Back"],["Once","Загрузка|Load","-","-"],["WhileCurrent","Детали|Details","!Отмена|Cancel","Детали|Details"],["WhileActive","Котировки|Price stream","!Отмена|Cancel","Котировки|Price stream"]]],
    'selection-refresh':[lifetimePicture,"Быстрая смена записи|Fast selection change",[["Выбор A|Select A","Выбор B|Select B","Поздний ответ A|Late reply A","Ответ B|B replies"],["A","Чтение|Read","!Отмена|Cancel","!Пропуск|Ignore","-"],["B","-","~Ждать|Wait","Чтение|Read","Показ|Show"]]],
    'retry-request':[lifetimePicture,"Повтор после сбоя|Retry after failure",[["Запрос|Load","Ошибка|Error","Retry","Готово|Done"],["Prices","Чтение|Read","!Нет сети|Offline","Чтение|Read","Показ|Shown"],["Кнопка Retry|Retry button","Скрыта|Hidden","Видна|Visible","-","Скрыта|Hidden"]]],

    'page-scope':[ownerPicture,"Кому принадлежат буферы редакторов?|Who owns each editor buffer?",["Область окна|Window scope",["Область страницы A|Page scope A","Редактор A|Editor A","Буфер A|Buffer A"],["Область страницы B|Page scope B","Редактор B|Editor B","Буфер B|Buffer B"]]],
    'form-constructor':[decisionPicture,"Кто создаёт представление?|Who creates the view?",[["Дизайнер|Previewer","DeliveryAddressView()"],["DI","DeliveryAddressView(form)"],["DataContext","DeliveryAddressViewModel"]]],
    'restore-stacks':[ownerPicture,"Стеки при сохранении и после успешного RestoreAsync|Stacks at capture and after a successful RestoreAsync",["Окно|Window",["До сохранения|Before saving","Документы → Документ A|Documents → Document A","Входящие → Reader → Письмо|Inbox → Reader → Message"],["Новая сессия|New session","Документы → Документ A|Documents → Document A","Входящие → Reader → Письмо|Inbox → Reader → Message"]]],
    'nested-url':[routePicture,"Две части одного ключа|Two parts of one key",["/projects/7/tasks/42",["7","ProjectId"],["42","TaskId"],["TaskLink","Проект 7 · Задача 42|Project 7 · Task 42"]]],
    'unknown-link':[decisionPicture,"Как ответить на результат открытия ссылки|Responding to a link result",[["NotFound","Предложить открыть отчёты|Offer to open Reports"],["Пользователь согласен|User accepts","SelectSectionAsync → reports"],["Пользователь отказался|User declines","Остаться на исходной странице|Stay on the original page"],["Rejected","Проверить причину отказа: очередь заполнена (QueueFull) или доступ запрещён. Объяснить причину без перенаправления.|Check why navigation failed: a full queue (QueueFull) or an access restriction. Explain the cause without redirecting."],["Opened","Оставить открытый экран|Keep the destination open"]]],
    'account-switch':[stackPicture,"Смена компании|Company switch",[["Компания A|Company A","A","Отчёт|Report"],["Rejected","A","Отчёт|Report"],["Completed","B"]]],
    'hidden-guard':[stackPicture,"Как несохранённые правки влияют на замену стека|How unsaved edits affect stack replacement",[["До замены|Before replacement","Корень|Root","Редактор|Editor","Предпросмотр|Preview"],["Есть правки · Rejected|Unsaved edits · Rejected","Корень|Root","Редактор|Editor","Предпросмотр|Preview"],["Все разрешили уход · Completed|All pages allow leaving · Completed","Новая страница|Next page"]]],
    'latest-selection':[lifetimePicture,"Пока Reader занят|While Reader is busy",[["A","B","C","Готово|Ready"],["A","~Ждёт|Waiting","!Отмена|Cancel","-","-"],["B","-","~Ждёт|Waiting","!Отмена|Cancel","-"],["C","-","-","~Ждёт|Waiting","Открыто|Open"]]],
    'forward-branch':[stackPicture,"Ветка Forward после Back из B и попытки открыть C|Forward history after Back from B and an attempt to open C",[["После Back · CanGoForward = true · Forward → B|After Back · CanGoForward = true · Forward → B","A"],["C · Completed · CanGoForward = false","A","C"],["C · Rejected · CanGoForward = true · Forward → B","A"]]],
    'modal-queue':[lifetimePicture,"Одно место в очереди подтверждений|One slot for a pending confirmation",[["Накладная|Invoice","Печать?|Print?","Отправка?|Send?","Закрытие накладной|Invoice closes"],["Накладная|Invoice","Открыта|Open","Открыта|Open","Открыта|Open","!Закрыта|Closed"],["Печать|Print","-","~В очереди|Queued","~В очереди|Queued","Открыт вопрос|Prompt open"],["Отправка|Send","-","-","!QueueFull","-"]]],
    'parent-visible':[decisionPicture,'Что видно при выборе налоговой ставки|What stays visible while choosing a tax rate',[
        ['KeepVisible','Счёт № 1048 с суммой $1,240.00 виден за списком ставок. Ввод принимает только список.|Invoice #1048 and its $1,240.00 total remain visible behind the picker. Only the picker accepts input.'],
        ['Hide','Счёт скрыт до закрытия списка ставок.|The invoice stays hidden until the picker closes.']]],
    'presentation-fallback':[processPicture,"Когда повторить открытие адресной книги|When to retry opening the address book",[["Dialog · KeepVisible","Открыть поверх накладной|Open over the waybill"],["UnsupportedPresentation","Только этот результат допускает повтор|Retry only for this result"],["Dialog · Hide","Скрыть накладную и повторить один раз|Hide the waybill and retry once"]]],
    'toast-owners':[lifetimePicture,"Уведомления при удалении страницы и закрытии окна до истечения 30 секунд|Notifications when the page and window close within 30 seconds",[["Редактор|Editor","Back","Закрытие окна|Window closes"],["Подсказка страницы|Page hint","Видна|Shown","!OwnerClosed","-"],["Резервная копия · окно|Backup · window","Видно|Shown","Видно|Shown","!HostClosed"]]],
    'window-focus':[lifetimePicture,"Какое окно активно?|Which window has focus?",[["A","B","A"],["Поток A|Stream A","Запуск|Start","!Отмена|Cancel","Запуск|Start"],["Поток B|Stream B","-","Запуск|Start","!Отмена|Cancel"]]],
    'manual-refresh':[lifetimePicture,"Когда работает автоматическое обновление|When automatic refresh runs",[["Старт|Start","Выкл.|Off","Уход|Leave","Возврат|Return","Вкл.|On"],["IsActive","true","true","!false","true","true"],["AutoRefresh","true","!false","!false","!false","true"],["Опрос|Polling","Запуск|Start","!Отмена|Cancel","-","-","Запуск|Start"]]],
    'state-mismatch':[decisionPicture,"Как читать RestoreResult|Reading RestoreResult",[["VersionMismatch","Версия не совпала. Стеки не изменились.|The version differs. Stacks are unchanged."],["IsPartial","HasChanges && Status != Completed. До сбоя изменилась страница или сменился раздел.|HasChanges && Status != Completed. A page changed or a section switched before the failure."],["Completed","Восстановление завершено|Restoration complete"]]],
    'account-keys':[ownerPicture,"Одинаковый номер, разные ключи|Same number, distinct keys",["DocumentId",["Организация A|Organization A","17 → A/17"],["Организация B|Organization B","17 → B/17"]]],
    'back-region':[stackPicture,"Куда уйдёт Back после Reader.Activate()|Back after Reader.Activate()",[["Preview","A","Вложение A|Attachment A"],["Reader","B","Вложение B|Attachment B"],["Reader · Back","B"]]],
    'queue-retry':[processPicture,"Когда повторить переход к заявке|When to retry opening a ticket",[["var id = SelectedId","Запомнить выбор до запроса|Capture the selection before the request"],["PushAsync","Запросить открытие по id|Open the ticket by id"],["QueueFull","Предложить повтор|Offer a retry"],["OfferRetryAsync","Продолжить только при согласии|Continue only if the user agrees"],["SelectedId == id","Проверить, что выбрана та же заявка|Check that the same ticket is selected"],["PushAsync","Повторить один раз, если выбор прежний|Retry once if the selection is unchanged"]]],
    'after-navigation':[decisionPicture,"Где произошёл сбой?|When did it fail?",[["До замены|Before replacement","Прежний корень|Old root"],["NavigatedTo","Возможен новый корень|New root may be active"],["ReferenceEquals(host.CurrentPage, report)","Повторить загрузку внутри отчёта|Reload data in place"]]],
    'cancel-wait':[lifetimePicture,"Отмена вопроса об отправке после удаления документа|Cancelling the send prompt when the document is deleted",[["Правка|Edit","Отправить?|Send?","Удаление|Delete","Закрытие|Close"],["Редактор|Editor","Открыт|Open","Открыт|Open","Открыт|Open","!Закрыт|Closed"],["Вопрос|Prompt","-","~В очереди|Queued","!Cancelled","-"]]],
    'popup-swap':[interfacePicture,"Смена Popup, когда доступны оба якоря|Switching popups when both anchors are available",[["popup","Rename","Поле имени у первого якоря|Name field at the first anchor"],["row","Color","Выбор цвета у второго якоря. Rename закрыт.|Color picker at the second anchor. Rename has closed."]]],
    'owner-dialog':[lifetimePicture,"Как закрытие карточки заказа влияет на запрос согласования|What happens to the approval request when the order page is removed",[["Заказ 7|Order 7","Одобрить?|Approve?","Удаление страницы|Remove page"],["Область страницы|Page scope","Активна|Live","Активна|Live","!Закрыта|Closed"],["Диалог|Dialog","-","~В очереди|Queued","!OwnerClosed"]]],
    'policy-duration':[lifetimePicture,"Время показа уведомлений|Notification display duration",[["0 с|0 s","3 с|3 s","12 с|12 s"],["Saved","По умолчанию в сессии|Session default","!Скрыто|Hidden","-"],["Review requested","По политике|Policy default","Видно|Shown","!Скрыто|Hidden"]]],
    'share-uri':[routePicture,"Сборка ссылки из OrderLink|Build a URI from OrderLink",["/orders/42/payments",["Id","42"],["Tab","payments"],["Без Tab|Without Tab","/orders/42"]]],
    'multi-filter':[routePicture,"Два значения в одном массиве|Two values in one array",["/catalog?tag=blue&tag=large",["tag[0]","blue"],["tag[1]","large"],["GetArray<string>","[\"blue\", \"large\"]"]]],
    'link-preview':[processPicture,"Проверка ссылки до перехода|Previewing a link before navigation",[["Uri.TryCreate","Разобрать текст ссылки|Parse the link text"],["TryResolve","Проверить шаблон и параметры|Check the pattern and parameters"],["PreviewPattern","Показать найденный шаблон|Display the matched pattern"],["OpenDetailedAsync","Открыть ссылку по команде пользователя|Open the link on user action"]]],
    'pause-modal':[lifetimePicture,"Число открытых форм и поток цен на активной странице|Open modals and the price stream on an active page",[["0","1","2","1","0"],["Цены|Prices","Запуск|Start","!Отмена|Cancel","Пауза|Paused","Пауза|Paused","Запуск|Start"]]],
    'window-drafts':[dialogPicture,"Закрытие окна с тремя черновиками|Closing a window with three drafts",[["Окно · CheckClose|Window · CheckClose","Диалог|Dialog"],["out","Отбросить правки в трёх документах?|Discard edits in three documents?"],["alt","Нет → окно остаётся открытым|No → keep the window open"],["alt","Да → окно проверяет revision == _drafts.Revision. Совпадает → Close(). Есть новые правки → оставить окно открытым.|Yes → the window checks revision == _drafts.Revision. Match → Close(). New edits → keep the window open."]]],
    'editor-handoff':[lifetimePicture,"Какое окно может записывать изменения при каждом значении Epoch?|Which window can save at each Epoch value?",[["Старт|Start","Передача B|Transfer to B","Закрытие B|Close B"],["Владелец|Owner","A","B","A"],["Epoch","0","1","2"],["A · 0","Запись|Write","!Отказ|Denied","!Отказ|Denied"]]],
    'selection-rollback':[lifetimePicture,"Выделение в списке и открытый счёт|List selection and open invoice",[["Старт|Start","Выбор B|Select B","Остаться|Stay"],["SelectedItem","A","~B","A"],["Current","A","A","A"]]],
    'cold-link':[lifetimePicture,"Ссылка до готовности окна|Link before startup finishes",[["URI A","URI B","Готово|Ready"],["Восстановление|Restore","Загрузка|Loading","Загрузка|Loading","Готово|Done"],["Ссылка|Link","~A","~B","Открыть B|Open B"]]],
    'edit-conflict':[dialogPicture,"Повтор с актуальной версией после подтверждения|Retry with the current version after confirmation",[["Редактор|Editor","Сервер|Server"],["out","SaveAsync · v4"],["in","Конфликт · v5|Conflict · v5"],["out","После согласия пользователя → SaveAsync · v5|After user confirmation → SaveAsync · v5"],["alt","Успех → сохранена v6|Success → v6 saved"],["alt","Новый конфликт → сравнить версии снова|Another conflict → compare versions again"]]],
    'resume-wizard':[processPicture,"Возврат к оплате после перезапуска|Resuming payment after restart",[["Address","Ввести и подтвердить адрес|Enter and confirm the address"],["CommitAsync","Сохранить Next = Payment|Persist Next = Payment"],["Перезапуск|Restart","ResumeAsync → LoadAsync"],["Payment","Пустая форма оплаты с сохранённым адресом|Blank payment form with the saved address"]]],
    'autosave-back':[lifetimePicture,"Один запрос сохранения без новых правок|One shared save when there are no new edits",[["Таймер|Timer","Back","Готово|Done"],["Запись v1|Write v1","Сохранение|Saving","Сохранение|Saving","Сохранено|Saved"],["Back","-","~Ожидание|Wait","Можно уйти|Leave allowed"]]],
    'dependent-lists':[lifetimePicture,"Закрытие формы выбора пункта выдачи и поздний ответ для города A|Closing the pickup form before the reply for city A",[["Город A|City A","Город B|City B","Закрытие формы|Close form","Ответ A|Reply A"],["A","Загрузка|Load","!Отмена|Cancel","-","!Пропустить|Ignore"],["B","-","Загрузка|Load","!Отмена|Cancel","-"]]],
    'workspace-ide':[ownerPicture,"Что остаётся открытым при смене проекта|What stays open when you switch projects",[
        'Проекты|Projects',
        ['Магазин|Shop',['Файлы · index.html|Files · index.html','Редактор с правками|Editor with unsaved edits','Просмотр заголовка|Title preview'],['История|History','Коммит № 42|Commit #42']],
        ['Блог|Blog',['Файлы · index.html|Files · index.html','Сохранённый заголовок блога|Saved blog title']]
    ]],
    'detach-document':[lifetimePicture,"Право на правку заказа № 42 при переносе между окнами|Edit access as order #42 moves between windows",[
        ['До переноса|Before','Открытие B|B opens','Возврат отменён|Return cancelled','B закрыто|B closed'],
        ['Окно A|Window A','Правка|Editing','~Чтение|Read only','~Чтение|Read only','Правка копии из B|Editing the copy from B'],
        ['Окно B|Window B','!Закрыто|Closed','Текст и выделение из A|Text and selection from A','Правка|Editing','!Закрыто|Closed']
    ]],
    'login-redirect':[routePicture,"Заказ № 84 после ответа на запрос входа|Order #84 after the sign-in decision",[
        '/orders/84?tab=payments',
        ['Intercept','Передать match.Uri на страницу входа|Pass match.Uri to the sign-in page'],
        ['Completed.Value = true','Allow → заказ № 84, вкладка «Платежи»|Allow → order #84, Payments tab'],
        ['Отказ от входа|Sign-in declined','Reject → остаётся список ссылок|Reject → the link list stays visible']
    ]],
    'triple-pane':[processPicture,"Три нажатия «Назад» в режиме «Телефон»|Three Back presses in Phone mode",[
        ['Просмотр|Preview','В стеке редактора открывается предпросмотр печати.|Print preview opens on the editor stack.'],
        ['Назад · 1|Back · 1','Редактор снова показывает правки в документе «Билеты».|The editor shows the changes to Tickets again.'],
        ['Назад · 2|Back · 2','Открывается список документов проекта «Поездка».|The Trip document list appears.'],
        ['Назад · 3|Back · 3','Можно выбрать другой проект. Черновик билетов сохранён в памяти.|Choose another project. The Tickets draft remains in memory.']
    ]],
    'close-review':[decisionPicture,"Закрытие редактора с двумя отмеченными документами из десяти|Closing the editor with two of ten documents selected",[
        ['Отмена|Cancel','Все десять правок остаются в редакторе.|All ten edits stay in the editor.'],
        ['Ошибка записи|Write failure','Диалог остаётся открытым. Оба документа по-прежнему отмечены.|The dialog stays open with both documents still selected.'],
        ['Повторить после ошибки|Retry after failure','Окно закрывается. Сохранены два документа, восемь правок отброшены.|The window closes. Two documents are saved and eight edits are discarded.']
    ]],
    'branch-wizard':[stackPicture,"Как «Изменить формат» и «Подтвердить» меняют стек записи|How Change format and Confirm reshape the booking stack",[
        ['На автобусе|Shuttle','Имя|Name','Формат|Format','Дорога|Travel','Остановка|Pickup stop','Проверка записи|Review booking'],
        ['Изменить формат|Change format','Имя|Name','Формат|Format'],
        ['Онлайн|Online','Имя|Name','Формат|Format','Электронная почта|Email','Проверка записи|Review booking'],
        ['Подтвердить|Confirm','Запись подтверждена|Booking confirmed']
    ]],
    'job-center':[lifetimePicture,"Подсчёт и повторная проверка 24 товаров|Counting and rechecking 24 products",[
        ['Запуск|Start','Отмена проверки|Cancel check','Повтор проверки|Retry check','Отчёт|Report'],
        ['units','Подсчёт|Counting','Подсчёт идёт|Still counting','Та же попытка|Same run','192 шт.|192 units'],
        ['low-stock','Попытка 1|Attempt 1','!Отменена|Cancelled','Попытка 2|Attempt 2','7 товаров с остатком меньше 5|7 products below 5 units']
    ]],
    'partial-recovery':[decisionPicture,"Один снимок заказа № 408 в четырёх новых сессиях|One snapshot of order #408 in four fresh sessions",[
        ['Нет области details|No details region','Заказ и заметка восстановлены. IsPartial = true, FailedRegion = details.|Order and note restored. IsPartial = true, FailedRegion = details.'],
        ['Страница invoice удалена|The invoice page was removed','FailedKey = invoice, VersionMismatch = false. Стек не изменился.|FailedKey = invoice, VersionMismatch = false. The stack is unchanged.'],
        ['В снимке invoice v1, в приложении v2|Invoice v1 in the snapshot, v2 in the app','VersionMismatch = true. Стек не изменился.|VersionMismatch = true. The stack is unchanged.'],
        ['Доступны details и invoice v1|Both details and invoice v1 available','Заказ с заметкой восстановлен. В области details открыт счёт № 408.|Order and note restored. The details region shows invoice #408.']
    ]],
    'role-navigation':[processPicture,"Как закрывается доступ к выплате № 42|How access to payment #42 is revoked",[
        ['Intercept','Для гостя ссылка /payroll/42 получает Reject.|Reject /payroll/42 for the guest.'],
        ['SelectSectionAsync','Перейти из карточки выплаты в «Обзор».|Switch from the payment page to Overview.'],
        ['ResetSectionAsync','Очистить историю разделов «Выплаты» и «Аудит».|Reset the Payroll and Audit stacks.'],
        ['Items.Remove','Убрать оба раздела. «Назад» больше не откроет выплату.|Remove both sections. Back can no longer reach the payment.']
    ]],
    'form-cascade':[processPicture,"Как новое имя попадает в заказ № 204|How a new name reaches order #204",[
        ['Применить имя|Apply name','Редактор возвращает имя в карточку получателя.|The editor returns the name to the recipient card.'],
        ['Подтвердить получателя|Confirm recipient','Карточка передаёт имя в нижнюю панель доставки.|The card passes the name to the delivery sheet.'],
        ['Подтвердить доставку|Confirm delivery','В черновике уже новое имя. На странице всё ещё Анна.|The draft has the new name. The page still shows Anna.'],
        ['Оформить заказ|Place order','Страница заказа показывает новое имя.|The order page shows the new name.']
    ]],
    'account-isolation':[ownerPicture,"Анна отправила напоминание и переключилась на Бориса|Anna sent a reminder and switched to Boris",[
        'Окно приложения|Application window',
        ['Анна · скрыта|Anna · hidden',['AppShellSession','Входящие → черновик Анны|Inbox → Anna’s draft','Свой AppShellOverlayHost|Dedicated AppShellOverlayHost'],'AccountMailbox.Sent = 1'],
        ['Борис · активен|Boris · active',['AppShellSession','Входящие без закрепления|Inbox with no pinned item','Свой AppShellOverlayHost|Dedicated AppShellOverlayHost'],'AccountMailbox.Sent = 0']
    ]],
    'concurrent-requests':[decisionPicture,"Второй переход, пока ссылка /tickets/42 ждёт решения|A second request while /tickets/42 is pending",[
        ['Повторно выбрана заявка 42|Ticket 42 selected again','Ключ 42 уже занят. Второй вызов получает Ignored.|Key 42 is busy. The second call returns Ignored.'],
        ['Заявка 73, затем «Продолжить»|Ticket 73, then Continue','Сначала открывается 42, затем 73. «Назад» вернёт к 42.|Ticket 42 opens first, then 73. Back returns to 42.'],
        ['Заявка 73, затем «Отменить ссылку»|Ticket 73, then Cancel link','Открывается только 73. «Назад» вернёт к списку.|Only 73 opens. Back returns to the list.']
    ]],
    'resume-operation':[dialogPicture,"Первая заявка после истечения сеанса|First request after the session expires",[
        ['Редактор заявки|Request editor','Повторный вход|Sign in again'],
        ['out','Показать тему заявки для подтверждения|Show the request subject for confirmation'],
        ['alt','Отмена → черновик можно изменить, отправлено 0|Cancel → editable draft, 0 sent'],
        ['alt','Войти и отправить → отправлена 1 заявка, кнопка выключена|Sign in and send → 1 request sent, Send disabled']
    ]],
    'feature-modules':[lifetimePicture,"Сколько ламп останется при повторном подключении склада|Desk lamp count after reloading Stock",[
        ['Открыть товар|Open item','Принять 5 шт.|Receive 5','Отключить|Unload','Подключить и открыть|Reload and open'],
        ['Заказы|Orders','Заказ № 481|Order #481','Заказ № 481|Order #481','Заказ № 481|Order #481','Заказ № 481|Order #481'],
        ['Склад|Stock','12 шт.|12 units','17 шт.|17 units','!Регион освобождён|Region disposed','12 шт.|12 units']
    ]],
    'unified-workspace':[dialogPicture,"Как диспетчерская проверяет ответ второго окна|How dispatch validates the second window’s response",[
        ['A · Диспетчерская|A · Dispatch desk','B · Проверка маршрута|B · Route review'],
        ['out','Номер отправки и адрес при открытии B|Dispatch number and destination when B opens'],
        ['alt','Адрес совпадает, есть имя → записать проверяющего|Destination matches and a name is present → record the reviewer'],
        ['alt','Адрес совпадает, проверка отменена → отмена в журнале|Destination matches, review cancelled → log the cancellation'],
        ['alt','Адрес изменился → результат устарел, нужна новая проверка|Destination changed → discard the stale result and request another review']
    ]],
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
    function row(label,links){
        if(!links.length)return '';
        const more=links.length-6;
        const overflow=more>0?`<details class="viz-more"><summary>${T('Ещё имён','More names')} +${more}</summary>${chips(links.slice(6))}</details>`:'';
        return `<div class="viz-member"><b>${label}</b>${chips(links.slice(0,6))+overflow}</div>`;
    }
    if(type.kind==='enum'){
        const values=names.members.map((s,i)=>[i,s.split(' = ')]).sort((a,b)=>Number(a[1][1])-Number(b[1][1]));
        return vizName(type.id,'values',type.name.split('.').at(-1)+' · '+T('значения','values'),
            chips(values.map(([i,[key,value]])=>member(i,key+' = '+value))));
    }
    const variants=topics.filter(t=>t.name.startsWith(type.name+'.'));
    if(variants.length){
        const links=variants.map(v=>go(typeLink(v),esc(v.name.split('.').at(-1))));
        if(type.id==='Overlays.Modals.ModalPresentation'){
            const values=names.members.flatMap((s,i)=>s.startsWith('public static ')&&s.includes(' { get; }')?[member(i,memberName(s))]:[]);
            return vizName(type.id,'variants',T('Способы показа формы','Form presentations'),
                row(T('Готовые значения','Preset values'),values)+row(T('Адаптивные типы','Adaptive types'),links));
        }
        return vizName(type.id,'variants',T('Варианты результата','Result variants'),'<b>'+heading+'</b>'+chips(links));
    }
    const indexers=[];
    const fields=[];
    const methods=new Map();
    const events=[];
    const constructorName=nameOf(type).split('.').at(-1).split('<')[0];
    for(const [i,s] of names.members.entries()){
        if(type.id==='Navigation.DeepLinks.DeepLinkExtensions'&&s.includes(' this[')){
            indexers.push(member(i,'links[uri] → DeepLinkMatch?'));
            continue;
        }
        const declaration=s.replace(/^\[OverloadResolutionPriority\(-?\d+\)\]\s*/,'');
        if(!declaration.startsWith('public ')||declaration.includes(' operator '))continue;
        const key=memberName(declaration);
        if(!key||key===constructorName||['Equals','ToString','GetHashCode','Deconstruct','Clone'].includes(key))continue;
        if(declaration.includes(' event '))events.push(member(i,key));
        else if(declaration.includes('(')){
            const label=type.id==='Navigation.DeepLinks.IDeepLinkConverter-1'?'TConverter.'+key:key;
            if(!methods.has(label))methods.set(label,[]);
            methods.get(label).push(i);
        }else fields.push(member(i,key));
    }
    const calls=Array.from(methods,([label,indices])=>{
        if(indices.length===1)return member(indices[0],label);
        const count=indices.length;
        const noun=T(count<5?'перегрузки':'перегрузок','overloads');
        const signatures=indices.map(i=>member(i,names.members[i])).join('');
        return `<details class="viz-overloads"><summary>${esc(label)} · ${count} ${noun}</summary>${signatures}</details>`;
    });
    let rows=row(T('Доступ по ключу','Key lookup'),indexers)+row(T('Данные','Data'),fields)+
        row(T('Вызовы','Calls'),calls)+row(T('События','Events'),events);
    if(!rows){
        const derived=window.apiIndex.filter(a=>a!==type&&a.signature.split(' : ')[1]?.split(', ').includes('AppShell.Avalonia.'+type.name));
        const interfaces=derived.filter(a=>a.kind==='interface');
        const implementations=derived.filter(a=>a.kind!=='interface');
        const links=types=>chips(types.map(a=>go('api/'+a.id,esc(nameOf(a)))));
        if(interfaces.length)rows+='<b>'+T('Производные интерфейсы','Derived interfaces')+'</b>'+links(interfaces);
        if(implementations.length)rows+='<b>'+T('Реализации','Implementations')+'</b>'+links(implementations);
        return rows?vizName(type.id,'variants',nameOf(type),rows):'';
    }
    const style=type.kind==='record'?'record':type.kind==='interface'?'interface':'members';
    if(methods.size)rows='<small>'+T('Методы сгруппированы по имени.','Methods are grouped by name.')+'</small>'+rows;
    const inherited=apiInherited[type.id];
    if(inherited){
        rows='<b>'+T('Собственные члены','Declared members')+'</b>'+rows+
            '<b>'+T('Унаследованные методы','Inherited methods')+'</b>'+inherited.map(([base,entries])=>
                row(base,entries.map(([key,path])=>path.startsWith('https:')?`<a href="${path}">${key}</a>`:go('api/'+path,key)))).join('');
    }
    return vizName(type.id,style,T('Карта API','API map')+' · '+nameOf(type),rows);
}
const apiInherited={
    'Navigation.Contracts.INavigator':[
        ['IBackNavigator',[['GoBackAsync','Navigation.Contracts.IBackNavigator/m-0']]],
        ['IPageNavigator',[['PushAsync','Navigation.Contracts.IPageNavigator/m-3'],['PushViewModelAsync','Navigation.Contracts.IPageNavigator/m-4']]],
        ['IPageResultNavigator',[['PushAsync','Navigation.Contracts.IPageResultNavigator/m-0'],['PushForResultAsync','Navigation.Contracts.IPageResultNavigator/m-1']]]],
    'Navigation.Events.IAsyncEventSubscription':[
        ['IAsyncDisposable',[['DisposeAsync','https://learn.microsoft.com/dotnet/api/system.iasyncdisposable.disposeasync']]],
        ['IDisposable',[['Dispose','https://learn.microsoft.com/dotnet/api/system.idisposable.dispose']]]]
};
const apiPictures={
    'Navigation.DeepLinks.DeepLinkBinding-1':[dialogPicture,'DeepLinkBinding<T>',[
        ['DeepLinkValues','T'],['out','read(values)'],['in','write(values, input) · опционально|write(values, input) · optional']]],
    'Navigation.DeepLinks.DeepLinkConverterAttribute-1':[decisionPicture,'DeepLinkConverterAttribute · IDeepLinkConverter<T>',[
        ['Чтение URI|Read URI','DeepLinkValues.Get → TConverter.TryParse → T · параметр или свойство|DeepLinkValues.Get → TConverter.TryParse → T · parameter or property'],
        ['Запись URI|Write URI','T → DeepLinkValues.Set → TConverter.Format → URI']]],
    'Navigation.Groups.ShellPageGroup':[decisionPicture,'ShellPageGroup',[
        ['Шаг 1|Step 1','PageOptions.Group → group'],['Шаг 2|Step 2','PageOptions.Group → group'],
        ['ShellGroupState<T>.Group','group · общая группа|group · shared instance'],
        ['ShellGroupState<T>.Value','Общее значение обоих шагов|Value shared by both steps']]],
    'Navigation.Registration.AppShellViewAttribute-1':[processPicture,'AppShellViewAttribute',[
        ['TViewModel','Уже созданный экземпляр|Existing instance'],['AppShellViews','Точное совпадение типа|Exact type match'],['View','DataContext']]],
    'Overlays.Registration.ShellOverlayTarget-2':[dialogPicture,'ShellOverlayTarget<TInput, TResult> · await → OverlayResult<TResult>',[
        ['Код вызова|Caller','Форма|Form'],['out','await service.ShowAsync(target, input) → OverlayContext.Input'],
        ['alt','Результат с ответом · Completed(TResult)|With a value · Completed(TResult)'],
        ['alt','Закрытие без ответа · Closed(OverlayDismissal)|Dismissed without a value · Closed(OverlayDismissal)']]],
    'Themes.ShellTheme':[ownerPicture,'ShellTheme',['Application.Styles',['ShellTheme','Button','TextBox','ScrollViewer']]],
    'Lifecycle.LifecyclePolicy':[decisionPicture,'LifecycleState → bool',[
        ['true','Операция разрешена|Operation allowed'],['false','Операция запрещена|Operation blocked']]]
};

function courseDiagram(id){
    const [draw,title,rows]=coursePictures[id];
    return draw('course-'+id,title,rows);
}
const coursePictures={
    shell:[processPicture,'Как Journal сохраняет чек при смене раздела|How Journal keeps the receipt when you switch sections',[
        ['Home → Open journal','SelectSectionAsync выбирает Journal. Виден список.|SelectSectionAsync selects Journal and shows the list.'],
        ['Journal → Groceries','PushAsync открывает чек поверх списка.|PushAsync opens the receipt above the list.'],
        ['Home','Видна сводка. Чек остаётся в стеке Journal.|The dashboard returns. The receipt stays on the Journal stack.'],
        ['Journal','При выборе раздела в меню снова виден тот же чек.|Selecting Journal in the menu shows the same receipt again.'],
        ['Back → список Journal|Back → Journal list','AppShell снимает чек с вершины стека. Под ним был список.|AppShell pops the receipt and reveals the list underneath.']
    ]],
    context:[processPicture,'Как команда получает навигатор окна|How a command gets the window navigator',[
        ['App → MainScope','Для окна создаётся своя AppShellSession.|Each window gets its own AppShellSession.'],
        ['MainView','Shell.Session и Layers.Session получают одну сессию.|Shell.Session and Layers.Session share that session.'],
        ['Loaded → HomeViewModel','После загрузки книги MainScope задаёт DataContext. Модель получает INavigator из session.Navigation.|After loading the ledger, MainScope sets the DataContext. The model gets its INavigator from session.Navigation.'],
        ['Journal()','SelectSectionAsync меняет раздел только в этом окне.|SelectSectionAsync switches sections in this window only.']
    ]],
    receipt:[processPicture,'При сборке генератор создаёт AppShellPages.Receipt по атрибуту [AppShellPage<ReceiptViewModel>] и параметру конструктора PageContext<Entry>. При выборе строки Journal чек открывается в три шага.|At build time, the generator uses [AppShellPage<ReceiptViewModel>] and the PageContext<Entry> constructor parameter to generate AppShellPages.Receipt. Selecting a Journal row opens the receipt in three steps.',[
        ['EntryRowViewModel.Open','PushAsync передаёт выбранную операцию в AppShellPages.Receipt.|PushAsync passes the selected entry to AppShellPages.Receipt.'],
        ['PageContext<Entry>.Input','ReceiptViewModel получает операцию. Чек открывается поверх списка.|ReceiptViewModel receives the entry. The receipt opens above the list.'],
        ['NavigationResult.Completed','Переход завершён. Чек остаётся открытым.|Navigation has finished. The receipt stays open.']
    ]],
    stack:[processPicture,'Стек Journal после каждой команды, вершина справа|Journal stack after each command, top on the right',[
        ['GetCurrentPageScopeAsync','Journal → Transaction · запоминаем ShellPageScope этой страницы ReceiptPage|Journal → Transaction · keep the ShellPageScope of this ReceiptPage instance'],
        ['Explain amount · PushAsync','Journal → Transaction → Impact'],
        ['Compare · PushAsync','Journal → Transaction → Impact → Member'],
        ['Switch view · ReplaceAsync','Journal → Transaction → Impact → Account impact'],
        ['Return to receipt · PopToAsync','Journal → Transaction']
    ]],
    result:[dialogPicture,'При сохранении редактор передаёт Entry в CompleteAsync(draft) и после await получает NavigationResult. Команда AddAsync получает один из трёх результатов.|On save, the editor passes an Entry to CompleteAsync(draft) and awaits a NavigationResult. AddAsync has three possible outcomes.',[
        ['HomeViewModel.AddAsync','AppShell'],
        ['out','await PushForResultAsync(AppShellPages.Compose, request)'],
        ['alt','Completed · AddAsync получает Entry из saved.Value и вызывает PostAsync.|Completed · AddAsync reads the Entry from saved.Value and calls PostAsync.'],
        ['alt','Closed · редактор закрыт без результата. Книга не меняется.|Closed · the editor closed without a result. The ledger stays unchanged.'],
        ['alt','NotOpened · редактор не открылся. Причина доступна в denied.Reason.|NotOpened · the editor did not open. Check denied.Reason for the cause.']
    ]],
    guard:[decisionPicture,'Как CanLeaveCommand отвечает на запрос ухода|How CanLeaveCommand handles a leave request',[
        ['Идёт сохранение или оба поля пусты|Saving or both fields empty','request.Allow() разрешает уход сразу.|request.Allow() allows the page to close immediately.'],
        ['Введена сумма или заметка, сохранение не идёт|Amount or note entered and no save in progress','request.DecideAsync ждёт ответа ConfirmAsync. Отказ оставляет редактор открытым.|request.DecideAsync awaits ConfirmAsync. Declining keeps the editor open.']
    ]],
    reader:[processPicture,'Как меняется стек региона Reader внутри Family|How the Reader stack changes within Family',[
        ['Alex · ReplaceStackAsync','Чек Алекса становится корнем региона.|Alex’s receipt becomes the region root.'],
        ['Explain amount · PushAsync','Groceries → Impact'],
        ['Sam · ReplaceStackAsync','Весь стек заменяется одним чеком Metro pass.|The Metro pass receipt replaces the entire stack.'],
        ['Back · ClearRootOnBack','Регион пуст. Сводка Family остаётся на экране.|The region is empty. The Family summary stays visible.']
    ]],
    resize:[interfacePicture,'NavigationLayouts выбирает меню по ширине W элемента AppShell в DIP|NavigationLayouts selects the menu by the AppShell width W in DIP',[
        ['bar phone','420 DIP · W < 650','Bar · снизу|Bar · bottom'],
        ['rail-76','800 DIP · 650 ≤ W < 960','Rail · 76 DIP · свёрнуто|Rail · 76 DIP · collapsed'],
        ['rail-overlay rail-76','800 DIP · 650 ≤ W < 960','Rail · 210 DIP · Overlay перекрывает часть списка|Rail · 210 DIP · Overlay covers part of the list'],
        ['sidebar-20','1000 DIP · W ≥ 960','Sidebar · 202 DIP · слева|Sidebar · 202 DIP · left']
    ]],
    finish:[ownerPicture,'Как MenuTemplate сохраняет выбор разделов|How MenuTemplate keeps section selection working',[
        'Sidebar · MenuTemplate','WORKSPACE',
        ['NavigationItemsPresenter','Home','Journal','Family']
    ]],
    sheet:[decisionPicture,'BottomSheets.ShowAsync<decimal, decimal> · результат панели|BottomSheets.ShowAsync<decimal, decimal> · sheet result',[
        ['Открытие|Open','context.Input содержит текущий лимит.|context.Input holds the current limit.'],
        ['Apply · Complete(limit)','При Completed метод SetLimitAsync сохраняет новый лимит.|On Completed, SetLimitAsync saves the new limit.'],
        ['Закрытие без Apply|Dismiss without Apply','Лимит остаётся прежним.|The previous limit stays in effect.']
    ]],
    popup:[processPicture,'Как Popups.ShowAsync меняет фильтр Journal|How Popups.ShowAsync changes the Journal filter',[
        ['MemberAnchor','Popup открывается у рамки кнопки Everyone.|The popup opens at the border around the Everyone button.'],
        ['Sam','Complete("Sam") передаёт выбранное имя вызывающей команде.|Complete("Sam") passes the selection to the caller.'],
        ['Member = "Sam"','Кнопка теперь показывает Sam.|The button label changes to Sam.'],
        ['Notify(nameof(JournalRows))','В списке остаются операции Сэма.|Only Sam’s entries remain in the list.']
    ]],
    search:[lifetimePicture,'Шаги поиска в Journal. Debounce ждёт 250 мс после последней правки.|Journal search steps. Debounce waits 250 ms after the last edit.',[
        ['1 · Ввод, 0 мс|1 · Type, 0 ms','2 · Правка, 100 мс|2 · Edit, 100 ms','3 · 350 мс|3 · 350 ms','4 · Открыть чек|4 · Open receipt','5 · Back → Journal'],
        ['Query','m','metro','metro','metro','metro'],
        ['WhileCurrent','Активна|Active','Активна|Active','Активна|Active','!Запрос отмены|Cancel requested','Новый запуск|Restart'],
        ['Поиск|Search','~Пауза|Wait','~Сброс таймера|Reset timer','Metro pass','-','~Повтор через 250 мс|Run again in 250 ms']
    ]],
    links:[decisionPicture,'Возврат с /entry/3 на Home при ReturnToPreviousSectionOnBack = true|Returning from /entry/3 to Home with ReturnToPreviousSectionOnBack = true',[
        ['До ссылки в Journal только список|Journal started with only the list','Открыто сейчас · Groceries № 3 → Назад 1 · список Journal → Назад 2 · Home|Open now · Groceries #3 → Back 1 · Journal list → Back 2 · Home'],
        ['В Journal уже открыт чек № 2|Journal already showed receipt #2','Открыто сейчас · Groceries № 3 → Назад 1 · Metro pass № 2 → Назад 2 · список Journal → Назад 3 · Home|Open now · Groceries #3 → Back 1 · Metro pass #2 → Back 2 · Journal list → Back 3 · Home']
    ]],
    bookmark:[processPicture,'Как сохранить и восстановить чек Groceries № 3|How to save and restore Groceries receipt #3',[
        ['Journal → Groceries → Tools → Bookmark','CaptureAsync создаёт снимок навигации в памяти. Кодек сохраняет в нём номер операции 3.|CaptureAsync creates an in-memory session snapshot. The codec stores entry ID 3 in the snapshot.'],
        ['BookmarkStore.SaveAsync','Приложение сериализует снимок в JSON и записывает его в workspace.json.|The app serializes the snapshot to JSON and writes it to workspace.json.'],
        ['Workspace saved → Home','Закройте панель, перейдите на Home и перезапустите приложение без новой закладки.|Close the drawer, go to Home and restart without saving another bookmark.'],
        ['MainScope → BookmarkStore.RestoreAsync','После загрузки book.json приложение читает workspace.json и собирает снимок из JSON.|After loading book.json, the app reads workspace.json and deserializes the snapshot.'],
        ['session.RestoreAsync','Ключ entry указывает на ReceiptPage. Кодек находит Entry № 3 в книге. В Journal открывается Groceries.|The entry key identifies ReceiptPage. The codec finds Entry #3 in the ledger. Journal opens Groceries.']
    ]],
    windows:[decisionPicture,'Какие события видит главное окно|Which events the main window receives',[
        ['LedgerStore.Changed','Оба окна обновляют суммы.|Both windows update their totals.'],
        ['PagePushed','Счётчик Pages opened here в Tools увеличивается на один.|Pages opened here in Tools increases by one.'],
        ['SectionChanged','Выбор раздела не меняет счётчик.|Selecting a section leaves the counter unchanged.'],
        ['RegionNavigationEvent','Переход в Reader не увеличивает счётчик главного окна.|Navigating in Reader leaves the main window counter unchanged.']
    ]],
    di:[ownerPicture,'AddAppShell() и область каждого окна|AddAppShell() and per-window scopes',[
        'Корневой контейнер|Root provider','LedgerStore · Singleton',
        ['MainScope','AppShellSession A','MainView','HomeViewModel'],
        ['OpenShellWindowAsync','AppShellSession B','BoardWindow']
    ]],
    toolkit:[decisionPicture,'Две привязки кнопки Open journal|Two bindings for Open journal',[
        ['C# · Journal','Avalonia вызывает метод Journal().|Avalonia calls Journal().'],
        ['Toolkit · JournalCommand','Команда вызывает тот же метод Journal().|The generated command calls the same Journal() method.'],
        ['Journal()','INavigator.SelectSectionAsync выбирает раздел journal.|INavigator.SelectSectionAsync selects the journal section.']
    ]]
};
