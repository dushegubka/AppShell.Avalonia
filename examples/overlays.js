'use strict';

scenario('overlays dialogs confirm',
    'Подтвердите действие, вернитесь через Back или нажмите «Отмена». Сравните результаты.|Confirm, use Back or choose Cancel. Compare what the command receives.',
    ()=>({choice:''}),(s,k)=>s.choice=k==='again'?'':k,
    s=>{
        const choice=s.choice;
        const output={
            yes:['Completed(true)','Подтверждение получено. Теперь вызывающий код может убрать документ в архив.|Confirmed. The caller can now archive the document.'],
            no:['Closed(Cancelled)','Кнопка «Отмена» вызвала Cancel. Действие не подтверждено.|The Cancel button called Cancel. The action was not confirmed.'],
            back:['Closed(Dismissed)','Форма закрыта через Back. ConfirmDetailedAsync позволяет отличить этот случай от нажатия «Отмена».|Back dismissed the form. ConfirmDetailedAsync distinguishes this from the Cancel button.']
        };
        return {html:choice?demoCard(output[choice][0],button('again','Спросить снова|Ask again')):
            demoCard('В архив?|Archive the document?',row(button('yes','Да|Yes'),button('no','Отмена|Cancel'),button('back','Back'))),
            code:`var answer = await dialogs.ConfirmDetailedAsync("Archive?", ct);
if (answer is OverlayResult<bool>.Completed { Value: true })
{
    await ArchiveAsync(ct);
}`+(choice?`\n// ${output[choice][0]}`:''),
            reason:choice?t(output[choice][1]):t('Вызов ожидает ответа. Архивирование начнётся только при Completed со значением true.|The call is pending. Only Completed with a value of true will start archiving.')};
    });
scenario('members',
    'Откройте список участников. Сравните Hide и KeepVisible, затем попробуйте подтвердить и отменить выбор.|Open the member picker. Compare Hide and KeepVisible, then try accepting and cancelling.',
    ()=>({open:false,keep:true,saved:false,draft:false,step:'start'}),
    (s,k)=>{
        if(k==='open'){s.draft=s.saved;s.open=true;}
        if(k==='change')s.draft=!s.draft;
        if(k==='keep')s.keep=!s.keep;
        if(k==='save')s.saved=s.draft;
        if(k==='save'||k==='close')s.open=false;
        s.step=k;
    },
    s=>{
        const title=s.saved?'Проект · Sam, Lin|Project · Sam, Lin':'Проект · Sam|Project · Sam';
        const parent=demoCard(title,button('open','Выбрать участников|Choose members',undefined,s.open));
        const child=demoCard('Участники|Members',row(button('change','Lin',s.draft),button('save','Применить|Apply'),button('close','Back')));
        return {html:row(button('keep','KeepVisible',s.keep,s.open))+
            (!s.open||s.keep?parent:'')+(s.open?child:''),
            code:`var answer = await context.ShowChildAsync(
    AppShellOverlays.Members, SelectedIds.ToArray(),
    ModalPresentation.Dialog, ParentModalVisibility.${s.keep?'KeepVisible':'Hide'}, ct);`+
    (s.step==='save'?'\n// Completed':s.step==='close'?'\n// Closed':''),
            reason:s.open?t('Список хранит рабочую копию. Действия родительской формы недоступны до закрытия дочерней.|The list edits a copy. The parent stays inactive until the child closes.'):
                t('Только «Применить» меняет состав проекта. KeepVisible оставляет родительский диалог видимым за вторым диалогом.|Only Apply changes the project. KeepVisible keeps the parent dialog visible behind the second one.')};
    });
