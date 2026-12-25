'use strict';

const $ = (id) => document.getElementById(id);
const el = (tag, props = {}, ...children) => {
  const node = Object.assign(document.createElement(tag), props);
  node.append(...children.filter((child) => child != null));
  return node;
};

const clean = (value) => {
  const str = String(value ?? '').trim();
  return /^(null|undefined)$/i.test(str) ? '' : str;
};

const fields = [
  'name',
  'category',
  'type',
  'version',
  'date',
  'description',
  'usage',
  'url',
  'sha256',
  'descriptionHu',
  'usageHu',
  'notes',
  'notesHu',
  'video',
];

function normalizeTool(tool) {
  const data = { ...tool };
  for (const key of fields) data[key] = clean(tool?.[key]);
  data.id = clean(tool?.id) || data.url || data.name;
  return data;
}

function safeUrl(value) {
  if (value === 'downloads/SmukkSight.exe') return true;
  try {
    const url = new URL(value);
    return (
      url.origin === 'https://github.com' &&
      !url.username &&
      !url.password &&
      /^\/[^/]+\/[^/]+\/releases\/(?:download\/[^/]+|latest\/download)\/[^/]+$/.test(url.pathname)
    );
  } catch {
    return false;
  }
}

function readSetting(key, fallback) {
  try {
    return JSON.parse(localStorage.getItem('smukk.' + key)) ?? fallback;
  } catch {
    return fallback;
  }
}

function saveSetting(key, value) {
  try {
    localStorage.setItem('smukk.' + key, JSON.stringify(value));
    return true;
  } catch {
    return false;
  }
}

let lang = readSetting('lang', navigator.language.split('-')[0]) === 'hu' ? 'hu' : 'en';
const tr = (en, hu) => (lang === 'hu' ? hu : en);

// Only fixed icon paths go into the SVG. Repository text is always inserted as text.
const paths = {
  grid: 'M3 3h7v7H3z M14 3h7v7h-7z M3 14h7v7H3z M14 14h7v7h-7z',
  list: 'M4 5h.2M9 5h12M4 12h.2M9 12h12M4 19h.2M9 19h12',
  x: 'M6 6l12 12M6 18 18 6',
  down: 'M12 3v17m-7-7 7 7 7-7',
  up: 'M12 21V4m-7 7 7-7 7 7',
  left: 'M21 12H3m7-7-7 7 7 7',
  right: 'M3 12h18m-7-7 7 7-7 7',
  external: 'M5 19 19 5M6 5h13v13',
  chevron: 'm6 9 6 6 6-6',
  search: 'M18 10.5a7.5 7.5 0 1 1-15 0 7.5 7.5 0 0 1 15 0ZM16 16l5 5',
  menu: 'M3 6h18M3 12h18M3 18h18',
  globe:
    'M22 12a10 10 0 1 1-20 0 10 10 0 0 1 20 0ZM2 12h20M12 2c-5.3 5.2-5.3 14.8 0 20 5.3-5.2 5.3-14.8 0-20Z',
  bookmark: 'M5.5 4c0-1 .9-1.6 1.8-1.6h9.4c1 0 1.8.6 1.8 1.6v17.5L12 17.2l-6.5 4.3Z',
  sort: 'M3 5h13M3 11h9M3 17h5M18 10v11m-4-4 4 4 4-4',
  lock: 'M5 10h14q1 0 1 1v9q0 1-1 1H5q-1 0-1-1v-9q0-1 1-1ZM7 10V7a5 5 0 0 1 10 0v3M12 14v3',
  shield: 'M12 2q4 3 9 3v6q0 7-9 11-9-4-9-11V5q5 0 9-3Zm-4 10 3 3 5-6',
  windows: 'M1 3.8 10.1 2.5V11H1ZM11.5 2.3 23 .7V11H11.5ZM1 12.5h9.1V21L1 19.7ZM11.5 12.5H23v10.3l-11.5-1.6Z',
  games:
    'M7 5h10q4 0 5 8l.5 4q0 4-3 2L16 16H8l-3.5 3q-3 2-3-2l.5-4q1-8 5-8ZM5 11h5M7.5 8.5v5M15 12h.4M18 9.5h.4',
  target: 'M20 12a8 8 0 1 1-16 0 8 8 0 0 1 16 0ZM12 1v6m0 10v6M1 12h6m10 0h6M11.5 12h1',
  stack: 'M12 2 2 7l10 5 10-5ZM2 12l10 5 10-5M2 17l10 5 10-5',
  pause: 'M8 5v14M16 5v14',
  play: 'M6 3.5v17l14-8.5Z',
  download: 'M12 2v13m-5-5 5 5 5-5M3 15v4q0 2 2 2h14q2 0 2-2v-4',
  copy: 'M9 9h12v12H9zM5 15H3V3h12v2',
  check: 'm4 12 5 5L20 6',
  terminal: 'm4 6 6 6-6 6M12 18h8',
  palette: 'M12 2a10 10 0 0 0 0 20c4 0 1-4 3-6s7 1 7-5c0-5-5-9-10-9ZM7 10h.2M12 7h.2M17 10h.2M7 15h.2',
  keyboard: 'M2 5h20v14H2zM6 9h.2m3.8 0h.2m3.8 0h.2M18 9h.2M6 12h.2m3.8 0h.2m3.8 0h.2M18 12h.2M9 15h6',
  mouse: 'M5 9a7 7 0 0 1 14 0v6a7 7 0 0 1-14 0ZM12 6v4',
  image: 'M3 3h18v18H3zM4 17l5-5 3 3 3-5 6 8M8 8h.2',
  tag: 'M2 3h10l10 10-9 9L2 11ZM7 7h.15',
};
function icon(name) {
  const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  svg.setAttribute('viewBox', '0 0 24 24');
  svg.setAttribute('aria-hidden', 'true');
  svg.classList.add('icon', 'i-' + name);
  const path = document.createElementNS(svg.namespaceURI, 'path');
  path.setAttribute('d', paths[name]);
  svg.append(path);
  return svg;
}
document.querySelectorAll('[data-icon]').forEach((node) => node.replaceWith(icon(node.dataset.icon)));

