'use strict';

const courseSources = {
    plain:{di:false,toolkit:false,label:'C#'},
    di:{di:true,toolkit:false,label:'Microsoft DI'},
    toolkit:{di:false,toolkit:true,label:'CommunityToolkit.Mvvm'},
    combined:{di:true,toolkit:true,label:'DI + CommunityToolkit.Mvvm'}
};

function courseDownloads(){
    return `<div class="book-downloads">${Object.entries(courseSources).map(([id,variant])=>
        `<button data-course-zip="${id}" type="button">${esc(variant.label)} <span>ZIP ↓</span></button>`).join('')}</div>`;
}

function courseContents(current){
    return course.groups.map(([heading,ids])=>{
        const entries=ids.map(id=>{
            const chapter=course.chapters.find(c=>c.id===id);
            return go('course/'+id,esc(t(chapter.title)),id===current?'selected':'');
        }).join('');
        return '<div class="group"><b>'+t(heading)+'</b>'+entries+'</div>';
    }).join('');
}

function coursePage(current,body,outline){
    const links=outline.map(([id,text])=>go('course/'+(current||'overview')+'/'+id,esc(text))).join('');
    return `<div class="wrap reading pocket-book">
        <aside class="side"><button class="sideBtn" aria-expanded="false">${icon('menu',17)}${T('Содержание','Contents')}${icon('down',16)}</button>
          <div class="slinks">${go('course',T('Обзор курса','Course overview'),'all')}${courseContents(current)}</div></aside>
        <article>
          <div class="crumb">${current?go('course',T('Обзор курса','Course overview')):'AppShell.Avalonia'}<span>/</span>${T('Курс','Course')}</div>
          <details class="mobile-outline"><summary>${T('На этой странице','On this page')}</summary>${links}</details>
          ${body}
        </article>
        <aside class="toc"><b>${T('На этой странице','On this page')}</b>${links}<button data-link>${T('Скопировать ссылку','Copy page link')}</button></aside>
    </div>`;
}

