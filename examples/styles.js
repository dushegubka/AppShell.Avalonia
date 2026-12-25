'use strict';
scenario('motion','Поменяйте время и начальное смещение. Запустите анимацию ещё раз, чтобы сравнить движение.|Change the duration and initial offset. Replay to compare the motion.',
    ()=>({slow:false,far:false}),
    (s,k)=>{if(k!=='play')s[k]=!s[k];},
    s=>{
        const duration=s.slow?640:240,offset=s.far?-64:-16;
        const source=recipes.find(r=>r.id==='motion').sections[0][2];
        return {html:row(button('slow','640 ms',s.slow),button('far','−64 DIP',s.far),button('play','Повторить|Replay'))+
            `<div class="motion-stage" style="--ms:${duration}ms;--from:${offset}px"><b>${t('Поиск документов|Find documents')}</b></div>`,
            code:source.replace('0:0:0.24','0:0:0.'+duration).replace('"-16"','"'+offset+'"'),
            reason:t('В первом кадре поле смещено вверх. В последнем оно полностью видно. В браузере движение приближённое и учитывает системную настройку уменьшения анимации.|The first frame starts above the resting position. The final frame is fully visible. The browser approximates the easing and honors reduced motion.')};
    });
function resourceAnchor(key){
    return 'key-'+key.replace(/[^\w.-]+/g,'-');
}
function resourcesTable(query=''){
    const rows=styleResources.filter(entry=>matches(entry.join(' '),query));
    if(!rows.length)return `<p>${T('Нет совпадений','No matches')}</p>`;
    return `<p class="resource-count">${T('Найдено','Matches')} · ${rows.length}</p><div class="resource-table">${rows.map(([file,type,key,value,usage])=>{
        const swatch=value.split(' · ').filter(c=>/^#[0-9a-f]{6,8}$/i.test(c)).map(c=>{
            const color=c.length===9?'#'+c.slice(3)+c.slice(1,3):c;
            return `<i style="background:${color}"></i>`;
        }).join('');
        const anchor=resourceAnchor(key);
        return `<div id="${anchor}"><div>${go('docs/resources/'+anchor,'<code>'+esc(key)+'</code>')}<br>${esc(t(usage))}<small>${esc(file)}</small></div>
        <div>${esc(type)}<br>${swatch}<code>${esc(value)}</code></div></div>`;
    }).join('')}</div>`;
}
function resourceIndex(){
    return `<div class="resource-filter">${inputBox('resourceq',T('Поиск ключа, значения или контрола','Search keys, values and controls'))}</div>
        <div id="resourceRows">${resourcesTable()}</div>`;
}
scenario('resources brand',
    'Смените палитру и тему. Выберите другой пункт, чтобы увидеть цвета текста и подложки при выделении.|Change palette and theme. Select another item to compare foreground and selection colors.',
    ()=>({dark:false,mint:false,item:0}),
    (s,k)=>{if(k==='dark'||k==='mint')s[k]=!s[k];else s.item=Number(k);},
    s=>{
        const [accent,selected]=s.mint?(s.dark?['#6EDAC5','#183D38']:['#086659','#D8F4EB']):
            s.dark?['#AAC0FF','#314D81']:['#465ADC','#D8E1FF'];
        return {html:row(button('mint','Мятная палитра|Mint palette',s.mint),button('dark','Dark',s.dark))+
            `<div class="palette" style="--fg:${accent};--fill:${selected};background:${s.dark?'#1B2236':'#fff'};color:${s.dark?'#F2F5FF':'#1B2643'}">${row(...['Планы|Plans','Модели|Models','Макеты|Layouts'].map((m,i)=>button(i,m,s.item===i)))}</div>`,
            code:`<ResourceDictionary x:Key="${s.dark?'Dark':'Light'}">
  <SolidColorBrush x:Key="Shell.Accent" Color="${accent}" />
  <SolidColorBrush x:Key="Shell.Selected" Color="${selected}" />
</ResourceDictionary>`,
            reason:t('Shell.Accent меняет цвет выделенного текста. Shell.Selected задаёт фон. Поместите оба варианта в ResourceDictionary.ThemeDictionaries.|Shell.Accent changes the selected foreground. Shell.Selected supplies the background. Place both variants inside ResourceDictionary.ThemeDictionaries.')};
    });
