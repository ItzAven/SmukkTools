'use strict';
(()=>{
 const {root,id}=document.body.dataset;
 const a=document.querySelector('a.download');
 document.querySelectorAll('nav a').forEach(link=>link.addEventListener('click',()=>{
   if(!link.hreflang)try{localStorage.setItem('smukk.lang',JSON.stringify(document.documentElement.lang))}catch{}
 }));
 document.querySelector('[hreflang]:is(a)')?.addEventListener('click',e=>{
   try{localStorage.setItem('smukk.lang',JSON.stringify(e.currentTarget.hreflang))}catch{}
 });
 if(!a)return;
 const target=a.href;
 a.removeAttribute('href');
 const label=a.textContent;
 a.textContent=document.documentElement.lang==='hu'?'Betöltés…':'Loading…';
 const stop=()=>a.replaceWith(document.createTextNode(document.documentElement.lang==='hu'?'A letöltés jelenleg nem ellenőrizhető.':'Download could not be verified.'));
 fetch(root+'programs.json',{cache:'no-store'}).then(r=>r.json()).then(async list=>{
   const t=list.find(x=>x.id===id&&!x.hidden);
   if(!t||new URL(t.url,new URL(root,location.href)).href!==target)return stop();
   if(t.sha256){
     if(!document.querySelector('#security code')?.textContent.endsWith(t.sha256))return stop();
     const m=/^https:\/\/github.com\/([^/]+\/[^/]+)\/releases\/download\/([^/]+)\//.exec(target);
     if(m)try{
       const r=await fetch('https://api.github.com/repos/'+m[1]+'/releases/tags/'+m[2],{credentials:'omit',signal:AbortSignal.timeout(4500)});
       if(r.ok){
         const asset=(await r.json()).assets.find(x=>x.browser_download_url===target);
         if(!asset||asset.digest&&asset.digest.toLowerCase()!=='sha256:'+t.sha256.toLowerCase())return stop();
       }
     }catch{}
   }
   a.textContent=label; a.href=target;
 }).catch(stop);
})();
