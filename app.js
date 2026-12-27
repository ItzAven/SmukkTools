'use strict';

const catalog = document.body.classList.contains('catalog');
const labels = {
  goHome:['← Back','← Vissza'],
  enter:['Open library','Alkalmazástár megnyitása'],
  safety:['Verify downloads · VirusTotal & SHA-256','Letöltések ellenőrzése · VirusTotal és SHA-256'],
  intro: ["Design a crosshair, test your keyboard or convert images in your browser. Download Windows tools for your desktop.", "Tervezz célkeresztet, teszteld a billentyűzeted vagy alakíts át képeket a böngésződben. Windowsra is találsz letölthető eszközöket."],
  inBrowser: ["Pick a color and copy its HEX or RGB value, test keys and reaction time, or convert PNG, JPEG and WebP files locally.", "Másolj HEX- vagy RGB-színkódot, teszteld a billentyűket és a reakcióidődet, vagy alakíts át PNG-, JPEG- és WebP-fájlokat a saját eszközödön."],
  aboutText: ["SmukkTools is a collection of free tools in English and Hungarian. Try the browser versions first. The Windows overlay and Brave policy controls require separate downloads.", "A SmukkTools ingyenes, magyar és angol nyelvű eszközök gyűjteménye. Kezdd a böngészős változatokkal. A Windows felett megjelenő célkereszthez és a Brave házirendjének módosításához külön letöltés szükséges."],
  review: ["Save your work before changing a Brave policy. The script asks for administrator rights and force-closes Brave when applying changes. Check game rules before using an overlay.", "A Brave házirendjének módosítása előtt mentsd a munkádat. A szkript rendszergazdai jogosultságot kér, és módosításkor kényszerítve bezárja a Brave-et. Célkereszt használata előtt nézd meg a játék szabályait."],
  libraryIntro: ["Smukk Sight lets you export a crosshair as a transparent PNG. Brave Password Fix checks or changes Brave’s password manager policy on Windows.", "A Smukk Sightban átlátszó PNG-ként mentheted a célkeresztedet. A Brave Password Fix a Brave jelszókezelőjének Windows-házirendjét ellenőrzi vagy módosítja."],
  directDesigner: ["Open the crosshair designer", "Célkereszt tervezése"],
  checkTitle: ["Verify a download", "Letöltés ellenőrzése"],
  checkLead: ["Select a downloaded file to compare its SHA-256 here. Your file stays on this device. A match confirms identical data, but cannot guarantee safety.", "Válassz ki egy letöltött fájlt a SHA-256 ellenőrzéséhez. A fájl a készülékeden marad. Az egyezés igazolja, hogy a fájl tartalma azonos, de nem garantálja a biztonságát."],
  checkNote: ["A SHA-256 match confirms file identity, not safety. VirusTotal links appear only when a report is attached.", "Az egyező SHA-256 a fájl azonosságát igazolja, a biztonságát nem. VirusTotal-link csak csatolt jelentésnél jelenik meg."],
  repoSource: ["Website source", "A weboldal forrása"],
  releasesLink: ["GitHub Releases", "GitHub-kiadások"],
  plainHashes: ["SHA-256 list", "SHA-256 lista"],

  online: ['Browser tools', 'Online eszközök'],
  theme: ['Color theme', 'Színtéma'],
  violet: ['Violet', 'Lila'],
  blue: ['Blue', 'Kék'],
  green: ['Green', 'Zöld'],
  red: ['Red', 'Piros'],
  library: ['Tool library', 'Eszköztár'],
  about: ['About', 'Névjegy'],
  saved: ['Saved', 'Mentések'],
  menu: ['Menu', 'Menü'],
  eyebrow: ['Free Windows utilities', 'Ingyenes Windows-eszközök'],
  headline: ['Small tools.', 'Kis eszközök.'],
  highlight: ['Big impact.', 'Nagy hatás.'],
  explore: ['Explore tools', 'Eszközök'],
  pause: ['Pause animation', 'Animáció leállítása'],
  resume: ['Play animation', 'Animáció indítása'],
  search: ['Search tools…', 'Keresés…'],
  clear: ['Clear search', 'Keresés törlése'],
  grid: ['Grid view', 'Rácsnézet'],
  rows: ['List view', 'Listanézet'],
  categories: ['Categories', 'Kategóriák'],
  sort: ['Sort by', 'Rendezés'],
  new: ['Newest first', 'Legújabb elöl'],
  old: ['Oldest first', 'Legrégebbi elöl'],
  alpha: ['Name A–Z', 'Név szerint'],
  aboutHeading: ['About Smukk Tools', 'A Smukk Toolsról'],
  before: ['Before you run a tool', 'Futtatás előtt'],
  back: ['Back to top', 'Vissza az elejére'],
  close: ['Close', 'Bezárás'],
};

