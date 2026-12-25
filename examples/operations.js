'use strict';
scenario('policies','Выберите событие и сравните три задачи, которые уже выполнялись на активной странице.|Choose an event and compare three jobs that were running on an active page.',
    ()=>({event:0}),
    (s,k)=>s.event=+k,
    s=>{
        const labels=['Страница видна|Current','Диалог|Dialog','Окно без фокуса|No focus','Фон|Background','Другой раздел|Other section','Страница удалена|Removed'];
        const preview=s.event===0;
        const alive=s.event!==5;
        const task=(label,on)=>demoCard(label,t(on?'Продолжает работу|Still running':'Запрошена отмена|Cancellation requested'));
        return {html:row(...labels.map((v,i)=>button(i,v,s.event===i)))+
            `<div class="demo-windows">${task('Справочник|Directory',alive)}${task('Цены|Prices',s.event<3)}${task('Превью|Preview',preview)}</div>`,
            code:`Lifecycle.Once(LoadDirectoryAsync);
Lifecycle.WhileActive(StreamPricesAsync);
Lifecycle.Add(LifecycleOperation.Create(PreviewAsync)
    .While(s => s.IsActive && s.IsWindowActive && !s.HasModalOverlay));`,
            reason:t(['Все три задачи продолжают работу, пока страница активна и окно в фокусе.|All three tasks keep running while the page is active and the window has focus.',
              'Превью останавливается по дополнительному условию. Цены под диалогом продолжают обновляться.|The custom condition stops preview. Quotes still update beneath the dialog.',
              'Окно остаётся на переднем плане. Только превью проверяет IsWindowActive.|The app is still in the foreground. Only the preview checks IsWindowActive.',
              'Фон выключает IsActive. `Once` у уже начатой загрузки не зависит от фона.|Backgrounding clears IsActive. A running `Once` is independent of foreground state.',
              'Страница уже не текущая, но пока в стеке. Справочник продолжает загружаться.|The page is no longer current, but it is still in the stack. The directory continues loading.',
              'При удалении владельца все незавершённые операции получают сигнал отмены.|On removal all unfinished operations receive cancellation.'][s.event])};
    });
scenario('restarts','Отмените ожидание и посмотрите, продолжится ли запрос. Затем остановите сам запрос или смоделируйте ошибку.|Cancel a wait and see if the request continues. Then stop the request itself or simulate failure.',
    ()=>({phase:'Running',step:'start',count:1,waiting:true}),
    (s,key)=>{
        s.step=key;
        if(key==='wait')s.waiting=false;
        if(key==='fail')s.phase='Failed';
        if(key==='cancel')s.phase='Canceled';
        if(key==='retry'||key==='restart'){s.phase='Running';s.count++;s.waiting=true;}
        if(key==='success')s.phase='Completed';
    },
    s=>{
        const active=s.phase==='Running';
        const [code,msg]={
            start:['await Search.WaitAsync(waitToken);','Поиск уже идёт. Код клиента ждёт его завершения.|Search is running and the caller is awaiting completion.'],
            wait:['waitSource.Cancel();\n// WaitAsync(waitSource.Token) → OperationCanceledException','Отменили токен ожидания. Сам поиск всё ещё выполняется.|The wait token was cancelled. Search is still running.'],
            cancel:['Search.Cancel();','Обработчик завершился по токену. Автозапуск на паузе, пока вы не перезапустите операцию.|The handler honored cancellation. Automatic runs are paused until restart.'],
            fail:['// Search.State == LifecycleOperationState.Failed\nvar error = Search.Error;', 'Сведения о сбое доступны в Error. Если политика разрешает запуск, нажмите Retry.|Error holds the failure details. Choose Retry while the policy allows the operation to run.'],
            retry:['await Search.RetryAsync();','Для неудачной операции запрошена новая попытка.|A new attempt was requested after failure.'],
            restart:['await Search.RestartAsync();','Предыдущая попытка завершилась. Новая использует текущие параметры.|The previous attempt exited. The next one reads current input.'],
            success:['// Search.IsCompleted == true','Операция завершена. Для обновления данных нужен новый запуск.|The operation completed. Restart for fresh data.']
        }[s.step];
        return {html:timeline(['#'+s.count,s.phase,...(active?[s.waiting?'Ожидание|Awaiting':'Без ожидания|No waiter']:[])])+
            row(button('wait','Отменить ожидание|Cancel wait',undefined,!active||!s.waiting),button('cancel','Остановить|Stop',undefined,!active),button('fail','Ошибка|Fail',undefined,!active),
                button('success','Завершить|Complete',undefined,!active),button('retry','Retry',undefined,s.phase!=='Failed'),button('restart','Restart')),code,reason:t(msg)};
    });
