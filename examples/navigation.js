'use strict';

scenario('mail',
    'Откройте вложение в первом письме. Затем выберите второе письмо и нажмите Back. Попробуйте тот же сценарий с ReplaceAsync.|Open the attachment in the first message. Select the second message and press Back. Repeat with ReplaceAsync.',
    ()=>({stack:['A'],mode:'ReplaceStack',last:'open',guard:false}),
    (s,action)=>{
        if(action==='switch'){
            s.mode=s.mode==='ReplaceStack'?'Replace':'ReplaceStack';
            s.stack=['A'];s.last='open';s.guard=false;return;
        }
        if(action==='lock'){s.guard=!s.guard;s.last='lock';return;}
        s.requested=action;
        s.empty=s.stack.length===0;
        if(s.guard&&s.stack.at(-1)==='pdf'){s.last='veto';return;}
        s.last=action;
        if(action==='pdf')s.stack.push('pdf');
        else if(action==='back')s.stack.pop();
        else if(s.mode==='ReplaceStack'||!s.stack.length)s.stack=[action];
        else s.stack.splice(-1,1,action);
    },
    s=>{
        const top=s.stack.at(-1);
        const names={A:'План поездки|Travel plans',B:'Смена терминала|Gate change',pdf:'Tickets.pdf'};
        const selected=top==='pdf'?'A':top;
        const open=(id,replace)=>`await Reader.${replace}Async(\n    AppShellPages.Message, ${id==='A'?41:42}, ct);`;
        const back='await Reader.GoBackAsync(ct);';
        let code=open(selected,s.mode);
        let reason=T('В области Reader открыт один экран. Список писем находится на родительской странице.','Reader starts with a single page. The message list belongs to its parent.');
        if(s.last==='open')code=open('A','ReplaceStack');
        if(['A','B'].includes(s.last)&&s.stack.length===1&&s.mode==='Replace'&&s.empty)code=open(s.last,'ReplaceStack');
        if(s.last==='pdf'){
            code='await Reader.PushAsync(\n    new ShellPageRequest("Tickets.pdf"), ct);';
            reason=T('Вложение добавилось поверх письма. Если сейчас нажать Back, вы вернётесь к этому письму.','The attachment is above the message. Back now returns to that message.');
        }
        if(['A','B'].includes(s.last)){
            reason=s.stack.length>1?T('`ReplaceAsync` заменил только верхний экран. Под ним осталось первое письмо. Нажмите Back, чтобы увидеть его.','`ReplaceAsync` replaced only the top page. The first message is still underneath. Press Back to reveal it.'):
            T('В Reader осталось только выбранное письмо. `ClearRootOnBack` разрешает убрать его, когда больше некуда возвращаться.','Only the selected message remains. `ClearRootOnBack` allows Back to remove the last page.');
        }
        if(s.last==='back'){
            code=back;
            reason=top?T('Back закрыл верхнюю страницу. Снова видно письмо, которое вы открыли перед ней.','One page was popped. The message underneath is visible again.'):
                T('Область чтения пуста. Список и основной стек окна остались на месте. Следующий Back сможет обработать родитель.','The reader is empty. The list and the window stack are intact. The parent can handle the next Back.');
        }
        if(s.last==='lock'){
            code=`AppShell.SetCanLeaveCommand(attachmentPage,\n    ${s.guard?'blockLeaveCommand':'null'});`;
            reason=s.guard?T('Теперь с экрана вложения нельзя уйти. Выберите другое письмо или нажмите Back.','You can no longer leave the attachment. Select another message or press Back.'):T('Проверку сняли. Переход снова разрешён.','The guard was removed. Navigation can proceed.');
        }
        if(s.last==='veto'){
            code=(s.requested==='back'?back:open(s.requested,s.mode))+'\n// NavigationResult.Rejected';
            reason=T('Вложение осталось открытым, история переходов не изменилась. Разрешите переход и попробуйте снова.','The attachment is still open and the history is unchanged. Allow navigation and try again.');
        }
        const body=top==='pdf'?`${icon('docs',23)}<strong>Tickets.pdf</strong>${button('lock',s.guard?'Разрешить переход|Allow navigation':'Запретить переход|Block navigation',s.guard)}`:
        top?`<strong>${t(names[top])}</strong><span>${top==='A'?T('Билеты на утренний рейс во вложении.','Your tickets for the morning flight are attached.'):T('Вылет перенесли в терминал B.','Departure has moved to terminal B.')}</span>${top==='A'?button('pdf','Tickets.pdf',undefined,false,'docs'):''}`:
        `<span>${t('Выберите письмо слева|Select a message')}</span>`;
        return {html:`<div class="lab-toolbar">${button('switch',s.mode+'Async',s.mode==='ReplaceStack')} ${button('back','Back',undefined,!top)}</div>
          <div class="mail-lab"><div>${button('A',names.A,selected==='A',false,'mail')}${button('B',names.B,selected==='B',false,'mail')}</div>
          <div>${body}</div></div><div class="lab-history">Reader · ${s.stack.length}</div>${timeline(s.stack.length?s.stack.map(x=>names[x]):['Пусто|Empty'])}`,reason,code};
    });