const t = (key) => tr(...labels[key]);
const store = readSetting('saved', []);
const bookmarks = new Set(Array.isArray(store) ? store : []);
const reduced = matchMedia('(prefers-reduced-motion: reduce)');
let paused = readSetting('paused', false) || reduced.matches;
let layout = readSetting('layout', 'grid') === 'rows' ? 'rows' : 'grid';
let category = '';
let onlySaved = catalog && new URLSearchParams(location.search).get('saved')==='1';
let items = [];
let state = 'loading';
let noticeTimer;

function notice(text) {
  clearTimeout(noticeTimer);
  $('notice').textContent = text;
  $('notice').hidden = false;
  noticeTimer = setTimeout(() => {
    $('notice').hidden = true;
  }, 2500);
}

const fold = (value) => value.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
const desc = (tool) => tr(tool.description, tool.descriptionHu || tool.description);
const guide = (tool) => tr(tool.usage, tool.usageHu || tool.usage);
const title = (tool) =>
  tool.name
    .replace(/^Brave password FIX$/, 'Brave Password Fix')
    .replace(/^Crosshair Studio FREE$/, 'Crosshair Studio Free') || tr('Untitled tool', 'Névtelen eszköz');
const categoryLabel = (value) => {
  if (value === 'BRAVE BROWSER') return 'Brave Browser';
  if (value === 'Gaming') return tr('Gaming', 'Játék');
  return value;
};
const kind = (tool) =>
  /brave/i.test(tool.name) ? 'brave' : /crosshair|smukk sight/i.test(tool.name) ? 'crosshair' : 'generic';

let liveAssets = [];
function download(tool) {
  if (wrongFile(tool) || !safeUrl(tool.url) || digestChanged(tool))
    return el('span', { className: 'unavailable' }, tr('Download unavailable', 'Nem tölthető le'));
  return el(
    'a',
    {
      className: 'btn primary download',
      href: tool.url,
      ...(tool.url === localSight ? { download: 'SmukkSight.exe' } : { target: '_blank' }),
      rel: 'noopener noreferrer',
      ariaLabel: tr('Download ', 'Letöltés – ') + title(tool),
    },
    icon('download'),
    tr('Download', 'Letöltés')
  );
}

function identity(tool, modal = false) {
  const type = kind(tool);
  const mark =
    type === 'brave'
      ? el('i', { className: 'brave-icon' })
      : icon(type === 'crosshair' ? 'target' : 'terminal');
  const label = categoryLabel(tool.category);
  const v = tool.version && 'v' + tool.version.replace(/^v(?=\d)/i, '');
  return el(
    'div',
    { className: 'identity' },
    el(
      'span',
      { className: 'tool-icon ' + type },
      validPicture(tool.iconImage) ? el('img', { src: tool.iconImage, alt: '' }) : mark
    ),
    el(
      'div',
      {},
      el(modal ? 'h2' : 'h3', modal ? { id: 'name' } : {}, title(tool)),
      el('div', { className: 'metadata' }, label, label && v ? el('span', { className: 'dot' }) : null, v)
    )
  );
}

function renderSave(btn, tool) {
  const on = bookmarks.has(tool.id);
  btn.setAttribute('aria-pressed', on);
  btn.title = on ? tr('Remove from saved', 'Eltávolítás a mentésekből') : tr('Save tool', 'Eszköz mentése');
  btn.setAttribute('aria-label', btn.title + ' – ' + title(tool));
}