function menuComparison(kind) {
    const buttons=menuExamples.filter(v=>v.menu===kind).map((variant,i)=>{
        const theme=i?'Dark':'Light';
        const image=menuPhoto(variant,theme,kind==='Drawer'||(kind==='Rail'&&i===1));
        return `<button type="button" data-preset="${variant.id}" data-mode="${theme}">
            <img src="assets/screens/${image}.png" width="640" height="352" alt="" loading="lazy">
            <span>${esc(t(variant.title))} · ${T('Открыть XAML','View XAML')}</span>
        </button>`;
    });
    return `<div class="menu-comparison">${buttons.join('')}</div>`;
}
function showMenuPreset(el) {
    const lab=document.querySelector('[data-lab="menu-styles"]');
    const variant=menuExamples.find(x=>x.id===el.dataset.preset);
    const click=key=>lab.querySelector(`[data-act="${key}"]`).click();
    lab.querySelector('[data-reset]').click();
    click(variant.menu);
    click(variant.id);
    click(el.dataset.mode);
    if(variant.menu==='Rail'&&el.dataset.mode==='Dark')click('expand');
    click('window');
    const heading=lab.querySelector('.trial-code figcaption');
    heading.tabIndex=-1;
    heading.focus({preventScroll:true});
    heading.scrollIntoView({block:'center'});
}
const menuKinds=[...new Set(menuExamples.map(v=>v.menu))];
function menuCodeView(s,variant){
    const choices=[
        ['layout','Раскладка|Layout',menuLayout(variant)],
        ['brushes','Ресурсы|Resources',menuResources(variant)],
        ['item','Контейнер пункта|Item container',variant.container],
        ['window','Весь файл|Full file',menuWindow(variant,s.theme)]
    ].filter(x=>x[2]);
    const current=choices.find(x=>s.tab===x[0])||choices[0];
    const label=current[0]==='window'?'MainWindow.axaml':t(current[1])+' · XAML';
    return {html:row(...choices.map(([id,text])=>button(id,text,current[0]===id))),code:current[2],label};
}
function menuPreview(photo,description){
    return `<a class="menu-photo" target="_blank" rel="noopener" href="assets/screens/${photo}.png">
        <img src="assets/screens/${photo}.png" alt="${esc(description)}"></a>`;
}
function menuThemeButtons(theme){
    return row(button('Light','Светлая|Light',theme==='Light'),button('Dark','Тёмная|Dark',theme==='Dark'));
}
scenario('menu-styles',
    'Выберите вид меню, оформление и тему. Для копирования полного XAML с ресурсами выберите «Весь файл».|Choose a menu, style and theme. Select Full file to copy the variant with all its resources.',
    ()=>({variant:menuExamples[0],open:false,tab:'layout',theme:'Light'}),
    (s,k)=>{
        if(k===s.variant.menu||k===s.variant.id)return;
        if(k==='Light'||k==='Dark')s.theme=k;
        else if(k==='expand')s.open=!s.open;
        else {
            const variant=menuExamples.find(x=>x.id===k||x.menu===k);
            if(!variant){s.tab=k;return;}
            s.variant=variant;
            s.open=variant.menu==='Drawer';
            if(!variant.container&&s.tab==='item')s.tab='layout';
        }
    },s=>{
        const variant=s.variant;
        const kind=variant.menu;
        const styles=menuExamples.filter(v=>v.menu===kind);
        const expandable=kind==='Rail'||kind==='Drawer';
        const image=menuPhoto(variant,s.theme,s.open);
        const code=menuCodeView(s,variant);
        const caption=kind+' · '+t(variant.title)+' · '+(s.theme==='Light'?T('Светлая','Light'):T('Тёмная','Dark'))+(expandable?' · '+t(s.open?'Раскрыто|Expanded':'Свёрнуто|Collapsed'):'');
        return {html:row(...menuKinds.map(key=>button(key,key,key===kind)))+
            row(...styles.map(v=>button(v.id,v.title,v===variant)))+
            `<div class="lab-toolbar">${menuThemeButtons(s.theme)}${expandable?button('expand',s.open?'Свернуть|Collapse':'Раскрыть|Expand'):''}</div>`+
            menuPreview(image,caption)+code.html,code:code.code,label:code.label,reason:t(variant.note)};
    });
scenario('menu-design',
    'Переключите ширину одного окна и сравните меню. Во всех трёх снимках открыта одна и та же страница Orders.|Change the width of one window. All three captures show the same Orders page instance.',
    ()=>({width:420,theme:'Light',tab:'layout'}),
    (s,k)=>{
        if(k==='Light'||k==='Dark')s.theme=k;
        else if(/^\d+$/.test(k))s.width=Number(k);
        else s.tab=k;
    },s=>{
        const code=menuCodeView(s,{...adaptiveMenu,width:s.width});
        const kind=s.width<600?'Bar':s.width<900?'Rail':'Sidebar';
        const note={
            Bar:'До 600 DIP меню внизу. Подпись есть у выбранного раздела, место распределяется поровну.|Below 600 DIP the bottom bar gives each item the same space. Only the current section has a label.',
            Rail:'От 600 до 899 DIP активен Rail. При раскрытии меню появится поверх содержимого.|From 600 to under 900 DIP the rail expands over content.',
            Sidebar:'При ширине окна от 900 DIP боковая панель занимает 226 DIP. Её строки используют шаблон ProjectRow.|At 900 DIP and above the 226 DIP sidebar uses the ProjectRow template.'
        };
        return {html:row(...[420,680,920].map(w=>button(w,w+' DIP',w===s.width)))+
            menuThemeButtons(s.theme)+menuPreview(`menu-adaptive-${s.theme.toLowerCase()}-${s.width}`,`${kind} · ${s.width} DIP`)+code.html,
            code:code.code,label:code.label,reason:t(note[kind])};
    });