scenario('dismissal shortcut',
    'Разрешите способы закрытия. Проверьте, дойдёт ли выбранное действие до проверки CanDismissAsync.|Enable dismissal methods, then see whether an action reaches CanDismissAsync.',
    ()=>({enabled:['Back','Shortcut'],veto:false,step:''}),
    (s,key)=>{
        if(key==='guard'){s.veto=!s.veto;s.step='';}
        else if(key.startsWith('try-'))s.step=key.slice(4);
        else{s.enabled=s.enabled.includes(key)?s.enabled.filter(x=>x!==key):[...s.enabled,key];s.step='';}
    },
    s=>{
        const methods=['Back','Escape','Backdrop','Shortcut'];
        const result=!s.step?'':!s.enabled.includes(s.step)?'ignored':s.veto?'blocked':'ok';
        return {html:row(...methods.map(k=>button(k,k,s.enabled.includes(k))))+row(button('guard','Есть правки|Unsaved edits',s.veto))+
            demoCard('Проверить действие|Test an action',row(...methods.map(k=>button('try-'+k,k==='Shortcut'?'Ctrl+W':k)))),
            code:`<modals:ModalOptions DismissOn="${s.enabled.join(', ')||'None'}">
  <modals:ModalOptions.DismissGestures>
    <KeyGesture>Ctrl+W</KeyGesture>
  </modals:ModalOptions.DismissGestures>
</modals:ModalOptions>`,
            reason:t({ignored:'Действие отключено. Форма остаётся открытой, проверка не вызывается.|This method is disabled. The form stays open and the guard is not called.',blocked:'Флаг разрешил действие, но проверка вернула false из-за правок. Форма осталась открытой.|The flag allowed the action but the guard returned false because of edits. The form stays open.',ok:'Действие разрешено и проверка прошла. Форма закроется. Следующая попытка моделирует новую форму.|The flag and the guard both allow dismissal. The next attempt starts with a fresh form.','':'В примере проверка возвращает false, если есть правки. Нажмите одну из кнопок в рамке.|Here the guard returns false when edits exist. Try one of the actions inside the frame.'}[result])};
    });
scenario('sheets filters',
    'Разверните фильтры, откройте клавиатуру и дважды нажмите Back. Попробуйте применить фильтр в следующей попытке.|Expand filters, open the keyboard and press Back twice. Then try applying a filter.',
    ()=>({height:0,keyboard:false,open:true,step:'show',draft:false,saved:false}),
    (s,k)=>{
        s.step=k;
        if(k==='again'){s.draft=s.saved;s.open=true;s.height=0;}
        if(k==='size')s.height=1-s.height;
        if(k==='keyboard')s.keyboard=true;
        if(k==='filter')s.draft=!s.draft;
        if(k==='back'){
            if(s.keyboard){s.keyboard=false;s.step='ime';}
            else s.open=false;
        }
        if(k==='apply'){s.saved=s.draft;s.open=false;s.keyboard=false;}
    },
    s=>{
        const parts={size:`await sheets.TrySetCurrentDetentAsync(${s.height}, ct);`,back:'if (result is OverlayResult<Filters>.Closed)\n{\n    return;\n}',apply:'context.Complete(editedFilters);',filter:`editedFilters = editedFilters with { ActiveOnly = ${s.draft} };`};
        const status={ime:'Android сначала скрыл клавиатуру. Back ещё не дошёл до формы.|Android hid the keyboard first. The sheet has not received Back yet.',back:'Панель закрылась без применения черновика.|The sheet closed and discarded the draft.',apply:'Complete вернул новый фильтр. Теперь вызывающая страница может обновить список.|Complete returned the new filter. The caller can refresh the list.',keyboard:'Встроенный шаблон учитывает доступную высоту над клавиатурой.|The standard template uses the space available above the keyboard.'};
        return {html:`<div class="sheet-lab ${s.keyboard?'ime':''}"><b>${t(s.saved?'Только активные|Active only':'Все записи|All records')}</b>
            ${s.open?`<div class="sheet-view ${s.height?'tall':''}"><i></i><strong>${t('Фильтры|Filters')} · ${s.height?85:45}%</strong>
            ${button('filter','Только активные|Active only',s.draft)}</div>`:''}
            ${s.keyboard?`<div class="keys">${icon('keyboard')} ${t('Клавиатура|Keyboard')}</div>`:''}</div>`+
            (s.open?row(button('size',s.height?'Свернуть|Collapse':'Развернуть|Expand'),button('keyboard','Ввод|Type',undefined,s.keyboard),button('back','Back'),button('apply','Применить|Apply')):row(button('again','Открыть заново|Open again'))),
            code:parts[s.step]||`var result = await sheets.ShowAsync<Filters, Filters>(
    current with { }, ctx => new FilterEditorViewModel(ctx),
    new BottomSheetDetents([0.45, 0.85]), ct);`,
            reason:t(status[s.step]||'Позиции 0 и 1 соответствуют 45% и 85% доступной высоты. Фильтр на странице изменится только после подтверждения.|Stops 0 and 1 map to 45% and 85% of the available height. Only confirmation updates the page filter.')};
    });
