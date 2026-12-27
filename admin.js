'use strict';

const labels = {
  seoNote:['Automatic publishing · EN + HU pages, Open Graph, sitemap and SHA-256 list. The public URL stays the same when you rename a tool.','Automatikus közzététel · EN + HU aloldalak, Open Graph, sitemap és SHA-256 lista. Átnevezéskor megmarad a webcím.'],
  req:['System requirements (EN)','Rendszerkövetelmények (EN)'],
  reqHu:['System requirements (HU)','Rendszerkövetelmények (HU)'],
  srcTitle:['Source code · optional','Forráskód · opcionális'],
  srcLink:['GitHub source URL','GitHub-forrás címe'],
  srcArchive:['Source ZIP · local path or GitHub URL','Forrás ZIP · helyi útvonal vagy GitHub-cím'],
  srcLicense:['License','Licenc'],
  srcOpen:['Open source','Nyílt forráskód'],
  srcHint:['Upload the folder and ZIP to source/ first. Only mark Open source if the project grants an open-source license. Clear all fields to hide the links.','Először töltsd fel a mappát és a ZIP-et a source/ alá. Csak nyílt licencű projektnél kapcsold be a jelvényt. A linkek elrejtéséhez ürítsd a mezőket és kapcsold ki a jelvényt.'],
  vtReport: ['VirusTotal report URL (optional)', 'VirusTotal-jelentés URL-je (opcionális)'],
  vtHelp: ['Only paste an existing report you have checked for this file. Otherwise leave blank.', 'Csak az ehhez a fájlhoz tartozó, megnyitott és ellenőrzött jelentést add meg. Egyébként hagyd üresen.'],
  notes: ['Release notes', 'Kiadási megjegyzések'],
  movie: [
    'Demo video · built-in path or GitHub Release MP4 / WebM',
    'Bemutató · beépített videó címe vagy GitHub Release MP4 / WebM',
  ],
  featured: ['Featured', 'Kiemelt'],
  hiddenTool: ['Hidden from library', 'Elrejtve a listában'],
  iconPic: ['Icon', 'Ikon'],
  coverPic: ['Cover image', 'Borítókép'],
  clearImage: ['Remove image', 'Kép eltávolítása'],
  preview: ['Live preview', 'Élő előnézet'],
  site: ['View website', 'Weboldal'],
  heading: ['Manage tools', 'Eszközök kezelése'],
  disconnect: ['Disconnect', 'Leválasztás'],
  login: ['GitHub connection', 'Kapcsolódás a GitHubhoz'],
  intro: [
    'Connect the repository that contains your programs.json file. Your access token is sent only to GitHub and stays in memory until you disconnect or reload the page.',
    'Kapcsolódj a programs.json fájlt tartalmazó tárolóhoz. A tokent csak a GitHub kapja meg. Az oldal a leválasztásig vagy újratöltésig tartja a memóriában.',
  ],
  owner: ['Owner or organization', 'Tulajdonos vagy szervezet'],
  repo: ['Repository', 'Tároló neve'],
  token: ['Fine-grained personal access token', 'Személyes hozzáférési token (fine-grained)'],
  permission: [
    'Limit the token to this repository. Grant Contents → Read and write access.',
    'A token csak ehhez a tárolóhoz férjen hozzá. A szükséges jogosultság a Contents → Read and write.',
  ],
  connect: ['Connect to GitHub', 'Csatlakozás'],
  file: ['Release asset', 'Kiadáshoz csatolt fájl'],
  name: ['Tool name', 'Eszköz neve'],
  category: ['Category', 'Kategória'],
  type: ['Type', 'Típus'],
  version: ['Version', 'Verzió'],
  date: ['Release date', 'Kiadás dátuma'],
  description: ['Description', 'Leírás'],
  usage: ['Instructions', 'Használati útmutató'],
  translation: ['Hungarian translation (optional)', 'Magyar változat (opcionális)'],
  url: ['Download URL', 'Letöltési cím'],
  hash: ['SHA-256 checksum (optional)', 'SHA-256 ellenőrzőösszeg (opcionális)'],
  clear: ['Clear form', 'Űrlap törlése'],
  published: ['Library entries', 'Eszköztár bejegyzései'],
  editInfo: [
    'Each save rebuilds bilingual app pages, the sitemap and SHA-256 list. Removing a tool keeps its release file on GitHub.',
    'Mentéskor az appoldalak, a sitemap és a hashlista is frissül. Ha eltávolítasz egy eszközt a listából, a fájl megmarad a GitHubon.',
  ],
  add: ['Add a tool', 'Új eszköz'],
  save: ['Publish tool', 'Közzététel'],
  update: ['Update tool', 'Módosítás mentése'],
  edit: ['Edit', 'Szerkesztés'],
  remove: ['Remove', 'Eltávolítás'],
  none: ['No tools published yet.', 'Még nincs közzétett eszköz.'],
  conflict: [
    'This entry changed on GitHub. Reconnect and review the latest version before editing.',
    'Ez a bejegyzés közben megváltozott a GitHubon. Csatlakozz újra, és nézd át a legújabb változatot!',
  ],
  format: [
    'Expected a list of tools with unique identifiers in programs.json.',
    'A programs.json fájlnak egyedi azonosítójú eszközök listáját kell tartalmaznia.',
  ],
  verify: [
    'GitHub accepted the save, but verification failed. Check programs.json before trying again.',
    'A GitHub elfogadta a mentést, de az ellenőrzés sikertelen volt. Újabb mentés előtt ellenőrizd a programs.json fájlt!',
  ],
};