function courseHome(){
    const routes=[
        ['shell','Открыть журнал из сводки|Open Journal from Home','SelectSectionAsync'],
        ['resize','Перенести нижнюю панель вбок|Move the bar to the side','NavigationLayouts'],
        ['receipt','Показать детали операции|Show a transaction receipt','PushAsync'],
        ['result','Получить сумму из редактора|Get an amount back from an editor','PushForResultAsync'],
        ['guard','Защитить несохранённый ввод|Protect unsaved input','CanLeaveCommand'],
        ['reader','Сменить чек в соседней области|Switch the receipt in another pane','ReplaceStackAsync'],
        ['stack','Вернуться к конкретному чеку|Return to a specific receipt','PopToAsync'],
        ['sheet','Открыть панель изменения лимита|Open a bottom sheet to edit the spending limit','BottomSheets.ShowAsync'],
        ['windows','Открыть второе окно|Open a second window','OpenShellWindowAsync']
    ];
    const outcomes=[
        ['resize','Адаптивное меню|Adaptive menus','Настроите нижнее меню на телефоне и боковую панель на компьютере. При изменении ширины окна открытая страница останется на месте.|Set up a bottom bar on a phone and a sidebar on desktop. Keep the current page open as the window changes size.'],
        ['stack','История переходов|Navigation history','Настроите отдельную историю для каждого раздела. Разберётесь, куда ведёт кнопка «Назад» и как запросить подтверждение, если на странице остались несохранённые изменения.|Give each section its own history and make Back return to the right page while protecting unsaved changes.','guard','Кнопка «Назад»|Back and leave guards'],
        ['result','Обмен данными между страницами|Passing data between pages','Откроете редактор из ViewModel, передадите ему данные и отличите подтверждённый результат от отмены.|Open an editor from a ViewModel, pass it data and distinguish a confirmed result from a cancellation.'],
        ['reader','Список и детали|List and detail','Покажете карточку рядом со списком на широком экране и разберётесь, как заменить её без лишних шагов в истории.|Show details beside a list on a wide screen and replace them without adding extra steps to the history.'],
        ['sheet','BottomSheet','Выберете, когда открыть нижнюю панель, привязать Popup к кнопке или показать уведомление.|Decide when to use a bottom sheet, anchor a popup to a button or show a toast.','popup','Popup и уведомления|Popups and toasts'],
        ['links','Deep Links','Откроете нужную страницу по URI и научитесь восстанавливать её после перезапуска приложения.|Navigate directly to a page by URI and learn how to restore it after the app restarts.','bookmark','Восстановление состояния|State restoration'],
        ['windows','Несколько окон|Multiple windows','Выделите каждому окну свою сессию и подпишетесь на события навигации конкретного окна.|Give each window its own session and subscribe to navigation events for that window.']
    ];
    const outline=[
        ['outcomes',T('Чему вы научитесь','What you’ll learn')],
        ['project',T('Учебный проект','Example project')],
        ['routes',T('Выбор API','Choosing an API')],
        ['sources',T('Исходники','Source code')],
        ['run',T('Запуск','Run the app')]
    ];
    const body=`<h1>${t(course.title)}</h1>
        <p class="lead">${T('Этот курс поможет вам спроектировать навигацию в приложении для Windows и Android. Вы разберётесь, когда переключать раздел, когда открывать новую страницу и как вернуть пользователя туда, где он остановился.','This course teaches you how to design navigation for a Windows and Android app. Learn when to switch sections, when to open a new page and how to bring people back to where they left off.')}</p>
        <p>${T('Для старта достаточно знать основы C# и XAML. Начните с главы ','You only need basic C# and XAML. Start with ')}${go('course/shell',T('«Разделы, страницы и меню»','Sections, pages and menus'),'text-link')}${T('. Главы про Microsoft DI и CommunityToolkit.Mvvm можно пропустить, если вы не используете эти библиотеки.','. You can skip the Microsoft DI and CommunityToolkit.Mvvm chapters if you don’t use those libraries.')}</p>
        <section id="outcomes"><h2>${outline[0][1]}</h2>
          <ul class="course-outcomes">${outcomes.map(([id,label,description,related,relatedLabel])=>
              `<li>${go('course/'+id,t(label),'text-link')}${related?' · '+go('course/'+related,t(relatedLabel),'text-link'):''}<span>${t(description)}</span></li>`).join('')}</ul>
        </section>
        <section id="project"><h2>${outline[1][1]}</h2>
          <p>${T('В примерах курса мы используем PocketLedger — приложение для учёта личных расходов. Один и тот же чек можно открыть из журнала, из сводки или по ссылке. От этого зависит, куда вернёт кнопка «Назад».','Every chapter uses PocketLedger, a personal expense tracker. You can open the same receipt from the journal, the summary or a link. Where you start determines which pages appear in the history and where Back takes you.')}</p>
          <figure class="book-cover"><img src="assets/course/home2.png" alt="PocketLedger · Windows"><img src="assets/course/android-home.png" alt="PocketLedger · Android"></figure>
          <p>${T('В каждой главе указаны файлы и строки готового проекта. Чтобы найти конкретный вызов, выберите задачу в таблице.','Each chapter points to files and line numbers in the full project. To find a specific API call, choose a task in the table.')}</p>
        </section>
        <section id="routes"><h2>${outline[2][1]}</h2>
          <div class="table-wrap"><table><thead><tr><th>${T('Задача','Goal')}</th><th>AppShell</th></tr></thead><tbody>${routes.map(([id,label,api])=>'<tr><td>'+go('course/'+id,t(label),'text-link')+'</td><td><code>'+api+'</code></td></tr>').join('')}</tbody></table></div></section>
        <section id="sources"><h2>${outline[3][1]}</h2>
          <p>${T('Во всех архивах одна и та же программа для обеих платформ. В базовом варианте C# объекты создаются вручную, а команды привязываются к методам ViewModel средствами Avalonia.','Each archive contains the same app for both platforms. In the base C# version, you create dependencies by hand and use Avalonia to bind commands to ViewModel methods.')}</p>
          ${courseDownloads()}
          <p>${go('course/di','Microsoft DI','text-link')} ${T('управляет созданием и освобождением объектов.','manages object creation and disposal.')} ${go('course/toolkit','CommunityToolkit.Mvvm','text-link')} ${T('генерирует свойства и команды. Пакеты можно использовать независимо.','generates properties and commands. The packages are independent.')}</p>
        </section>
        <section id="run"><h2>${outline[4][1]}</h2>
          <p>${T('Откройте PocketLedger.slnx в папке архива. Нужен .NET 11 SDK. Если пакет Dushegubka.AppShell.Avalonia 1.0.0 недоступен в вашем источнике NuGet, положите актуальный .nupkg в папку packages рядом с решением. Первая команда создаёт отдельный кеш, чтобы не подхватить старую сборку с тем же номером.','Open PocketLedger.slnx from the archive using the .NET 11 SDK. If Dushegubka.AppShell.Avalonia 1.0.0 is unavailable on your feed, place the current .nupkg in a packages folder beside the solution. The first command isolates the package cache from older builds with the same version.')}</p>
          ${block('$env:NUGET_PACKAGES = Join-Path $PWD ".packages"\ndotnet run --project PocketLedger.Desktop','PowerShell · Windows')}
          <p>${T('Для Android нужны workload android и Android SDK. Подключите одно устройство или эмулятор с Android 14 и выше. Команды выполняются из папки с решением.','Android needs the android workload and Android SDK. Connect a single device or emulator running Android 14 or later. Run from the solution directory.')}</p>
          ${block('adb devices\ndotnet build PocketLedger.Android -t:Run -f net11.0-android','Terminal · Android')}
          <p>${T('Все версии на одном устройстве используют одну локальную книгу. Пример хранит вымышленные данные без шифрования и синхронизации с банком.','All variants on a device share a local ledger. This sample stores fictional data without encryption or bank synchronization.')}</p>
        </section>
        <div class="also">${go('course/shell',T('Разделы, страницы и меню →','Sections, pages and menus →'))}</div>`;
    return coursePage('',body,outline);
}

