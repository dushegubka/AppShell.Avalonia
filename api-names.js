'use strict';
const apiNameCache = new WeakMap();
let declaredTypes;
function namespaceEnd(token){
    declaredTypes??=new Set(window.apiIndex.map(item=>'AppShell.Avalonia.'+item.name.split('<')[0]));
    let end=token.lastIndexOf('.');
    while(end>0&&declaredTypes.has(token.slice(0,end)))end=token.lastIndexOf('.',end-1);
    return end;
}
function apiNames(type){
    if(apiNameCache.has(type))return apiNameCache.get(type);
    const imports=new Set();
    function shorten(source){
        if(source.includes('[OverloadResolutionPriority('))imports.add('System.Runtime.CompilerServices');
        return source.replace(/"(?:\\.|[^"\\])*"|\b(?:AppShell\.Avalonia|Avalonia|System|Microsoft|CompiledAvaloniaXaml)(?:\.[\w!]+)+/g,token=>{
            if(token.startsWith('"'))return token;
            // Keep nested types together. Generic owners stop at '<' in the expression above.
            const boundary=namespaceEnd(token);
            const ns=token.slice(0,boundary);
            if(ns!=='CompiledAvaloniaXaml')imports.add(ns);
            return token.slice(boundary+1);
        });
    }
    const signature=shorten(type.signature);
    const members=type.members.map(shorten);
    const directives=Array.from(imports).sort().map(ns=>`using ${ns};`);
    const value={signature,members,imports:directives.join('\n')};
    apiNameCache.set(type,value);
    return value;
}
