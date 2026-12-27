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

function proofPanel(tool) {
  const filename = decodeName(tool.url);
  const digest = tool.sha256.toLowerCase();
  const status = el('p',{className:'check-result',role:'status'});
  const picker = el('input',{type:'file',hidden:true});
  const select = el('button',{type:'button',className:'check-file'},icon('shield'),tr('Check file','Fájl ellenőrzése'));
  select.setAttribute('aria-label',select.textContent+' – '+filename);
  select.onclick = () => picker.click();
  picker.onchange = async () => {
    const file = picker.files[0];
    picker.value = '';
    if (!file) return;
    select.disabled = true;
    status.className = 'check-result';
    status.textContent = tr('Checking…','Ellenőrzés…');
    try {
      if (file.size > 128*1024*1024 || !globalThis.crypto?.subtle) {
        status.textContent = tr('Use PowerShell Get-FileHash for this file or browser.',
          'Ehhez a fájlhoz vagy böngészőhöz használd a PowerShell Get-FileHash parancsát.');
        return;
      }
      const result = await crypto.subtle.digest('SHA-256',await file.arrayBuffer());
      const actual = Array.from(new Uint8Array(result),n=>n.toString(16).padStart(2,'0')).join('');
      if (digestChanged(tool)) {
        status.classList.add('changed');
        status.textContent = warningText();
      } else if (actual === digest) {
        status.classList.add('matches');
        status.textContent = file.name + tr(' · Matches the listed SHA-256.', ' · A közzétett SHA-256 egyezik.');
      } else {
        status.classList.add('changed');
        status.textContent = file.name + tr(' · Different SHA-256. Do not run this file.', ' · Eltérő SHA-256. Ne futtasd a fájlt.');
      }
    } catch {
      status.textContent = tr('Could not read the file. Try Get-FileHash in PowerShell.',
        'A fájl nem olvasható. Próbáld a PowerShell Get-FileHash parancsát.');
    } finally { select.disabled = digestChanged(tool); }
  };
  return el('article',{className:'proof'},
    el('div',{className:'proof-top'},el('h3',{},filename),select,picker),
    el('code',{},el('span',{},'SHA-256 '),digest),sourcePanel(tool),evidenceLinks(tool),status);
}

function decodeName(url) {
  const name = url.split('/').pop().split(/[?#]/)[0];
  try { return decodeURIComponent(name); } catch { return name; }
}
const checkable = list => list.filter(tool => safeUrl(tool.url) && hasHash(tool));
function refreshWarnings(list) {
  checkable(list).forEach((tool,i) => {
    if (!digestChanged(tool)) return;
    const panel = $('proofs').children[i];
    if (panel) {
      panel.querySelector('button').disabled = true;
      const status = panel.querySelector('.check-result');
      status.className = 'check-result changed';
      status.textContent = warningText();
    }
    const modal = $('info-content');
    if (modal.dataset.id === tool.id && !modal.querySelector('.changed'))
      modal.querySelector('.proof-links')?.append(el('strong',{className:'changed'},warningText()));
  });
}
function renderProofs(list) {
  const tools = checkable(list);
  $('verify').hidden = !tools.length;
  $('proofs').replaceChildren(...tools.map(proofPanel));
  const link = $('hash-list');
  link.download = 'SHA256SUMS.txt';
  const lines = tools.map(tool => tool.sha256.toLowerCase()+'  '+decodeName(tool.url).replace(/[\r\n]/g,'_')+'\n').join('');
  link.href = 'data:text/plain;charset=utf-8,' + encodeURIComponent(lines);
  refreshWarnings(list);
}