function courseExample(part,variants){
    if(part.table)return table(part.table[0],part.table.slice(1));
    if(part.place)return placedCode(part.code,part.place);
    const option=courseSources[part.variant];
    const files=variants[part.variant]??=courseProject(15,option);
    const lines=files[part.file].split('\n').slice(part.from-1,part.to);
    const indent=Math.min(...lines.filter(line=>line.trim()).map(line=>line.search(/\S/)));
    const source=lines.map(line=>line.slice(indent)).join('\n');
    return placedCode(source,part.file+' · '+part.from+'–'+part.to+' · '+option.label);
}

function courseArticle(chapter){
    const versions={};
    const sections=chapter.sections.map(([title,body,...examples],i)=>[
        'part-'+i,t(title),paragraphs(body)+examples.map(p=>courseExample(p,versions)).join('')
    ]);
    const shot=chapter.image;
    const platform=shot?.startsWith('android-')?'Android':'Windows';
    const image=shot?`<figure class="book-figure ${platform==='Android'?'phone':''}">
        <a target="_blank" rel="noopener" href="assets/course/${shot}.png"><img src="assets/course/${shot}.png" alt="${esc(t(chapter.title))}"></a>
        <figcaption>PocketLedger · ${platform}</figcaption></figure>`:'';
    const links=chapter.guides.map(id=>go('docs/'+id,esc(t(guides.find(x=>x.id===id).title))))
        .concat(chapter.examples.map(id=>go('handbook/'+id,'Handbook · '+esc(t(recipes.find(x=>x.id===id).title)))));
    const list=course.chapters;
    const index=list.indexOf(chapter);
    const neighbor=(item,label)=>go(item?'course/'+item.id:'course','<small>'+label+'</small>'+esc(item?t(item.title):T('Обзор курса','Course overview')));
    const body=`<h1>${esc(t(chapter.title))}</h1>
        <p class="lead">${rich(chapter.story)}</p>${courseDiagram(chapter.id)}${image}
        ${sections.map(([key,title,html])=>`<section id="${key}"><h2>${esc(title)}</h2>${html}</section>`).join('')}
        <section id="sources"><h2>${T('Исходники','Source code')}</h2>${courseDownloads()}</section>
        <div class="also">${links.join('')}</div>
        <nav class="chapter-nav">${neighbor(list[index-1],T('Назад','Previous'))}${neighbor(list[index+1],T('Далее','Next'))}</nav>`;
    return coursePage(chapter.id,body,[...sections,['sources',T('Исходники','Source code')]]);
}
