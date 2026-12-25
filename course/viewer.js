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
        ['shell','Переключить раздел и сохранить его историю|Switch sections and keep their history','SelectSectionAsync'],
        ['context','Получить навигатор текущего окна|Get the window navigator','AppShellSession.Navigation'],
        ['receipt','Открыть страницу по выбранной записи|Open details for a selected item','PushAsync'],
        ['stack','Вернуться к конкретному экземпляру страницы|Return to a specific page instance','PopToAsync'],
        ['result','Получить новую операцию из редактора|Get a new entry from the editor','PushForResultAsync'],
        ['guard','Подтвердить выход с несохранёнными изменениями|Confirm leaving with unsaved edits','CanLeaveCommand'],
        ['reader','Заменить историю вложенной области|Replace a nested region’s history','ReplaceStackAsync'],
        ['resize','Переместить меню при изменении ширины|Move the menu when width changes','NavigationLayouts'],
        ['finish','Изменить вид меню для одной раскладки|Customize one menu layout','MenuTemplate'],
        ['sheet','Получить число из нижней панели|Return a number from a bottom sheet','BottomSheets.ShowAsync'],
        ['popup','Открыть выбор у кнопки|Show choices next to a button','Popups.ShowAsync'],
        ['search','Выполнять поиск, пока страница активна|Search while the page is current','LifecycleOperation.WhileCurrent'],
        ['links','Открыть страницу по URI в другом разделе|Open a page in another section by URI','Links.OpenDetailedAsync'],
        ['bookmark','Восстановить страницы после перезапуска|Restore pages on restart','CaptureAsync / RestoreAsync'],
        ['windows','Отслеживать переходы в отдельном окне|Observe navigation in a specific window','NavigationEvents']
    ];
    const outline=[
        ['outcomes',T('Чему вы научитесь','What you’ll learn')],
        ['project',T('Учебный проект','Example project')],
        ['routes',T('Выбор API','Choosing an API')],
        ['sources',T('Варианты проекта','Project variants')],
        ['run',T('Запуск','Run the app')]
    ];
    const chapterLink=id=>go('course/'+id,esc(t(course.chapters.find(ch=>ch.id===id).title)),'text-link');
    const body=`<h1>${t(course.title)}</h1>
        <p class="lead">${T('Курс для разработчиков, которые знакомы с C# и XAML и хотят организовать навигацию в приложении для Windows и Android. Вы научитесь выбирать стек для перехода, передавать данные между страницами и управлять возвратом.','This course is for developers familiar with C# and XAML who are building navigation for Windows and Android. You’ll learn which stack a page belongs to, how to pass data between pages and how to control Back.')}</p>
        <section id="outcomes"><h2>${outline[0][1]}</h2>
          <p>${T('В первых трёх главах вы разберёте один переход целиком. Сначала объявите разделы в XAML, затем получите навигатор окна во ViewModel и откроете страницу из списка. Проследите, что останется в истории после переключения разделов и куда приведёт Back.','The first three chapters follow one complete navigation flow. Declare sections in XAML, obtain the window navigator in a ViewModel and open a detail page from a list. See what stays in each stack when you switch sections and where Back takes you.')}</p>
          <p>${T('Дальше вы научитесь возвращать результат из редактора, защищать несохранённые данные и вести отдельную историю внутри страницы. Затем настроите меню для разной ширины окна, формы, Deep Links и восстановление страниц.','Next, return a result from an editor, guard unsaved changes and manage a separate stack inside a page. Later chapters cover responsive menus, overlays, Deep Links and restoring pages.')}</p>
          <p>${T('Начните с главы «','Start with “')}${chapterLink('shell')}${T('». Основной путь использует обычный C#. В конце — две независимые главы для проектов с Microsoft DI и CommunityToolkit.Mvvm.','”. The main path uses plain C#. The last two chapters cover Microsoft DI and CommunityToolkit.Mvvm independently.')}</p>
        </section>
        <section id="project"><h2>${outline[1][1]}</h2>
          <p>${T('PocketLedger — готовый проект, на котором показаны все переходы. Один и тот же чек можно открыть из сводки, из журнала или по ссылке. Вы увидите, почему в каждом случае Back может вести на другую страницу.','PocketLedger is the complete sample used throughout the course. The same receipt opens from a dashboard, a journal or a link. You’ll see why Back can lead to a different page in each case.')}</p>
          <figure class="book-cover"><img src="assets/course/home2.png" alt="PocketLedger · Windows"><img src="assets/course/android-home.png" alt="PocketLedger · Android"></figure>
          <p>${T('Чтобы повторить примеры, скачайте один архив. У выдержек из архива указаны вариант проекта, файл и строки. Сокращённая разметка и альтернативы для вашего приложения подписаны отдельно.','Download one archive to follow along. Excerpts from the archive include the variant, file and line numbers. Simplified markup and alternatives for your app are labeled separately.')}</p>
          <div class="book-start"><button type="button" class="button primary" data-course-zip="plain">${T('Скачать проект на C#','Download C# project')} · ZIP</button>
          ${go('course/overview/run',T('Как запустить','Run instructions'),'text-link')}
          ${go('course/overview/sources',T('Другие варианты','Other variants'),'text-link')}</div>
        </section>
        <section id="routes"><h2>${outline[2][1]}</h2>
          <div class="table-wrap"><table><thead><tr><th>${T('Задача','Goal')}</th><th>AppShell</th></tr></thead><tbody>${routes.map(([id,label,api])=>'<tr><td>'+go('course/'+id,t(label),'text-link')+'</td><td><code>'+api+'</code></td></tr>').join('')}</tbody></table></div></section>
        <section id="sources"><h2>${outline[3][1]}</h2>
          <p>${T('Во всех четырёх вариантах одинаковые экраны и переходы. В варианте C# приложение само создаёт зависимости, а кнопки привязаны к публичным методам.','All four variants use the same screens and navigation. In the C# variant the app creates dependencies directly and buttons bind to public methods.')}</p>
          <p>${chapterLink('di')}${T(' — создание и освобождение зависимостей каждого окна.',' covers window-scoped dependencies and disposal.')} ${chapterLink('toolkit')}${T(' — генерация команд и наблюдаемых свойств. Если нужны обе возможности, выберите DI + CommunityToolkit.Mvvm.',' covers generated commands and observable properties. Choose DI + CommunityToolkit.Mvvm to use both.')}</p>
          ${courseDownloads()}
        </section>
        <section id="run"><h2>${outline[4][1]}</h2>
          <p>${T('Установите .NET 11 SDK и распакуйте ZIP. Откройте терминал в папке с PocketLedger.slnx. При первом запуске .NET загрузит зависимости из NuGet.org, включая Dushegubka.AppShell.Avalonia 1.0.0.','Install the .NET 11 SDK and extract the ZIP. Open a terminal in the folder containing PocketLedger.slnx. On first run, .NET restores dependencies from NuGet.org, including Dushegubka.AppShell.Avalonia 1.0.0.')}</p>
          ${block('dotnet run --project PocketLedger.Desktop','PowerShell · Windows')}
          <p>${T('Для Android нужны Android SDK, JDK и рабочая нагрузка android. Выполните первую команду один раз, если она ещё не установлена. Подключите одно устройство или эмулятор с Android 14 или новее. В выводе adb devices его статус должен быть device.','Android requires the Android SDK, JDK and android workload. Run the first command once if the workload is missing. Connect one device or emulator running Android 14 or later. Its status in adb devices should be device.')}</p>
          ${block('dotnet workload install android\nadb devices\ndotnet build PocketLedger.Android -t:Run -f net11.0-android','Terminal · Android')}
          <p>${T('Откройте Home → Open journal → Groceries. Если приложение сразу показало другой экран, проверьте сохранённую закладку. Варианты проекта используют общие файлы на одном устройстве. Закройте предыдущий экземпляр перед сменой варианта. Используйте только тестовые данные. Пример хранит их без шифрования.','Open Home → Open journal → Groceries. If the app starts on a different screen, check for a saved bookmark. Variants on the same device share files. Close the previous instance before switching variants. Use sample data only. The files are unencrypted.')} ${go('course/bookmark/part-3',T('Как вернуться к исходному состоянию','Restoring the original sample data'),'text-link')}</p>
        </section>
        <div class="also">${chapterLink('shell')}</div>`;
    return coursePage('',body,outline);
}

