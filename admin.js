'use strict';

const $ = id => document.getElementById(id);

const fields = [
  'name', 'category', 'type', 'version', 'date',
  'description', 'usage', 'url', 'sha256'
];

let items = [];
let assets = [];
let editing = null;
let busy = false;
let connected = false;
let branch = 'main';

if (location.hostname.endsWith('.github.io')) {
  $('owner').value = location.hostname.split('.')[0];
  const parts = location.pathname.split('/').filter(Boolean);
  $('repo').value = parts.length ? parts[0] : location.hostname.split('.')[0] + '.github.io';
}

const clean = value => {
  if (value === null || value === undefined) return '';
  const result = String(value).trim();
  return !result || ['null', 'undefined'].includes(result.toLowerCase()) ? '' : result;
};

const say = message => { $('status').textContent = message; };
const base = () => `https://api.github.com/repos/${encodeURIComponent($('owner').value.trim())}/${encodeURIComponent($('repo').value.trim())}`;
const filePath = () => `/contents/programs.json?ref=${encodeURIComponent(branch)}`;

async function api(path, options = {}) {
  const token = $('token').value.trim();
  if (!token) throw new Error('Enter your GitHub token first.');

  const response = await fetch(base() + path, {
    ...options,
    cache: 'no-store',
    headers: {
      Authorization: `Bearer ${token}`,
      Accept: 'application/vnd.github+json',
      'X-GitHub-Api-Version': '2022-11-28',
      ...(options.headers || {})
    }
  });

  if (!response.ok) {
    const body = await response.json().catch(() => ({}));
    throw Object.assign(
      new Error(`GitHub error ${response.status}: ${body.message || response.statusText}`),
      { status: response.status }
    );
  }
  return response.status === 204 ? null : response.json();
}

const decode = value => new TextDecoder().decode(Uint8Array.from(
  atob(value.replace(/\s/g, '')),
  character => character.charCodeAt(0)
));

const encode = value => btoa(Array.from(
  new TextEncoder().encode(value),
  byte => String.fromCharCode(byte)
).join(''));

function normalizeTool(tool, index = 0) {
  const result = {};
  fields.forEach(key => { result[key] = clean(tool?.[key]); });
  // Old entries without an ID still receive a stable ID for this loaded list.
  result.id = clean(tool?.id) || `legacy-${index}`;
  return result;
}

async function load() {
  try {
    const file = await api(filePath());
    const parsed = JSON.parse(decode(file.content));
    if (!Array.isArray(parsed)) throw new Error('programs.json must contain a JSON array.');
    return { list: parsed.map((tool, index) => normalizeTool(tool, index)), sha: file.sha };
  } catch (error) {
    if (error.status === 404) return { list: [], sha: undefined };
    throw error;
  }
}

async function change(mutator, message) {
  if (busy || !connected) return false;
  busy = true;
  $('save').disabled = true;
  say(`Saving to GitHub (${branch})...`);

  try {
    // Reload immediately before writing so the SHA is current.
    let latest = await load();
    let next = mutator(latest.list).map((tool, index) => normalizeTool(tool, index));
    const content = JSON.stringify(next, null, 2) + '\n';

    const write = async current => api('/contents/programs.json', {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        message,
        branch,
        ...(current.sha ? { sha: current.sha } : {}),
        content: encode(content)
      })
    });

    try {
      await write(latest);
    } catch (error) {
      // A concurrent edit can make the SHA stale. Reload once and retry.
      if (![409, 422].includes(error.status)) throw error;
      latest = await load();
      next = mutator(latest.list).map((tool, index) => normalizeTool(tool, index));
      await api('/contents/programs.json', {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          message,
          branch,
          ...(latest.sha ? { sha: latest.sha } : {}),
          content: encode(JSON.stringify(next, null, 2) + '\n')
        })
      });
    }

    // Verify that GitHub now returns the exact updated data.
    const verified = await load();
    const expected = JSON.stringify(next);
    const actual = JSON.stringify(verified.list);
    if (expected !== actual) {
      throw new Error('GitHub accepted the save, but the verification did not match. Check the repository branch and programs.json.');
    }

    items = verified.list;
    draw();
    say(`Saved and verified on branch “${branch}”. The live site may need 1–2 minutes to deploy.`);
    return true;
  } catch (error) {
    say(`Save failed: ${error.message}`);
    return false;
  } finally {
    busy = false;
    $('save').disabled = false;
  }
}

function makeButton(label, action, className = '') {
  const button = document.createElement('button');
  button.type = 'button';
  button.textContent = label;
  button.className = className;
  button.addEventListener('click', action);
  return button;
}

function resetEditor() {
  editing = null;
  $('form').reset();
  $('editor-title').textContent = 'Add a new tool';
  $('save').textContent = 'Publish tool';
}

