
'use strict';

const $ = id => document.getElementById(id);

const fields = [
  'name',
  'category',
  'type',
  'version',
  'date',
  'description',
  'usage',
  'url',
  'sha256'
];

let items = [];
let assets = [];
let editing = null;
let busy = false;
let connected = false;

if (location.hostname.endsWith('.github.io')) {
  $('owner').value = location.hostname.split('.')[0];

  const parts = location.pathname.split('/').filter(Boolean);

  $('repo').value = parts.length
    ? parts[0]
    : location.hostname.split('.')[0] + '.github.io';
}

const clean = value => {
  if (value === null || value === undefined) return '';

  const result = String(value).trim();

  if (
    !result ||
    result.toLowerCase() === 'null' ||
    result.toLowerCase() === 'undefined'
  ) {
    return '';
  }

  return result;
};

const say = message => {
  $('status').textContent = message;
};

const base = () =>
  `https://api.github.com/repos/${encodeURIComponent($('owner').value.trim())}/${encodeURIComponent($('repo').value.trim())}`;

async function api(path, options = {}) {
  const token = $('token').value.trim();

  if (!token) {
    throw new Error('Enter your GitHub token first.');
  }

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
      new Error(
        `GitHub error ${response.status}: ${body.message || response.statusText}`
      ),
      { status: response.status }
    );
  }

  return response.status === 204 ? null : response.json();
}

const decode = value =>
  new TextDecoder().decode(
    Uint8Array.from(
      atob(value.replace(/\s/g, '')),
      character => character.charCodeAt(0)
    )
  );

const encode = value =>
  btoa(
    Array.from(
      new TextEncoder().encode(value),
      byte => String.fromCharCode(byte)
    ).join('')
  );

function normalizeTool(tool) {
  const result = {};

  fields.forEach(key => {
    result[key] = clean(tool?.[key]);
  });

  result.id = clean(tool?.id);

  return result;
}

async function load() {
  try {
    const file = await api('/contents/programs.json');

    const parsed = JSON.parse(decode(file.content));

    if (!Array.isArray(parsed)) {
      throw new Error('programs.json must contain a JSON array.');
    }

    return {
      list: parsed.map(normalizeTool),
      sha: file.sha
    };

  } catch (error) {
    if (error.status === 404) {
      return { list: [], sha: undefined };
    }

    throw error;
  }
}

async function change(mutator, message) {
  if (busy || !connected) return false;

  busy = true;
  $('save').disabled = true;

  say('Saving changes to GitHub...');

  try {
    const latest = await load();
    const next = mutator(latest.list);

    const content = JSON.stringify(next, null, 2) + '\n';

    await api('/contents/programs.json', {
      method: 'PUT',
      headers: {
        'Content-Type': 'application/json'
      },
      body: JSON.stringify({
        message,
        ...(latest.sha ? { sha: latest.sha } : {}),
        content: encode(content)
      })
    });

    items = next.map(normalizeTool);

    draw();

    say('Saved successfully. Your website may take a minute or two to update.');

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
    $('rows').append(
      Object.assign(document.createElement('p'), {
        className: 'panel-intro',
        textContent: 'No tools published yet. Add your first tool using the form.'
      })
    );
  }

  for (const tool of items) {
    const row = document.createElement('div');
    row.className = 'tool-row';

    const details = document.createElement('div');

    const name = document.createElement('strong');
    name.textContent = clean(tool.name) || 'Untitled tool';

    const meta = document.createElement('small');

    meta.textContent = [
      clean(tool.category),
      clean(tool.type),
      clean(tool.version)
    ].filter(Boolean).join(' · ');

    details.append(name, meta);

    const actions = document.createElement('div');
    actions.className = 'row-actions';

    actions.append(
      makeButton('Edit', () => {
        editing = tool.id;

        fields.forEach(key => {
          $(key).value = clean(tool[key]);
        });

        $('editor-title').textContent = 'Edit tool';
        $('save').textContent = 'Update tool';

        $('form').scrollIntoView({
          behavior: 'smooth',
          block: 'start'
        });
      }),

      makeButton('Delete', async () => {
        if (!confirm(`Delete "${tool.name || 'Untitled tool'}" from the public list?`)) {
          return;
        }

        const ok = await change(
          list => list.filter(entry => entry.id !== tool.id),
          `Remove ${tool.name || 'tool'}`
        );

        if (ok && editing === tool.id) {
          resetEditor();
        }
      })
    );

    row.append(details, actions);
    $('rows').append(row);
  }

  const categories = [
    ...new Set(items.map(tool => clean(tool.category)).filter(Boolean))
  ].sort();

  $('cats').replaceChildren(
    ...categories.map(value => new Option(value, value))
  );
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

  $('token').value = '';

  $('panel').hidden = true;
  $('disconnect').hidden = true;
  $('connect-panel').hidden = false;

  $('asset').replaceChildren(
    new Option('Connect to load release files', '')
  );

  $('rows').replaceChildren();

  resetEditor();

  say('Disconnected. Your token has been cleared from this page.');
}

$('connect').addEventListener('click', async () => {
  if (
    !$('owner').value.trim() ||
    !$('repo').value.trim() ||
    !$('token').value.trim()
  ) {
    say('Enter the repository owner, repository name and token.');
    return;
  }

  $('connect').disabled = true;
  say('Connecting to GitHub...');

  try {
    await api('');

    const data = await load();
    items = data.list;

    const releases = await api('/releases?per_page=100');

    assets = releases.flatMap(release =>
      (release.assets || []).map(asset => ({
        ...asset,
        tag: release.tag_name
      }))
    );

    $('asset').replaceChildren(
      new Option(
        assets.length
          ? 'Choose a release file...'
          : 'No release assets found',
        ''
      ),

      ...assets.map((asset, index) =>
        new Option(
          `${asset.tag || 'Release'} / ${asset.name}`,
          String(index)
        )
      )
    );

    showConnected();
    draw();

    say(`Connected successfully. ${items.length} tool(s) loaded.`);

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
  const index = Number($('asset').value);

  if (!$('asset').value || !Number.isInteger(index)) return;

  const asset = assets[index];

  if (!asset) return;

  $('url').value = clean(asset.browser_download_url);
  $('version').value = clean(asset.tag);
  $('date').value = clean(asset.updated_at).slice(0, 10);

  $('sha256').value = clean(asset.digest)
    .replace(/^sha256:/i, '');
});

$('form').addEventListener('reset', () => {
  editing = null;

  $('editor-title').textContent = 'Add a new tool';
  $('save').textContent = 'Publish tool';
});

$('form').addEventListener('submit', async event => {
  event.preventDefault();

  if (!connected) {
    say('Connect to GitHub before publishing.');
    return;
  }

  const tool = {
    id: editing || (
      typeof crypto.randomUUID === 'function'
        ? crypto.randomUUID()
        : String(Date.now())
    )
  };

  fields.forEach(key => {
    tool[key] = clean($(key).value);
  });

  if (!/^https:\/\/github\.com\//i.test(tool.url)) {
    say('The download link must be a valid GitHub URL.');
    return;
  }

  if (!tool.name || !tool.category || !tool.description) {
    say('Please fill in the required fields.');
    return;
  }

  const ok = await change(
    list => list.some(entry => entry.id === tool.id)
      ? list.map(entry => entry.id === tool.id ? tool : entry)
      : [...list, tool],
    `${editing ? 'Update' : 'Add'} ${tool.name}`
  );

  if (ok) {
    resetEditor();
  }
});