const t = (key) => tr(...labels[key]);
let items = [];
let assets = [];
let editing = null;
let connection = null;
let busy = false;

if (location.hostname.endsWith('.github.io')) {
  $('owner').value = location.hostname.split('.')[0];
  const parts = location.pathname.split('/').filter(Boolean);
  $('repo').value = parts.length > 1 ? parts[0] : location.hostname;
}

function say(message, level = '') {
  $('status').className = level;
  $('status').textContent = message;
  if (
    level &&
    ($('status').getBoundingClientRect().top > innerHeight - 50 ||
      $('status').getBoundingClientRect().top < 70)
  ) {
    $('status').scrollIntoView({ block: 'center' });
  }
}

function setBusy(active) {
  busy = active;
  for (const id of ['connect-panel', 'panel']) $(id).inert = active;
  for (const id of ['connect', 'disconnect', 'save', 'language']) $(id).disabled = active;
}

async function api(path, body, method='POST') {
  const response = await fetch(connection.base + path, {
    method: body ? method : 'GET',
    cache: 'no-store',
    redirect: 'error',
    headers: {
      Authorization: 'Bearer ' + connection.token,
      Accept: 'application/vnd.github+json',
      'X-GitHub-Api-Version': '2022-11-28',
      ...(body && { 'Content-Type': 'application/json' }),
    },
    body: body ? JSON.stringify(body) : undefined,
  });
  if (!response.ok) {
    const data = await response.json().catch(() => ({}));
    const message = 'GitHub (' + response.status + ') — ' + (data.message || response.statusText);
    throw Object.assign(new Error(message), { status: response.status });
  }
  return response.json();
}

const decode = (value) =>
  new TextDecoder().decode(Uint8Array.from(atob(value.replace(/\s/g, '')), (char) => char.charCodeAt(0)));
const encode = (value) =>
  btoa(Array.from(new TextEncoder().encode(value), (byte) => String.fromCharCode(byte)).join(''));