scenario('popups anchor',
    'Меняйте ширину и уберите кнопку, к которой привязан попап. Посмотрите, когда включится запасной способ показа.|Change the width and remove the popup anchor. See when the fallback presentation takes over.',
    ()=>({wide:true,anchor:true,fallback:true,lost:false}),
    (s,k)=>{
        s[k]=!s[k];
        if(s.wide&&!s.anchor)s.lost=true;
    },
    s=>{
        const pop=s.wide&&!s.lost,closed=s.lost&&!s.fallback;
        return {html:row(button('wide',s.wide?'960 DIP':'420 DIP',undefined,closed),button('anchor','Якорь|Anchor',s.anchor,closed),button('fallback','FallbackOnAnchorLoss',s.fallback,s.lost))+
            `<div class="popup-lab">${s.anchor?`<span>${t('Цвет|Color')}</span>`:''}<b class="${pop?'pop':closed?'lost':'sheet'}">${pop?'Popup':closed?'AnchorUnavailable':'BottomSheet'}</b></div>`,
            reason:t(pop?'Кнопка видна и ширина достигла 720 DIP. Форма открыта рядом с якорем.|The button is visible and the width is at least 720 DIP. The form opens next to its anchor.':closed?'Якорь потерян. Вызов завершился без ответа. Сбросьте пример для повторного открытия.|The anchor was lost. This call ended without an answer. Reset to reopen.':s.lost?'После потери якоря форма останется в панели до закрытия, даже если кнопка вернётся. Сбросьте пример для нового показа.|After anchor loss this form stays in a sheet even if the button returns. Reset to open again.':'Применена нижняя панель. При смене представления остаётся тот же контекст формы.|The bottom sheet is used. A presentation change keeps the same form context.'),
            code:`var presentation = new ModalPresentation.AnchoredAdaptive(
    Anchors.Color, 720, ModalPlacement.BottomSheet,
    FallbackOnAnchorLoss: ${s.fallback});`};
    });
scenario('toasts progress',
    'Запустите выгрузку и обновите процент. Закройте тост до завершения и попробуйте обновить его ещё раз.|Start an export and advance progress. Dismiss the toast before it finishes, then try updating it again.',
    ()=>({progress:0,started:false,closed:false,last:''}),
    (s,k)=>{
        s.last=k;
        if(k==='start'){s.started=true;s.closed=false;s.progress=0;}
        if(k==='next'&&!s.closed)s.progress+=25;
        if(k==='dismiss')s.closed=true;
    },
    s=>{
        const done=s.progress===100;
        return {html:(s.started&&!s.closed?demoCard(done?'Готово|Done':`Export · ${s.progress}%`,`<progress max="100" value="${s.progress}"></progress>`):timeline([s.closed?'Dismissed':'ToastKey("export")']))+
            row(button('start',s.started?'Заново|Restart':'Запустить|Start'),button('next','+25%',undefined,!s.started||done),button('dismiss','Закрыть|Dismiss',undefined,!s.started||s.closed)),
            code:!s.started?'var key = new ToastKey("export");':s.last==='start'?'var closed = nav.Toasts.ShowAsync(key, "Export", TimeSpan.FromMinutes(2), ct);':s.last==='dismiss'?'var reason = await closed;':done?'await nav.Toasts.UpdateAsync(key, "Done", TimeSpan.FromSeconds(3));':`bool updated = await nav.Toasts.UpdateAsync(
    key, "Export", progress: ${(s.progress+(s.closed?25:0))/100}, cancellationToken: ct);`,
            reason:t(s.closed?(s.last==='next'?'UpdateAsync вернул false. Для нового показа нужен ShowAsync.|UpdateAsync returned false. Call ShowAsync to show another toast.':'Задача показа завершилась. Ключ свободен.|The display task completed. The key is available.'):
                done?'Новая длительность заменяет остаток. В приложении тост исчезнет через три секунды видимого времени.|The new duration replaces the remaining time. In the app the toast disappears after three visible seconds.':
                'ShowAsync ждёт закрытия. Сохраните задачу и обновляйте тост по ключу, пока идёт выгрузка.|ShowAsync waits for dismissal. Keep the task and update the toast by key while exporting.')};
    });
