'use strict';
const ui = {lang:'ru', route:'', page:'', anchor:''};
const T = (ru,en) => ui.lang === 'ru' ? ru : en;
const t = s => typeof s === 'string' ? s.split('|')[ui.lang === 'ru' ? 0 : 1] ?? s : '';
const esc = s => String(s).replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const rich = s => esc(t(s)).replace(/`([^`]+)`/g,'<code>$1</code>').replace(/\*\*(.+?)\*\*/g,'<strong>$1</strong>');
const $ = s => document.querySelector(s);
const $$ = s => [...document.querySelectorAll(s)];
const href = (path = '',lang = ui.lang) => '#/'+lang+'/'+path;
const go = (path, label, cls='') => `<a href="${href(path)}" class="${cls}">${label}</a>`;
const titles = () => [T('Обзор','Overview'),T('Документация','Docs'), 'API', 'Handbook',T('Курс','Course'),'Playground'];

const pathsNav = ['','docs','api','handbook','course','playground'];
const brand = () => go('',`<img src="assets/mark.svg" width="36" height="38" alt="">AppShell`,'brand');
const nameOf = typ => typ.name.split('.').slice(typ.name.includes('>.')?-2:-1).join('.');
const typeLink = typ => 'api/'+typ.id;
const pkg = 'dotnet add package Dushegubka.AppShell.Avalonia --version 1.0.0';
const codeButton = () => `<button class="copy" data-copy title="${T('Копировать код','Copy code')}" aria-label="${T('Копировать код','Copy code')}">${icon('copy',17)}</button>`;
function highlight(source) {
    const re = /(\/\/.*$|<!--[\s\S]*?-->|"(?:\\.|[^"\\])*"|'[^'\n]*'|\b[A-Z]\w+\b|\b(?:var|public|private|internal|async|await|new|class|static|sealed|partial|interface|enum|using|if|else|record|return|is|not|null|true|false|default|void|bool|string|int|double|this|where|struct|readonly|event|get|set|init|throw|protected|override|abstract|params|out|ref|in|switch|case|typeof|nameof|with|for|foreach|const)\b|\b\d+(?:\.\d+)?\b)/gm;
    let pos=0, html='';
    for (const match of source.matchAll(re)) {
        const word=match[0], k=/^[/<]/.test(word)?'comment':/^["']/.test(word)?'str':/^[A-Z]/.test(word)?'type':/^\d/.test(word)?'num':'kw';
        html+=esc(source.slice(pos,match.index))+`<span class="${k}">${esc(word)}</span>`;
        pos=match.index+word.length;
    }
    return html+esc(source.slice(pos));
}
function block(code,label,help='') {
    return `<figure class="codebox"><figcaption><span>${esc(label || (code.trim().startsWith('<')?'XAML':'C#'))}</span>${codeButton()}</figcaption>${help}<pre tabindex="0"><code>${highlight(code)}</code></pre></figure>`;
}
function header() {
    const isDark=document.documentElement.dataset.theme==='dark';
    $('#skip').textContent=T('К содержанию','Skip to content');
    $('#header').innerHTML=`<div class="wrap top">${brand()}
        <nav id="primary" aria-label="${T('Разделы сайта','Site navigation')}">
          ${titles().map((name,i)=>`<a href="${href(pathsNav[i])}" ${ui.route===pathsNav[i]?'aria-current="page"':''}>${name}</a>`).join('')}
          <a href="https://github.com/dushegubka/AppShell.Avalonia" target="_blank" rel="noopener noreferrer"
             aria-label="${T('Репозиторий AppShell.Avalonia на GitHub (новая вкладка)','AppShell.Avalonia repository on GitHub (new tab)')}">GitHub<span aria-hidden="true"> ↗</span></a>
        </nav>
        <div class="tools"><button id="search" aria-label="${T('Открыть поиск','Open search')}">${icon('search',17)}<span>${T('Поиск','Search')}</span><kbd>${/Mac/.test(navigator.platform)?'⌘':'Ctrl'} K</kbd></button>
        <button id="lang" aria-label="${T('Switch to English','Переключить на русский')}" title="${T('English','Русский')}">${icon('globe',18)}${ui.lang.toUpperCase()}</button>
        <button id="theme" aria-label="${isDark?T('Светлая тема','Light theme'):T('Тёмная тема','Dark theme')}">${icon(isDark?'sun':'moon')}</button>
        <button id="menu" aria-label="${T('Меню','Menu')}" aria-controls="primary" aria-expanded="false">${icon('menu')}</button></div></div>`;
    $('#footer').innerHTML=`<div class="wrap foot">${brand()}<span>Dushegubka.AppShell.Avalonia 1.0.0</span>${go('docs',titles()[1])}${go('api','API')}${go('handbook','Handbook')}<a href="LICENSE.txt" target="_blank" rel="noopener">MIT</a></div>`;
}
function artLink(slug,label,cls) {
    return go('docs/'+slug, label,'pin '+cls);
}
function layoutPreview() {
    const sections = [['blocks',T('Обзор','Overview')],['life',T('Отчёты','Reports')],['settings',T('Настройки','Settings')]];
    const menu = compact => sections.map(([symbol,label],i)=>
        `<span class="${i===1?'current':''}">${icon(symbol,15)}${compact?'':label}</span>`).join('');
    const report = `<div class="report-plot"><b>${T('Отчёты','Reports')}</b>
        <svg viewBox="0 0 220 65" preserveAspectRatio="none" fill="none">
          <path d="M0 49 23 43 40 47 68 29 86 37 112 22 134 26 160 10 182 18 215 5V65H0Z" fill="currentColor" opacity=".1"/>
          <path d="M0 49 23 43 40 47 68 29 86 37 112 22 134 26 160 10 182 18 215 5" stroke="currentColor" stroke-width="2.5" stroke-linejoin="round"/>
          <circle cx="215" cy="5" r="4" fill="currentColor"/>
        </svg></div>`;
    return `<div class="layout-preview" aria-hidden="true">
        <div class="report-screen"><div class="report-side">${menu(false)}</div>${report}</div>
        <div class="report-phone">${report}<div class="report-bar">${menu(true)}</div></div>
    </div>`;
}

function homeHighlights() {
    const link = (slug, label) => go('docs/'+slug, label+icon('down',16),'highlight-link');
    const snippet = (label,code) => `<figure><figcaption>${label}</figcaption>
        <pre><code>${highlight(code)}</code></pre></figure>`;
    const details = [
        ['navigation','layers','История каждого раздела|History per section',
            'При возврате в раздел открывается та же страница. Кнопка «Назад» ведёт по истории этого раздела.|When you return to a section, you see the same page. Back takes you through that section’s history.'],
        ['overlays','windows','Адаптивные формы|Adaptive forms',
            'Форму можно настроить так, чтобы при изменении ширины окна она переключалась между диалогом и нижней панелью. Введённые данные сохраняются.|The same form can appear in a dialog or a bottom sheet. When the window changes size, AppShell can switch between them while preserving user input.'],
        ['lifecycle','life','Управление загрузкой данных|Data loading and lifecycle',
            'Для каждой операции можно задать, когда её запускать, отменять и повторять. Условия зависят от состояния страницы, активности окна и изменений данных.|For each operation, you can choose when it starts, stops, or restarts based on page state, window activity, and data changes.']
    ];
    return `<section class="highlights" aria-labelledby="highlights-title">
        <h2 id="highlights-title">${T('Основные функции AppShell','Core AppShell features')}</h2>
        <div class="highlight-grid">
          <div class="highlight-layout">
            <h3>${T('Адаптивное меню навигации','Adaptive navigation menu')}</h3>
            <p>${T('В XAML задайте пороги ширины окна, вид и расположение меню. При смене раскладки AppShell сохраняет текущую страницу.','Define width thresholds, menu types, and placement in XAML. AppShell keeps the current page when the layout changes.')}</p>
            <div class="highlight-links">${link('layouts',T('15 видов меню','15 menu types'))}${link('themes',T('Свои стили и шаблоны','Custom styles and templates'))}</div>
            ${layoutPreview()}
          </div>
          <div class="highlight-result">
            <h3>${T('Возврат данных во ViewModel','Returning data to a ViewModel')}</h3>
            <p>${T('ViewModel может передать данные при открытии страницы и дождаться результата через await. Компилятор проверяет типы входных данных и результата.','A ViewModel can pass data to a page when it opens and await the result. The compiler checks both the input and result types.')}</p>
            <div class="highlight-code">
              ${snippet(T('Вызывающая ViewModel','Calling ViewModel'),'var result = await _nav.PushForResultAsync(\n    target, input, ct);')}
              ${snippet(T('ViewModel открытой страницы','Destination ViewModel'),'await _context.CompleteAsync(value);')}
            </div>
            <div class="highlight-links">${link('toolkit',T('Пример целиком','Full example'))}${link('generator',T('Как работает генератор','How generation works'))}</div>
          </div>
          ${details.map(([slug,symbol,title,copy])=>go('docs/'+slug,`
            <div class="highlight-symbol">${icon(symbol,24)}${icon('down',17)}</div>
            <h3>${t(title)}</h3><p>${t(copy)}</p>`,'highlight-detail')).join('')}
        </div>
    </section>`;
}

function featureIndex() {
    const groups=featureGroups.map(([symbol,title,links])=>`
        <details class="feature-topic">
            <summary>${icon(symbol,20)}<span>${esc(t(title))}</span><small>${links.length}</small>${icon('down',16)}</summary>
            <ul>${links.map(([path,label])=>`<li>${go(path,esc(t(label)))}</li>`).join('')}</ul>
        </details>`);
    const columns=[];
    const perColumn=Math.ceil(groups.length/3);
    for(let i=0;i<groups.length;i+=perColumn){
        columns.push(`<div class="feature-column">${groups.slice(i,i+perColumn).join('')}</div>`);
    }
    return `<section class="feature-index" aria-labelledby="features-title">
        <div class="feature-heading">
            <h2 id="features-title" tabindex="-1">${T('Возможности AppShell','AppShell features')}</h2>
            ${inputBox('feature-query',T('Поиск по возможностям','Search features'))}
        </div>
        <p id="feature-status" role="status"></p>
        <div class="feature-columns">${columns.join('')}</div>
    </section>`;
}

function filterFeatures(input){
    const query=input.value.trim().toLowerCase().replaceAll('ё','е');
    const list=$('.feature-columns');
    const wasSearching=list.classList.contains('searching');
    list.classList.toggle('searching',!!query);
    let total=0;
    $$('.feature-topic').forEach((group,i)=>{
        const [,title,links]=featureGroups[i];
        if(!wasSearching)group.toggleAttribute('data-expanded',group.open);
        let count=0;
        group.querySelectorAll('li').forEach((item,j)=>{
            const [path,label,keywords='']=links[j];
            const text=[title,label,keywords,path.split('/')[1]].join(' ').toLowerCase().replaceAll('ё','е');
            item.hidden=!!query&&!matches(text,query);
            if(!item.hidden)count++;
        });
        group.hidden=!count;
        group.open=query?count>0:group.hasAttribute('data-expanded');
        group.querySelector('small').textContent=count;
        total+=count;
    });
    $('#feature-status').textContent=!query?'':total
        ? T('Найдено возможностей: ','Matching features: ')+total
        : T('Ничего не найдено. Попробуйте другое слово или очистите поиск.','No features found. Try another word or clear the search.');
}

function playground() {
    const url='./sample/?lang='+ui.lang;
    return `<section class="playground">
      <div class="playground-tools">
        <h1>Playground</h1>
        ${go('handbook/expert','Expert · '+expertRecipes.length,'text-link')}
        <a class="text-link" href="${url}" target="_blank" rel="noopener">${T('В новой вкладке','Open in new tab')} ↗</a>
      </div>
      <iframe src="${url}" title="AppShell SampleApp" allow="clipboard-write; fullscreen" allowfullscreen></iframe>
    </section>`;
}

function home() {
    return `<section class="hero"><div class="wrap hero-grid">
        <div class="intro"><div class="eyebrow"><span>v1.0.0</span> Avalonia 12 <i></i> .NET 11</div>
        <h1>AppShell<span>.Avalonia</span></h1>
        <p>${T('AppShell — библиотека навигации для Avalonia. Она адаптирует меню к ширине окна, хранит историю переходов для каждого раздела и управляет диалогами и панелями.','AppShell is a navigation library for Avalonia. It adapts menus to the window width, keeps a separate navigation history for each section, and manages dialogs and panels.')}</p>
        <ul class="hero-benefits">
          <li>${icon('check',16)}${T('Без привязки к MVVM-библиотеке','Independent of MVVM frameworks')}</li>
          <li>${icon('check',16)}${go('docs/toolkit',T('Совместимость с CommunityToolkit.Mvvm','Compatible with CommunityToolkit.Mvvm'))}</li>
          <li>${icon('check',16)}${T('Поддержка внедрения зависимостей (DI)','Dependency injection (DI) support')}</li>
          <li>${icon('check',16)}${T('Сенсорное управление и поддержка стилуса','Touch and stylus support')}</li>
          <li>${icon('check',16)}Native AOT</li>
        </ul>
        <div class="actions">${go('docs/start',icon('book')+T('Начать работу','Get started'),'button primary')}${go('course',icon('code')+T('Открыть курс','Read the course'),'button secondary')}
          <a class="button secondary" href="${href('playground')}"><svg width="17" height="17" viewBox="0 0 20 20" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linejoin="round" aria-hidden="true"><path d="M5 3 16 10 5 17Z"/></svg>Playground</a>
          <button id="show-features" aria-controls="features-title">${T('Все возможности','All features')}${icon('down',16)}</button>
        </div>
        <div class="install"><span aria-hidden="true">$</span><code>${pkg}</code>${codeButton()}</div>
        </div>
        <div class="illustration"><img src="assets/layers.svg" alt="${T('Схема оболочки, навигации и оверлеев','Exploded view of shell, navigation and overlays')}" fetchpriority="high" width="640" height="474">
        ${artLink('navigation','NavigationPage','nav-pin')}${artLink('overlays','Overlays','overlay-pin')}${artLink('shell','AppShell','shell-pin')}</div>
    </div></section>
    <div class="wrap landing">
      ${homeHighlights()}
      ${featureIndex()}
      <section><h2>${T('С чего начать','Where to start')}</h2>${docChoices(true)}</section>
      <section class="lab"><div class="kicker">${T('Интерактивная схема','Interactive diagram')}</div>
      <h2>${T('Выбор меню по ширине окна','Menu selection by window width')}</h2>
      <p>${T('Передвиньте ползунок и выберите раздел. Схема показывает, как AppShell сохраняет выбор при смене меню.','Move the slider and select a section. This diagram shows how AppShell keeps the selection when the menu changes.')}</p>
      ${widget('layouts')}</section>
      <section class="compare"><h2>${T('Что AppShell добавляет к Avalonia','What AppShell adds to Avalonia')}</h2>
      ${table(['Задача|Task','Основа Avalonia|Avalonia foundation','Основные функции AppShell|Handled by AppShell'],[
        ['Переходы|Navigation','TabControl · NavigationPage','У каждого раздела свой стек. AppShell обрабатывает Back, проверяет, можно ли покинуть страницу, и возвращает результат.|Per-section stacks, coordinated Back, leave guards and typed results.'],
        ['Изменение ширины|Resizing','SplitView · DrawerPage','Правила для меню и панелей по ширине окна. Сохранение открытых страниц.|Width rules for menus and panels while preserving open pages.'],
        ['Выбор представления|View resolution','IDataTemplate · ContentControl','Генератор связывает ViewModel с View и проверяет регистрации при компиляции. DI можно подключить отдельно.|Generated ViewModel-to-View mappings, optional DI and compile-time registration diagnostics.'],
        ['Окна и формы|Windows and forms','Window · ContentPage','У каждого окна своя сессия и очередь форм. AppShell открывает дочерние формы и освобождает ресурсы.|Each window has its own session and form queue. AppShell manages nested forms and releases resources.']
      ])}</section>
      <section class="home-recipes"><div class="row"><h2>Handbook</h2>${go('handbook',T('Все рецепты','All recipes')+' ('+recipes.length+')','text-link')}</div>
      ${advancedLink()}${recipeGrid(fieldCases.filter(r=>['window-drafts','cold-link','autosave-back'].includes(r.id)))}</section></div>`;
}

function table(head,rows) {
    const cells = (row,tag)=>row.map(x=>'<'+tag+'>'+rich(x)+'</'+tag+'>').join('');
    return '<div class="table-wrap" tabindex="0"><table><thead><tr>'+cells(head,'th')+'</tr></thead><tbody>'+
        rows.map(row=>'<tr>'+cells(row,'td')+'</tr>').join('')+'</tbody></table></div>';
}
function trackFor(id) {
    return learningTracks.find(track => track.ids.includes(id));
}
function learningIndex() {
    return [
        ['docs/start','book','Первое приложение|First application','Собрать окно с двумя разделами и историей переходов.|Build a window with two sections and independent histories.'],
        ['docs','layers','Руководства|Guides','Разобраться, кто хранит состояние, что вызывает переход и как меняется интерфейс.|Learn what owns state, what triggers navigation and how the UI responds.'],
        ['handbook','guide','Handbook','Выбрать задачу, взять пример и проверить результат в проекте.|Find a task, adapt working code and check the outcome in your app.'],
        ['api','brackets','Справочник API|API reference','Найти тип, сигнатуру или нужную перегрузку метода.|Look up a type, signature or method overload.']
    ];
}
function docChoices(homePage=false) {
    return '<div class="doc-choices">'+learningIndex().filter(([url])=>homePage||url!=='docs').map(([url,ic,title,body])=>
        go(url,icon(ic,21)+'<strong>'+t(title)+'</strong><span>'+t(body)+'</span>','doc-choice')).join('')+'</div>';
}
function docsHome() {
    return `<div class="wrap library learn-hub">
      <div class="kicker">AppShell.Avalonia</div>
      <h1>${T('Документация','Documentation')}</h1>
      ${go('course',titles()[4]+' · '+t(course.title)+' →','advanced-link')}
      ${docChoices()}
      <h2>${T('Руководства по темам','Guides by topic')}</h2>
      <div class="tracks">${learningTracks.map((track,i)=>`<section class="track">
         <div><small>0${i+1}</small><h3>${t(track.title)}</h3><p>${t(track.desc)}</p></div>
         <ol>${track.ids.map(id=>`<li>${go('docs/'+id,'<strong>'+esc(t(guides.find(g=>g.id===id).title))+'</strong><span>'+esc(t(lessons[id].question))+'</span>')}</li>`).join('')}</ol>
      </section>`).join('')}</div>
    </div>`;
}
function sidebar(isRecipes, current) {
    const prefix=isRecipes?'handbook':'docs';
    const links=learningTracks.map(track=>{
        const entries=isRecipes ? recipes.filter(r=>track.ids.includes(r.guide)) : track.ids.map(id=>guides.find(g=>g.id===id));
        if (!entries.length) return '';
        return `<div class="group"><b>${t(track.title)}</b>${entries.map(r=>go(prefix+'/'+r.id,esc(t(r.title)),r.id===current?'selected':'')).join('')}</div>`;
    }).join('');
    return `<aside class="side"><button class="sideBtn" aria-expanded="false">${icon('menu',17)}${isRecipes?'Handbook':titles()[1]} ${icon('down',16)}</button><div class="slinks">${go(prefix,isRecipes?T('Все рецепты','All recipes'):T('Все руководства','All guides'),'all')}${links}</div></aside>`;
}
const advancedTitle=()=>T('Сложные сценарии','Advanced workflows');
function advancedLink(){
    return '<div class="also">'+go('handbook/expert','Expert · '+expertRecipes.length+' →','advanced-link')+
        go('handbook/advanced',advancedTitle()+' · '+(advancedRecipes.length+fieldCases.length)+' →','advanced-link')+'</div>';
}
function expertHandbook(){
    return `<section class="wrap library learn-hub">${go('handbook','← Handbook','text-link')}
      <h1>Expert</h1>
      <p class="lead">${T('В этих рецептах несколько механизмов AppShell работают вместе. Разберите ход перехода на схеме, проверьте разные исходы и запустите тот же сценарий в SampleApp.','These recipes combine several AppShell features. Follow the diagram, explore different outcomes, and run the same scenario in SampleApp.')}</p>
      ${recipeGrid(expertRecipes)}</section>`;
}
function expertLink(id){
    const r=expertRecipes.find(item=>item.id===id);
    if(!r)return '';
    if(r.desktopOnly)return `<aside class="verify"><b>Windows</b><p>${T('Сценарию нужны отдельные окна. В браузере доступны схема, разбор и код. Для запуска откройте этот рецепт в SampleApp на Windows.','This scenario needs separate windows. View the diagram, walkthrough and code here, or run this recipe in SampleApp on Windows.')}</p></aside>`;
    return `<a class="button secondary" href="./sample/?recipe=${r.id}&amp;lang=${ui.lang}" target="_blank" rel="noopener">${T('Запустить в Playground','Run in Playground')} ↗</a>`;
}
function advancedHandbook(){
    return `<div class="wrap library learn-hub">${go('handbook','← Handbook','text-link')}
      <h1>${advancedTitle()}</h1>
      <details><summary>Expert · ${expertRecipes.length}</summary>${recipeGrid(expertRecipes)}</details>
      <h2>${T('Новые задачи','New cases')} · ${fieldCases.length}</h2>
      ${recipeGrid(fieldCases)}
      <h2>${T('Как связать несколько механизмов','Combining features')}</h2>
      <div class="also">${workflows.map(w=>go('handbook/advanced/'+w.ids[0],esc(t(w.title)))).join('')}</div>
      ${workflows.map((w,i)=>`<section class="track workflow" id="${w.ids[0]}">
        <div><small>0${i+1}</small><h2>${esc(t(w.title))}</h2><p>${rich(w.task)}</p><p>${rich(w.note)}</p></div>
        <div><ol>${w.ids.map((id,j)=>{
            const r=recipes.find(x=>x.id===id);
            return '<li>'+go('handbook/'+id,'<strong>'+(j+1)+'. '+esc(t(r.title))+'</strong><span>'+rich(r.desc??r.behavior)+'</span>')+'</li>';
        }).join('')}</ol>${w.code?placedCode(w.code,w.place):''}
        <div class="verify"><b>${T('Проверка','Check')}</b><p>${rich(w.check)}</p></div></div>
      </section>`).join('')}</div>`;
}
function handbook() {
    return `<section class="wrap library"><div class="kicker">${T('Практические задачи','Practical tasks')}</div><h1>Handbook</h1>
      ${advancedLink()}
      <div class="also">${fieldCases.map(r=>go('handbook/'+r.id,esc(t(r.title)))).join('')}</div>
      <h2>${T('Все рецепты','All recipes')} · ${recipes.length}</h2>
      ${inputBox('recipequery',T('Найти задачу по слову «черновик» или Back','Search tasks for “draft” or “Back”'))}
      <div class="row filters">${[T('Все','All'),...learningTracks.map(x=>t(x.title))].map((n,i)=>`<button data-group="${i-1}" aria-pressed="${i===0}">${n}</button>`).join('')}</div>
      <div id="recipes">${recipeGrid(recipes)}</div></section>`;
}
function matchingRecipes(query,track) {
    return recipes.filter(r=>(!track||track.ids.includes(r.guide))&&matches([r.expert?'Expert':'',r.title,r.desc??r.behavior,r.scenario,r.steps,r.guide,r.troubleshooting,r.hint].join(' '),query));
}
function filterRecipes() {
    const track=learningTracks[Number($('[data-group][aria-pressed=true]').dataset.group)];
    const query=$('#recipequery').value.trim().toLowerCase();
    const found=matchingRecipes(query,track);
    $('#recipes').innerHTML=found.length?recipeGrid(found):'<p role="status">'+T('В этой теме совпадений нет. Измените запрос или выберите «Все».','No matches in this topic. Try a different query or select All.')+'</p>';
}
function queryWarning(id) {
    if(id!=='performance')return '<aside class="performance-note">'+T('Глобальные правила ContainerQuery в Avalonia 12 могут замедлить смену меню. Ограничьте их ближайшим общим контейнером. ','Global ContainerQuery rules in Avalonia 12 can slow menu changes. Scope them to the nearest shared container. ')+go('docs/performance',T('Замеры и пример','Measurements and example'),'text-link')+'</aside>';
    const more='<a href="https://docs.avaloniaui.net/docs/styling/container-queries">'+T('Как устроены Container Queries в Avalonia','How Avalonia container queries work')+'</a>';
    return `<aside class="performance-note"><strong>${T('Глобальные ContainerQuery в Avalonia 12','Global ContainerQuery rules in Avalonia 12')}</strong>
    <p>${T('Если при смене меню или раздела интерфейс замирает, проверьте область действия <code>ContainerQuery</code>. При отключении большого поддерева массовая отписка от изменений размера может вызвать всплеск временных аллокаций на UI-потоке. Перенесите правило в <code>Styles</code> ближайшего общего предка нужных элементов. Для шапки и подвала задайте отдельные области.','If switching menus or sections stalls the UI, check the scope of <code>ContainerQuery</code>. Detaching a large subtree can remove many size subscriptions at once and spike temporary UI-thread allocations. Move the rule into the <code>Styles</code> of the closest common ancestor of the affected controls. Scope header and footer rules separately.')}</p>${more}</aside>`;
}
function chapterLinks(r,rec){
    const track=trackFor(rec?r.guide:r.id);
    const flow=rec&&workflows.find(w=>w.ids.includes(r.id));
    const list=r.expert?expertRecipes:r.states?fieldCases:flow?flow.ids.map(id=>recipes.find(x=>x.id===id)):rec?recipes.filter(x=>track.ids.includes(x.guide)):track.ids.map(id=>guides.find(g=>g.id===id));
    const i=list.indexOf(r);
    const link=(item,label)=>item?go((rec?'handbook/':'docs/')+item.id,'<small>'+label+'</small>'+esc(t(item.title))):go(rec?'handbook':'docs','<small>'+T('К разделу','Browse')+'</small>'+(rec?'Handbook':T('Все руководства','All guides')));
    return '<nav class="chapter-nav">'+link(list[i-1],T('Назад','Previous'))+link(list[i+1],T('Далее','Next'))+'</nav>';
}
function recipeGrid(list) {
    return `<div class="recipeGrid">${list.map(r=>go('handbook/'+r.id,`<div class="kicker">${icon(r.icon,17)}${r.expert?'Expert · ':''}${esc(t(guides.find(g=>g.id===r.guide).title))}${r.desktopOnly?' · Windows':''}</div><h3>${t(r.title)}</h3><p>${rich(r.scenario)}</p>`,'recipe')).join('')}</div>`;
}

function paragraphs(body) {
    return body.split('~').map(line=>`<p>${rich(line)}</p>`).join('');
}
function quickStartSections(item) {
    const parts=item.sections.map(([title,body,code,file],i)=>[
        'part-'+i,t(title),paragraphs(body)+(code?placedCode(code,file||(code.startsWith('dotnet ')?'Terminal · .csproj':'App.axaml · ResourceDictionary.MergedDictionaries'),!!file):'')
    ]);
    function optional(i){
        const [id,title,html]=parts[i];
        return `<details id="${id}"${ui.anchor===id?' open':''}><summary>${esc(title)}</summary>${html}</details>`;
    }
    parts[0][2]+=optional(1)+optional(2);
    parts[7][2]='<div id="part-6">'+placedCode(item.sections[6][2],'Terminal · .csproj')+'</div>'+parts[7][2]+
        '<div id="check">'+mechanism(item)+experiment('start')+'</div>'+optional(8)+optional(9);
    return [parts[0],parts[3],parts[4],parts[5],parts[7]];
}
function articleSections(item) {
    if(item.id==='start')return quickStartSections(item);
    const recipe=!!item.guide;
    const explanation=[recipe && item.desc,item.behavior].filter(Boolean).map(paragraphs).join('');
    const purpose=item.purpose?`<div id="purpose">${paragraphs(item.purpose)}</div>`:'';
    const sections=[['how',t(item.behaviorTitle||'Как это работает|How it works'),explanation+purpose]];
    if(['layouts','themes','resources','menu-styles','custom-menu','performance','menu-design','rail'].includes(item.id))
        sections.push(['container-query',T('Область действия стилей','Style scope'),queryWarning(item.id)]);
    function addReference(){
        const {title, rows}=item.reference;
        const grid=table(['API','Назначение|Purpose'],rows.map(([key,role])=>['`'+key+'`',role]));
        const note=item.note?`<aside class="guide-note">${rich(item.note)}</aside>`:'';
        sections.push(['reference',t(title),grid+note]);
    }

    const menuGuide=T('Оформление меню. Пять видов и десять вариантов XAML','Navigation styling. Five menus and ten XAML examples');
    const seeMenu=['brand','resources','themes','layouts','rail','menu-design'].includes(item.id);
    if(item.id==='menu-styles'){
        const redraw=go('docs/custom-menu',icon('code',18)+T('Заменить меню целиком. Четыре шаблона','Replace the menu. Four templates'),'menu-link');
        sections[0][2]+=redraw;
        sections.push(['keys',T('Ключи ресурсов меню','Menu resource keys'),
            paragraphs('Значения взяты из словарей библиотеки. У кисти слева указан Light, справа Dark. У темы указан целевой тип контрола. Нажмите на имя ключа, чтобы открыть его в общем справочнике.|Values come from the library dictionaries. Brushes list Light first, then Dark. Themes show the target control. Select any key to open its catalog entry.')+menuKeyIndex()]);
    }
    let excerpt=0;
    const addSection=([title,body,code,filename,menu],i)=>{
        const snippets=[code].flat().filter(Boolean).map(c=>{
            const place=filename||(c.startsWith('dotnet ')&&item.id==='toolkit'?'Terminal · .csproj':(item.places||snippetPlaces[item.id])[excerpt++]);
            return placedCode(c,place,!!filename);
        }).join('');
        const resources=item.id==='resources'&&i===0?resourceIndex():'';
        sections.push(['part-'+i,t(title),paragraphs(body)+(menu?menuComparison(menu):'')+snippets+resources]);
    };
    if(item.id==='resources')addSection(item.sections[0],0);
    if(item.id==='custom-menu')sections.push(['choose-template',T('Какой шаблон менять','Which template to change'),
        paragraphs('Чтобы изменить только кнопку «Ещё», задайте `OverflowButtonContent`, `OverflowButtonContentTemplate` или `OverflowButtonTheme` на `NavigationLayout`. Для новой рамки, заголовка или кнопки рядом с меню задайте `NavigationLayout.MenuTemplate`. Если нужны штатные выбор и переполнение, оставьте внутри `NavigationItemsPresenter`. Для своего списка кнопок привяжите `SelectItemCommand` к исходным элементам. Меняйте шаблон всей оболочки, только если нужно переместить и саму область страниц.|To customize only the More button, set `OverflowButtonContent`, `OverflowButtonContentTemplate` or `OverflowButtonTheme` on `NavigationLayout`. For a new frame, heading or adjacent button, set `NavigationLayout.MenuTemplate`. Keep `NavigationItemsPresenter` inside it for built-in selection and overflow. For your own button list, bind `SelectItemCommand` to the original items. Replace the whole shell template only when the page area also needs to move.')+
        go('docs/layouts/part-4',T('Посмотреть MenuTemplate с кнопкой «Ещё»','See a MenuTemplate with More'),'text-link')]);
    if(item.id==='layouts')sections.push(['compare',T('Как выбрать вид меню','Choosing a menu'),
        table(['Задача|Goal','Меню|Menu','Что увидит пользователь|What users see'],[
        ['Частые переходы|Frequent switches','Bar · Tabs · Segmented','Постоянные пункты, вкладки или сегменты одинаковой ширины.|Persistent items, tabs or equal-width segments.'],
        ['Сохранить ширину страницы|Keep page width','Rail · Dock · Drawer','Полоса значков, плавающее меню или панель по кнопке. У Rail режим Overlay оставляет место под узкую полосу.|An icon strip, floating menu or on-demand panel. An overlay rail still reserves its compact width.'],
        ['Открыть вложенный раздел|Reach nested destinations','Sidebar · Tree · Accordion · DualRail','Список, дерево с несколькими открытыми ветками, одна ветка на уровне или две колонки.|A list, a tree with several open branches, one branch per level or two columns.'],
        ['Найти пункт среди многих|Find a destination','Grid · Launcher · MegaMenu','Плитки на странице, панель с поиском или категории с колонками.|Tiles on the page, a searchable launcher or a category bar with columns.'],
        ['Показать порядок или круговое меню|Show order or a circular menu','Stepper · Radial','Нумерованные шаги либо пункты вокруг центральной кнопки. Проверку шага задаёт приложение.|Numbered steps or items around a center button. The app owns step validation.']
        ])]);
    if(recipe)sections.push(['plan',T('Как подключить','How to wire it up'),paragraphs(item.steps)]);
    if(item.guardRecipe)sections.at(-1)[2]+=go('handbook/'+item.guardRecipe,T('Как запросить подтверждение в редакторе','How to prompt before leaving the editor'),'text-link');
    const example=(recipe?'':paragraphs(item.scenario))+mechanism(item)+experiment(item.id)
        +(item.id==='layouts'?widget('layouts'):'')+(item.id==='toolkit'?'':gallery(item.id));
    const responsive=item.id==='custom-menu'?go('docs/menu-styles/keys',icon('palette',20)+T('Все ключи оформления меню','All menu styling keys'),'menu-link'):item.id==='menu-styles'?go('handbook/menu-design',icon('panels',20)+T('Собрать адаптивное меню из трёх раскладок','Combine three layouts in one responsive menu'),'menu-link'):'';
    sections.push(['example',t(item.exampleTitle),example+responsive]);

    item.sections.forEach(([title,body,code,filename,menu],i)=>{
        if(item.id==='resources'&&i===0)return;
        addSection([title,body,code,filename,menu],i);
    });
    if(recipe)sections.push(['troubleshooting',T('Если результат отличается','Troubleshooting'),'<div class="verify">'+paragraphs(item.troubleshooting)+'</div>']);
    if(!recipe)sections.push(['check',T('Проверьте результат','Check your understanding'),'<div class="verify">'+paragraphs(lessons[item.id].check)+'</div>']);
    if(item.reference)addReference();
    if(item.id==='toolkit')sections.push(['references',T('Справка','References'),'<div class="also">'+
        go('docs/start','OrderDesk · '+T('Быстрый старт','Quick start'))+go('docs/generator','AppShellPage')+
        go('handbook/autosave-back','RelayCommand · CanLeaveCommand')+go('handbook/dependent-lists','ObservableObject · '+T('Зависимые списки','Cascading lists'))+
        '<a href="https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/generators/relaycommand">Microsoft · RelayCommand</a>'+
        '<a href="https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/generators/observableproperty">Microsoft · ObservableProperty</a></div>']);
    if(seeMenu)sections.push(['styling',T('Связанные примеры оформления','Related styling examples'),
        '<div class="also">'+go('docs/menu-styles',icon('palette',18)+menuGuide)+
        go('docs/menu-styles/keys',icon('brackets',18)+T('Ключи оформления меню','Menu resource keys'))+
        go('docs/custom-menu',icon('code',18)+T('Четыре шаблона меню','Four menu templates'))+'</div>']);
    return sections;
}
function article(rec,r) {
    const guide=rec?guides.find(g=>g.id===r.guide):r;
    const base=ui.route+'/'+r.id;
    const also=rec?[guide]:recipes.filter(x=>x.guide===r.id);
    const flow=rec&&workflows.find(w=>w.ids.includes(r.id));
    const types=topics.filter(x=>x.guide===guide.id&&!x.system);
    const track=trackFor(guide.id);
    const sections=articleSections(r);
    const outline=sections.map(([key,title])=>go(base+'/'+key,esc(title))).join('');
    return `<div class="wrap reading">${sidebar(rec,r.id)}
      <article><div class="crumb">${go(rec?'handbook':'docs',rec?'Handbook':titles()[1])}<span>/</span>${t(track.title)}${rec?'':' · '+(track.ids.indexOf(r.id)+1)+' / '+track.ids.length}</div>
      <h1>${esc(t(r.title))}</h1>
      ${r.expert?go('handbook/expert','← Expert','text-link'):r.states?go('handbook/advanced','← '+advancedTitle(),'text-link'):flow?go('handbook/advanced/'+flow.ids[0],'← '+esc(t(flow.title)),'text-link'):''}
      ${rec?'<div class="situation">'+paragraphs(r.scenario)+'</div>':'<p class="lead">'+rich(r.desc)+'</p>'}
      ${r.expert?expertLink(r.id):''}
      ${r.id==='toolkit'?go('docs/start','OrderDesk · '+T('Подготовить базовый проект','Set up the base project'),'text-link'):''}
      <details class="mobile-outline"><summary>${T('На этой странице','On this page')}</summary>${outline}</details>
      ${sections.map(([key,title,html])=>`<section id="${key}">
          ${key==='example'?`<div class="kicker">${T('Пример','Example')}</div>`:''}
          <h2>${go(base+'/'+key,esc(title))}</h2>${html}</section>`).join('')}
      ${also.length?`<h2>${rec?T('Связанная глава','Related guide'):'Handbook'}</h2><div class="also">${also.map(a=>go((rec?'docs/':'handbook/')+a.id,icon(rec?'book':'guide',18)+esc(t(a.title)))).join('')}</div>`:''}
      ${types.length?`<h2>${T('Типы API','API types')}</h2><div class="chips">${types.map(a=>go(typeLink(a),esc(nameOf(a)))).join('')}</div>`:''}
      ${chapterLinks(r,rec)}
      </article>
      <aside class="toc"><b>${T('На этой странице','On this page')}</b>${outline}<button data-link>${icon('link',15)}${T('Скопировать ссылку','Copy page link')}</button></aside></div>`;
}
function matches(s,q) {
    return q.toLowerCase().trim().split(/\s+/).every(w=>s.toLowerCase().includes(w));
}
function apiList(q='',short=false) {
    const found=topics.filter(a=>matches(a.name+' '+a.desc,q));
    return [...new Set(found.map(a=>a.ns))].map(ns=>`<section class="api-group"><h2>${ns}</h2>${found.filter(a=>a.ns===ns).map(a=>go(typeLink(a),`<strong>${esc(nameOf(a))}</strong>`+(short?'':`<span>${rich(a.desc)}</span>`),a.id===ui.page?'selected':'')).join('')}</section>`).join('') || `<p>${T('Совпадений нет','No results')}</p>`;
}
function inputBox(id,label) {
    return `<label class="input">${icon('search',18)}<input autocomplete="off" type="search" id="${id}" placeholder="${label}" aria-label="${label}"></label>`;
}
const apiFilter = () => inputBox('apiquery',T('Тип или пространство имён','Type or namespace'));
function apiHome() {
    return `<div class="wrap library"><div class="kicker">AppShell.Avalonia · 1.0.0</div><h1>${T('Справочник API','API reference')}</h1>
    <p class="lead">${T('Поиск методов и свойств — Ctrl K.','Search methods and properties with Ctrl K.')}</p>
    <div class="api-start">${[
        ['AppShell','Разместить оболочку|Host the shell'],['INavigator','Открыть страницу|Open a page'],
        ['NavigationLayout','Выбрать меню|Choose a menu'],['AppShellSession','Управлять окном|Manage a window'],
        ['AppShellOverlayHost','Показать форму|Present a form'],['NavigationItemsPresenter','Встроить пункты меню|Embed menu items']
    ].map(([name,label])=>go(typeLink(topics.find(a=>nameOf(a)===name)),t(label)+'<code>'+name+'</code>')).join('')}</div>
    <h2>${T('Все типы','All types')} · ${topics.length}</h2>
    ${apiFilter()}<div id="types" class="api-grid">${apiList()}</div></div>`;
}
function memberName(s) {
    if(s.includes(' this['))return 'this';
    const declaration=s.replace(/^\[OverloadResolutionPriority\(-?\d+\)\]\s*/,'').split(/[({=]/)[0].trim();
    return declaration.replace(/<[^<>]*>$/,'').split(/\s+/).pop();
}
function relatedApi(a){
    const type=nameOf(a).split('<')[0];
    const extensions={
        INavigator:['IPageNavigator','IPageResultNavigator','PageNavigationExtensions','DeepLinkExtensions','IBackNavigator','IOverlayServices'],
        IPageNavigator:['PageNavigationExtensions','ShellPageRequest','PageOptions','NavigationResult'],
        IPageResultNavigator:['PageNavigationExtensions','PageContext','ShellPageResult'],
        NavigationRegion:['INavigator','PageNavigationExtensions','RegionDeepLinks'],
        INavigationEvents:['NavigationEventExtensions','AsyncNavigationEventExtensions'],
        IToastService:['ToastServiceExtensions','ToastStackPolicies','ToastKey'],
        IBottomSheetService:['BottomSheetServiceExtensions','BottomSheetDetents'],
        ShellDeepLinks:['DeepLinkExtensions','DeepLinkTargets','RegionDeepLinks'],
        OverlayContext:['OverlayContextExtensions','OverlayResult','IDismissalGuard'],
        AppShell:['ShellSection','AppShellSession','AppShellOverlayHost','NavigationLayout'],
        ShellSection:['SectionGroup','AppShell','PageOptions'],
        AppShellOverlayHost:['IOverlayServices','ModalOptions','AppShellSession'],
        AppShellSession:['INavigator','WindowServiceExtensions','AppShellServiceCollectionExtensions'],
        PageOptions:['ShellPageReuse','ShellPageDuplicatePolicy','PageNavigationExtensions']
    };
    const types=topics.filter(t=>extensions[type]?.includes(nameOf(t).split('<')[0]));
    return types.length?`<div class="chips">${types.map(t=>go(typeLink(t),esc(nameOf(t)))).join('')}</div>`:'';
}
function rank(s){
    if(s.includes(' this['))return 1;
    if(s.startsWith('protected'))return 4;
    if(/\bevent\s/.test(s))return 5;
    if(Object.hasOwn(notes,memberName(s)))return 0;
    if(s.includes('static readonly')||s.includes('operator '))return 3;
    return s.includes('(')?2:1;
}
function members(q='') {
    const type=window.apiIndex.find(a=>a.id===ui.page);
    const names=apiNames(type);
    const list=type.members.map((s,i)=>[s,i]).filter(([s,i])=>matches(s,q)||matches(names.members[i],q)).sort(([a],[b])=>rank(a)-rank(b));
    const compact=$('#compact').checked;
    const categories=[T('С пояснениями','With usage notes'),T('Свойства и значения','Properties and values'),T('Методы и конструкторы','Methods and constructors'),T('Поля и операторы','Fields and operators'),T('Для наследников','For derived types'),T('События','Events')];
    let lastRank=-1;
    return list.map(([s,i])=>{
        const group=rank(s);
        const heading=group===lastRank?'':'<h3 class="member-group">'+categories[group]+'</h3>';
        lastRank=group;
        const sig=compact?names.members[i]:s;
        const key=memberName(s);
        const note=Object.hasOwn(notes,key)?`<p>${rich(notes[key])}</p>`:'';
        return heading+`<div class="member" id="m-${i}"><a title="${T('Ссылка на член','Member permalink')}" href="${href('api/'+ui.page+'/m-'+i)}">${icon('link',16)}</a><div><code>${highlight(sig)}</code>${note}</div>${codeButton()}</div>`;
    }).join('') || `<p>${T('Совпадений нет','No matches')}</p>`;
}
function apiType(a) {
    const topic=topics.find(x=>x.id===a.id),guide=guides.find(g=>g.id===topic.guide);
    const related=recipes.filter(r=>r.guide===topic.guide);
    const names=apiNames(a);
    const example=referenceExample(topic);
    const subject=recipes.find(r=>r.id===example)||guides.find(g=>g.id===example);
    const exampleLabel=example==='events'
        ? T('Пример подписки на события окна','Example: subscribing to window events')
        : T('Как работает','How it works')+' · '+t(subject.title);
    return `<div class="wrap reading api-reading"><aside class="side"><button class="sideBtn" aria-expanded="false">${icon('menu',17)}API ${icon('down',16)}</button><div class="slinks">${go('api',T('Все типы','All types'),'all')}${apiFilter()}<div id="types">${apiList('',true)}</div></div></aside>
      <article><div class="crumb">${go('api','API')}<span>/</span>${topic.system?'CompiledAvaloniaXaml':'AppShell.Avalonia.'+topic.ns}</div>
      <h1>${esc(nameOf(a))}</h1><p class="lead">${rich(topic.desc)}</p>
      ${guide?go('docs/'+guide.id,icon('book',17)+T('Руководство','Guide')+' · '+esc(t(guide.title)),'api-guide'):''}
      <div class="signature-tools"><label><input id="compact" type="checkbox" checked> ${T('Краткие имена','Short names')}</label></div>
      <div id="signature">${block(names.signature,'C# · '+a.kind)}</div>
      ${names.imports?`<details class="example imports"><summary>${T('Директивы using для типа и его членов','Using directives for this type and its members')}</summary>${block(names.imports,'C# · using')}</details>`:''}
      ${apiDiagram(a,names)}
      ${relatedApi(a)}
      ${related.length?`<div class="also">${related.slice(0,2).map(r=>go('handbook/'+r.id,icon('guide',18)+t(r.title))).join('')}</div>`:''}
      <details class="example topic-demo"><summary>${esc(exampleLabel)}</summary>
      <div class="explained">${subject.behavior?paragraphs(subject.behavior):paragraphs(subject.desc)}
      <h2>${esc(t(subject.exampleTitle))}</h2>${paragraphs(subject.scenario)}${experiment(example)}
      ${go((subject.guide?'handbook/':'docs/')+example,T('Пошаговое объяснение и код','Walkthrough and code'),'text-link')}</div></details>
      ${a.members.length?`<h2>${T('Состав типа','Declared members')} (${a.members.length})</h2><div class="memberTools">${inputBox("memberq",T('Поиск по сигнатурам','Filter signatures'))}</div><div id="members"></div>`:''}
      </article></div>`;
}
let apiLoaded;
function loadAPI() {
    if (!apiLoaded) apiLoaded=new Promise((resolve,reject)=>{
        const s=document.createElement('script');
        s.src='data/api.js';
        s.onload=()=>resolve(window.apiIndex);
        s.onerror=reject;
        document.head.append(s);
    });
    return apiLoaded;
}
function missing() {
    return `<div class="wrap library"><h1>${T('Страница не найдена','Page not found')}</h1>${go('',T('К обзору','Back to overview'),'text-link')}</div>`;
}
let renderId=0;
function pathFromHash() {
    const [lang,route='',page='',anchor='']=location.hash.replace(/^#\//,'').split('/');
    ui.lang=['ru','en'].includes(lang)?lang:pref('shell-lang')||'ru';
    Object.assign(ui,{route,page,anchor});
}
async function render() {
    const id=++renderId;
    pathFromHash();
    document.documentElement.lang=ui.lang;
    pref('shell-lang',ui.lang);
    header();
    const rec=ui.route==='handbook';
    let body, title;
    if(!ui.route) body=home();
    else if(ui.route==='playground'){body=playground();title='Playground';}
    else if(ui.route==='course'){
        const chapter=course.chapters.find(x=>x.id===ui.page);
        if(!ui.page||ui.page==='overview'){ui.page='overview';body=courseHome();title=t(course.title);}
        else if(chapter){body=courseArticle(chapter);title=t(chapter.title);}
    }
    else if(ui.route==='docs'&&!ui.page){body=docsHome();title=titles()[1];}
    else if(rec&&!ui.page){body=handbook();title='Handbook';}
    else if(rec&&ui.page==='advanced'){body=advancedHandbook();title=advancedTitle();}
    else if(rec&&ui.page==='expert'){body=expertHandbook();title='Expert · Handbook';}
    else if(rec||ui.route==='docs'){
        const r=(rec?recipes:guides).find(x=>x.id===ui.page);
        if(r){body=article(rec,r);title=t(r.title);}
    } else if(ui.route==='api'){
        title=titles()[2];
        if(!ui.page)body=apiHome();
        else{
            try{
                const a=(await loadAPI()).find(x=>x.id===ui.page);
                if(id!==renderId)return;
                if(a){body=apiType(a);title=nameOf(a);}
            } catch{body=`<div class="wrap library">${T('Не удалось загрузить data/api.js. Проверьте комплект файлов.','Could not load data/api.js. Check the site files.')}</div>`;}
        }
    }
    if(id!==renderId)return;
    document.title=(title?title+' · ':'')+'AppShell.Avalonia'+(!title?' · '+titles()[1]:'');
    $('#content').innerHTML=body||missing();
    if($('#members'))$('#members').innerHTML=members();
    initWidgets();
    $$('[data-lab]').forEach(attachLab);
    const side=$('.side .selected');
    if(side){side.setAttribute('aria-current','page');const panel=side.closest('.slinks');if(side.offsetTop>panel.clientHeight-60) panel.scrollTop=side.offsetTop-180;}
    const feature=!ui.route&&history.state?.feature;
    if(feature?.expanded){
        const input=$('#feature-query');
        $$('.feature-topic').forEach((group,i)=>group.open=feature.expanded.includes(i));
        input.value=feature.query;
        filterFeatures(input);
    }
    const dest=feature ? $$('.feature-topic a').find(link=>link.hash===(feature.hash??feature)) : ui.anchor&&document.getElementById(ui.anchor);
    if(feature&&dest)dest.closest('details').open=true;
    if(dest&&$('#content').contains(dest)){
        if(!dest.hasAttribute('tabindex')&&dest.tabIndex<0)dest.tabIndex=-1;
        dest.focus({preventScroll:true});
        dest.classList.add('target');
        requestAnimationFrame(()=>{
            if(id===renderId)dest.scrollIntoView({block:feature||ui.anchor.startsWith('key-')?'center':'start'});
        });
    }else{
        $('#content').focus({preventScroll:true});
        scrollTo(0,0);
    }
    markToc();
}

function pref(key,value) {
    try { if(value!==undefined)localStorage.setItem(key,value);return localStorage.getItem(key); } catch {return null;}
}
let timer;
async function copy(button,value) {
    try {
        await navigator.clipboard.writeText(value);
    } catch {
        const input=document.createElement('textarea');
        input.value=value;
        document.body.append(input);
        input.select();
        const ok=document.execCommand('copy');
        input.remove();
        button.focus({preventScroll:true});
        if(!ok){window.prompt(T('Скопируйте текст','Copy the text'),value);return;}
    }
    clearTimeout(timer);
    $('#notice').textContent=T('Скопировано','Copied');
    timer=setTimeout(()=>$('#notice').textContent='',1700);
}
function markToc() {
    const links=$$('.toc a');
    if(!links.length)return;
    const sections=$$('article > section[id]');
    let active=0;
    sections.forEach((s,i)=>{if(s.getBoundingClientRect().top<140)active=i;});
    links.forEach((l,i)=>l.classList.toggle('selected',i===active));
}
function doSearch(){
    const q=$('#keyword').value.trim().toLowerCase();
    const results=[];
    function add(path,title,subtitle,source,base) {
        if(!matches(source,q))return;
        const key=title.toLowerCase();
        const score=!q?base:key===q?100:key.startsWith(q)?80:key.includes(q)?60:base;
        results.push({path,title,subtitle,score});
    }
    add('playground','Playground','SampleApp','Playground WebAssembly WASM SampleApp демо примеры конструктор',25);
    add('handbook/advanced',advancedTitle(),'Handbook','Сложные кейсы сценарии advanced cases workflows',24);
    add('handbook/expert','Expert','Handbook','Экспертные рецепты Expert scenarios',25);
    add('course',t(course.title),titles()[4],['курс course',course.title,course.name,course.description].join(' '),22);
    if(q)for(const chapter of course.chapters){
        add('course/'+chapter.id,t(chapter.title),titles()[4]+' · '+course.name,
            [chapter.title,chapter.goal,chapter.story,chapter.guides,...chapter.sections.flatMap(s=>s.slice(0,2))].join(' '),23);
    }
    for(const w of workflows)add('handbook/advanced/'+w.ids[0],t(w.title),advancedTitle(),w.title+' '+w.task,22);
    for (const [items,slug,label] of [[guides,'docs',titles()[1]],[recipes,'handbook','Handbook']]) {
        for(const entry of items){
            const path=slug+'/'+entry.id;
            const source=[entry.title,entry.desc,entry.behavior,entry.purpose,entry.scenario,lessons[entry.id]?.question,entry.steps,entry.id].join(' ');
            add(path,t(entry.title),label,source,slug==='docs'?15:20);
            if(!q)continue;
            for(const [index,[head,body,code]] of entry.sections.entries()){
                add(path+'/part-'+index,t(head),t(entry.title),[head,body,code].join(' '),10);
            }
            if(entry.troubleshooting)add(path+'/troubleshooting',t(entry.title),T('Если результат отличается','Troubleshooting'),entry.troubleshooting,14);
            if(lessons[entry.id])add(path+'/check',t(lessons[entry.id].question),t(entry.title),lessons[entry.id].check,9);
        }
    }
    if(q){
        add('docs/performance/container-query',T('Паузы при смене меню и разделов','Pauses during layout and section changes'),'ContainerQuery','ContainerQuery WidthChanged подписки задержки тормоза производительность аллокации resize performance subscriptions slow lag allocations',70);
        for(const [file,,key,,usage] of styleResources)add('docs/resources/'+resourceAnchor(key),key,t(usage),key+' '+usage+' '+file,17);
        for(const a of topics)add(typeLink(a),nameOf(a),'API · '+a.ns,a.name+' '+a.desc,21);
        if(window.apiIndex&&q.length>=2){
            for(const a of window.apiIndex){
                const compact=apiNames(a);
                a.members.forEach((sig,i)=>{
                    if(!matches(sig,q)&&!matches(compact.members[i],q))return;
                    const key=memberName(sig);
                    if(key.toLowerCase().includes(q))add(typeLink(a)+'/m-'+i,key,'API · '+nameOf(a),sig+' '+compact.members[i],25);
                });
            }
        }
    }
    $('#results').innerHTML=results.sort((a,b)=>b.score-a.score).slice(0,40).map(({path,title,subtitle})=>go(path,`<span>${esc(title)}</span><small>${esc(subtitle)}</small>`)).join('') || `<p>${T('Совпадений нет. Сократите запрос или попробуйте другое слово.','No matches. Shorten your query or try a different term.')}</p>`;
    $('#results a')?.classList.add('selected');
    $('#results').scrollTop=0;
}
function search() {
    const dialog=$('#finder');
    if(dialog.open)return;
    dialog.innerHTML=`<div class="findBar"><span id="finder-title" class="sr">${T('Поиск по документации','Search documentation')}</span>${inputBox('keyword',T('Найти статью, тип или метод','Find a guide, type or method'))}<button data-close aria-label="${T('Закрыть','Close')}">${icon('close')}</button></div><div id="results"></div><small>${T('↑ ↓ выбор   ·   Enter открыть   ·   Esc закрыть','↑ ↓ select   ·   Enter open   ·   Esc close')}</small>`;
    dialog.showModal();
    $('#keyword').focus();
    doSearch();
    loadAPI().then(()=>{if(dialog.open)doSearch();}).catch(()=>{});
}
function changeLanguage() {
    const next=ui.lang==='en'?'ru':'en';
    const sections=$$('article > section[id]');
    const active=sections.filter(s=>s.getBoundingClientRect().top<140).pop();
    const target=ui.anchor.startsWith('key-')||ui.anchor.startsWith('m-')?ui.anchor:active?.id||ui.anchor;
    location.hash=href([ui.route,ui.page,target].filter(Boolean).join('/'),next);
}
document.addEventListener('keydown',e=>{
    if((e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='k'){e.preventDefault();search();return;}
    if(e.key==='Escape'){
        $('#primary')?.classList.remove('open');
        $('#menu')?.setAttribute('aria-expanded','false');
    }
    if(!$('#finder').open||!['ArrowDown','ArrowUp','Enter'].includes(e.key))return;
    if(document.activeElement!==$('#keyword'))return;
    e.preventDefault();
    const links=$$('#results a');
    const idx=links.indexOf($('#results .selected'));
    if(!links.length)return;
    if(e.key==='Enter'){links[idx]?.click();return;}
    const link=links[(idx+(e.key==='ArrowDown'?1:-1)+links.length)%links.length];
    links[idx]?.classList.remove('selected');
    link.classList.add('selected');
    link.scrollIntoView({block:'nearest'});
});
document.addEventListener('input',e=>{
    const el=e.target;
    if(el.id==='keyword')doSearch();
    if(el.id==='feature-query')filterFeatures(el);
    if(el.id==='recipequery')filterRecipes();
    if(el.id==='resourceq')$('#resourceRows').innerHTML=resourcesTable(el.value);
    if(el.id==='apiquery')$('#types').innerHTML=apiList(el.value,!!ui.page);
    if(el.id==='compact'){
        const type=window.apiIndex.find(a=>a.id===ui.page);
        $('#signature').innerHTML=block(el.checked?apiNames(type).signature:type.signature,'C# · '+type.kind);
    }
    if((el.id==='memberq'||el.id==='compact')&&$('#members'))$('#members').innerHTML=members($('#memberq').value);
});
document.addEventListener('click',e=>{
    const el=e.target.closest('button,a,dialog');
    if(!el)return;
    if(el.hasAttribute('data-course-zip'))downloadCourse(courseSources[el.dataset.courseZip]);
    if(el.closest('#finder')&&(el.matches('a,[data-close]')||e.target===$('#finder')))$('#finder').close();
    if(el.matches('a')&&el.hash&&el.hash===location.hash){e.preventDefault();render();}
    if(el.id==='skip'){e.preventDefault();$('#content').focus();scrollTo(0,0);return;}
    if(el.hasAttribute('data-preset'))showMenuPreset(el);
    if(el.id==='search')search();
    if(el.matches('.feature-topic a')&&!e.ctrlKey&&!e.metaKey&&!e.shiftKey&&!e.altKey){
        const query=$('#feature-query').value;
        const expanded=$$('.feature-topic').flatMap((group,i)=>
            (query.trim()?group.hasAttribute('data-expanded'):group.open)?[i]:[]);
        history.replaceState({...history.state,feature:{hash:el.hash,query,expanded}},'');
    }
    if(el.id==='show-features'){
        const title=$('#features-title');
        title.focus({preventScroll:true});
        title.scrollIntoView({block:'start'});
    }
    if(el.id==='lang')changeLanguage();
    if(el.id==='theme'){
        const root=document.documentElement;
        root.dataset.theme=root.dataset.theme==='dark'?'light':'dark';
        pref('shell-theme',root.dataset.theme);
        header();
        $('#theme').focus();
    }
    if(el.id==='menu')el.setAttribute('aria-expanded',$('#primary').classList.toggle('open'));
    if(el.closest('.mobile-outline')&&el.matches('a'))el.closest('details').open=false;
    if(el.matches('.sideBtn'))el.setAttribute('aria-expanded',el.parentElement.classList.toggle('open'));
    if(el.hasAttribute('data-copy'))copy(el,el.closest('.codebox,.install,.member').querySelector('code').textContent);
    if(el.hasAttribute('data-link'))copy(el,location.href);
    if(el.hasAttribute('data-group')){
        for(const b of $$('[data-group]'))b.setAttribute('aria-pressed',el===b);
        filterRecipes();
    }
});
window.addEventListener('scroll',markToc,{passive:true});
window.addEventListener('hashchange',()=>{if($('#finder').open)$('#finder').close();render();});
render();