function courseFigure(shot,label){
    const platform=shot.startsWith('android-')?'Android':'Windows';
    const src='assets/course/'+shot+'.png';
    const action=T('Открыть снимок в новой вкладке','Open screenshot in a new tab');
    return `<figure class="book-figure ${platform==='Android'?'phone':''}">
        <a target="_blank" rel="noopener" href="${src}" aria-label="${action} · ${platform}"><img src="${src}" alt="" loading="lazy"></a>
        <figcaption>PocketLedger · ${platform} · ${esc(t(label))}</figcaption></figure>`;
}

function courseExample(part,variants){
    if(part.image)return courseFigure(part.image,part.alt);
    if(part.table)return table(part.table[0],part.table.slice(1));
    if(part.place){
        const label=part.outline?T('Сокращённая разметка','Simplified markup'):T('Вариант для своего проекта','Alternative for your app');
        return block(part.code,label+' · '+part.place);
    }
    const option=courseSources[part.variant];
    const files=variants[part.variant]??=courseProject(15,option);
    const file=files[part.file];
    const lines=file.split('\n').slice(part.from-1,part.to);
    const indent=Math.min(...lines.filter(line=>line.trim()).map(line=>line.search(/\S/)));
    const source=lines.map(line=>line.slice(indent)).join('\n');
    const range=part.from===part.to?part.from:part.from+'–'+part.to;
    const label=option.label+' · '+part.file+' · '+range;
    const xaml=part.file.endsWith('.axaml');
    const imports=xaml
        ? [...file.matchAll(/xmlns:(\w+)="[^"]+"/g)].filter(m=>source.includes(m[1]+':')&&!source.includes(m[0])).map(m=>m[0])
        : file.split('\n').filter(line=>line.startsWith('using ')&&!source.includes(line));
    const help=imports.length?`<details class="snippet-help"><summary>${xaml?T('Префиксы этого файла','Prefixes in this file'):T('Директивы using этого файла','Using directives in this file')}</summary><pre>${esc(imports.join('\n'))}</pre></details>`:'';
    return block(source,label,help);
}

function courseArticle(chapter){
    const versions={};
    const sections=chapter.sections.map(([title,body,...examples],i)=>[
        'part-'+i,t(title),paragraphs(body)+examples.map(p=>courseExample(p,versions)).join('')
    ]);
    const image=chapter.image?courseFigure(chapter.image,chapter.imageCaption||chapter.title):'';
    const list=course.chapters;
    const links=(chapter.seeAlso||[]).map(id=>go('course/'+id,T('Курс','Course')+' · '+esc(t(list.find(x=>x.id===id).title))))
        .concat(chapter.guides.map(id=>go('docs/'+id,T('Руководство','Guide')+' · '+esc(t(guides.find(x=>x.id===id).title)))))
        .concat(chapter.examples.map(id=>go('handbook/'+id,'Handbook · '+esc(t(recipes.find(x=>x.id===id).title)))));
    const index=list.indexOf(chapter);
    const neighbor=(item,label)=>go(item?'course/'+item.id:'course','<small>'+label+'</small>'+esc(item?t(item.title):T('Обзор курса','Course overview')));
    const body=`<h1>${esc(t(chapter.title))}</h1>
        <p class="lead">${rich(chapter.goal)}</p>
        ${paragraphs(chapter.story)}${courseDiagram(chapter.id)}${image}
        ${sections.map(([key,title,html])=>`<section id="${key}"><h2>${esc(title)}</h2>${html}</section>`).join('')}
        <section id="sources"><h2>${T('Исходники','Source code')}</h2>
        <p>${T('Название архива указано над выдержкой из файла.','The file header identifies the source archive.')} ${go('course/overview/run',T('Запуск на Windows и Android','Run on Windows and Android'),'text-link')}</p>
        ${courseDownloads()}</section>
        <div class="also">${links.join('')}</div>
        <nav class="chapter-nav">${neighbor(list[index-1],T('Назад','Previous'))}${neighbor(list[index+1],T('Далее','Next'))}</nav>`;
    return coursePage(chapter.id,body,[...sections,['sources',T('Исходники','Source code')]]);
}
