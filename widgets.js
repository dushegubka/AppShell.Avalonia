'use strict';
const modes=[
    [0,'Bar','Bottom'],[540,'Drawer','Right'],[680,'Tabs','Top'],[880,'Rail','Left'],[1040,'Sidebar','Left']
];
const menuCode='<shell:AppShell.NavigationLayouts>\n'+modes.map(([from,kind,side])=>
    `  <shell:NavigationLayout MinWidth="${from}"\n      Menu="${kind}" Placement="${side}" />`).join('\n')+'\n</shell:AppShell.NavigationLayouts>';
function widget(name){
    if(name==='layouts')return `<div class="sim" data-sim>
      <div class="sandbox"><div class="picks">${modes.map(([from,mode],i)=>`<button data-size="${[390,600,760,940,1200][i]}">${mode}</button>`).join('')}</div>
      <div class="view"><div class="window"></div></div>
      <div class="size"><label>${T('Ширина','Width')}<input type="range" min="320" max="1400" step="10" value="940" list="layout-thresholds"></label><output>940 DIP</output></div>
      <datalist id="layout-thresholds">${modes.slice(1).map(([from,mode])=>`<option value="${from}" label="${mode}"></option>`).join('')}</datalist></div>
      <div class="sampleCode">${placedCode(menuCode,'MainWindow.axaml · AppShell')}</div></div>`;
}
function initWidgets(){
    for(const root of $$('[data-sim]')){
        const box=root.querySelector('.window'), slider=root.querySelector('input');
        const values=root.querySelectorAll('.sampleCode pre code .str');
        const items=[['docs',T('Файлы','Files')],['star',T('Избранное','Starred')],['settings',T('Настройки','Settings')]];
        let selected=0,expanded=false;
        function draw() {
            const w=Number(slider.value),[,mode]=modes.filter(m=>m[0]<=w).pop();
            root.querySelector('output').value=w+' DIP';
            root.querySelectorAll('[data-size]').forEach(b=>b.setAttribute('aria-pressed',b.textContent===mode));
            box.className='window '+mode+(expanded?' expanded':'');
            const progress=(w-Number(slider.min))/(Number(slider.max)-Number(slider.min));
            box.style.setProperty('--progress',progress);
            values.forEach(value=>value.classList.toggle('active-menu',value.textContent===`"${mode}"`));
            const title=items[selected][1];
            box.innerHTML=`<div class="mocktop"><i></i><i></i><i></i><b>${mode}</b>${mode==='Drawer'?`<button aria-expanded="${expanded}" aria-label="${T('Меню','Menu')}" data-draw>${icon('menu',16)}</button>`:''}</div>
            <div class="mockbody"><div class="mocknav">${items.map(([ico,label],i)=>`<button data-item="${i}" title="${label}" aria-label="${label}" aria-pressed="${i===selected}">${icon(ico,17)}<span>${label}</span></button>`).join('')}</div>
            <div class="mockcontent"><b>${title}</b>${[0,1,2].map(n=>`<div class="wire tone${(selected+n)%3}"><i></i><div></div></div>`).join('')}</div></div>`;
        }
        slider.oninput=()=>{expanded=false;draw();};
        root.onclick=e=>{
            const b=e.target.closest('button');
            if(!b||b.hasAttribute('data-copy'))return;
            if(b.dataset.size){slider.value=b.dataset.size;expanded=false;}
            if(b.hasAttribute('data-item')){selected=Number(b.dataset.item);expanded=false;}
            if(b.hasAttribute('data-draw'))expanded=!expanded;
            draw();
            if(!b.isConnected)box.querySelector(modeButton())?.focus({preventScroll:true});
        };
        function modeButton(){return box.classList.contains('Drawer')?'[data-draw]':`[data-item="${selected}"]`;}
        draw();
    }
}
