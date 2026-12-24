'use strict';

// Offline ZIP, method 0 (stored). Only the small UTF-8 teaching sources are exported.
function courseArchive(files) {
    const encoder=new TextEncoder();
    const parts=[], index=[];
    let offset=0, size=0;
    for(const [path,source] of Object.entries(files)){
        const name=encoder.encode('PocketLedger/'+path);
        const data=encoder.encode(source+'\n');
        let crc=0xffffffff;
        for(const byte of data){
            crc^=byte;
            for(let i=0;i<8;i++)crc=(crc>>>1)^((crc&1)?0xedb88320:0);
        }
        const head=new DataView(new ArrayBuffer(30));
        head.setUint32(0,0x04034b50,true);
        head.setUint16(4,20,true);
        head.setUint16(6,0x800,true);
        head.setUint16(12,33,true);
        head.setUint32(14,~crc,true);
        head.setUint32(18,data.length,true);
        head.setUint32(22,data.length,true);
        head.setUint16(26,name.length,true);
        const entry=new DataView(new ArrayBuffer(46));
        entry.setUint32(0,0x02014b50,true);
        entry.setUint16(4,20,true);
        new Uint8Array(entry.buffer).set(new Uint8Array(head.buffer,4),6);
        entry.setUint32(42,offset,true);
        index.push(entry,name);
        parts.push(head,name,data);
        offset+=30+name.length+data.length;
        size+=46+name.length;
    }
    const end=new DataView(new ArrayBuffer(22));
    end.setUint32(0,0x06054b50,true);
    end.setUint16(8,index.length/2,true);
    end.setUint16(10,index.length/2,true);
    end.setUint32(12,size,true);
    end.setUint32(16,offset,true);
    return new Blob([...parts,...index,end],{type:'application/zip'});
}

function downloadCourse(options){
    const files=courseProject(15,options);
    const link=document.createElement('a');
    link.download='PocketLedger-'+(options.toolkit?'Toolkit':options.di?'DI':'CSharp')+
        (options.di&&options.toolkit?'-DI':'')+'.zip';
    link.href=URL.createObjectURL(courseArchive(files));
    document.body.append(link);
    link.click();
    link.remove();
    setTimeout(()=>URL.revokeObjectURL(link.href),30000);
}
