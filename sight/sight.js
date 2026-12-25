'use strict';
const $ = (id) => document.getElementById(id);
const native = location.origin === 'https://sight.smukk.invalid' && window.chrome?.webview;
const post = (payload) => native && native.postMessage(payload);
const read = (key, fallback) => {
  try {
    return JSON.parse(localStorage.getItem('sight.' + key)) ?? fallback;
  } catch {
    return fallback;
  }
};
function write(key, value) {
  try {
    localStorage.setItem('sight.' + key, JSON.stringify(value));
    return true;
  } catch {
    note(t('A tárhely nem írható. Exportáld a profilt!', 'Storage unavailable. Export your profile.'));
    return false;
  }
}
const hu = read('language', readLanguage()) === 'hu';
function readLanguage() {
  try {
    return JSON.parse(localStorage.getItem('smukk.lang')) || navigator.language.slice(0, 2);
  } catch {
    return navigator.language.slice(0, 2);
  }
}
const t = (h, e) => (hu ? h : e);
document.documentElement.lang = t('hu', 'en');
document.querySelectorAll('[data-hu]').forEach((n) => (n.textContent = t(n.dataset.hu, n.dataset.en)));
$('lang').textContent = t('EN', 'HU');
$('lang').onclick = () => {
  if (write('language', t('en', 'hu'))) location.reload();
};
$('site').onclick = () => (native ? post({ type: 'site' }) : location.assign(location.protocol === 'file:' ? '../index.html' : '../'));
$('get').hidden = !!native;
document.querySelector('.web-guide').hidden = !!native;
if (location.protocol === 'file:') $('proof-link').href = '../index.html#verify';
document.title = t('Smukk Sight | Ingyenes célkereszt-tervező', 'Smukk Sight | Free Online Crosshair Designer');
if (hu) document.querySelector('meta[name=description]').content = 'Tervezz célkeresztet tíz formából élő előnézettel. Ments átlátszó PNG-képet, vagy töltsd le a szerkeszthető JSON-profilt a Smukk Sight Windows-verziójához.';
function note(msg) {
  $('message').textContent = msg;
}
const button = (text, title, click) => {
  const b = document.createElement('button');
  b.type = 'button';
  b.title = title;
  b.setAttribute('aria-label', title);
  b.textContent = text;
  b.onclick = click;
  return b;
};
const choose = (node, selected) => node.setAttribute('aria-pressed', String(selected));
const canvas = $('reticle'),
  scene = $('scene');
const shapeName = (index) => (hu ? huShapes[index] : shapes[index]);
const parseOrDefault = (data) => {
  try {
    return parseProfile(data);
  } catch {
    return { ...defaults };
  }
};
let profile = parseOrDefault(read('draft', defaults));
const stored = read('profiles', []);
let saved = Array.isArray(stored) ? stored.map(parseOrDefault) : [];
let zoom = 2,
  screenInfo = null,
  legacy = null,
  lastImage = '',
  pending = false,
  active = false;