scenario('position',
    'Выберите угол или передайте свои координаты. Отдельный тост можно расположить независимо от всего стека.|Choose a corner or specify coordinates. You can place one toast independently of the stack.',
    ()=>({corner:'BottomRight',own:false}),
    (s,k)=>{if(k==='own')s.own=!s.own;else s.corner=k;},
    s=>({html:row(...['TopLeft','TopRight','BottomLeft','BottomRight','Point'].map(k=>button(k,k,s.corner===k)))+
      `<div class="position-lab"><b class="${s.corner}">A<br>B</b>${s.own?'<strong>C</strong>':''}</div>`+
      row(button('own','Отдельный тост C|Position C separately',s.own)),
      code:(s.corner==='Point'?'host.ToastStackPosition = new Point(24, 40);':`host.ToastStackPosition = null;\nhost.ToastCorner = ToastCorner.${s.corner};`)+(s.own?'\nawait nav.Toasts.ShowAtAsync(new Point(120, 80), "C", ct);':''),
      reason:t('Для A и B меняется общая точка привязки. Координаты C считаются от верхнего левого угла безопасной области и не зависят от ToastCorner.|A and B share an origin. C is positioned relative to the safe area’s top-left corner, independently of ToastCorner.')}));
choices('scope','Что случится с тостом, когда пользователь закроет страницу документа?|What happens to a toast when the user pops the document page?',
    [['Страница|Page',['Page','Back','OwnerClosed'],`var page = await nav.GetCurrentPageScopeAsync(ct);
page?.Toasts.Notify("Draft saved");`,'Удаление страницы завершает её открытые и ожидающие сообщения. Переключение вкладки сохраняет владельца.|Removing the page ends its active and queued messages. Switching tabs retains the owner.'],
    ['Окно|Window',['Window','Back','TimedOut'],`session.Toasts.Notify("Sync complete");`,'Сессия ещё открыта. Тост останется до окончания срока показа или закрытия окна.|The session is still open. The toast stays until its timeout or window closure.']]);
choices('policy','Стек вмещает один тост. В нём уже виден A. Пришёл запрос с вводом B. Выберите политику.|Only one toast fits. A is visible and B requests input. Choose a policy.',
    [['InteractiveFirst',['B · visible','A · waiting'],'host.ToastStackPolicy = ToastStackPolicies.InteractiveFirst;','B вытеснил A в очередь. Когда B закроется, A продолжит отсчёт оставшегося времени.|B moved A to the queue. When B closes, A resumes with its remaining time.'],
    ['Fifo',['A · visible','B · waiting'],'host.ToastStackPolicy = ToastStackPolicies.Fifo;','A пришёл раньше. B появится, когда освободится место.|A arrived first. B appears when the slot becomes free.'],
    ['Custom',['A · visible','B · DismissedByPolicy'],`host.ToastStackPolicy = ToastStackPolicies.Custom(
    (snapshot, ct) => new ToastStackPlan([],
        snapshot.Items.Select(item => item.Id).ToArray()),
    appliesTo: item => item.Key == new ToastKey("B"));`,'Политика отклоняет B по ключу. A не участвует в расчёте и остаётся видимым.|The custom policy dismisses B by key. A is outside the policy and remains visible.']]);
choices('form-link','Сравните три исхода одной ссылки на форму. Когда можно записать новый адрес?|Compare three outcomes of a link to a form. When can you write the address?',
    [['Сохранить|Save',['Opened','Completed','Value'],'context.Complete(address);','Форма открылась и вернула адрес. Записывайте значение из Completed.|The form opened and returned an address. Save Value from Completed.'],
    ['Отменить|Cancel',['Opened','Closed','Cancelled'],'context.Cancel();','Успешное открытие не подтверждает ввод. Сохраните прежний адрес.|Opening succeeded but no edit was confirmed. Keep the original address.'],
    ['Отказать|Deny',['Intercept','Rejected'],'links.Intercept = (_, _) => ValueTask.FromResult(DeepLinkDecision.Reject);','Перехватчик остановил переход. Форма не создаётся.|The interceptor stopped navigation before form creation.']]);