function showSavedCount() {
  const total = items.filter((item) => bookmarks.has(item.id)).length;
  $('saved-count').hidden = !total;
  $('saved-count').textContent = total;
  $('saved').setAttribute('aria-pressed', onlySaved);
}

function card(tool) {
  const save = el('button', { className: 'icon-button save', type: 'button' }, icon('bookmark'));
  renderSave(save, tool);
  save.onclick = () => {
    if (bookmarks.has(tool.id)) bookmarks.delete(tool.id);
    else bookmarks.add(tool.id);
    if (!saveSetting('saved', [...bookmarks]))
      notice(tr('Saved for this page only.', 'Csak az oldal bezárásáig tároljuk.'));
    if (onlySaved) {
      const index = [...$('list').querySelectorAll('.save')].indexOf(save);
      render();
      const others = $('list').querySelectorAll('.save');
      (others[index] || others[index - 1] || $('msg').querySelector('button'))?.focus({
        preventScroll: true,
      });
    } else {
      renderSave(save, tool);
      showSavedCount();
    }
  };
  const details = el(
    'button',
    {
      className: 'details',
      type: 'button',
      onclick: () => showInfo(tool),
      ariaLabel: tr('View details for ', 'Részletek – ') + title(tool),
    },
    tr('View details', 'Részletek'),
    icon('right')
  );
  const node = el('article',{className:'tile'},identity(tool),save,
    el('div',{className:'tile-actions'},details,
      validMovie(tool.video)?demoButton(tool.video,title(tool)):null,download(tool)));
  node.dataset.tone = /island/i.test(tool.name)?'pink':/controller/i.test(tool.name)?'mint':kind(tool);
  node.onclick = e=>{if(!e.target.closest('button,a,.unavailable')) showInfo(tool)};
  node.dataset.id = tool.id;
  return node;
}