scenario('toolkit',
    'Введите номер, выберите доставку и проверьте возврат через Back.|Enter a number, choose delivery and try returning with Back.',
    ()=>({page:0,selection:1,back:false}),
    (s,action)=>{
        s.back=action==='back';
        if(action==='open') s.page=2;
        if(action==='type') s.page=1;
        if(action==='back') s.page=s.selection;
        if(action==='courier'||action==='pickup') s.page=s.selection=action==='courier'?3:4;
    },
    s=>{
        const [name,alt]=screens.toolkit[s.page];
        const controls=s.page===0?button('type','Ввести 42|Enter 42'):s.page===2?
            row(button('courier','Courier'),button('pickup','Pickup'),button('back','Back')):button('open','Choose delivery');
        const reason=s.back?'Closed не меняет Status.|Closed leaves Status unchanged.':[
            'CanChooseDelivery возвращает false.|CanChooseDelivery returns false.',
            'Number изменился. Команда доступна.|Number changed. The command is enabled.',
            'Контекст передал номер 42 в ShippingViewModel.|The context passed order 42 to ShippingViewModel.',
            'CompleteAsync вернул Courier.|CompleteAsync returned Courier.',
            'CompleteAsync вернул Pickup.|CompleteAsync returned Pickup.'
        ][s.page];
        const [code,label]=s.back?
            ['var number = Number.Trim();\nvar result = await _nav.PushForResultAsync(\n    AppShellPages.Shipping, number, ct);\n\nif (result is ShellPageResult<string>.Completed accepted)\n{\n    Status = $"Order {number} · {accepted.Value}";\n}', 'ViewModels/OrdersViewModel.cs · ChooseDeliveryAsync']:
            s.page===0?['private bool CanChooseDelivery() =>\n    !string.IsNullOrWhiteSpace(Number);','ViewModels/OrdersViewModel.cs · CanChooseDelivery']:
            s.page===1?['<Button Command="{Binding ChooseDeliveryCommand}" />','MainWindow.axaml']:
            s.page===2?['public string Title => $"Order {_context.Input}";','ViewModels/ShippingViewModel.cs · Title']:
            ['await _context.CompleteAsync(method);','ViewModels/ShippingViewModel.cs · SelectAsync'];
        return {html:`<img class="order-shot" src="assets/screens/${name}.png" width="640" height="420" alt="${esc(t(alt))}">${controls}`,
            code,reason:t(reason),label};
    });