function setLanguage(dictionary) {
  document.documentElement.lang = lang;
  const t = (key) => tr(...dictionary[key]);
  $('language').value = lang;
  $('lang-code').textContent = lang.toUpperCase();
  document.querySelectorAll('[data-t]').forEach((node) => (node.textContent = t(node.dataset.t)));
  document.querySelectorAll('[data-label]').forEach((node) => {
    node.title = t(node.dataset.label);
    node.setAttribute('aria-label', node.title);
  });
}
$('language').onchange = (e) => {
  lang = e.target.value;
  saveSetting('lang', lang);
  localize();
};

// V3: media stored locally or in a release, plus statistics for exact matching artifacts.
const localSight = 'downloads/SmukkSight.exe';
function validPicture(src) {
  return (
    typeof src === 'string' &&
    (/^data:image\/(?:webp|png|jpeg);base64,[a-zA-Z0-9+/=]+$/.test(src) ||
      /^(assets|sight)\/[a-zA-Z0-9_-]+\.(?:png|webp|svg|jpg)$/.test(src))
  );
}
function validMovie(src) {
  return (
    typeof src === 'string' &&
    (/^assets\/(?:sight|brave|palette|keyboard|mouse|image)\.mp4$/.test(src) ||
      (safeUrl(src) && /\.(mp4|webm)$/i.test(src)))
  );
}
function sizeText(n) {
  if (!Number.isFinite(n) || n < 0) return '';
  const i = n < 1024 ? 0 : n < 1048576 ? 1 : 2;
  return (n / 1024 ** i).toLocaleString(lang, { maximumFractionDigits: 1 }) + ' ' + ['B', 'KB', 'MB'][i];
}
function releaseOf(item, assets) {
  const found = assets.find(
    (asset) =>
      asset.browser_download_url === item.url ||
      (item.url === localSight &&
        asset.name === 'SmukkSight.exe' &&
        item.sha256 &&
        asset.digest === 'sha256:' + item.sha256)
  );
  return found && safeUrl(found.browser_download_url) && found.browser_download_url !== localSight
    ? found
    : null;
}
function downloadStats(item, assets) {
  const count = releaseOf(item, assets)?.download_count;
  if (Number.isFinite(count)) return { count, date: '' };
  const snapshot = item.githubSnapshot;
  if (
    snapshot &&
    snapshot.url === item.url &&
    snapshot.sha256 === item.sha256 &&
    Number.isFinite(snapshot.count)
  )
    return snapshot;
  return {};
}
async function publicReleases(tools) {
  if (location.protocol === 'file:') return [];
  const repos = new Set();
  for (const item of tools) {
    if (item.url === localSight) repos.add('ItzAven/SmukkTools');
    else if (safeUrl(item.url)) repos.add(new URL(item.url).pathname.split('/').slice(1, 3).join('/'));
  }
  const results = await Promise.all(
    [...repos].slice(0, 12).map(async (repo) => {
      const key = 'gh3.' + repo;
      const cache = readSetting(key, null);
      if (cache?.time > Date.now() - 900000 && Array.isArray(cache.assets)) return cache.assets;
      try {
        const response = await fetch('https://api.github.com/repos/' + repo + '/releases?per_page=100', {
          signal: AbortSignal.timeout(7000),
          credentials: 'omit',
        });
        if (!response.ok) return [];
        const data = await response.json();
        const assets = data
          .filter((r) => !r.draft)
          .flatMap((r) =>
            (r.assets || []).map(
              ({ browser_download_url, name, size, digest, download_count, updated_at }) => ({
                browser_download_url,
                name,
                size,
                digest,
                download_count,
                updated_at,
                tag: r.tag_name,
              })
            )
          );
        saveSetting(key, { assets, time: Date.now() });
        return assets;
      } catch {
        return [];
      }
    })
  );
  return results.flat();
}