function demoButton(src, name) {
  const builtIn = src.startsWith('assets/');
  const label = tr('Watch demo', 'Bemutató megtekintése') + ' – ' + name + (builtIn ? ' (EN, 0:30)' : '');
  return el(
    'button',
    {
      className: 'demo',
      type: 'button',
      title: label,
      ariaLabel: label,
      onclick: () => watchDemo(src, name),
    },
    icon('play'),
    tr('Demo', 'Videó'),
    builtIn ? el('span', {}, '0:30') : null
  );
}
function designerLink() {
  return el(
    'a',
    { className: 'designer-link', href: designerUrl() },
    icon('target'),
    tr('Try online', 'Kipróbálom')
  );
}
function releaseLine(tool, withVideo = false) {
  const line = el('div', { className: 'release-line' });
  const recent = Date.now() - Date.parse(tool.date);
  if (sourceData(tool).openSource) line.append(el('span',{className:'flag'},tr('Open source','Nyílt forráskód')));
  if (tool.featured) line.append(el('span', { className: 'flag' }, tr('Featured', 'Kiemelt')));
  if (recent >= -86400000 && recent < 14 * 86400000)
    line.append(
      el(
        'span',
        { className: 'flag fresh' },
        tool.history?.length ? tr('Updated', 'Frissült') : tr('New', 'Új')
      )
    );
  const asset = releaseOf(tool, liveAssets);
  const bytes = sizeText(asset?.size ?? tool.bytes);
  if (bytes) line.append(el('span', {}, bytes));
  const { count, date } = downloadStats(tool, liveAssets);
  if (Number.isFinite(count))
    line.append(
      el(
        'span',
        {},
        icon('download'),
        count.toLocaleString(lang) + tr(' downloads', ' letöltés') + (date ? ' · ' + date : '')
      )
    );
  if (withVideo && validMovie(tool.video)) line.append(demoButton(tool.video, title(tool)));
  return line;
}
function updateAssetInfo() {
  for (const node of document.querySelectorAll('.tile[data-id],#info-content[data-id]')) {
    const tool = items.find((item) => item.id === node.dataset.id);
    if (!tool) continue;
    node.querySelector('.release-line')?.replaceWith(releaseLine(tool, node.matches('.card')));
    const a = releaseOf(tool, liveAssets);
    const link = node.querySelector('a.download');
    if (link && digestChanged(tool)) link.replaceWith(download(tool));
    if (a && link && tool.url === localSight) link.href = a.browser_download_url;
  }
}
function extraInfo(tool) {
  const area = el('div', { className: 'extra-info' });
  const share = el(
    'button',
    { className: 'details', type: 'button' },
    icon('copy'),
    tr('Copy link', 'Link másolása')
  );
  share.onclick = async () => {
    try {
      await navigator.clipboard.writeText(location.href);
      share.replaceChildren(icon('check'), tr('Copied', 'Kimásolva'));
    } catch {
      const input = el('input', { readOnly: true, value: location.href });
      share.replaceWith(input);
      input.select();
    }
  };
  area.append(el('div', { className: 'extra-actions' }, releaseLine(tool), share));
  if (validMovie(tool.video))
    area.append(demoPlayer(tool.video, title(tool), validPicture(tool.coverImage) ? tool.coverImage : ''));
  else if (validPicture(tool.coverImage))
    area.append(el('img', { className: 'cover', src: tool.coverImage, alt: title(tool) }));
  if (tool.webDesigner) area.append(designerLink());
  return area;
}
function historyBlock(tool) {
  const section = el(
    'details',
    { className: 'history' },
    el('summary', {}, tr('Version history', 'Verziótörténet'))
  );
  for (const v of [tool, ...(Array.isArray(tool.history) ? tool.history : [])]) {
    section.append(
      el('strong', {}, [v.version, v.date].filter(Boolean).join(' · ')),
      el('p', {}, tr(v.notes, v.notesHu || v.notes) || '')
    );
  }
  return section;
}
function showInfo(tool) {
  const url = new URL(location.href);
  url.searchParams.set('tool', tool.id);
  url.hash = '';
  try {
    history.replaceState(null, '', url);
  } catch {}
  $('info-content').dataset.id = tool.id;
  const usage = guide(tool);
  const instructions = [];
  let group = el('ol');
  for (const string of usage
    .split('\n')
    .map((s) => s.trim())
    .filter(Boolean)) {
    const numbered = /^(\d+)[.)]\s+(.+)/.exec(string);
    if (numbered) {
      if (!group.childElementCount) {
        group.start = Number(numbered[1]);
        instructions.push(group);
      }
      group.append(el('li', {}, numbered[2]));
    } else {
      instructions.push(el('p', { className: 'note' }, string));
      group = el('ol');
    }
  }
  const fileType = tool.url.split('/').pop().split('?')[0].split('.').pop().toUpperCase();
  const type = tool.type === 'Other' && /^[A-Z0-9]{2,6}$/.test(fileType) ? fileType : tool.type;
  const meta = [type, tool.date].filter(Boolean).join('  ·  ');
  const code = el('code', {}, tool.sha256);
  const copy = el(
    'button',
    { className: 'icon-button', type: 'button', title: tr('Copy checksum', 'Ellenőrzőösszeg másolása') },
    icon('copy')
  );
  copy.setAttribute('aria-label', copy.title);
  copy.onclick = async () => {
    try {
      await navigator.clipboard.writeText(tool.sha256);
      copy.replaceChildren(icon('check'));
      copy.title = tr('Copied', 'Kimásolva');
      copy.setAttribute('aria-label', copy.title);
    } catch {
      const range = document.createRange();
      range.selectNodeContents(code);
      const selection = getSelection();
      selection.removeAllRanges();
      selection.addRange(range);
      copy.insertAdjacentText('beforebegin', tr('Select Copy', 'Másolás kézzel'));
      copy.hidden = true;
    }
  };
  $('info-content').replaceChildren(
    identity(tool, true),
    extraInfo(tool),
    el('p', {}, desc(tool)),
    ...(usage ? [el('h3', {}, tr('How to use', 'Használati útmutató')), ...instructions] : []),
    ...(tool.sha256 ? [el('h3', {}, 'SHA-256'), el('div', { className: 'checksum' }, code, copy)] : []),
    sourcePanel(tool),
    evidenceLinks(tool),
    historyBlock(tool),
    el('div', { className: 'dialog-bottom' }, el('span', {}, meta), download(tool))
  );
  updateAssetInfo();
  $('info').showModal();
  $('info').scrollTop = 0;
}
$('info').addEventListener('close', () => {
  if ($('info').open) return;
  $('info-content').replaceChildren();
  delete $('info-content').dataset.id;
  const url = new URL(location.href);
  url.searchParams.delete('tool');
  url.hash = 'library';
  try {
    history.replaceState(null, '', url);
  } catch {}
});
$('close').onclick = () => $('info').close();
$('info').onclick = (e) => {
  if (e.target === $('info')) $('info').close();
};

