'use strict';

scenario('links route',
    'Введите адрес товара. Попробуйте поменять 42 на abc, затем запретите доступ к товару.|Enter a product link. Replace 42 with abc, then deny access to the product.',
    ()=>({url:'/products/42',allow:true}),
    (s,k,v)=>{if(k==='url')s.url=v;else s.allow=!s.allow;},
    s=>{
        let parts=[];
        let malformed=!s.url.startsWith('/')||/[\s\\?#]/.test(s.url);
        try{
            parts=s.url.slice(1).split('/').map(decodeURIComponent);
            malformed||=parts.some((x,i)=>/[\/\\\x00-\x1f]|%[0-9a-f]{2}/i.test(x)||x==='.'||x==='..'||!x.trim()&&i<parts.length-1);
        }catch{
            malformed=true;
        }
        const found=parts.length===2&&parts[0]==='products'&&parts[1];
        const valid=!malformed&&found&&/^[+-]?\d+$/.test(parts[1])&&+parts[1]>=-2147483648&&+parts[1]<=2147483647;
        const route=valid?(s.allow?'Opened':'Rejected'):(malformed||found?'InvalidParameters':'NotFound');
        return {html:textField('url','Путь без query и фрагмента|Path without query or fragment',s.url)+row(button('access',s.allow?'Доступ разрешён|Access allowed':'Доступ запрещён|Access denied',s.allow))+timeline(['URI',valid?'id = '+Number(parts[1]):'/{id:int}',route]),
            code:`links.MapRoute<int>("/products/{id:int}", OpenProductAsync);
links.Intercept = (match, ct) =>
    ValueTask.FromResult(DeepLinkDecision.${s.allow?'Allow':'Reject'});
var uri = new Uri(${quote(s.url)}, UriKind.Relative);
var result = await links.OpenDetailedAsync(uri, ct);`,
            reason:!valid?t('Для этого маршрута нужен путь /products/ и целое число в диапазоне Int32. До проверки прав дело не дошло.|This route needs /products/ and an Int32 value. The access check never runs.'):
                s.allow?t('После разбора числа и проверки доступа вызывается OpenProductAsync. Здесь обработчик успешно открыл страницу.|The router parsed an integer, checked access and called OpenProductAsync. The handler in this example succeeded.'):
                    t('Число распознано, но Intercept отклонил запрос. Обработчик страницы не запускается.|The integer parsed, but Intercept rejected the request. The page handler does not run.')};
    });
scenario('state restore',
    'Сохраните текст, измените его, затем восстановите снимок. Попробуйте открыть тот же снимок с другой версией страницы.|Capture the text, edit it and restore the snapshot. Then change the page version and try again.',
    ()=>({text:'Plan A',saved:null,version:1,step:'edit'}),
    (s,k,v)=>{
        s.step=k;
        if(k==='edit')s.text=v;
        if(k==='save')s.saved={draft:s.text,version:s.version};
        if(k==='version')s.version=3-s.version;
        if(k==='restore'&&s.saved.version===s.version)s.text=s.saved.draft;
    },
    s=>{
        const invalid=s.saved&&s.saved.version!==s.version;
        const save=s.step==='save', restore=s.step==='restore';
        return {html:textField('edit','Текст заметки|Note text',s.text)+row(button('save','Сохранить|Capture'),button('restore','Восстановить|Restore',undefined,!s.saved),button('version','RestoreVersion = '+s.version))+
                `<div class="lab-history">${t('В снимке|Snapshot')} · ${s.saved?esc(JSON.stringify(s.saved)):'—'}</div>`,
            code:save?'var snapshot = await session.CaptureAsync(codec, ct);':
                restore?`var result = await freshSession.RestoreAsync(snapshot, codec, ct);
if (result.VersionMismatch)
{
    ShowMigrationOptions(result.FailedKey);
}`:s.step==='version'?`[AppShellPage<NoteViewModel>(RestoreKey = "notes.detail", RestoreVersion = ${s.version})]`:`Draft = ${quote(s.text)};`,
            reason:restore?(invalid?t('Ключ найден, версия отличается. RestoreAsync вернул UnknownPage с VersionMismatch. Старый снимок остался доступен для миграции.|The key exists but its version differs. RestoreAsync returned UnknownPage with VersionMismatch. The original snapshot remains available for migration.'):
                t('Новая ViewModel получила сохранённый текст через Restore. Несохранённые изменения в снимок не попали.|The fresh ViewModel received the saved text through Restore. Later edits were not in the snapshot.')):
                save?t('Capture копирует состояние. После редактирования снимок не изменится. В этой демонстрации он хранится только до ухода со страницы.|Capture copies the state. Editing does not change this snapshot. The demo holds it only until you leave the page.'):
                t('Восстановление сверяет постоянный ключ и версию до начала перехода. В реальном приложении используйте новую сессию.|Restore checks the stable key and version before navigation. In your app, use a fresh session.')};
    });
scenario('lifecycle',
    'Выберите политику, затем откройте другую страницу или сверните приложение. Когда отменится текущая загрузка?|Choose a policy, then navigate away or background the app. When will the current load be cancelled?',
    ()=>({mode:'WhileActive',event:'current'}),
    (s,k)=>{if(k.startsWith('W')||k==='Once')s.mode=k;else s.event=k;},
    s=>{
        const running=s.event!=='removed'&&(s.mode==='Once'||s.event==='current'||s.event==='modal'||
            (s.event==='background'&&s.mode==='WhileCurrent'));
        return {html:row(...['Once','WhileActive','WhileCurrent'].map(k=>button(k,k,s.mode===k)))+
            row(...['Открыта|Current','Диалог|Dialog','Уход|Navigate away','Фон|Background','Удаление|Remove'].map((l,i)=>{const k=['current','modal','away','background','removed'][i];return button(k,l,s.event===k);}))+
            timeline([s.mode,running?'Running':'Canceling','CancellationToken = '+!running]),
            code:`var load = LifecycleOperation.${s.mode}(LoadAsync);\nLifecycle.Add(load);`,
            reason:s.event==='removed'?t('Удаление завершает все политики. Операция получает отмену и должна выйти, прежде чем освободятся зависимости.|Removal ends every policy. The operation must honor cancellation before its dependencies are released.'):
            s.event==='modal'?t('Диалог не меняет текущую страницу. Для остановки под диалогом задайте `.While(s => s.IsActive && !s.HasModalOverlay)`.|A dialog leaves the page current. Use `.While(s => s.IsActive && !s.HasModalOverlay)` to pause underneath it.'):
            running?t('Начатая операция продолжает работу. Здесь каждый вариант начинается с открытой страницы и ещё не завершившегося запроса.|The running operation continues. Each case starts with the page open and a request still running.'):
            t('Условие больше не выполнено. AppShell сигнализирует отмену. Вызовите API загрузки с переданным токеном.|The policy no longer holds. AppShell signals cancellation. Pass the supplied token to your loader.')};
    });
scenario('debounce','Введите слово в несколько приёмов. Сделайте паузу на 300 мс и посмотрите, какой запрос ушёл в поиск.|Type a word in several bursts. Pause for 300 ms and see which query reaches the search service.',
    ()=>({query:'',sent:null,count:0,waiting:false}),
    (s,k,v)=>{
        if(k==='send'){s.sent=s.query;s.count++;s.waiting=false;return;}
        s.query=v;s.waiting=true;
    },
    s=>({html:textField('query','Поиск рейса|Flight search',s.query)+`<div class="lab-history">${s.waiting?t('Ждём паузу…|Waiting…'):t('Последний запрос|Last query')} · ${s.sent===null?'—':esc(quote(s.sent))} · ${s.count}</div>`,
        delay:s.waiting?300:0,code:`Search = LifecycleOperation.WhileCurrent(SearchAsync)
    .RestartOn(this, nameof(Query))
    .Debounce(TimeSpan.FromMilliseconds(300));
Lifecycle.Add(Search);\n\nQuery = ${quote(s.query)};`,
        reason:t('Каждое изменение Query заново отсчитывает паузу. В примере первый запуск уже завершился. Счётчик учитывает только запросы после ввода.|Each Query change resets the delay. The initial run has already finished here. The counter tracks only searches after your edits.')}));
scenario('results',
    'Выберите сотрудника. Сравните подтверждение, отмену кнопкой и возврат через Back.|Choose a person. Compare confirmation, explicit cancellation and Back.',
    ()=>({person:'Olivia',committed:'Olivia',result:''}),
    (s,k)=>{
        if(k==='open'){s.result='';s.person=s.committed;}
        else if(k==='ok'){s.committed=s.person;s.result='Completed';}
        else if(k==='back'||k==='cancel')s.result=k==='back'?'Dismissed':'Cancelled';
        else s.person=k;
    },
    s=>{
        const success=s.result==='Completed';
        return {html:`<div class="lab-history">${t('В проекте|Project owner')} · ${s.committed}</div>`+
            (s.result?demoCard(success?'Completed':`Closed · ${s.result}`,row(button('open','Выбрать снова|Choose again'))):
                demoCard('Назначить ответственного|Assign owner',row(...['Olivia','Kai','Amir'].map(k=>button(k,k,s.person===k)))+row(button('ok','Применить|Apply'),button('cancel','Отмена|Cancel'),button('back','Back')))),
            code:success?`await context.CompleteAsync("${s.person}");`:
            s.result==='Dismissed'?'await nav.GoBackAsync(ct);':s.result?'await context.CancelAsync();':
            'var result = await nav.PushForResultAsync(\n    AppShellPages.Picker, teamId, ct);',
            reason:s.result?(success?t('Родитель получил Completed и записал Value. Следующий выбор начнётся с нового имени.|The caller received Completed and committed Value. Next time it will start from the new name.'):
                t('Родитель получил Closed. Причина показывает, как закрыли экран. Значение в проекте осталось прежним.|The caller received Closed. Its reason tells how the picker closed. The project still has the previous name.')):
                t('Выбор пока локален для страницы. Вызывающая команда ждёт результат, поэтому имя в проекте ещё не поменялось.|The choice is local to the page. The caller is awaiting a result, so the project has not changed yet.')};
    });
scenario('windows reports',
    'Откройте второе окно и создайте в нём отчёт. Закройте окно и проверьте историю первого.|Open another window, view its report, then close it and check the first window’s history.',
    ()=>({other:false,detail:false,step:'start'}),
    (s,k)=>{s.step=k;s.other=k!=='close';s.detail=k==='push';},
    s=>({html:`<div class="demo-windows">${demoCard('MainWindow',timeline(['Home','Note 42']))}${s.other?demoCard('ReportsWindow',timeline(s.detail?['Reports','Q2']:['Reports'])):''}</div>`+
        row(...(s.other?[button('push','Открыть отчёт|Open report',undefined,s.detail),button('close','Закрыть окно|Close window')]:[button('open','Новое окно|New window',undefined,false,'windows')])),
        code:{start:'services.AddAppShell(shell => shell.ForWindow<ReportsWindow>(\n    w => w.MaxPendingNavigations = 10));',open:'var reports = await provider.OpenShellWindowAsync<ReportsWindow>();',push:'await reportNav.PushAsync(new ShellPageRequest("Q2"), ct);',close:'await reports.WhenShellWindowClosedAsync();'}[s.step],
        reason:t(s.other?'У ReportsWindow собственный навигатор. Переходы этого окна не меняют историю MainWindow.|ReportsWindow has its own navigator. Its transitions do not modify MainWindow history.':
            s.step==='close'?'Область отчётов освобождена. Первое окно осталось на Note 42.|The report scope is disposed. The first window remains on Note 42.':'В первом окне уже открыта заметка. Для следующего окна подготовлен отдельный лимит очереди.|A note is open in the first window. The next window has a separate queue limit.')}));

choices('di service',
    'Сравните, когда освободится сервис, если получить его в конструкторе страницы, формы или окна.|Compare when a service is disposed if a page, a form or a window requests it.',
    [
        ['Страница|Page',['OrderPage','Back','DisposeAsync'],`services.AddScoped<IOrderStore, OrderStore>();
services.AddAppShell();
await nav.PushAsync<OrderPage>(ct);`,'Страница получила зависимость из своей области. После удаления страницы AppShell освободит область. Повторное открытие получит новый экземпляр.|The page resolves its dependency from a page scope. Removal releases the scope. A fresh opening gets a new instance.'],
        ['Группа|Group',['Step 1','Step 2','Last page removed','DisposeAsync'],`services.AddAppShell(b => b.AddGroupState<Cart>());
var options = new PageOptions { Group = new ShellPageGroup() };
await nav.PushViewModelAsync<CartViewModel>(options, ct);
await nav.PushViewModelAsync<ReviewViewModel>(options, ct);`,'Обе ViewModel получают ShellGroupState<Cart> и читают один Value. Снятие второго шага не уничтожит корзину, пока первый остаётся в стеке.|Both ViewModels read the same ShellGroupState<Cart>.Value. Popping the second step keeps the cart alive while the first is on the stack.'],
        ['Форма|Form',['ShowAsync','Complete','View detached','DisposeAsync'],`services.AddScoped<IDirectory, DirectoryService>();
services.AddAppShell();
var answer = await nav.Dialogs.ShowAsync(
    AppShellOverlays.People, teamId, ct);`,'В сгенерированной форме можно запросить IDirectory. Её scope освободится после отсоединения представления. Владелец окна продолжает работу.|The generated form can request IDirectory. Its scope ends after the view detaches. The owning window stays alive.'],
        ['Окно|Window',['OpenShellWindowAsync','Closed','DisposeAsync'],`var window = await provider.OpenShellWindowAsync<ReportsWindow>();
await window.WhenShellWindowClosedAsync();`,'Сервисы, разрешённые в области окна, живут до закрытия. Отмена закрытия оставляет область активной.|Services resolved in the window scope live until closure. Vetoing closure keeps the scope alive.']
    ]);
choices('generator view',
    'Выберите, с чем вы начинаете переход. От этого зависит, кто создаёт ViewModel и как находится View.|Choose the starting point for navigation. It determines who creates the ViewModel and how the view is found.',
    [
        ['Типизированный вход|Typed input',['42','PageContext<int>','ProductViewModel','ProductPage'],`await nav.PushAsync(AppShellPages.Product, 42, ct);`,'Конструктор ProductViewModel принимает PageContext<int>. Генератор узнаёт тип по нему. Если передать строку вместо 42, вызов не скомпилируется.|ProductViewModel takes PageContext<int>. The generator infers the type from that constructor. Passing a string instead of 42 fails at compile time.'],
        ['Готовая ViewModel|Existing ViewModel',['ReceiptViewModel','AppShellViews','ReceiptView'],`await nav.PushViewModelAsync(receipt, ct);`,'Без DI подключите AppShellViews в DataTemplates. По точному типу объекта шаблон создаёт ReceiptView. За срок жизни ViewModel отвечает вызывающий код.|Without DI, install AppShellViews in DataTemplates. The template creates ReceiptView from the exact object type. The caller owns the ViewModel.'],
        ['Тип страницы|Page type',['SettingsPage','DI','SettingsViewModel'],`await nav.PushAsync<SettingsPage>(ct);`,'Контейнер создаёт страницу по зарегистрированному типу и заполняет её конструктор. Для страницы с обязательным входом выберите типизированный адрес.|DI resolves the registered page and its constructor arguments. For required input use a typed target instead.']
    ]);
choices('aot aot-check',
    'Выберите симптом, чтобы посмотреть, на каком этапе его искать. Команды запускаются в терминале проекта.|Pick a symptom to see which step to inspect. Run the commands in your project terminal.',
    [
        ['Нет AppShellPages|No AppShellPages',['NuGet','Analyzer','AppShellPages.g.cs'],`dotnet build -c Release -p:EmitCompilerGeneratedFiles=true`,'Проверьте, что пакет подключён к проекту с атрибутами и сборка видит анализатор. Ищите файлы в obj и адреса в RootNamespace этого проекта.|Check the package reference in the project containing the attributes and verify analyzer inclusion. Inspect obj and the project root namespace.'],
        ['Предупреждения IL|IL warnings',['Publish','IL2026 / IL3050','Call site'],`dotnet publish -c Release -r win-x64 -p:PublishAot=true`,'Проверьте указанную цепочку вызовов. Для сериализации добавьте метаданные используемых типов. Успех обычной сборки не гарантирует запуск после trimming.|Follow the reported call chain. Provide metadata for serialized types. A regular build does not verify behavior after trimming.'],
        ['Проверка запуска|Startup checks',['SampleApp','--verify','--verify-shutdown'],`.\\AppShell.Avalonia.SampleApp.exe --verify
.\\AppShell.Avalonia.SampleApp.exe --verify-shutdown`,'Эти два ключа реализованы в SampleApp. Первый проверяет переходы и формы, второй ждёт завершения очистки окна. Успешный код выхода — 0.|Only SampleApp implements these two flags. The first checks navigation and forms. The second waits for window cleanup. Both should exit with code 0.']
    ]);