const colors = ['#55FFB6', '#52DCFA', '#B99AFF', '#FF6192', '#FF7752', '#FFF179', '#FFFFFF', '#151722'];
const on = (p, key) => p[key] && !((p.TStyle || p.Shape === 'T-shape') && key === 'TopArm');
const dotOn = (p) => p.DotEnabled || ['Dot', 'Cross with center dot'].includes(p.Shape);
const hasArms = (p) => !['Dot', 'Circle', 'Hollow circle'].includes(p.Shape);
const visible = (p) => p.Opacity > 0 && (dotOn(p) || !hasArms(p) || armIds.some((key) => on(p, key)));
function constrain() {
  for (const [key, axis] of [
    ['OffsetX', 'w'],
    ['OffsetY', 'h'],
  ]) {
    const extent = screenInfo?.[axis] || 16385;
    const floor = Math.floor(extent / 2);
    ranges[key] = [-floor, extent - floor - 1];
    $(key).min = -floor;
    $(key).max = extent - floor - 1;
    profile[key] = clamp(Math.round(profile[key]), ...ranges[key]);
  }
}
function draw() {
  pending = false;
  const { OffsetX: x, OffsetY: y } = profile;
  const centered =
    Math.abs(x * zoom) > scene.clientWidth / 2 - 18 || Math.abs(y * zoom) > scene.clientHeight / 2 - 18;
  canvas.style.transform =
    'translate(-50%,-50%) translate(' +
    (centered ? 0 : x * zoom) +
    'px,' +
    (centered ? 0 : y * zoom) +
    'px) scale(' +
    zoom +
    ')';
  $('position').textContent = (centered ? t('Követés · ', 'Following · ') : '') + 'X ' + x + '   Y ' + y;
  const signature = JSON.stringify({ ...profile, Name: '', OffsetX: 0, OffsetY: 0 });
  const update = lastImage !== signature;
  if (update) {
    drawReticle(canvas, profile);
    lastImage = signature;
  }
  if (native) {
    const m = { type: 'frame', x, y };
    if (update) m.image = canvas.toDataURL('image/png').split(',')[1];
    post(m);
  }
  write('draft', profile);
}
function redraw() {
  if (!pending) {
    pending = true;
    requestAnimationFrame(draw);
  }
}
function refresh() {
  constrain();
  const p = profile;
  $('shape').textContent = shapeName(shapes.indexOf(p.Shape));
  [...$('shapes').children].forEach((b, i) => choose(b, p.Shape === shapes[i]));
  [...$('swatches').children].forEach((b, i) => choose(b, p.Color === colors[i]));
  for (const id of ['DotEnabled', 'OutlineEnabled', 'TStyle']) $(id).checked = p[id];
  const requiredDot = ['Dot', 'Cross with center dot'].includes(p.Shape);
  $('DotEnabled').disabled = requiredDot;
  $('DotEnabled').checked = dotOn(p);
  $('arms').hidden = !hasArms(p);
  $('TStyle').disabled = p.Shape === 'T-shape';
  $('TStyle').checked = p.Shape === 'T-shape' || p.TStyle;
  armIds.forEach((key, i) => {
    const b = $('armButtons').children[i];
    b.disabled = i === 0 && $('TStyle').checked;
    choose(b, on(p, key));
    b.textContent = (p.Shape === 'X-shape' ? ['↖', '↗', '↘', '↙'] : ['↑', '→', '↓', '←'])[i];
  });
  for (const [key, [min, max]] of Object.entries(ranges)) {
    const ctrl = $(key);
    if (document.activeElement !== ctrl || ctrl.type === 'range') ctrl.value = p[key];
    if (ctrl.type !== 'range') continue;
    ctrl.disabled =
      (key === 'DotSize' && !dotOn(p)) ||
      (key === 'Outline' && !p.OutlineEnabled) ||
      (key === 'Gap' && ['Dot', 'Plus', 'Tiny cross', 'Circle', 'Hollow circle'].includes(p.Shape)) ||
      (key === 'Size' && ['Dot', 'Four squares'].includes(p.Shape)) ||
      (key === 'Thickness' && p.Shape === 'Dot');
    ctrl.parentElement.classList.toggle('inactive', ctrl.disabled);
    ctrl.style.setProperty('--pos', ((p[key] - min) / (max - min)) * 100 + '%');
    $(key + 'Value').textContent = p[key] + (key === 'Opacity' ? '%' : ' px');
  }
  $('color').value = p.Color;
  $('hex').value = p.Color;
  if (document.activeElement !== $('name')) $('name').value = p.Name;
  $('delete').disabled = !saved.some((item) => item.Name === p.Name);
  $('scale').textContent = zoom + '×';
  $('minus').disabled = zoom <= 0.5;
  $('plus').disabled = zoom >= 6;
  if (!visible(p))
    note(
      t(
        'A célkereszt most láthatatlan. Ellenőrizd a formát és a láthatóságot.',
        'Invisible reticle. Check shape and opacity.'
      )
    );
  else if ($('message').textContent.match(/láthatatlan|Invisible/)) note('');
  redraw();
}
function load(data) {
  profile = parseProfile(data);
  refresh();
}
function profileList() {
  const select = $('presets');
  select.replaceChildren(new Option(t('Profil betöltése…', 'Load profile…'), ''));
  for (const [name, items] of [
    [t('Saját', 'Saved'), saved],
    [t('Minták', 'Presets'), presets],
  ]) {
    if (!items.length) continue;
    const g = document.createElement('optgroup');
    g.label = name;
    for (const entry of items) {
      const o = new Option(entry.Name, entry.Name);
      o.profile = entry;
      g.append(o);
    }
    select.append(g);
  }
  select.value = '';
}
$('presets').onchange = (e) => {
  const selected = e.target.selectedOptions[0].profile;
  if (selected) load(selected);
  e.target.value = '';
};
$('name').oninput = (e) => {
  profile.Name = e.target.value.trim();
  $('delete').disabled = !saved.some((p) => p.Name === profile.Name);
};
$('name').onchange = () => {
  profile.Name = profile.Name || t('Saját', 'Custom');
  $('name').value = profile.Name;
  write('draft', profile);
};
$('save').onclick = () => {
  const existing = saved.find((p) => p.Name === profile.Name);
  if (existing && !confirm(t('Felülírod ezt a profilt? ', 'Replace this profile? ') + profile.Name)) return;
  const next = [{ ...profile }, ...saved.filter((p) => p !== existing)];
  if (write('profiles', next)) {
    saved = next;
    profileList();
    refresh();
    note(t('Profil elmentve.', 'Profile saved.'));
  }
};
$('delete').title = t('Profil törlése', 'Delete profile');
$('delete').onclick = () => {
  if (!confirm(t('Törlöd a profilt? ', 'Delete profile? ') + profile.Name)) return;
  const next = saved.filter((p) => p.Name !== profile.Name);
  if (write('profiles', next)) {
    saved = next;
    profileList();
    refresh();
    note(t('Profil törölve.', 'Profile deleted.'));
  }
};
function download(format, value) {
  if (native) {
    post({ type: 'save', format, value });
    return;
  }
  const a = document.createElement('a');
  a.download = 'Smukk-Sight.' + format;
  a.href =
    format === 'json'
      ? URL.createObjectURL(new Blob([value], { type: 'application/json' }))
      : 'data:image/png;base64,' + value;
  a.click();
  if (format === 'json') setTimeout(() => URL.revokeObjectURL(a.href), 3000);
}
$('export').onclick = () => download('json', JSON.stringify(profile, null, 2));
$('png').onclick = () => {
  draw();
  const out = document.createElement('canvas');
  const dim =
    2 *
    Math.ceil(
      Math.min(
        256,
        Math.max(profile.Size + profile.Gap + profile.Thickness * 2, profile.DotSize) + profile.Outline + 3
      )
    );
  out.width = out.height = dim;
  out.getContext('2d').drawImage(canvas, (dim - 512) / 2, (dim - 512) / 2);
  download('png', out.toDataURL().split(',')[1]);
};
const invalid = () => note(t('Érvénytelen vagy nem támogatott profil.', 'Invalid or unsupported profile.'));
function importProfile(text) {
  try {
    const next = parseProfile(JSON.parse(text));
    if (confirm(t('Betöltöd ezt a profilt? ', 'Load this profile? ') + next.Name)) {
      load(next);
      note(t('Profil betöltve.', 'Profile loaded.'));
    }
  } catch {
    invalid();
  }
}
$('import').onclick = () => $('importFile').click();
$('importFile').onchange = async (e) => {
  const f = e.target.files[0];
  e.target.value = '';
  if (!f) return;
  try {
    if (f.size <= 65536) importProfile(await f.text());
    else invalid();
  } catch {
    invalid();
  }
};
$('legacy').onclick = () => importProfile(legacy);
$('reset').onclick = () => {
  zoom = 2;
  load(defaults);
};
for (const [i, Shape] of shapes.entries()) {
  const b = button('', shapeName(i), () => {
    profile.Shape = Shape;
    refresh();
  });
  const art = document.createElement('canvas');
  art.width = art.height = 48;
  drawReticle(art, {
    ...defaults,
    Shape,
    Size: 12,
    Thickness: 3,
    Color: '#FFFFFF',
    OutlineEnabled: false,
    DotEnabled: false,
    DotSize: Shape === 'Dot' ? 12 : 5,
  });
  b.append(art);
  $('shapes').append(b);
}
for (const [key, [min, max, h, e]] of Object.entries(ranges)) {
  if (key.startsWith('Offset')) continue;
  const label = document.createElement('label');
  label.className = 'slider';
  const display = document.createElement('output');
  display.id = key + 'Value';
  display.htmlFor.add(key);
  const input = document.createElement('input');
  Object.assign(input, {
    id: key,
    type: 'range',
    min,
    max,
    step: ['Thickness', 'Outline', 'DotSize'].includes(key) ? 0.5 : 1,
  });
  input.oninput = () => {
    profile[key] = Number(input.value);
    refresh();
  };
  label.append(t(h, e), display, input);
  $(key === 'DotSize' || key === 'Outline' ? 'extra' : 'sliders').append(label);
}
for (const key of ['DotEnabled', 'OutlineEnabled', 'TStyle'])
  $(key).onchange = (e) => {
    profile[key] = e.target.checked;
    refresh();
  };