function makeChips() {
  const cats = [...new Set(items.map((item) => item.category).filter(Boolean))].sort();
  if (!cats.includes(category)) category = '';
  $('chips').replaceChildren(
    ...['', ...cats].map((value) => {
      const glyph = !value
        ? 'stack'
        : /brave|browser/i.test(value)
          ? 'globe'
          : /gaming/i.test(value)
            ? 'games'
            : 'tag';
      const button = el(
        'button',
        {
          type: 'button',
          className: 'chip',
          value,
          onclick: () => {
            category = value;
            render();
          },
        },
        icon(glyph),
        categoryLabel(value) || tr('All tools', 'Összes')
      );
      return button;
    })
  );
}

function empty(text, action, callback) {
  $('msg').hidden = false;
  $('msg').replaceChildren(el('p', {}, text));
  if (action) $('msg').append(el('button', { className: 'btn', type: 'button', onclick: callback }, action));
}

function render() {
  for (const btn of $('chips').children) btn.setAttribute('aria-pressed', category === btn.value);
  for (const view of ['grid', 'rows']) $(view).setAttribute('aria-pressed', layout === view);
  $('library-title').textContent = t(onlySaved ? 'saved' : 'library');
  $('sort-title').textContent = t($('sort').value);
  $('list').className = layout;
  $('clear').hidden = !$('q').value;
  document.querySelector('kbd').hidden = !$('clear').hidden;
  showSavedCount();
  if (!catalog || state === 'loading') return;
  if (state === 'failed') {
    $('count').textContent = '–';
    return empty(
      tr('Could not load the library.', 'Nem sikerült betölteni az eszköztárat.'),
      tr('Try again', 'Újra'),
      loadTools
    );
  }
  const terms = fold($('q').value).split(/\s+/).filter(Boolean);
  const hits = items.filter((tool) => {
    if (onlySaved && !bookmarks.has(tool.id)) return false;
    if (category && category !== tool.category) return false;
    const search = fold([...fields.map((key) => tool[key]), categoryLabel(tool.category)].join(' '));
    return terms.every((term) => search.includes(term));
  });
  const sort = $('sort').value;
  hits.sort((a, b) =>
    sort === 'alpha'
      ? title(a).localeCompare(title(b), lang)
      : (sort === 'old' ? 1 : -1) * a.date.localeCompare(b.date)
  );

  $('count').textContent = hits.length;
  $('list').replaceChildren(...hits.map(card));
  updateAssetInfo();
  $('msg').hidden = true;
  if (!items.length) return empty(tr('No tools published yet.', 'Még nincs közzétett eszköz.'));
  if (!hits.length) {
    const noSaved = onlySaved && $('saved-count').hidden;
    empty(
      noSaved
        ? tr(
            'Use the bookmark icon to save a tool here.',
            'A könyvjelző ikonra kattintva ide mentheted az eszközeidet.'
          )
        : tr(
            'No matching tools. Try another keyword or category.',
            'Nincs találat. Próbálj másik kulcsszót vagy kategóriát.'
          ),
      tr('Show all tools', 'Összes eszköz'),
      () => {
        resetFilters();
        $('q').focus({ preventScroll: true });
      }
    );
  }
}