scenario('start',
    'Сравнивайте своё окно со снимками на каждом шаге.|Compare your window with each screenshot.',
    ()=>({step:0}),
    (state,action)=>{state.step+=action==='next'?1:-1;},
    ({step})=>{
        const shots=[[0,'Open order #42'],[1,'Settings'],[2,'Orders'],[1,'← Back'],[0]];
        const [index,next]=shots[step];
        const [name,alt]=screens.start[index];
        const reason=[
            'Сейчас в Orders только начальная страница. В XAML кнопка указывает на метод `OpenOrder`.|Orders contains just its root page. In XAML the button names its `OpenOrder` handler.',
            'Метод `OpenOrder` открыл вторую страницу. Слева от заголовка Order #42 появилась стрелка возврата.|`OpenOrder` opened a second page. The back arrow appeared to the left of the Order #42 title.',
            'У Settings своя страница. Переключение раздела оставило обе страницы Orders в истории.|Settings has its own page. Changing sections left both Orders pages in history.',
            'Карточка по-прежнему открыта. Повторно вызывать `PushAsync` при выборе Orders не нужно.|The order is still open. Selecting Orders needs no second call to `PushAsync`.',
            'Стрелка убрала карточку из истории и вернула исходную страницу с кнопкой. Встроенный Back уже сделал это. В коде тот же возврат запрашивает `GoBackAsync`.|The arrow removed the detail page and revealed the original button. Built-in Back handles this. In code, `GoBackAsync` requests the same action.'
        ];
        const source=guides.find(g=>g.id==='start').sections;
        const windowCode=source.find(s=>s[3]==='MainWindow.axaml')[2];
        const snippets=[
            windowCode.split('\n').find(line=>line.includes('Click=')).trim(),
            'await Shell.ShellNavigation.PushAsync(\n    new ShellPageRequest(details, "Order #42"));',
            windowCode.match(/<sections:ShellSection Id="settings"[\s\S]*?<\/sections:ShellSection>/)[0].replaceAll('\n    ','\n'),
            windowCode.match(/<sections:ShellSection Id="orders"[\s\S]*?<\/sections:ShellSection>/)[0].replaceAll('\n    ','\n'),
            'await Shell.ShellNavigation.GoBackAsync();'
        ];
        const controls=row(button('previous','Предыдущий шаг|Previous step',undefined,step===0),
            next?button('next',next):`<strong>${T('Готово','Done')}</strong>`);
        return {
            html:`<strong>${step+1} / 5 · ${esc(t(alt))}</strong>
                <img class="order-shot" src="assets/screens/${name}.png" width="640" height="420" alt="${esc(t(alt))}">${controls}`,
            code:snippets[step],
            label:step===4?t('Эквивалент в C#|C# equivalent'):step===1?'MainWindow.axaml.cs':'MainWindow.axaml',
            reason:t(reason[step])
        };
    });

scenario('minimal shell',
    'Откройте заказ, перейдите в настройки и вернитесь к заказам. Посмотрите, когда срабатывает Back.|Open an order, visit Settings, then return to Orders. Notice when Back is available.',
    ()=>({area:0,detail:false,last:'init'}),
    (s,key)=>{s.last=key;if(key==='open'||key==='back')s.detail=key==='open';else s.area=Number(key);},
    s=>{
        const code=s.last==='init'?'<sections:ShellSection Id="orders" Header="Orders">\n  <ContentPage Content="Orders" />\n</sections:ShellSection>':
            s.last==='open'?'await nav.PushAsync(new ShellPageRequest("Order 42"), ct);':
            s.last==='back'?'await nav.GoBackAsync(ct);':`await nav.SelectSectionAsync(\n    new ShellSectionId("${s.area?'settings':'orders'}"), ct);`;
        const reason=s.area?
            T('У настроек свой корень. Переключение раздела не удаляет страницы заказов.','Settings has its own root. Switching sections keeps the order stack intact.'):
            s.detail?T('Back вернёт вас из заказа № 42 к списку, даже если вы открывали настройки.','Back returns you from order 42 to the list even after a visit to Settings.'):
            T('Список — корень раздела. В этом примере нет предыдущей страницы или отдельного правила возврата.','The list is the section root. There is no previous page or section return rule in this example.');
        return {html:row(button(0,'Заказы|Orders',!s.area),button(1,'Настройки|Settings',!!s.area))+
            demoCard(s.area?'Настройки|Settings':s.detail?'Заказ № 42|Order 42':'Заказы|Orders',s.area?t('Язык приложения|Application language'):s.detail?button('back','Back'):button('open','Открыть № 42|Open #42'))+
            timeline([`Orders × ${s.detail?2:1}`,'Settings × 1']),reason,code};
    });

