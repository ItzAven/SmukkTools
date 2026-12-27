'use strict';
const SEO=(()=>{
 const site='https://itzaven.github.io/SmukkTools/';
 const fixed={
 '37fc94a4-b3d3-4e67-9708-939f28ef1494':'smukk-sight',
 '753cb390-cebb-4d47-8a04-215f0c67ef6f':'brave-password-fix',
 '53af8868-44f0-4e1c-bcff-c8ef097a43bc':'smukk-island',
 'bcebaf2a-11bc-46bd-aa3f-007da6967c43':'brave-fix',
 'b84e7078-dcc0-4c80-8783-7fce06580040':'controllerx'};
 const slug=t=>Object.hasOwn(fixed,t.id)?fixed[t.id]:/^[a-z0-9][a-z0-9-]{0,80}$/.test(t.slug||'')?t.slug:
 t.name.normalize('NFKD').replace(/[\u0300-\u036f]/g,'').toLowerCase().replace(/[^a-z0-9]+/g,'-').slice(0,65).replace(/^-|-$/g,'')||'app';
 const path=(t,hu=false)=>'apps/'+slug(t)+'/'+(hu?'hu/':'');
 const esc=v=>String(v??'').replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;').replaceAll('"','&quot;').replaceAll("'",'&#39;');
 const hash=t=>/^[a-f0-9]{64}$/i.test(t.sha256);
 const requirements={
 'smukk-sight':'Windows 10 / 11 x64 · Microsoft Edge WebView2 Runtime',
 'brave-fix':'Windows 10 / 11 x64 · .NET 8 Desktop Runtime x64 · WebView2 · Brave',
 'brave-password-fix':'Windows · Brave',
 'smukk-island':'Windows · .NET 8 Desktop Runtime x64',
 controllerx:'Windows 10 / 11 · .NET Framework 4.8'};
 const questions={
 'smukk-sight':['Can I use the designer online?','Use the browser designer to export a PNG. The desktop overlay requires Windows.','Használható böngészőben?','A tervező böngészőben is exportál PNG-t. A játék fölötti megjelenítéshez Windows kell.'],
 'brave-fix':['Which Brave tool should I use?','Choose Brave Fix for multiple policies and a graphical interface. Brave Password Fix only manages password saving.','Melyik Brave eszközt válasszam?','A Brave Fix grafikus felületen több házirendet kezel. A Brave Password Fix csak a jelszómentést állítja.'],
 'brave-password-fix':['Can it recover lost passwords?','No. It changes the password saving policy. Save your work because applying changes closes Brave.','Visszaállítja az elveszett jelszavakat?','Nem. A jelszómentés házirendjét módosítja. Előbb mentsd a munkád, mert a változtatás bezárja a Brave-et.'],
 'smukk-island':['Where can I adjust the appearance?','Open Settings on the island and choose Appearance to change the theme and scale.','Hol módosíthatom a megjelenést?','A szigeten a Settings, majd az Appearance menüben állítható a téma és a méret.'],
 controllerx:['What should I check before using a virtual controller?','Check the required driver in the app guide and review the current security report before running the file.','Mit ellenőrizzek a virtuális kontroller használata előtt?','Nézd meg az útmutatóban az illesztőprogram követelményeit és futtatás előtt ellenőrizd a biztonsági jelentést.']};
 function render(t,hu){
 const l=(en,h)=>hu?h:en, lang=l('en','hu'), root=hu?'../../../':'../../', key=slug(t);
 const url=site+path(t,hu), name=esc(t.name), version=esc(t.version), desc=l(t.description,t.descriptionHu||t.description);
 const usage=l(t.usage,t.usageHu||t.usage), notes=l(t.notes,t.notesHu||t.notes);
 const os=l(t.system,t.systemHu||t.system)||(Object.hasOwn(requirements,key)?requirements[key]:'')||'Windows';
 const src=sourceData(t), title=name+' '+version+' – '+l('Download & guide','Letöltés és útmutató')+' | SmukkTools';
 const loc=s=>esc(s.startsWith('https://')?s:root+s);
 const link=(u,label)=>u?'<a href="'+loc(u)+'">'+label+' ↗</a>':'';
 const report=hash(t)&&(t.vtReportHash===t.sha256.toLowerCase()||t.sha256==='dfbe9d7cc9b1a9df59b32506ce5a0d482f836cb8d0abc79fd4e2e958ec3218eb');
 const faq=Object.hasOwn(questions,key)?questions[key]:['What does '+t.name+' do?',t.description,'Mire használható a '+t.name+'?',desc];
 const ld={'@context':'https://schema.org','@type':'SoftwareApplication',name:t.name,url,inLanguage:lang,description:desc,softwareVersion:t.version,operatingSystem:'Windows',softwareRequirements:os,applicationCategory:'UtilitiesApplication',offers:{'@type':'Offer',price:'0',priceCurrency:'USD'},image:site+'assets/smukktools-social.jpg'};
 const icon=validPicture(t.iconImage)?t.iconImage:/brave/i.test(t.name)?'assets/brave.svg':'assets/mark.svg';
 const video=validMovie(t.video);
 const posters={'smukk-sight':'sight-demo.jpg','brave-password-fix':'brave-demo.jpg'};
 if(Object.hasOwn(posters,key))ld.image=site+'assets/'+posters[key];
 const poster=validPicture(t.coverImage)?(t.coverImage.startsWith('data:')?t.coverImage:loc(t.coverImage)):'';
 const videoPoster=poster?' poster="'+poster+'"':'';
 if(t.sourceLicense&&src.openSource)ld.license=t.sourceLicense;
 const warning=t.sha256==='dfbe9d7cc9b1a9df59b32506ce5a0d482f836cb8d0abc79fd4e2e958ec3218eb';
 return `<!doctype html>
<html lang="${lang}"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>${title}</title><meta name="description" content="${esc(desc)}">
<link rel="canonical" href="${url}">
${['en','hu','x-default'].map(x=>'<link rel="alternate" hreflang="'+x+'" href="'+site+path(t,x==='hu')+'">').join('\n')}
<meta property="og:url" content="${url}"><meta property="og:site_name" content="SmukkTools"><meta property="og:title" content="${title}">
<meta property="og:type" content="website"><meta property="og:locale" content="${l('en_US','hu_HU')}"><meta property="og:description" content="${esc(desc)}"><meta property="og:image" content="${ld.image}">
<meta name="twitter:card" content="summary_large_image">
<link rel="icon" href="${root}assets/mark.svg"><link rel="stylesheet" href="${root}product.css?v=3.6">
<script type="application/ld+json">${JSON.stringify(ld).replaceAll('<','\\u003c')}</script>
<script defer src="${root}product.js?v=3.6"></script><script defer src="${root}analytics.js?v=3.6"></script></head>
<body data-tool="${key}" data-root="${root}" data-id="${esc(t.id)}">
<header><a href="${root}"><img width="30" height="30" src="${root}assets/mark.svg" alt="">SmukkTools</a><nav><a href="${root}library.html">← ${l('Library','Eszköztár')}</a><a href="${hu?'../':'hu/'}" hreflang="${l('hu','en')}">${l('HU','EN')}</a></nav></header>
<main><section class="intro"><div><div class="meta"><img width="54" height="54" alt="" src="${icon.startsWith('data:')?icon:loc(icon)}"> WINDOWS &nbsp; / &nbsp; ${esc(t.type)} &nbsp; / &nbsp; ${version}</div>
<h1>${name}</h1><p>${esc(desc)}</p>
${warning?'<p class="warn">'+l('Security vendors have flagged this build. Review the report before downloading.','Vírusirtók jelezték ezt a kiadást. Letöltés előtt nézd meg a jelentést.')+'</p>':''}
<div class="links">${safeUrl(t.url)&&!wrongFile(t)?'<a class="download" href="'+loc(t.url)+'">'+l('Download','Letöltés')+' ↓</a>':''}<a href="#security">${l('Verify file','Ellenőrzés')}</a>${t.webDesigner?link('sight/',l('Try online','Kipróbálom')):''}</div></div>
${video?'<video aria-label="'+name+' demo" playsinline controls preload="metadata"'+videoPoster+' src="'+loc(t.video)+'"></video>':'<img class="art" alt="" src="'+root+'assets/smukktools-social.jpg">'}</section>
<div class="columns"><article><h2>${l('Getting started','Első lépések')}</h2>
${usage?usage.split(/\n+/).map(line=>'<p>'+esc(line)+'</p>').join(''):'<p>'+esc(desc)+'</p>'}
${notes?'<h2>'+l('Release notes','Kiadási megjegyzések')+'</h2><p>'+esc(notes)+'</p>':''}
<h2>${l('FAQ','Gyakori kérdések')}</h2>
<details><summary>${esc(faq[hu?2:0])}</summary><p>${esc(faq[hu?3:1])}</p></details>
<details><summary>${l('How do I verify the download?','Hogyan ellenőrizhetem a letöltést?')}</summary><p>${l('Select your file in the local checker. A matching SHA-256 confirms identity, not safety.','Válaszd ki a fájlt a helyi ellenőrzőben. Az egyező SHA-256 az azonosságot igazolja, a biztonságot nem.')}</p></details></article>
<aside id="security"><h2>${l('Requirements','Rendszerkövetelmények')}</h2><p>${esc(os)}</p>
<h2>${l('File verification','Fájlellenőrzés')}</h2>
${hash(t)?'<code>SHA-256 · '+t.sha256+'</code>':'<p>'+l('No published checksum.','Nincs közzétett hash.')+'</p>'}
${report?link('https://www.virustotal.com/gui/file/'+t.sha256,'VirusTotal'):''}
${link('#verify',l('Local file check','Helyi fájlellenőrzés'))}
${link(src.sourceUrl,l('View source','Forráskód'))}${link(src.sourceZip,l('Source ZIP','Forrás ZIP'))}</aside></div></main>
<footer>© SmukkTools · 3.6</footer></body></html>`;
 }
 function generate(list){
 const files={}, live=list.filter(t=>!t.hidden), sums=[], pages=['','library.html','sight/','apps/'];
 let links='';
 for(const t of live){
 for(const hu of [false,true]){
 const dir=path(t,hu);
 if(pages.includes(dir))throw Error('Duplicate URL / Azonos cím: '+dir);
 pages.push(dir);files[dir+'index.html']=render(t,hu);
 }
 links+='<li><a href="'+slug(t)+'/">'+esc(t.name)+'</a> · <a lang="hu" href="'+slug(t)+'/hu/">Magyar</a><p>'+esc(t.description)+'</p></li>';
 if(hash(t)&&safeUrl(t.url)&&!wrongFile(t))sums.push(t.sha256.toLowerCase()+'  '+decodeURIComponent(t.url.split('/').pop()).replace(/[\\/\r\n\0]/g,'_'));
 }
 files['apps/index.html']='<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Windows apps | SmukkTools</title><link rel="canonical" href="'+site+'apps/"><link rel="stylesheet" href="../product.css"><main><a href="../library.html">← Library</a><h1>Windows apps</h1><ul>'+links+'</ul></main></html>';
 files['SHA256SUMS.txt']=sums.join('\n')+'\n';
 files['sitemap.xml']='<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n'+pages.map(x=>'  <url><loc>'+site+x+'</loc></url>').join('\n')+'\n</urlset>\n';
 return files;
 }
 return {slug,path,generate};
})();