function resetFilters(saved = false) {
  category = '';
  $('q').value = '';
  onlySaved = saved;
  render();
}

$('saved').onclick = () => {
  if(!catalog) return location.assign('library.html?saved=1');
  resetFilters(!onlySaved);
  $('library').scrollIntoView();
};

$('q').oninput = render;
$('sort').onchange = render;
$('clear').onclick = () => {
  $('q').value = '';
  render();
  $('q').focus();
};
for (const view of ['grid', 'rows'])
  $(view).onclick = () => {
    layout = view;
    saveSetting('layout', view);
    render();
  };

function menu(show) {
  $('menu').setAttribute('aria-expanded', show);
  $('menu').replaceChildren(icon(show ? 'x' : 'menu'));
  $('nav').classList.toggle('open', show);
  if (show) $('nav-library').focus({ preventScroll: true });
}
$('menu').onclick = () => menu(!$('nav').classList.contains('open'));
document.addEventListener('click', (e) => {
  if (!e.composedPath().includes($('menu')) && $('nav').classList.contains('open')) menu(false);
});
document.addEventListener('focusin', (e) => {
  if ($('nav').classList.contains('open') && !e.target.closest('#nav,#menu')) menu(false);
});
document.addEventListener('keydown', (e) => {
  if (document.querySelector('dialog[open]') || e.ctrlKey || e.altKey || e.metaKey) return;
  if (e.key === '/' && !/INPUT|SELECT|TEXTAREA/.test(e.target.tagName)) {
    e.preventDefault();
    if(!catalog) return location.assign('library.html?search=1');
    $('q').focus({ preventScroll: true });
    $('library').scrollIntoView();
  }
  if (e.key === 'Escape' && $('nav').classList.contains('open')) {
    menu(false);
    $('menu').focus();
  }
});

function syncMotion() {
  document.body.classList.toggle('motion-opt-in', reduced.matches && !paused);
  document.body.classList.toggle('paused', paused);
  $('motion').replaceChildren(icon(paused ? 'play' : 'pause'));
  $('motion').dataset.label = paused ? 'resume' : 'pause';
  $('motion').title = t($('motion').dataset.label);
  $('motion').setAttribute('aria-label', $('motion').title);
}
$('motion').onclick = () => {
  paused = !paused;
  saveSetting('paused', paused);
  syncMotion();
};
reduced.addEventListener('change', () => {
  paused = reduced.matches || readSetting('paused', false);
  syncMotion();
});