scenario('navigation forward',
    'Добавьте страницу, замените её или вернитесь назад. Сравните Replace и ReplaceStack по тому, что останется в истории.|Push a page, replace it or go back. Compare the entries left by Replace and ReplaceStack.',
    ()=>({pages:[1,2],history:[],last:'Push',num:2}),
    (s,key)=>{
        s.last=key;
        if(key==='Back')s.history.push(s.pages.pop());
        else if(key==='Forward')s.pages.push(s.history.pop());
        else{
            s.history=[];
            if(key==='ReplaceStack')s.pages=[];
            if(key==='Replace')s.pages.pop();
            s.pages.push(++s.num);
        }
    },
    s=>{
        const label=n=>'Note '+n;
        const reason={
            Push:'Новая заметка открылась поверх предыдущей. Push очистил историю Forward.|The new note is on top. Push cleared the Forward history.',
            Replace:'Заменили последнюю заметку. Back пропустит заменённый экран.|Only the last note was replaced. Back skips the replaced entry.',
            ReplaceStack:'Новая заметка стала корнем. При отказе любой страницы осталась бы прежняя история.|The new note is the root. A veto from any old page would have preserved the original history.',
            Back:'Forward может заново открыть закрытую заметку. `ForwardLimit` позволяет хранить данные для восьми таких переходов.|Forward can reopen the note. With `ForwardLimit` set to 8, the history holds data for up to eight forward steps.',
            Forward:'Forward создал страницу заново с теми же входными данными. Прежний экземпляр страницы не хранится.|A new page is created from the original input. The removed instance is not retained.'
        };
        return {html:timeline(s.pages.map(label))+row(...['Push','Replace','ReplaceStack','Back','Forward'].map(k=>button(k,k,undefined,k==='Back'?s.pages.length===1:k==='Forward'?!s.history.length:k==='Push'&&s.pages.length>=6)))+
            `<div class="lab-history">Forward · ${s.history.length?s.history.map(label).reverse().join(' · '):'—'}</div>`,
            code:`// ForwardLimit = 8\nawait nav.${['Back','Forward'].includes(s.last)?'Go'+s.last+'Async(ct)':s.last+'Async(AppShellPages.Note, '+s.num+', ct)'};`,reason:t(reason[s.last])};
    });

scenario('layouts rail',
    'Выберите ширину и раскройте Rail. В режиме Inline страница сужается, в Overlay меню перекрывает её часть.|Choose a width and expand the rail. Inline narrows the page. Overlay covers part of it.',
    ()=>({open:false,inline:false}),
    (s,key)=>{if(key==='expand')s.open=!s.open;else s.inline=key==='wide';},
    s=>({html:row(button('small','800 DIP',!s.inline),button('wide','1100 DIP',s.inline),button('expand',s.open?'Свернуть|Collapse':'Раскрыть|Expand'))+
        `<div class="rail-lab ${s.open?'reveal':''} ${s.inline?'inline':''}"><div>${icon('book')} ${s.open?t('Проекты|Projects'):''}</div><b>${s.inline?'Inline':'Overlay'}</b></div>`,
        code:`<shell:NavigationLayout MinWidth="${s.inline?960:0}" Menu="Rail"\n    Placement="Left" ShowExpandButton="True"\n    Width="68" ExpandedWidth="224"\n    ExpansionMode="${s.inline?'Inline':'Overlay'}" />`,
        reason:s.open?(s.inline?t('Меню заняло 224 DIP. Страница получила меньше места, её стек сохранился.|The menu takes 224 DIP. The page has less room but its stack is intact.'):t('Для меню по-прежнему зарезервировано 68 DIP. Остальная часть закрывает страницу до сворачивания.|Only 68 DIP are reserved. The rest of the menu covers the page until it collapses.')):t('Узкая полоса занимает 68 DIP. Порог 960 DIP выбран для этого примера.|The collapsed rail occupies 68 DIP. This example switches modes at 960 DIP.')}));