scenario('surface-styles grip',
    'Измените толщину ручки и радиус панели. Пунктиром отмечена область, за которую можно потянуть.|Change the line thickness and sheet radius. The dashed outline marks the grip.',
    ()=>({thick:false,round:true}),
    (s,k)=>s[k]=!s[k],
    s=>{
        const height=s.thick?7:4, radius=s.round?24:0;
        return {html:row(button('thick','Толстая ручка|Thick handle',s.thick),button('round','Скруглить|Rounded',s.round))+
              `<div class="grip-preview"><div style="border-radius:${radius}px ${radius}px 0 0"><div><i style="height:${height}px"></i></div>Thumb · 48 DIP</div></div>`,
              code:`<CornerRadius x:Key="AppShell.Overlay.BottomSheetCornerRadius">${radius},${radius},0,0</CornerRadius>
<ControlTheme x:Key="AppShell.Overlay.BottomSheetHandleTheme" TargetType="Border">
  <Setter Property="Width" Value="42" />
  <Setter Property="Height" Value="${height}" />
  <Setter Property="HorizontalAlignment" Value="Center" />
  <Setter Property="Background" Value="{DynamicResource Shell.Accent}" />
  <Setter Property="CornerRadius" Value="4" />
  <Setter Property="Margin" Value="0,0,0,12" />
</ControlTheme>`,
              reason:t('При любой толщине ручки высота области захвата равна 48 DIP. Пунктир виден только на схеме.|The grip area stays 48 DIP high at either handle thickness. Only the diagram shows the dashed outline.')};
    });

scenario('custom-menu',
    'Сравните шаблоны, переключите тему и выберите действие в каждом окне. Вкладка «Весь файл» содержит готовый MainWindow.axaml.|Compare the templates, switch themes and try the actions in each window. Full file contains a complete MainWindow.axaml.',
    ()=>({layout:'custom',theme:'Light',step:0,tab:'template'}),
    (s,k)=>{
        if(customCases.some(([key])=>key===k)){
            s.layout=k;
            s.step=0;
        }else if(['Light','Dark'].includes(k))s.theme=k;
        else if(k==='template'||k==='window')s.tab=k;
        else s.step=Number(k);
    },s=>{
        const layout=s.layout;
        const actions={
            custom:['Routes','Tickets'],
            steps:['1 · Customer','2 · Delivery'],
            launcher:['Все комнаты|All rooms','Living room'],
            desk:['Overview','Audit','Audit + Services']
        }[layout];
        const description={
            custom:'Пульт и страница находятся в одном Grid. После подтверждения выбора `SelectedSection` определяет, какой пункт подсветить.|The dock shares a Grid with the page. Its highlight follows the committed SelectedSection.',
            steps:'Цвет номера показывает текущий раздел. Выбор любого этапа разрешён. Правила прохождения задаёт приложение.|A numbered circle highlights the current section. Every step is reachable. The app supplies any validation rules.',
            launcher:'Сетка — отдельный начальный раздел. Кнопка All rooms выбирает его снова и возвращает к плиткам.|The grid is a dedicated home section. All rooms selects it again to reveal the tiles.',
            desk:'Нажмите Audit, затем смените раздел слева. Инспектор останется открытым.|Select Audit, then switch sections on the left. The inspector stays open.'
        };
        const file=customWindow(layout,s.theme);
        const title=customCases.find(([key])=>layout===key)[1];
        const photo=`redraw-${layout}-${s.theme.toLowerCase()}${['','-next','-both'][s.step]}`;
        return {
            html:row(...customCases.map(([key,label])=>button(key,label,key===layout)))+
                menuThemeButtons(s.theme)+row(...actions.map((action,i)=>button(i,action,s.step===i)))+
                menuPreview(photo,t(title)+' · '+t(actions[s.step]))+
                row(button('template','Шаблон|Template',s.tab==='template'),button('window','Весь файл|Full file',s.tab==='window')),
            code:s.tab==='window'?file:customTemplates[layout],
            label:s.tab==='window'?'MainWindow.axaml':t('Содержимое ControlTemplate|Inside ControlTemplate'),
            reason:t(description[layout])
        };
    });