// Each area has a matching 3D render with that switch depressed.
function animatePad() {
  const pad = document.querySelector('.pad');
  const base = pad.querySelector('img');
  const points = [
    [35.37, 21.25],
    [55.5, 29.29],
    [24.37, 35.98],
    [44.5, 44.03],
    [64.63, 52.07],
  ];
  const frames = points.map((point, i) => {
    const frame = el('img', { src: 'assets/key' + i + '.webp', alt: '', className: 'key', draggable: false });
    pad.append(frame);
    return frame;
  });
  let active = -1,
    timer;
  function show(i) {
    if (i === active) return;
    if (active >= 0) frames[active].classList.remove('on');
    base.style.clipPath = '';
    active = -1;
    if (i < 0 || !frames[i].naturalWidth || paused) return;
    const [x, y] = points[i];
    // Cut out the unpressed silhouette, including the transparent top edge.
    const a = x - 15.6,
      b = x + 15.6,
      c = y - 13.6,
      d = y + 25.8;
    base.style.clipPath =
      'polygon(evenodd,0 0,100% 0,100% 100%,0 100%,0 0,' +
      [
        a + '% ' + c + '%',
        b + '% ' + c + '%',
        b + '% ' + d + '%',
        a + '% ' + d + '%',
        a + '% ' + c + '%',
      ].join(',') +
      ')';
    frames[i].classList.add('on');
    active = i;
  }
  // A stationary mouse may already be over a key when its image loads.
  let hover = -1;
  frames.forEach((frame,i) => frame.addEventListener('load', () => {
    if (hover === i && pad.matches(':hover')) show(i);
  }));
  pad.addEventListener('pointerenter', e => { if (e.pointerType === 'mouse') pointer(e); });
  pad.addEventListener('pointermove', pointer);
  pad.addEventListener('pointerdown', pointer);
  function pointer(e) {
    if (paused) return;
    const rect = pad.getBoundingClientRect();
    const x = ((e.clientX - rect.left) * 100) / rect.width;
    const y = ((e.clientY - rect.top) * 100) / rect.height;
    const key = points.findIndex(([cx, cy]) => {
      const dx = x - cx,
        dy = (y - cy) * 0.8;
      return Math.abs(0.878 * dx + 0.48 * dy) < 10 && Math.abs(-0.48 * dx + 0.878 * dy) < 6.2;
    });
    hover = e.pointerType === 'mouse' ? key : -1;
    pad.style.cursor = key >= 0 ? 'pointer' : '';
    if (e.type === 'pointerdown' && key >= 0 && pad.animate) {
      // A mouse hover already depressed this key. Give clicks a second tactile pulse.
      pad.animate([{ scale: '1' }, { scale: '.987' }, { scale: '1' }], { duration: 230, easing: 'ease-out' });
    }
    if (e.type === 'pointerdown' || (e.pointerType === 'mouse' && key !== active)) {
      clearTimeout(timer);
      show(key);
      if (e.pointerType !== 'mouse') timer = setTimeout(() => show(-1), 230);
    }
  }
  pad.addEventListener('pointerleave', (e) => {
    if (e.pointerType === 'mouse') { hover = -1; show(-1); }
  });
  pad.addEventListener('pointercancel', () => show(-1));
  reduced.addEventListener('change', () => show(-1));
  $('motion').addEventListener('click', () => show(-1));
}
function localize() {
  setLanguage(labels);
  document.title = tr('SmukkTools | Free Windows Utilities & Browser Tools', 'SmukkTools | Ingyenes Windows- és böngészős eszközök');
  document.querySelector('meta[name=description]').content = tr('Design a custom crosshair, test your keyboard and reaction time, or convert an image in your browser. Explore Smukk Sight and Brave Password Fix for Windows.', 'Tervezz célkeresztet, tesztelj billentyűzetet és reakcióidőt, vagy alakíts át képeket a böngészőben. Ismerd meg a Smukk Sight és a Brave Password Fix eszközöket.');
  if(catalog){
    document.title=t('library')+' | SmukkTools';
    document.querySelector('meta[name=description]').content=tr('Search free Windows apps and browse demos and source code.','Ingyenes Windows-alkalmazások, bemutatók és forráskódok keresése.');
  }
  if (state === 'ready' && !catalog) renderProofs(items);
  $('q').placeholder = t('search');
  syncMotion();
  makeChips();
  render();
}

async function loadTools() {
  state = 'loading';
  $('msg').hidden = true;
  $('count').textContent = '…';
  try {
    let data;
    if (location.protocol === 'file:') {
      // Only a double-clicked local copy needs a snapshot. Hosted pages always use programs.json.
      await new Promise((resolve, reject) => {
        document.head.append(el('script', { src: 'assets/offline.js', onload: resolve, onerror: reject }));
      });
      data = window.smukkOffline;
    } else {
      const response = await fetch('programs.json', { cache: 'no-cache' });
      if (!response.ok) throw new Error('HTTP ' + response.status);
      data = await response.json();
    }
    if (!Array.isArray(data)) throw new Error('Expected array');
    items = data.map(normalizeTool).filter((x) => !x.hidden);
    state = 'ready';
    if(!catalog) renderProofs(items);
  } catch {
    state = 'failed';
  }
  makeChips();
  render();
  if (state === 'ready') {
    const selected = items.find((x) => x.id === new URLSearchParams(location.search).get('tool'));
    if (selected) showInfo(selected);
    liveAssets = await publicReleases(items);
    refreshWarnings(items);
    updateAssetInfo();
  }
}
$('year').textContent = new Date().getFullYear();
localize();
if(!catalog) animatePad();
else if(location.search.includes('search=1')) $('q').focus();
loadTools();