scenario('drawers search',
    'Выберите край и сравните положение центра страницы в режимах Overlay и Split.|Choose an edge and compare the center of the page in Overlay and Split modes.',
    ()=>({edge:'Top',split:false,open:true}),
    (s,key)=>{if(key==='toggle')s.open=!s.open;else if(key==='mode')s.split=!s.split;else s.edge=key;},
    s=>{
        const mode=s.split?'Split':'Overlay';
        return {html:row(...['Top','Right','Bottom','Left'].map(k=>button(k,k,s.edge===k)))+
          `<div class="exampleDrawer ${s.edge}${s.split?' split':''}"><div>${t('Страница|Page')}</div>${s.open?`<b>${mode}</b>`:''}</div>`+
          row(button('mode','Split',s.split),button('toggle',s.open?'Закрыть|Close':'Открыть|Open')),
          code:`<DrawerPage DrawerPlacement="${s.edge}" DrawerLength="220"\n    DrawerLayoutBehavior="${mode}" IsOpen="${s.open?'True':'False'}"\n    DrawerBreakpointLength="0">\n  <shell:Drawer.Transition>\n    <shell:DrawerSlide Duration="0:0:0.22" />\n  </shell:Drawer.Transition>\n  <DrawerPage.Drawer><TextBlock Text="Tools" /></DrawerPage.Drawer>\n</DrawerPage>`,
          reason:!s.open?t('Панель закрыта. В обоих режимах страница занимает доступную область.|The drawer is closed. In either mode the page has all available space.'):
          s.split?t('В режиме Split панель занимает часть окна, поэтому центр страницы смещается.|In Split mode, the drawer takes up part of the window, shifting the center of the page.'):
          t('Overlay оставил размеры страницы прежними. DrawerLength задаёт высоту сверху и снизу, ширину по бокам.|Overlay preserves the page bounds. DrawerLength is height at the top and bottom, width at the sides.')};
    });
scenario('panes',
    'Выберите рейс и сузьте окно. Вернитесь к списку, затем снова расширьте окно.|Select a flight and narrow the window. Go back to the list, then widen the window again.',
    ()=>({wide:true,chosen:false,index:0,last:'wide'}),
    (s,key)=>{s.last=key;if(key==='wide'||key==='small')s.wide=key==='wide';else if(key==='back')s.chosen=false;else{s.chosen=true;s.index=Number(key);}},
    s=>{
        const items=['Лондон|London','Сеул|Seoul','Мадрид|Madrid'];
        return {html:row(button('small','480 DIP',!s.wide),button('wide','960 DIP',s.wide),button('back','Back',undefined,s.wide||!s.chosen))+
          `<div class="mail-lab"><div ${!s.wide&&s.chosen?'hidden':''}>${items.map((m,i)=>button(i,m,i===s.index)).join('')}</div>
          <div ${!s.wide&&!s.chosen?'hidden':''}><strong>${t(items[s.index])}</strong><span>${t('Рейс|Flight')} ${['BA 12','KE 51','IB 20'][s.index]}</span></div></div>`,
          code:s.last==='back'?'group.BackCommand.Execute(null);':s.last==='wide'||s.last==='small'?`// var details = group.Add(700);\ngroup.Resize(${s.wide?960:480});`:`Selected = flights[${s.index}];\ndetails.Select();`,
          reason:s.wide?t('При ширине от 700 DIP видны обе панели. Выбор изменяет данные, не создавая страницу в истории.|At 700 DIP and above both panes are visible. Selection changes data without adding history.'):
          s.chosen?t('Открыты сведения о рейсе. Нажмите Back, чтобы вернуться к списку.|Flight details are open. Press Back to return to the list.'):t('В узком окне виден список. ViewModel хранит текущий выбор.|The narrow window shows the list. The ViewModel keeps the current selection.')};
    });