async function load(ref=connection.branch) {
  let file;
  try {
    file = await api('/contents/programs.json?ref=' + encodeURIComponent(ref));
  } catch (error) {
    if (error.status === 404) return { list: [] };
    throw error;
  }
  const parsed = JSON.parse(decode(file.content));
  if (
    !Array.isArray(parsed) ||
    parsed.some((tool) => !tool || typeof tool !== 'object' || Array.isArray(tool))
  ) {
    throw new Error(t('format'));
  }
  const list = parsed.map(normalizeTool);
  const ids = new Set(list.map((tool) => tool.id));
  if (ids.size !== list.length || ids.has('')) throw new Error(t('format'));
  return { list, sha: file.sha };
}

const same = (a, b) => JSON.stringify(a) === JSON.stringify(b);

// Reapply a change once if an unrelated edit landed while saving.
// If the target was modified or removed in another tab, do not overwrite or recreate it.
async function change(previous, replacement) {
  if (busy || !connection) return false;
  setBusy(true);
  say(tr('Saving to GitHub…', 'Mentés a GitHubra…'));
  const id = (previous || replacement).id;
  let accepted = false;
  try {
    for (let attempt = 0; attempt < 2; attempt++) {
      const branch=connection.branch.split('/').map(encodeURIComponent).join('/');
      const head=await api('/git/ref/heads/'+branch);
      const parent=head.object.sha;
      const current = await load(parent);
      const existing = current.list.find((entry) => entry.id === id);
      if (!same(existing, previous || undefined)) throw new Error(t('conflict'));
      const next = current.list.slice();
      if (!existing) next.push(replacement);
      else if (!replacement) next.splice(next.indexOf(existing), 1);
      else next[next.indexOf(existing)] = replacement;
      const content = JSON.stringify(next, null, 2) + '\n';
      if (new TextEncoder().encode(content).length > 950000)
        throw Error(
          tr(
            'Catalog too large. Remove some images or use smaller files.',
            'Túl nagy a katalógus. Távolíts el néhány képet, vagy használj kisebbeket.'
          )
        );
      const action = !replacement ? 'Remove' : existing ? 'Update' : 'Add';
      try {
        const files=SEO.generate(next);
        files['programs.json']=content;
        const commit=await api('/git/commits/'+parent);
        const tree=Object.entries(files).map(([path,content])=>({path,mode:'100644',type:'blob',content}));
        const removed=Object.keys(SEO.generate(current.list)).filter(path=>!(path in files));
        if(removed.length){
          const snapshot=await api('/git/trees/'+commit.tree.sha+'?recursive=1');
          if(snapshot.truncated)throw Error('Incomplete file list. Save cancelled.');
          for(const path of removed)if(snapshot.tree.some(f=>f.type==='blob'&&f.path===path))
            tree.push({path,mode:'100644',type:'blob',sha:null});
        }
        const updated=await api('/git/trees',{base_tree:commit.tree.sha,tree});
        const saved=await api('/git/commits',{message:action+' '+(replacement||existing).name+' and refresh app pages',tree:updated.sha,parents:[parent]});
        await api('/git/refs/heads/'+branch,{sha:saved.sha,force:false},'PATCH');
        accepted = true;
        break;
      } catch (error) {
        if (attempt || ![409, 422].includes(error.status)) throw error;
      }
    }
    const verified = await load();
    if (
      !same(
        verified.list.find((entry) => entry.id === id),
        replacement || undefined
      )
    )
      throw new Error(t('verify'));
    items = verified.list;
    draw();
    say(
      tr(
        'Saved and verified. Deployment may take a few minutes.',
        'A mentés és az ellenőrzés sikerült. Néhány perc múlva frissülhet az oldal.'
      ),
      'success'
    );
    return true;
  } catch (error) {
    say(accepted ? t('verify') : error.message, 'error');
    return false;
  } finally {
    setBusy(false);
  }
}

function drawEditor() {
  $('editor-title').textContent = editing ? t('edit') + ' — ' + editing.name : t('add');
  $("save").textContent = t(editing ? 'update' : 'save');
  preview();
}

