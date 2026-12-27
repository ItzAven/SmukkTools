'use strict';
const sourceIndex = {
  "bfb452b354ee8e0bdbbd7cd4b8a4fc2da7aaae62defa36cdc9c45b9564a75061": [
    "SmukkSight",
    "3.0"
  ],
  "60b3464569ccba0be3bb20c0425a7a7856c7761a8ff3e39d86b2c0fc06dea3f1": [
    "BravePasswordFix",
    "2.1"
  ],
  "d533fcf195f29c8cf8789bdd57afd23a1a5c9607fcaa0c813b15ddb0fb5405a4": [
    "SmukkIsland",
    "1.0 Beta 5 Lite"
  ],
  "78bddb64832c6fde55ce401bb07c9d7a4020cbd262d58efa5fd15038f03a0ac0": [
    "BraveFix",
    "4.0.2 Beta"
  ],
  "1ac0e3ca6b93535b5d5c4399c0102802d8cfaa93fb088cfd7d4bbb9bc44ed786": [
    "SmukkControllerX",
    "0.5.0 Beta"
  ]
};
const projectBase = 'https://github.com/ItzAven/SmukkTools/tree/main/source/';
function knownSource(tool) {
  const match = sourceIndex[clean(tool.sha256).toLowerCase()];
  if (!Array.isArray(match) || clean(tool.version) !== match[1]) return {};
  return {sourceUrl:projectBase+match[0],sourceZip:'source/'+match[0]+'.zip'};
}
function validSource(value,zip=false) {
  if(!value) return false;
  if(zip && /^source\/[A-Za-z0-9_-][A-Za-z0-9._-]*\.zip$/i.test(value))return true;
  try {
    const u=new URL(value);
    return u.origin==='https://github.com' && !u.username && !u.password &&
      !u.search && !u.hash && !/[\\%\s]/.test(value) &&
      /^\/[\w.-]+\/[\w.-]+(?:\/[\w.+-]+)*\/?$/.test(u.pathname) &&
      (!zip || /\/(?:releases\/download|archive|raw)\/.+\.zip$/i.test(u.pathname));
  }catch{return false;}
}
function sourceData(tool) {
  const s=Object.hasOwn(tool,'sourceUrl')?tool:knownSource(tool);
  if(!validSource(s.sourceUrl))return {};
  return {sourceUrl:s.sourceUrl,sourceZip:validSource(s.sourceZip,true)?s.sourceZip:'',
    sourceLicense:clean(s.sourceLicense),openSource:s.openSource===true && !!clean(s.sourceLicense)};
}
function wrongFile(tool){
  return (tool.type==='EXE' && /\.(bat|cmd|ps1|py)(?:$|[?#])/i.test(tool.url)) ||
    (tool.type==='Batch' && /\.exe(?:$|[?#])/i.test(tool.url));
}
function sourcePanel(tool) {
  const s=sourceData(tool);
  if(!s.sourceUrl)return null;
  const panel=el('section',{className:'src-box'});
  const top=el('div',{className:'src-row'},el('strong',{},tr('Source code','Forráskód')));
  if(s.openSource)top.append(el('span',{className:'flag'},tr('Open source','Nyílt forráskód')));
  if(s.sourceLicense)top.append(el('small',{},tr('License · ','Licenc · ')+s.sourceLicense));
  const links=el('div',{className:'src-row'});
  const git=el('a',{className:'btn',href:s.sourceUrl,target:'_blank',rel:'noopener noreferrer'},tr('View source','Forrás megtekintése'),icon('external'));
  const mark=icon('external');
  mark.firstChild.setAttribute('d','M12 1a11 11 0 0 0-3.48 21.44c.55.1.75-.24.75-.53v-2.05c-3.06.66-3.7-1.3-3.7-1.3-.5-1.27-1.23-1.61-1.23-1.61-1-.68.08-.67.08-.67 1.1.08 1.68 1.13 1.68 1.13.98 1.68 2.57 1.19 3.2.91.1-.71.39-1.19.7-1.46-2.44-.28-5.01-1.22-5.01-5.44 0-1.2.43-2.19 1.13-2.96-.11-.28-.49-1.4.11-2.92 0 0 .92-.3 3.02 1.13a10.5 10.5 0 0 1 5.5 0c2.1-1.43 3.02-1.13 3.02-1.13.6 1.52.22 2.64.11 2.92.71.77 1.13 1.76 1.13 2.96 0 4.23-2.57 5.16-5.02 5.43.4.34.75 1.01.75 2.04v3.02c0 .29.2.64.76.53A11 11 0 0 0 12 1Z');
  mark.setAttribute('class','src-git');git.prepend(mark);links.append(git);
  if(s.sourceZip)links.append(el('a',{className:'btn',href:s.sourceZip,download:'',rel:'noopener noreferrer'},icon('download'),tr('Download source','Forrás letöltése'),' · ZIP'));
  panel.append(top,links);return panel;
}
