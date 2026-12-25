'use strict';
function referenceExample(topic) {
    if(topic.system)return 'aot';
    const name=topic.name.split('.').pop().split('<')[0];
    const cases={
        DrawerSlide:'motion',KeyFrameTransition:'motion',ShellNavigationView:'secondary',ShellNavigationItem:'secondary',
        AppShellViewAttribute:'view',ShellPageScope:'scope',PageLeaveRequest:'guard',IPopupService:'anchor',
        PageContext:'results',ToastCorner:'position',ToastKey:'progress',NavigationSnapshot:'navigation',
        RegionDeepLinks:'dispatch',LifecycleOperation:'restarts',LifecycleOperationState:'restarts',
        LifecyclePolicies:'policies',LifecycleState:'policies',LifecyclePolicy:'policies',
        OverlayContext:'members',FormPresentations:'members',ParentModalVisibility:'members',
        NavigationLayout:'menu-styles',NavigationMenu:'menu-styles',ShellTheme:'resources',
        ModalDismissTrigger:'shortcut',WindowSessionOptions:'reports',IPageResultNavigator:'results',
        ShellOverlayTarget:'service',AppShellOverlayAttribute:'service',ShellPageTarget:'generator',
        NavigationSubscriptionStatistics:'telemetry',IAsyncEventSubscription:'telemetry'
    };
    if(/Toast(Plan|Stack|Order|Id)/.test(name))return 'policy';
    if(/DeepLink(Parameter|Converter|Binding|Values|Options|Duplicates)/.test(name))return 'binding';
    if(/DeepLink(Decision|Status|Result|Match|Targets)/.test(name))return 'dispatch';
    return cases[name]||topic.guide;
}
scenario('selection','Выберите файлы и нажмите «Назад» дважды. Затем сбросьте пример и попробуйте выйти из папки без выделения.|Select files and press Back twice. Then reset the example and leave the folder with nothing selected.',
    ()=>({ids:new Set(),last:'init'}),
    (s,k)=>{
        if(k==='back'){
            s.last=s.ids.size?'clear':'leave';
            s.ids.clear();
        }else if(k==='open')s.last='init';
        else{
            s.ids.has(k)?s.ids.delete(k):s.ids.add(k);
            s.last='select';
        }
    },s=>{
        const out=s.last==='leave';
        const code=out?'await nav.GoBackAsync(ct);\n// NavigationResult.Completed':s.last==='clear'?
          'Selected.Clear();\nClearSelectionCommand.RaiseCanExecuteChanged();':
          `private bool CanClear() => Selected.Count > 0;\n// Selected.Count = ${s.ids.size}, CanExecute = ${!!s.ids.size}`;
        const html=out?demoCard('Папки|Folders',button('open','Открыть проект|Open project')):
          demoCard('Проект|Project',row(...['Plan.pdf','Model.dwg','Notes.txt'].map((f,i)=>button(i,f,s.ids.has(String(i)),false,s.ids.has(String(i))?'check':'docs')))+
          row(button('back','Назад|Back'),`<span>${t('Выбрано|Selected')} · ${s.ids.size}</span>`));
        return {html:html+timeline(out?['Папки|Folders']:['Папки|Folders','Проект|Project']),code,
            reason:out?t('Команда снятия выделения недоступна, поэтому AppShell вернул вас к списку папок.|The clear-selection command was unavailable, so AppShell returned to the folder list.'):
            s.ids.size?t('`CanExecute` возвращает true. Кнопка «Назад» снимет выделение, а текущая папка останется открытой.|`CanExecute` returns true. Back will clear the selection and leave the folder open.'):
            t('Файлы не выделены. `CanExecute` возвращает false, поэтому теперь «Назад» вернёт к списку папок.|No files selected. `CanExecute` is false, so Back will return to the folder list.')};
    });
