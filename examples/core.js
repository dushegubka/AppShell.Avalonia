'use strict';
window.labs=Object.create(null);

function scenario(keys,task,create,act,draw){
    for(const key of keys.split(' ')){
        if(labs[key])throw Error('Duplicate example '+key);
        labs[key]={task,create,act,draw};
    }
}

function button(key,label,active,disabled=false,ico=''){
    const flag=active===undefined?'':` aria-pressed="${active}"`;
    return `<button type="button" data-act="${key}"${flag}${disabled?' disabled':''}>${ico?icon(ico,16):''}${esc(t(label))}</button>`;
}

function choices(keys,task,variants){
    scenario(keys,task,()=>({index:0}),(state,key)=>state.index=Number(key),state=>{
        const [,trace,code,reason]=variants[state.index];
        const buttons=variants.map(([title],i)=>button(i,title,i===state.index)).join('');
        return {html:`<div class="experiment-buttons">${buttons}</div>${timeline(trace)}`,code,reason:t(reason)};
    });
}

function timeline(labels){
    return `<div class="sequence">${labels.map(x=>`<span>${esc(t(x))}</span>`).join('')}</div>`;
}
function row(...buttons){return `<div class="experiment-buttons">${buttons.join('')}</div>`;}
function textField(key,label,value){
    return `<label class="trial-field">${esc(t(label))}<input data-edit="${key}" autocomplete="off" maxlength="60" type="text" value="${esc(value)}"></label>`;
}
function demoCard(heading,body){
    return `<div class="trial-card"><strong>${esc(t(heading))}</strong><div>${body}</div></div>`;
}
function quote(value){return JSON.stringify(value);}
function experiment(key){
    const sample=labs[key];
    return `<section class="experiment" data-lab="${key}" aria-label="${T('Интерактивный пример','Interactive example')}">
      <div class="trial-heading"><strong>${icon('terminal',17)}${T('Попробуйте','Try it')}</strong>
      <button type="button" data-reset>${T('Сбросить','Reset')}</button></div>
      ${sample.task?`<p class="task">${esc(t(sample.task))}</p>`:''}
      <div class="trial-stage"></div>
      ${key==='debounce'?'<div class="lab-history" role="status" aria-atomic="true"></div><div class="trial-output"></div>':'<div class="trial-output" aria-live="polite" aria-atomic="true"></div>'}
      ${key==='custom-menu'?`<details class="design-code"><summary>${T('Показать XAML','Show XAML')}</summary><div class="trial-code"></div></details>`:'<div class="trial-code"></div>'}
      <small class="trial-caption">${key==='custom-menu'?T('Кнопки переключают снимки, сделанные в Avalonia Headless после каждого действия.','The buttons switch between screenshots captured in Avalonia Headless after each action.'):['menu-design','menu-styles'].includes(key)?T('Снимки из Avalonia Headless. Нажмите на снимок, чтобы открыть его в полном размере. После запуска примера раскройте Rail или Drawer кнопкой меню.','Captured with Avalonia Headless. Select a screenshot to see it full size. In the running app, expand Rail or Drawer using the menu button.'):['start','toolkit'].includes(key)?T('Снимки OrderDesk на Windows в светлой теме.','Captured in OrderDesk on Windows using the light theme.'):T('В браузере показана имитация. Запускайте код примера в проекте Avalonia.','Browser simulation. Run the C# example in an Avalonia project.')}</small></section>`;
}
function attachLab(root){
    const model=labs[root.dataset.lab];
    const stage=root.querySelector('.trial-stage');
    const result=root.querySelector('.trial-output');
    const status=root.querySelector('.lab-history[role="status"]');
    const code=root.querySelector('.trial-code');
    let state=model.create();
    let timer;
    function paint(){
        const el=document.activeElement;
        const field=stage.contains(el)?el.dataset.edit:null;
        const sel=stage.contains(el)?el.dataset.act:null;
        const frame=model.draw(state);
        clearTimeout(timer);
        if(frame.delay)timer=setTimeout(()=>{
            if(!root.isConnected)return;
            model.act(state,'send');
            paint();
        },frame.delay);
        // Keep the text editor attached during input so that IME, undo and selection survive.
        if(field){
            const fresh=document.createElement('template');
            fresh.innerHTML=frame.html;
            const editor=el.closest('.trial-field');
            const replacement=fresh.content.querySelector(`[data-edit="${field}"]`)?.closest('.trial-field');
            if(editor?.parentNode===stage && replacement?.parentNode===fresh.content){
                while(editor.previousSibling)editor.previousSibling.remove();
                while(editor.nextSibling)editor.nextSibling.remove();
                while(replacement.previousSibling)editor.before(fresh.content.firstChild);
                while(replacement.nextSibling)editor.after(fresh.content.lastChild);
            }else stage.innerHTML=frame.html;
        }else stage.innerHTML=frame.html;
        if(status && status.textContent!==frame.status)status.textContent=frame.status;
        if(!status || !result.hasChildNodes())result.innerHTML=rich(frame.reason);
        if(!model.codeInArticle){
            code.innerHTML=placedCode(frame.code,labPlace(root.dataset.lab,frame,state),frame.code.trim().startsWith('<Window '));
        }
        const focus=field?stage.querySelector(`[data-edit="${field}"]`):sel?stage.querySelector(`[data-act="${sel}"]`):null;
        if(focus&&!focus.disabled){
            focus.focus({preventScroll:true});
        }else if(sel)stage.querySelector('button:not(:disabled),input')?.focus({preventScroll:true});
    }
    root.addEventListener('click',event=>{
        const b=event.target.closest('button');
        if(!b||b.disabled)return;
        if(b.hasAttribute('data-reset'))state=model.create();
        else if(b.hasAttribute('data-act')){
            model.act(state,b.dataset.act);
            if(root.dataset.lab==='custom-menu'&&['template','window'].includes(b.dataset.act))
                root.querySelector('.design-code').open=true;
        }
        else return;
        paint();
    });
    root.addEventListener('input',event=>{
        const {target}=event;
        if(!target.dataset.edit||event.isComposing)return;
        model.act(state,target.dataset.edit,target.value);
        paint();
    });
    paint();
}
