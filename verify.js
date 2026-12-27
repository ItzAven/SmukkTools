'use strict';

function designerUrl() {
  return location.protocol === 'file:' ? 'sight/index.html' : 'sight/';
}
$('quick-designer').href = designerUrl();

// A source snapshot belongs to a specific build. Never attach it to a new file by name alone.
const sourceSnapshots = new Map([
  ['bfb452b354ee8e0bdbbd7cd4b8a4fc2da7aaae62defa36cdc9c45b9564a75061',
    ['source/SmukkSight-3.0-reference.zip', 'Reference code (ZIP)', 'Referenciakód (ZIP)']],
  ['3b6e41a19a34aa6b1c5fdce48b78fef07fa34317415114ff57383449c7e7dad3',
    ['source/Brave.fix.bat.txt', 'Read batch file', 'Szkript olvasása']],
]);
const hasHash = tool => /^[a-f0-9]{64}$/i.test(tool.sha256);
function digestChanged(tool) {
  const digest = releaseOf(tool, liveAssets)?.digest;
  return hasHash(tool) && /^sha256:[a-f0-9]{64}$/i.test(digest) &&
    digest.toLowerCase() !== 'sha256:' + tool.sha256.toLowerCase();
}
function warningText() {
  return tr('GitHub reports a different checksum. Do not run this file.',
            'A GitHub eltérő ellenőrzőösszeget jelez. Ne futtasd a fájlt.');
}
function evidenceLinks(tool) {
  if (!hasHash(tool)) return null;
  const hash = tool.sha256.toLowerCase();
  const links = el('div', {className:'proof-links'});
  const source = sourceSnapshots.get(hash);
  if (source && !sourceData(tool).sourceUrl && !Object.hasOwn(tool,"sourceUrl")) {
    const link = el('a', {href:source[0], target:'_blank', rel:'noopener noreferrer'}, tr(source[1],source[2]));
    if (source[0].endsWith('.zip')) link.download = 'SmukkSight-3.0-reference.zip';
    links.append(link);
  }
  if (!digestChanged(tool) && tool.vtReportHash === hash) {
    links.append(el('a', {
      href: 'https://www.virustotal.com/gui/file/' + hash,
      target:'_blank', rel:'noopener noreferrer'
    },tr('VirusTotal report','VirusTotal-jelentés'),icon('external')));
  } else {
    links.append(el('span',{className:'proof-info'},tr(
      'No VirusTotal report linked. Compare the downloaded file with the listed SHA-256.',
      'Nincs csatolt VirusTotal-jelentés. A letöltött fájlt a Fájl ellenőrzése gombbal hasonlíthatod össze.'
    )));
  }
  if (digestChanged(tool)) links.append(el('strong',{className:'changed'},warningText()));
  return links;
}

function decodeName(url) {
  const name = url.split('/').pop().split(/[?#]/)[0];
  try { return decodeURIComponent(name); } catch { return name; }
}
const checkable = list => list.filter(tool => safeUrl(tool.url) && hasHash(tool));
function refreshWarnings(list) {
  checkable(list).forEach((tool,i) => {
    if (!digestChanged(tool)) return;
    const modal = $('info-content');
    if (modal.dataset.id === tool.id && !modal.querySelector('.changed'))
      modal.querySelector('.proof-links')?.append(el('strong',{className:'changed'},warningText()));
  });
  if(!catalog) paintCheck();
}

let chosen='', actual='', filename='', checking=false, failed=false;
function paintCheck(){
  const tool=items.find(x=>x.id===chosen);
  const out=$('comparison'), box=$('selected-app');
  if(!out)return;
  box.replaceChildren();
  out.className='';
  out.textContent=checking?tr('Calculating…','Számítás…'):failed?tr('Cannot read this file. Maximum size 128 MB.','Nem sikerült beolvasni. A mérethatár 128 MB.'):'';
  if(actual){
    out.append(el('strong',{},filename),el('code',{},actual));
    const match=checkable(items).find(x=>x.sha256.toLowerCase()===actual);
    if(tool && digestChanged(tool)) out.append(el('p',{className:'changed'},warningText()));
    else if(tool && hasHash(tool)){
      const ok=tool.sha256.toLowerCase()===actual;
      out.append(el('p',{className:ok?'matches':'changed'},ok?tr('Match for ','Egyezés • ')+title(tool):tr('Different hash. Do not run this file.','Eltérő hash. Ne futtasd a fájlt.')));
    }else if(!tool && match && !digestChanged(match))out.append(el('p',{className:'matches'},tr('Match for ','Egyezés • ')+title(match)));
    else out.append(el('p',{},tr('No verified match.','Nincs igazolt egyezés.')));
  }
  if(!tool)return;
  box.append(identity(tool),el('p',{},desc(tool)));
  if(hasHash(tool))box.append(el('code',{},'SHA-256 · '+tool.sha256),evidenceLinks(tool));
  else box.append(el('p',{},tr('No checksum listed.','Nincs közzétett hash.')));
  const src=sourcePanel(tool);
  if(src)box.append(src);
  box.append(el('button',{type:'button',className:'btn',onclick:()=>showInfo(tool)},tr('Full details & instructions','Részletek és útmutató'),icon('right')));
}
function renderProofs(list){
  $('verify').hidden=!list.length;
  const file=el('input',{type:'file',hidden:true});
  const pick=el('button',{type:'button',className:'hash-btn',onclick:()=>file.click()},icon('shield'),tr('Choose file','Fájl kiválasztása'),el('small',{},'SHA-256'));
  const prompt=tr('Choose an app','Alkalmazás kiválasztása');
  const select=el('select',{id:'choose-app',ariaLabel:prompt},new Option(prompt,''),...list.map(x=>new Option(title(x)+' · '+x.version,x.id)));
  select.value=chosen;
  select.onchange=()=>{chosen=select.value;paintCheck()};
  file.onchange=async()=>{
    const f=file.files[0];file.value='';
    if(!f||checking)return;
    checking=true;actual='';failed=false;filename=f.name;paintCheck();
    try{
      if(f.size>128*1024*1024)throw Error();
      const bytes=await crypto.subtle.digest('SHA-256',await f.arrayBuffer());
      actual=Array.from(new Uint8Array(bytes),n=>n.toString(16).padStart(2,'0')).join('');
    }catch{failed=true}finally{checking=false;paintCheck()}
  };
  const lines=checkable(list).map(x=>x.sha256+'  '+decodeName(x.url).replace(/[\r\n]/g,'_')).join('\n');
  $('proofs').replaceChildren(
    el('div',{className:'check-side'},pick,file,el('div',{id:'comparison',role:'status'}),
      el('p',{},tr('Checked on your device. A matching hash does not guarantee safety.','A fájl a gépeden marad. Az egyező hash önmagában nem jelent biztonságot.')),
      el('a',{href:'data:text/plain;charset=utf-8,'+encodeURIComponent(lines),download:'SHA256SUMS.txt'},tr('Download SHA-256 list','SHA-256 lista letöltése'))),
    el('div',{className:'check-side'},select,el('div',{id:'selected-app',ariaLive:'polite'})));
  paintCheck();
}