scenario('back',
    'Нажмите Back, чтобы снять выделение. Измените название проекта и нажмите Back ещё раз.|Press Back to clear the selection. Change the project name and press Back again.',
    ()=>({selected:true,text:'Apollo',prompt:false,closed:false,last:'init'}),
    (s,key,value)=>{
        if(key==='text'){s.text=value;s.last='edit';return;}
        if(key==='back'&&s.selected){s.selected=false;s.last='clear';return;}
        if(key==='back'&&s.text!=='Apollo'){s.prompt=true;s.last='ask';return;}
        s.prompt=false;s.closed=key!=='stay';s.last=key;
    },
    s=>{
        const steps={
            init:['AppShell.SetBackHandler(page, ClearSelectionCommand);','Пока выделена строка, CanExecute возвращает true. Back сначала вызовет команду страницы.|With a selected row, CanExecute returns true. Back calls the page command first.'],
            clean:['AppShell.SetCanLeaveCommand(page, LeaveCommand);','Измените название проекта и нажмите Back, чтобы увидеть запрос подтверждения.|Change the project name and press Back to see the confirmation prompt.'],
            clear:['Selected.Clear();\nClearSelectionCommand.RaiseCanExecuteChanged();','Выделение снято. Команда становится недоступной. Следующий Back попытается закрыть страницу.|Selection is cleared and the command is disabled. The next Back tries to close this page.'],
            edit:[`Title = ${quote(s.text)};\nIsDirty = Title != "Apollo";`,s.selected?'Выделение всё ещё активно. Сначала снимите его кнопкой Back.|Selection is still active. Clear it with Back first.':s.text==='Apollo'?'Заголовок совпадает с исходным. Уход разрешён.|The title matches its initial value. You can leave.':'Заголовок изменился. При уходе CanLeaveCommand запросит подтверждение.|The title has changed. CanLeaveCommand will ask before leaving.'],
            ask:['await request.DecideAsync(ct =>\n    dialogs.ConfirmAsync("Discard changes?", ct));','Пока вы решаете, выйти ли из редактора, страница остаётся в стеке, а правки видны в поле.|The editor stays on the stack while you decide whether to leave. Your edits are still in the draft.'],
            stay:['// ConfirmAsync → false\n// NavigationResult.Rejected','Вы остались в редакторе. Можно продолжить правки.|You stayed in the editor and can keep editing.'],
            leave:['// ConfirmAsync → true\n// NavigationResult.Completed','Редактор закрыт. Пример не записывает изменения в хранилище.|The editor closed. This example does not persist edits.'],
            back:['request.Allow();','Несохранённых изменений нет. Страница закрылась без запроса.|No unsaved changes. The page closed without a prompt.']
        };
        const [code,msg]=steps[s.last];
        const body=s.closed?demoCard('Проекты|Projects',t('Редактор закрыт|Editor closed')):s.prompt?
            demoCard('Отменить правки?|Discard changes?',row(button('stay','Остаться|Stay'),button('leave','Выйти|Leave'))):
            textField('text','Название проекта|Project name',s.text)+row(button('back','Back'),`<span>${t(s.selected?'Выделена 1 строка|1 row selected':'Нет выделения|Nothing selected')}</span>`);
        return {html:body,code,reason:t(msg)};
    });

labs.guard={...labs.back,create:()=>({...labs.back.create(),selected:false,last:'clean'}),
    task:'Измените название, нажмите Back и останьтесь в редакторе. Снова нажмите Back и подтвердите выход.|Edit the title, press Back and choose to stay in the editor. Press Back again and discard your changes.'};
