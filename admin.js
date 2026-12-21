const $ = id => document.getElementById(id);
const fields = ['name', 'category', 'type', 'version', 'date', 'description', 'usage', 'url', 'sha256'];
let items = [], assets = [], editing = null, busy = false;

if (location.hostname.endsWith('.github.io')) {
  $('owner').value = location.hostname.split('.')[0];
  const parts = location.pathname.split('/').filter(Boolean);
  $('repo').value = parts.length ? parts[0] : location.hostname.split('.')[0] + '.github.io';
}
const say = message => $('status').textContent = message;
const base = () => `https://api.github.com/repos/${encodeURIComponent($('owner').value.trim())}/${encodeURIComponent($('repo').value.trim())}`;

async function api(path, options = {}) {
  const token = $('token').value.trim();
  if (!token) throw new Error('Enter your GitHub token first.');
  const response = await fetch(base() + path, {
    ...options, cache: 'no-store',
    headers: {
      Authorization: `Bearer ${token}`,
      Accept: 'application/vnd.github+json',
      'X-GitHub-Api-Version': '2022-11-28',
      ...(options.headers || {})
    }
  });
  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    throw Object.assign(new Error(`GitHub error ${response.status}: ${body.message || response.statusText}`), { status: response.status });
  }
  return response.status === 204 ? null : response.json();
}
const decode = value => new TextDecoder().decode(Uint8Array.from(atob(value.replace(/\s/g, '')), c => c.charCodeAt(0)));
const encode = value => btoa(Array.from(new TextEncoder().encode(value), byte => String.fromCharCode(byte)).join(''));

async function load() {
  try {
    const file = await api('/contents/programs.json');
    return { list: JSON.parse(decode(file.content)), sha: file.sha };
  } catch (error) {
    if (error.status === 404) return { list: [], sha: undefined };
    throw error;
  }
}
async function change(mutator, message) {
  if (busy) return false;
  busy = true;
  $('save').disabled = true;
  say('Saving changes to GitHub…');
  try {
    const latest = await load();
    const next = mutator(latest.list);
    await api('/contents/programs.json', {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ message, ...(latest.sha ? { sha: latest.sha } : {}), content: encode(JSON.stringify(next, null, 2) + '\n') })
    });
    items = next;
    draw();
    say('Saved successfully. GitHub Pages may take a minute or two to update.');
    return true;
  } catch (error) {
    say(error.message);
    return false;
  } finally {
    busy = false;
    $('save').disabled = false;
  }
}
function makeButton(label, action, className = '') {
  const button = document.createElement('button');
  button.type = 'button'; button.textContent = label; button.className = className; button.addEventListener('click', action);
  return button;
}
function draw() {
  $('rows').replaceChildren();
  if (!items.length) $('rows').append(Object.assign(document.createElement('p'), { className: 'panel-intro', textContent: 'No tools published yet.' }));
  for (const tool of items) {
    const row = document.createElement('div'); row.className = 'tool-row';
    const details = document.createElement('div');
    const name = document.createElement('strong'); name.textContent = tool.name || 'Untitled';
    const meta = document.createElement('small'); meta.textContent = [tool.category, tool.type, tool.version].filter(Boolean).join(' · ');
    details.append(name, meta);
    const actions = document.createElement('div'); actions.className = 'row-actions';
    actions.append(
      makeButton('Edit', () => {
        editing = tool.id;
        fields.forEach(key => { $(key).value = tool[key] || ''; });
        $('editor-title').textContent = 'Edit tool';
        $('save').textContent = 'Update tool';
        $('form').scrollIntoView({ behavior: 'smooth', block: 'start' });
      }),
      makeButton('Delete', () => {
        if (confirm(`Delete "${tool.name}" from the public tools list?`)) {
          change(list => list.filter(entry => entry.id !== tool.id), `Remove ${tool.name}`);
        }
      })
    );
    row.append(details, actions); $('rows').append(row);
  }
  $('cats').replaceChildren(...[...new Set(items.map(tool => tool.category).filter(Boolean))].sort().map(value => new Option(value, value)));
}
$('connect').addEventListener('click', async () => {
  if (!$('owner').value.trim() || !$('repo').value.trim() || !$('token').value.trim()) {
    say('Enter the repository owner, repository name and token.'); return;
  }
  $('connect').disabled = true; say('Connecting to GitHub…');
  try {
    await api('');
    items = (await load()).list;
    const releases = await api('/releases?per_page=100');
    assets = releases.flatMap(release => (release.assets || []).map(asset => ({ ...asset, tag: release.tag_name })));
    $('asset').replaceChildren(new Option(assets.length ? 'Choose a release file…' : 'No release files found', ''),
      ...assets.map((asset, index) => new Option(`${asset.tag} / ${asset.name}`, String(index))));
    $('panel').hidden = false; draw(); say(`Connected. ${items.length} tool(s) loaded.`);
  } catch (error) {
    $('panel').hidden = true; say(error.message);
  } finally { $('connect').disabled = false; }
});
$('asset').addEventListener('change', () => {
  const asset = assets[Number($('asset').value)];
  if (!asset) return;
  $('url').value = asset.browser_download_url;
  $('version').value = asset.tag || '';
  $('date').value = (asset.updated_at || '').slice(0, 10);
  $('sha256').value = (asset.digest || '').replace(/^sha256:/i, '');
});
$('form').addEventListener('reset', () => {
  editing = null;
  $('editor-title').textContent = 'Add a tool';
  $('save').textContent = 'Save tool';
});
$('form').addEventListener('submit', async event => {
  event.preventDefault();
  const tool = { id: editing || (crypto.randomUUID ? crypto.randomUUID() : String(Date.now())) };
  fields.forEach(key => tool[key] = $(key).value.trim());
  if (!/^https:\/\/github\.com\//i.test(tool.url)) { say('The download link must be a GitHub URL.'); return; }
  const ok = await change(list => list.some(entry => entry.id === tool.id)
    ? list.map(entry => entry.id === tool.id ? tool : entry)
    : [...list, tool], `${editing ? 'Update' : 'Add'} ${tool.name}`);
  if (ok) $('form').reset();
});