function draw() {
  showDashboard();
  $('rows').replaceChildren();
  if (!items.length) $('rows').append(el('p', { className: 'panel-intro' }, t('none')));
  for (const tool of items) {
    const edit = el(
      'button',
      {
        type: 'button',
        className: 'btn',
        onclick: () => {
          editing = tool;
          $('system').value=tool.system||'';
          $('systemHu').value=tool.systemHu||'';
          setSource(sourceData(tool));
          $('asset').value = '';
          for (const field of fields) $(field).value = tool[field];
          $('hiddenTool').checked = !!tool.hidden;
          $('featured').checked = !!tool.featured;
          $('vtReport').value = tool.vtReportHash && tool.vtReportHash === tool.sha256.toLowerCase()
            ? 'https://www.virustotal.com/gui/file/' + tool.vtReportHash : '';
          setImages(tool);
          drawEditor();
          $('editor-title').scrollIntoView({ block: 'start' });
          $('name').focus({ preventScroll: true });
        },
      },
      t('edit')
    );
    const remove = el(
      'button',
      {
        type: 'button',
        className: 'btn',
        onclick: async () => {
          if (
            !confirm(
              tr(
                'Remove “' + tool.name + '” from the library?',
                'Eltávolítod az eszközt a listából? „' + tool.name + '”'
              )
            )
          )
            return;
          if ((await change(tool, null)) && editing?.id === tool.id) $('form').reset();
        },
      },
      t('remove')
    );
    $('rows').append(
      el(
        'div',
        { className: 'tool-row' },
        el(
          'div',
          {},
          el(
            'strong',
            {},
            tool.name,
            tool.hidden ? ' · ' + t('hiddenTool') : tool.featured ? ' · ' + t('featured') : ''
          ),
          el('small', {}, [tool.category, tool.type, tool.version].filter(Boolean).join(' · '))
        ),
        el('div', { className: 'form-actions' }, edit, remove,
          tool.hidden?null:el('a',{className:'btn',href:SEO.path(tool,lang==='hu'),target:'_blank',rel:'noopener'},tr('App page ↗','Appoldal ↗')))
      )
    );
  }
  const cats = [...new Set(items.map((item) => item.category).filter(Boolean))].sort();
  $('cats').replaceChildren(...cats.map((value) => new Option(value, value)));
}

function localize() {
  setLanguage(labels);
  drawEditor();
  draw();
  populateAssets();
}
function populateAssets() {
  const selected = $('asset').value;
  $('asset').replaceChildren(
    new Option(
      assets.length
        ? tr('Choose a file…', 'Válassz fájlt…')
        : tr('Enter the link below', 'Add meg a linket lent'),
      ''
    ),
    ...assets.map((asset, i) => new Option((asset.tag || 'GitHub') + ' / ' + asset.name, String(i)))
  );
  $('asset').value = selected;
}

$('connect-panel').onsubmit = async (e) => {
  e.preventDefault();
  if (busy || connection) return;
  const owner = clean($('owner').value),
    repo = clean($('repo').value),
    token = $('token').value.trim();
  if (!owner || !repo || !token || /^\.+$/.test(repo)) {
    return say(tr('Fill in all three fields.', 'Töltsd ki mindhárom mezőt!'), 'error');
  }
  setBusy(true);
  connection = {
    base: 'https://api.github.com/repos/' + encodeURIComponent(owner) + '/' + encodeURIComponent(repo),
    token,
  };
  $('token').value = '';
  say(tr('Connecting…', 'Kapcsolódás…'));
  try {
    const data = await api('');
    connection.branch = clean(data.default_branch) || 'main';
    items = (await load()).list;
    let releaseError = false;
    try {
      const releases = await api('/releases?per_page=100');
      assets = releases
        .filter((rec) => !rec.draft)
        .flatMap((rec) => (rec.assets || []).map((asset) => ({ ...asset, tag: rec.tag_name })));
    } catch {
      releaseError = true;
    }
    $('connect-panel').hidden = true;
    $('repo-name').textContent = owner + '/' + repo + ' · ' + connection.branch;
    $('panel').hidden = $('disconnect').hidden = false;
    localize();
    say(
      releaseError
        ? tr(
            'Connected. Release files could not be listed. Paste a release URL manually.',
            'Sikerült csatlakozni, de a kiadások nem érhetők el. A letöltési címet kézzel is beírhatod.'
          )
        : tr('Connected to GitHub.', 'Sikeres GitHub-kapcsolat.'),
      'success'
    );
  } catch (error) {
    connection = null;
    say(error.message, 'error');
  } finally {
    setBusy(false);
  }
};