choices('sections lazy','Откройте раздел отчётов и выберите его ещё раз. Сравните, что происходит при первом и повторном выборе.|Open Reports, then select it again. Compare what happens on the first and second selections.',
[
['Открыть впервые|First visit',['Home','Reports','CreateRootAsync'],`var reports = new ShellSection
{
    Id = "reports", Header = "Reports",
    RootPageRequest = new ShellPageRequest(CreateRootAsync)
};`,'Пока раздел пуст, первый выбор вызывает фабрику. Следующий вход использует созданный корень.|The first selection runs the factory for the empty section. Subsequent visits reuse the root.'],
['Раскрыть группу|Expand group',['Office','Reports','Sales'],`var office = new SectionGroup { Header = "Office" };
reports.Group = office;`,'Раскрытие группы показывает пункты меню и не меняет историю Back.|Expanding the group reveals its items without adding a Back entry.'],
['Повторный выбор|Reselect',['Reports','Details','Reports'],`reports.ResetOnReselect = true;`,'Коснитесь заголовка активного раздела, когда открыты детали. Если проверка ухода разрешает возврат, стек сократится до корня.|Tap the selected section while viewing details. If leave checks allow it, the stack returns to its root.']
]);
choices('secondary','Смените проект в шапке и проверьте, остался ли календарь открытым.|Switch projects in the header and watch the active page.',
['Atlas','Apollo','Gemini'].map(name=>[name,[name,'Календарь|Calendar','12 июля|July 12'],`<shell:ShellNavigationView Menu="Tabs"
    ItemsSource="{Binding Workspaces}"
    SelectedItem="{Binding Workspace, Mode=TwoWay}" />
<!-- Workspace.Name = ${name} -->`,'Вы изменили Workspace. ShellNavigationView меняет выбор в ViewModel. Сбросить стек или перечитать данные для этого проекта может сама ViewModel.|Workspace changed. ShellNavigationView updates the bound selection. The ViewModel decides whether to reset history or reload this project.']));
scenario('fullscreen themes',
    'Скройте шапку или меню только для текущей страницы. Подберите цвет выделения для новой темы.|Hide the header or menu for this page only. Choose a theme accent.',
    ()=>({nav:true,header:true,color:'#245BED'}),
    (s,k)=>{if(k.startsWith('#'))s.color=k;else s[k]=!s[k];},
    s=>({html:row(button('nav','Меню|Menu',s.nav),button('header','Шапка|Header',s.header),...['#245BED','#08785D','#8944CE'].map((c,i)=>button(c,['Синий|Blue','Мята|Mint','Сирень|Lilac'][i],s.color===c)))+
        `<div class="page-lab" style="--demo:${s.color}">${s.header?'<div>AppShell</div>':''}<div>${s.nav?`<span>${icon('book')}</span>`:''}<strong>${t('Документ|Document')}</strong></div></div>`,
        reason:t('Видимость задана у страницы. При возврате оболочка снова прочитает настройки предыдущей страницы. Цвет наследуют элементы в области ресурса.|Visibility belongs to the page. Back restores the previous page’s settings. The color applies within the resource scope.'),
        code:`<ContentPage shell:AppShell.IsHeaderVisible="${s.header?'True':'False'}"
             shell:AppShell.IsNavigationVisible="${s.nav?'True':'False'}" />

<!-- Window.Resources -->
<SolidColorBrush x:Key="Shell.Accent" Color="${s.color}" />`}));
choices('options double',
    'Два раза нажали «Открыть», пока шёл один запрос. Что получит второй вызов при совпадении ключей?|The user clicked Open twice while the first request was pending. What does the second call get with the same key?',
    [
        ['Allow',['#1','Queue','#2'], 'Второе открытие встаёт в очередь. Без переиспользования могут появиться два экрана одного товара.|The second request queues. Without reuse you can get two screens for the same product.'],
        ['Join',['#1 + #2','1 Task','1 Page'],'Повторный вызов дождётся результата первого, включая отказ. Вторая фабрика не вызывается.|The duplicate waits for the first outcome, even a rejection. Its own factory never runs.'],
        ['Ignore',['#1','#2','Ignored'],'Второй вызов сразу вернёт Ignored. Первый всё ещё выполняется и может завершиться ошибкой.|The second call returns Ignored immediately. The first is still pending and may fail.'],
        ['Reject',['#1','#2','Rejected'],'Повтор отклонён. Используйте этот вариант, когда клиенту нужно обработать отказ явно.|The duplicate is rejected. Choose this when the caller must handle a rejection explicitly.']
    ].map(([label,trace,why])=>[label,trace,`var options = new PageOptions
{
    Key = new ShellPageKey(42),
    DuplicatePolicy = ShellPageDuplicatePolicy.${label}
};
await nav.PushAsync(AppShellPages.Product, 42, options, ct);`,why]));
choices('events telemetry',
    'Событие A ещё обрабатывается. Пришли B и C. Выберите, что делать с новыми событиями.|A is still running when B and C arrive. Choose how to handle these events.',
    [
        ['Sequential',['A','B','C'],'Оба события ждут своей очереди. В обработчик передаются по порядку, пока в очереди есть место.|Both events wait for a turn. They run in order while the queue has room.'],
        ['Latest',['A ×','B ×','C'],'AppShell запрашивает отмену A. Если обработка B ещё не началась, C заменит B. Обработчик должен учитывать токен отмены.|A receives a cancellation request. If B has not started yet, C supersedes it. The handler must honor cancellation.'],
        ['Parallel',['A + B','C'],'При лимите 2 одновременно работают A и B. C начнётся после освобождения любого места.|With a limit of 2, A and B run concurrently. C starts when either slot opens.'],
        ['SkipWhileBusy',['A','DroppedCount +2'],'B и C пропускаются. Подходит для обновления данных, если одного уже запущенного запроса достаточно.|B and C are dropped. Use this for refreshes when one running request is enough.']
    ].map(([mode,trace,reason])=>[mode,trace,`var subscription = session.NavigationEvents.Subscribe<PagePushed>(
    ProcessAsync, EventConcurrency.${mode},
    EventExecution.Background, queueCapacity: 8,
    maxConcurrency: 2);`,reason]));