scenario('regions','Выберите задачу и откройте следующий экран справа. Нажмите Back или смените объект. Сравните историю окна с историей области.|Pick a task and open the next page on the right. Try Back or switching items. Compare the window and region histories.',
    ()=>({mode:0,depth:1,other:false,last:'open'}),
    (s,k)=>{
        s.last=k;
        if(k==='back')s.depth--;
        else if(k==='next')s.depth++;
        else if(k==='swap'){s.other=!s.other;s.depth=1;}
        else{s.mode=+k;s.depth=1;s.other=false;}
    },s=>{
        const modes=['Объекты|Assets','Настройка|Setup','Документы|Documents'];
        const [title,first,second,child,deep]=[
            ['Оборудование|Equipment','Насос 7|Pump 7','Датчик 2|Sensor 2','История работ|Service history','Акт № 12|Report 12'],
            ['Подключения|Connections','Wi-Fi','VPN','Параметры|Settings','Проверка|Test'],
            ['Проекты|Projects','План|Plan','Смета|Budget','Версии|Versions','Сравнение|Compare']
        ][s.mode];
        const list=[s.other?second:first,child,deep];
        const name=list[s.depth-1];
        const method=s.last==='next'?'PushAsync':'ReplaceStackAsync';
        return {html:row(...modes.map((m,i)=>button(i,m,i===s.mode)))+
            `<div class="mail-lab"><div><strong>${t(title)}</strong>${button('swap',s.other?first:second)}</div>
             <div><strong>${s.depth?t(name):t('Область пуста|Region empty')}</strong>
             ${s.depth&&s.depth<3?button('next',list[s.depth]):''}${button('back','Back',undefined,!s.depth)}</div></div>`+
             `<div class="lab-history">${t('Окно|Window')} · ${t(title)}</div>`+timeline(s.depth?list.slice(0,s.depth):['Пусто|Empty']),
            code:s.last==='back'?'await Details.GoBackAsync(ct);':`await Details.${method}(\n    new ShellPageRequest(${quote(t(name))}), ct);`,
            reason:s.last==='back'?t('Back затронул только Details. Последнюю страницу здесь можно убрать благодаря `ClearRootOnBack`.|Back affected only Details. `ClearRootOnBack` lets it remove even the final page.'):
            s.last==='next'?t('Следующий экран добавился в историю Details. Основная страница окна не изменилась.|The next page joined the Details stack. The window’s main page stayed put.'):
            t('У нового объекта собственная история. `ReplaceStackAsync` оставил справа только его первую страницу.|The new item starts its own history. `ReplaceStackAsync` left only its first page on the right.')};
    });
scenario('picker','Выберите дату, затем нажмите Back или «Применить». Сверьте дату в брони.|Choose a date and press Back or Apply. Check the booking date.',
    ()=>({selected:8,stored:8,action:''}),
    (s,k)=>{
        if(k==='apply')s.stored=s.selected;
        else if(['open','back'].includes(k))s.selected=s.stored;
        else s.selected=Number(k);
        s.action=k;
    },s=>{
        const done=['apply','back'].includes(s.action);
        return {html:demoCard('Дата брони|Booking',`${s.stored} ${t('июля|July')}`)+
            (done?row(button('open','Открыть календарь|Open calendar')):row(...[8,9,10,11].map(day=>button(day,String(day),day===s.selected)))+row(button('apply','Применить|Apply'),button('back','Back'))),
            code:done?s.action==='apply'?'await _context.CompleteAsync(Selected);':'await nav.GoBackAsync(ct);':
                `Selected = new DateOnly(2027, 7, ${s.selected});`,
            reason:done?s.action==='apply'?t('Ветка `Completed` обновила дату. Следующий показ начнётся с неё.|The `Completed` branch updated the booking. It’s the next starting date.'):t('Календарь вернул `Closed`. Дата брони осталась прежней.|The caller received `Closed`. The date stayed the same.'):
            t('В календаре своя копия даты. ViewModel брони ждёт результата.|The calendar edits its own copy. The booking awaits the result.')};
    });
scenario('split','Выберите заказ, сверните список и снова разверните его.|Select an order, hide the list and bring it back.',
    ()=>({open:true,order:0,last:''}),
    (s,k)=>{if(k==='toggle')s.open=!s.open;else s.order=Number(k);s.last=k;},
    s=>({html:row(button('toggle',s.open?'Скрыть список|Hide list':'Показать список|Show list'))+
        `<div class="mail-lab"><div ${s.open?'':'hidden'}>${[0,1,2].map(n=>button(n,'#'+(n+42),s.order===n)).join('')}</div>
        <div><strong>#${s.order+42}</strong>${[65,122,99][s.order]} EUR</div></div>`,
        code:s.last==='toggle'?`IsListOpen = ${s.open};`:`Selected = Orders[${s.order}];`,
        reason:t('В стеке одна страница. `Selected` хранит текущий заказ даже при скрытом списке.|There is one page on the stack. `Selected` retains the order even when the list is hidden.')}));