$('disconnect').onclick = () => {
  if (busy) return;
  connection = null;
  items = [];
  assets = [];
  $('repo-name').textContent = $('token').value = '';
  $('form').reset();
  $('connect-panel').hidden = false;
  $('disconnect').hidden = $('panel').hidden = true;
  localize();
  say(tr('Disconnected. Token cleared.', 'Kapcsolat bontva. A tokent töröltük.'), 'success');
};

function setSource(data){
  for(const key of ['sourceUrl','sourceZip','sourceLicense']) $(key).value=data[key]||'';
  $('openSource').checked=!!data.openSource;
  preview();
}
function readSource(){
  return {sourceUrl:clean($('sourceUrl').value), sourceZip:clean($('sourceZip').value),
    sourceLicense:clean($('sourceLicense').value),openSource:$('openSource').checked};
}
$('asset').onchange = () => {
  const asset = assets[$('asset').value];
  if (!asset) return;
  $('vtReport').value = '';
  $('url').value = clean(asset.browser_download_url);
  $('version').value = clean(asset.tag);
  $('date').value = clean(asset.updated_at).slice(0, 10);
  $('sha256').value = clean(asset.digest).replace(/^sha256:/i, '');
  const match=sourceIndex[$('sha256').value.toLowerCase()];
  if(Array.isArray(match)) $('version').value=match[1];
  setSource(knownSource({sha256:$('sha256').value,version:$('version').value}));
};
$('sha256').addEventListener('input', () => { $('vtReport').value = ''; });
$('url').oninput = () => {
  $('vtReport').value = '';
  $('asset').value = '';
  $('sha256').value = '';
};
$('form').onreset = () => {
  editing = null;
  setImages({});
  queueMicrotask(drawEditor);
};
$('form').onsubmit = async (e) => {
  e.preventDefault();
  if (!connection || busy) return;
  const tool = { ...editing, id: editing?.id || crypto.randomUUID?.() || String(Date.now()) };
  for (const field of fields) tool[field] = clean($(field).value);
  Object.assign(tool, pictures, { hidden: $('hiddenTool').checked, featured: $('featured').checked });
  Object.assign(tool,readSource());
  if(!tool.hidden && wrongFile(tool))return say(tr('File extension does not match the selected type.','A fájl kiterjesztése nem egyezik a kiválasztott típussal.'),'error');
  if((tool.sourceUrl||tool.sourceZip||tool.sourceLicense||tool.openSource)&&!validSource(tool.sourceUrl))return say(tr('Enter a GitHub project or folder URL.','Add meg a GitHub-projekt vagy -mappa URL-jét.'),'error');
  if(tool.sourceZip&&!validSource(tool.sourceZip,true))return say(tr('Use source/name.zip or a GitHub ZIP URL.','Adj meg source/nev.zip útvonalat vagy GitHub ZIP-címet.'),'error');
  if(tool.openSource&&!tool.sourceLicense)return say(tr('Specify the open-source license.','Add meg a nyílt licenc nevét.'),'error');
  delete tool.vtReportHash;
  const report = $('vtReport').value.trim();
  if (report) {
    const match = /^https:\/\/(?:www\.)?virustotal\.com\/gui\/file\/([a-f0-9]{64})(?:[/?#].*)?$/i.exec(report);
    if (!match || match[1].toLowerCase() !== tool.sha256.toLowerCase())
      return say(tr('Use the VirusTotal file report matching this SHA-256.', 'A VirusTotal fájljelentés címében ennek az SHA-256 értéknek kell szerepelnie.'), 'error');
    tool.vtReportHash = tool.sha256.toLowerCase();
  }
  if (tool.video && !validMovie(tool.video))
    return say(
      tr(
        'Choose a built-in demo or a direct GitHub Release MP4 or WebM file.',
        'Beépített videót vagy GitHub Release MP4 vagy WebM fájl közvetlen címét add meg.'
      ),
      'error'
    );
  if (editing && editing.version && tool.version !== editing.version) {
    const { date, version, url, sha256, notes, notesHu, githubSnapshot } = editing;
    tool.history = [
      { date, version, url, sha256, notes, notesHu, ...(githubSnapshot ? { githubSnapshot } : {}) },
      ...(Array.isArray(editing.history) ? editing.history : []),
    ];
  }
  if (tool.url !== editing?.url || tool.sha256 !== editing?.sha256) {
    delete tool.bytes;
    delete tool.githubSnapshot;
  }
  const asset = releaseOf(tool, assets);
  if (Number.isFinite(asset?.size)) tool.bytes = asset.size;
  if (!safeUrl(tool.url))
    return say(
      tr(
        'Use the direct GitHub Release file URL.',
        'A GitHub Releases fájl közvetlen letöltési címét add meg!'
      ),
      'error'
    );
  if (!tool.name || !tool.category || !tool.description)
    return say(
      tr('Name, category and description are required.', 'A név, kategória és leírás kötelező.'),
      'error'
    );
  tool.system=clean($('system').value);
  tool.systemHu=clean($('systemHu').value);
  tool.slug=SEO.slug(editing||tool);
  if(!editing && items.some(x=>SEO.slug(x)===tool.slug))tool.slug+='-'+tool.id.slice(0,8);
  if(asset?.digest?.startsWith('sha256:')){
    const sha=asset.digest.slice(7).toLowerCase();
    if(tool.sha256 && tool.sha256.toLowerCase()!==sha)return say(tr('Release hash mismatch.','Eltérő kiadási hash.'),'error');
    tool.sha256=sha;
  }
  if (await change(editing, tool)) $('form').reset();
};

function showDashboard() {
  const target = $('dashboard');
  target.hidden = !connection;
  target.replaceChildren();
  if (!connection) return;
  const visible = items.filter((x) => !x.hidden);
  const metrics = el('div', { className: 'metrics' });
  function stat(n, title) {
    metrics.append(el('div', {}, el('b', {}, n), el('span', {}, title)));
  }
  stat(visible.length, tr('Visible', 'Látható'));
  stat(items.length - visible.length, tr('Hidden', 'Rejtett'));
  stat(visible.filter((x) => x.featured).length, t('featured'));
  const graph = el(
    'div',
    { className: 'downloads-graph' },
    el('h2', {}, tr('GitHub downloads', 'GitHub-letöltések'))
  );
  const entries = [];
  for (const item of items) {
    const used = new Set();
    for (const entry of [item, ...(Array.isArray(item.history) ? item.history : [])]) {
      if (!entry || used.has(entry.url)) continue;
      used.add(entry.url);
      const { count: n, date } = downloadStats(entry, assets);
      if (entry !== item && !Number.isFinite(n)) continue;
      entries.push([item.name + (entry.version ? ' · ' + entry.version : ''), n, date]);
    }
  }
  const max = Math.max(1, ...entries.map(([, n]) => n || 0));
  for (const [name, n, date] of entries) {
    const bar = el(
      'div',
      { className: 'chart-row' },
      el('span', {}, name, date ? el('small', {}, ' · ' + date) : null)
    );
    if (Number.isFinite(n))
      bar.append(
        el('meter', { min: 0, max, value: n, ariaLabel: name }),
        el('b', {}, n.toLocaleString(lang))
      );
    else bar.append(el('small', {}, tr('No GitHub data', 'Nincs GitHub-adat')));
    graph.append(bar);
  }
  target.append(metrics, graph);
}
let pictures = {};
function setImages(item) {
  pictures = { iconImage: item.iconImage || '', coverImage: item.coverImage || '' };
  $('iconUpload').value = $('coverUpload').value = '';
}
function preview() {
  const sourceCard=sourcePanel(readSource());
  $('srcPreview').replaceChildren(...(sourceCard?[sourceCard]:[]));
  const value = (key) => clean($(key).value);
  const iconPic = validPicture(pictures.iconImage)
    ? el('img', { src: pictures.iconImage, alt: '' })
    : icon('terminal');
  const cover = validPicture(pictures.coverImage) ? pictures.coverImage : '';
  const video = value('video');
  const heading = el(
    'div',
    { className: 'preview-head' },
    iconPic,
    el(
      'div',
      {},
      el('h3', {}, value('name') || t('name')),
      el('small', {}, [value('category'), value('type'), value('version')].filter(Boolean).join(' · '))
    )
  );
  if ($('featured').checked) heading.append(el('span', { className: 'flag' }, t('featured')));
  if ($('hiddenTool').checked) heading.append(el('span', { className: 'flag' }, t('hiddenTool')));
  const preview = $('preview');
  const mediaKey = [cover, video];
  const reuse =
    preview.lastElementChild?.matches('video,img') && preview.cover === cover && preview.movie === video;
  const media = reuse
    ? preview.lastElementChild
    : validMovie(video)
      ? el('video', { src: video, controls: true, playsInline: true, preload: 'none', poster: cover })
      : cover
        ? el('img', { src: cover, alt: '' })
        : null;
  [preview.cover, preview.movie] = mediaKey;
  preview.replaceChildren(
    heading,
    el(
      'p',
      { className: 'panel-intro' },
      tr(value('description'), value('descriptionHu') || value('description')) || t('description')
    )
  );
  if (media) preview.append(media);
  for (const type of ['icon', 'cover']) $(type + 'Clear').hidden = !pictures[type + 'Image'];
}
$('form').addEventListener('input', preview);
$('form').addEventListener('change', preview);
for (const type of ['icon', 'cover']) {
  const upload = $(type + 'Upload');
  const key = type + 'Image';
  $(type + 'Clear').onclick = () => {
    pictures[key] = '';
    upload.value = '';
    preview();
  };
  upload.onchange = async () => {
    const file = upload.files[0];
    if (!file || busy) return;
    const message = tr(
      'Choose a PNG, JPEG or WebP under 10 MB.',
      'Válassz 10 MB alatti PNG-, JPEG- vagy WebP-képet.'
    );
    setBusy(true);
    let bitmap;
    try {
      if (!['image/png', 'image/jpeg', 'image/webp'].includes(file.type) || file.size > 10000000)
        throw Error();
      bitmap = await createImageBitmap(file);
      const scale = Math.min(1, (type === 'icon' ? 128 : 800) / Math.max(bitmap.width, bitmap.height));
      const canvas = el('canvas', {
        width: Math.max(1, Math.round(bitmap.width * scale)),
        height: Math.max(1, Math.round(bitmap.height * scale)),
      });
      canvas.getContext('2d').drawImage(bitmap, 0, 0, canvas.width, canvas.height);
      const image = canvas.toDataURL('image/webp', 0.81);
      if (!validPicture(image)) throw Error();
      pictures[key] = image;
      say('');
      preview();
    } catch {
      say(message, 'error');
    } finally {
      bitmap?.close();
      upload.value = '';
      setBusy(false);
    }
  };
}

localize();