scenario('binding','Измените номер и набор меток. Посмотрите, из каких частей адреса получились поля модели.|Change the ID and tags. See how each part maps to a model property.',
    ()=>({order:'42',tags:true,tab:true}),(s,k,v)=>{if(k==='order')s.order=v;else s[k]=!s[k];},
    s=>{
        const id=s.order;
        const ok=/^\d+$/.test(id)&&Number(id)<=2147483647;
        const path=`/orders/${Number(id)}${s.tab?'/payments':''}${s.tags?'?Tag=red&Tag=large':''}#total`;
        return {html:textField('order','Номер заказа, от 0 до 2147483647|Order number, 0 to 2147483647',id)+
          row(button('tab','Вкладка оплаты|Payments tab',s.tab),button('tags','Две метки|Two tags',s.tags))+
          (ok?demoCard('URI',`<code>${esc(path)}</code>`):''),
          code:ok?`var order = new OrderLink(${Number(id)}, ${s.tab?'"payments"':'null'},
    ${s.tags?'["red", "large"]':'null'}, "total");
var uri = nav.Links.CreateUri(AppShellPages.Order, order, "details");`:
             `if (!int.TryParse(${quote(id)}, System.Globalization.NumberStyles.None,
                  System.Globalization.CultureInfo.InvariantCulture, out var number))
{
    ShowInputError();
}`,
          reason:t(ok?'Путь содержит номер и необязательную вкладку. Метки передаются повторяющимся ключом, фрагмент указывает на итог.|The path has an ID and optional tab. Tags use a repeated query key. The fragment points to the total.':
            'Введите целое число от 0 до 2147483647, используя только цифры. Без номера заказа URI создать нельзя.|Enter a whole number from 0 to 2147483647 using digits only. A valid order number is required to build the URI.')};
    });
choices('dispatch','Меняйте условия открытия одной и той же ссылки на документ и сравнивайте результаты.|Change the conditions for opening the same document link and compare the results.',[
    ['Есть доступ|Authorized',['Allow','Completed','Opened'],'nav.Links.Intercept = (match, token) =>\n    ValueTask.FromResult(DeepLinkDecision.Allow);','Навигатор открыл документ.|The navigator opened the document.'],
    ['Нет прав|Forbidden',['Reject','Rejected'],'nav.Links.Intercept = (match, token) =>\n    ValueTask.FromResult(DeepLinkDecision.Reject);','Обработчик документа не вызван. Предложите выбрать доступный документ.|The document handler never ran. Offer an accessible document.'],
    ['Нужен вход|Sign in',['Redirect','/login','Opened'],`nav.Links.Intercept = (match, token) =>
    ValueTask.FromResult(match.Pattern == "/login"
        ? DeepLinkDecision.Allow
        : DeepLinkDecision.Redirect(new Uri("/login", UriKind.Relative)));`,'Открылся зарегистрированный экран входа. Приложение само решает, когда повторить исходный запрос.|The registered sign-in page opened. Your app decides when to retry the original request.'],
    ['Очередь заполнена|Full queue',['Allow','QueueFull','Rejected'],'var result = await nav.Links.OpenDetailedAsync(uri, ct);\n// result.Navigation == NavigationResult.QueueFull','Проверка разрешила доступ, но навигация занята. Отличить перегрузку от отказа помогает поле Navigation.|Access was allowed but the queue was full. Navigation distinguishes overload from a veto.']
]);