function draw() {
  $('rows').replaceChildren();
  if (!items.length) {
    $('rows').append(Object.assign(document.createElement('p'), {
      className: 'panel-intro',
      textContent: 'No tools published yet. Add your first tool using the form.'
    }));
  }

  for (const tool of items) {
    const row = document.createElement('div');
    row.className = 'tool-row';
    const details = document.createElement('div');
    const name = document.createElement('strong');
    name.textContent = clean(tool.name) || 'Untitled tool';
    const meta = document.createElement('small');
    meta.textContent = [clean(tool.category), clean(tool.type), clean(tool.version)].filter(Boolean).join(' · ');
    details.append(name, meta);

    const actions = document.createElement('div');
    actions.className = 'row-actions';
    actions.append(
      makeButton('Edit', () => {
        editing = tool.id;
        fields.forEach(key => { $(key).value = clean(tool[key]); });
        $('editor-title').textContent = `Edit: ${tool.name || 'tool'}`;
        $('save').textContent = 'Update tool';
        $('form').scrollIntoView({ behavior: 'smooth', block: 'start' });
      }),
      makeButton('Delete', async () => {
        if (!confirm(`Delete "${tool.name || 'Untitled tool'}" from the public list?`)) return;
        const ok = await change(list => list.filter(entry => entry.id !== tool.id), `Remove ${tool.name || 'tool'}`);
        if (ok && editing === tool.id) resetEditor();
      })
    );
    row.append(details, actions);
    $('rows').append(row);
  }

  const categories = [...new Set(items.map(tool => clean(tool.category)).filter(Boolean))].sort();
  $('cats').replaceChildren(...categories.map(value => new Option(value, value)));
}

function showConnected() {
  connected = true;
  $('connect-panel').hidden = true;
  $('panel').hidden = false;
  $('disconnect').hidden = false;
}

function disconnect() {
  connected = false;
  items = [];
  assets = [];
  editing = null;
  branch = 'main';
  $('token').value = '';
  $('panel').hidden = true;
  $('disconnect').hidden = true;
  $('connect-panel').hidden = false;
  $('asset').replaceChildren(new Option('Connect to load release files', ''));
  $('rows').replaceChildren();
  resetEditor();
  say('Disconnected. Your token has been cleared from this page.');
}

$('connect').addEventListener('click', async () => {
  if (!$('owner').value.trim() || !$('repo').value.trim() || !$('token').value.trim()) {
    say('Enter the repository owner, repository name and token.');
    return;
  }

  $('connect').disabled = true;
  say('Connecting to GitHub...');
  try {
    const repoInfo = await api('');
    branch = clean(repoInfo.default_branch) || 'main';
    const data = await load();
    items = data.list;

    const releases = await api('/releases?per_page=100');
    assets = releases.flatMap(release => (release.assets || []).map(asset => ({ ...asset, tag: release.tag_name })));
    $('asset').replaceChildren(
      new Option(assets.length ? 'Choose a release file...' : 'No release assets found', ''),
      ...assets.map((asset, index) => new Option(`${asset.tag || 'Release'} / ${asset.name}`, String(index)))
    );

    showConnected();
    draw();
    say(`Connected. ${items.length} tool(s) loaded from branch “${branch}”.`);
  } catch (error) {
    connected = false;
    $('panel').hidden = true;
    $('connect-panel').hidden = false;
    say(error.message);
  } finally {
    $('connect').disabled = false;
  }
});

$('disconnect').addEventListener('click', disconnect);

$('asset').addEventListener('change', () => {
  const value = $('asset').value;
  if (!value) return;
  const index = Number(value);
  if (!Number.isInteger(index)) return;
  const asset = assets[index];
  if (!asset) return;
  $('url').value = clean(asset.browser_download_url);
  $('version').value = clean(asset.tag);
  $('date').value = clean(asset.updated_at).slice(0, 10);
  $('sha256').value = clean(asset.digest).replace(/^sha256:/i, '');
});

$('form').addEventListener('reset', () => {
  editing = null;
  $('editor-title').textContent = 'Add a new tool';
  $('save').textContent = 'Publish tool';
});

$('form').addEventListener('submit', async event => {
  event.preventDefault();
  if (!connected) return say('Connect to GitHub before publishing.');

  const tool = {
    id: editing || (typeof crypto.randomUUID === 'function' ? crypto.randomUUID() : String(Date.now()))
  };
  fields.forEach(key => { tool[key] = clean($(key).value); });

  if (!/^https:\/\/github\.com\//i.test(tool.url)) return say('The download link must be a valid GitHub URL.');
  if (!tool.name || !tool.category || !tool.description) return say('Please fill in the required fields.');

  const currentId = editing;
  const ok = await change(
    list => list.some(entry => entry.id === tool.id)
      ? list.map(entry => entry.id === tool.id ? tool : entry)
      : [...list, tool],
    `${currentId ? 'Update' : 'Add'} ${tool.name}`
  );
  if (ok) resetEditor();
});
