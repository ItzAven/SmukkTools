'use strict';

const labels = {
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
  url: ['GitHub Release download URL', 'GitHub Releases letöltési cím'],
  hash: ['SHA-256 checksum (optional)', 'SHA-256 ellenőrzőösszeg (opcionális)'],
  clear: ['Clear form', 'Űrlap törlése'],
  published: ['Published tools', 'Közzétett eszközök'],
  editInfo: [
    'Edits update programs.json on the default branch. Removing a tool keeps its release file on GitHub.',
    'A változtatások az alapértelmezett ág programs.json fájljába kerülnek. Ha eltávolítasz egy eszközt a listából, a fájl megmarad a GitHubon.',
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
  if (level && $('status').getBoundingClientRect().top > innerHeight - 50) {
    $('status').scrollIntoView({ block: 'center' });
  }
}

function setBusy(active) {
  busy = active;
  for (const id of ['connect-panel', 'panel']) $(id).inert = active;
  for (const id of ['connect', 'disconnect', 'save', 'language']) $(id).disabled = active;
}

async function api(path, body) {
  const response = await fetch(connection.base + path, {
    method: body ? 'PUT' : 'GET',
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

async function load() {
  let file;
  try {
    file = await api('/contents/programs.json?ref=' + encodeURIComponent(connection.branch));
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
      const current = await load();
      const existing = current.list.find((entry) => entry.id === id);
      if (!same(existing, previous || undefined)) throw new Error(t('conflict'));
      const next = current.list.slice();
      if (!existing) next.push(replacement);
      else if (!replacement) next.splice(next.indexOf(existing), 1);
      else next[next.indexOf(existing)] = replacement;
      const action = !replacement ? 'Remove' : existing ? 'Update' : 'Add';
      try {
        await api('/contents/programs.json', {
          message: action + ' ' + (replacement || existing).name,
          branch: connection.branch,
          sha: current.sha,
          content: encode(JSON.stringify(next, null, 2) + '\n'),
        });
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
  $('save').textContent = t(editing ? 'update' : 'save');
}

function draw() {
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
          $('asset').value = '';
          for (const field of fields) $(field).value = tool[field];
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
          el('strong', {}, tool.name),
          el('small', {}, [tool.category, tool.type, tool.version].filter(Boolean).join(' · '))
        ),
        el('div', { className: 'form-actions' }, edit, remove)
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
  const selected = $('asset').value;
  $('asset').replaceChildren(
    new Option(
      assets.length
        ? tr('Choose a file…', 'Válassz fájlt…')
        : tr('Enter the link below', 'Add meg a linket lent'),
      ''
    ),
    ...assets.map((asset, i) => new Option(asset.tag + ' / ' + asset.name, String(i)))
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

$('asset').onchange = () => {
  const asset = assets[$('asset').value];
  if (!asset) return;
  $('url').value = clean(asset.browser_download_url);
  $('version').value = clean(asset.tag);
  $('date').value = clean(asset.updated_at).slice(0, 10);
  $('sha256').value = clean(asset.digest).replace(/^sha256:/i, '');
};
$('url').oninput = () => {
  $('asset').value = '';
  $('sha256').value = '';
};
$('form').onreset = () => {
  editing = null;
  drawEditor();
};
$('form').onsubmit = async (e) => {
  e.preventDefault();
  if (!connection || busy) return;
  const tool = { ...editing, id: editing?.id || crypto.randomUUID?.() || String(Date.now()) };
  for (const field of fields) tool[field] = clean($(field).value);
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
  if (await change(editing, tool)) $('form').reset();
};
localize();