armIds.forEach((key, i) => {
  const b = button('', t(['Felső', 'Jobb', 'Alsó', 'Bal'][i], key), () => {
    profile[key] = !profile[key];
    refresh();
  });
  $('armButtons').append(b);
});
for (const col of colors) {
  const b = button('', col, () => {
    profile.Color = col;
    refresh();
  });
  b.style.background = col;
  $('swatches').append(b);
}
$('color').oninput = (e) => {
  profile.Color = e.target.value.toUpperCase();
  refresh();
};
$('hex').onchange = (e) => {
  const hex = e.target.value.trim().replace(/^#/, '').toUpperCase();
  if (/^[0-9A-F]{6}$/.test(hex)) profile.Color = '#' + hex;
  else note(t('Hatjegyű HEX színt adj meg, például #55FFB6.', 'Use six hex digits, e.g. #55FFB6.'));
  refresh();
};
$('hex').onkeydown = (e) => {
  if (e.key === 'Enter') $('hex').blur();
};
for (const key of ['OffsetX', 'OffsetY']) {
  $(key).oninput = (e) => {
    if (Number.isFinite(e.target.valueAsNumber)) {
      profile[key] = e.target.valueAsNumber;
      constrain();
      redraw();
    }
  };
  $(key).onchange = () => {
    $(key).value = profile[key];
  };
}
let start = null;
scene.onpointerdown = (e) => {
  if (e.target.closest('button') || e.button !== 0) return;
  scene.setPointerCapture(e.pointerId);
  start = { left: e.clientX, top: e.clientY, x: profile.OffsetX, y: profile.OffsetY };
};
scene.onpointermove = (e) => {
  if (!start || !scene.hasPointerCapture(e.pointerId)) return;
  profile.OffsetX = start.x + Math.round((e.clientX - start.left) / zoom);
  profile.OffsetY = start.y + Math.round((e.clientY - start.top) / zoom);
  refresh();
};
scene.onlostpointercapture = () => (start = null);
$('center').onclick = () => {
  profile.OffsetX = profile.OffsetY = 0;
  refresh();
};
$('scale').onclick = () => {
  zoom = 1;
  refresh();
};
$('minus').onclick = () => {
  zoom = Math.max(0.5, zoom - 1);
  refresh();
};
$('plus').onclick = () => {
  zoom = zoom === 0.5 ? 1 : Math.min(6, zoom + 1);
  refresh();
};
for (const [bg, h, e] of [
  ['range', 'Gyakorlópálya', 'Range'],
  ['grid', 'Rács', 'Grid'],
  ['dark', 'Sötét', 'Dark'],
  ['light', 'Világos', 'Light'],
]) {
  const b = button('', t(h, e), () => {
    scene.dataset.bg = bg;
    for (const node of $('switcher').children) choose(node, b === node);
  });
  b.dataset.bg = bg;
  choose(b, bg === 'range');
  $('switcher').append(b);
}
function updateOverlay(value) {
  active = value;
  choose($('toggle'), active);
  $('toggle').textContent = active
    ? t('Célkereszt elrejtése', 'Hide overlay')
    : t('Célkereszt indítása', 'Show overlay');
}
if (native) {
  $('get').hidden = true;
  $('monitor').hidden = $('toggle').hidden = false;
  $('monitor').onchange = (e) => post({ type: 'monitor', id: e.target.value });
  $('toggle').onclick = () => {
    draw();
    post({ type: 'toggle' });
  };
  updateOverlay(false);
  native.addEventListener('message', (e) => {
    const d = e.data;
    if (d.type === 'screens') {
      screenInfo = d.displays.find((screen) => screen.id === d.monitor);
      $('monitor').replaceChildren(
        ...d.displays.map(
          (s, i) => new Option(i + 1 + '. ' + s.w + ' × ' + s.h + (s.primary ? ' ★' : ''), s.id)
        )
      );
      $('monitor').value = d.monitor;
      $('hotkey').textContent = d.registered
        ? 'Ctrl + Shift + X  ·  Overlay'
        : t(
            'A Ctrl + Shift + X foglalt. Használd a felső gombot!',
            'Ctrl + Shift + X is unavailable. Use the top button.'
          );
      updateOverlay(d.active);
      refresh();
    }
    if (d.type === 'overlay') updateOverlay(d.active);
    if (d.type === 'legacy') {
      legacy = d.text;
      $('legacy').hidden = false;
    }
    if (d.type === 'saved') note(t('Fájl elmentve.', 'File saved.'));
    if (d.type === 'error') {
      if (d.code === 'overlayError') updateOverlay(false);
      note(t('A művelet nem sikerült.', 'The operation failed.'));
    }
  });
  post({ type: 'ready' });
} else {
  $('hotkey').textContent = t(
    'A képernyőfedvény a Windows-verzióban érhető el.',
    'Screen overlay is available in the Windows app.'
  );
}
note(t('Húzd az előnézetet a célkereszt mozgatásához.', 'Drag inside the preview to position the reticle.'));
profileList();
refresh();
new ResizeObserver(redraw).observe(scene);
