'use strict';

const themes = ['violet', 'blue', 'green', 'red'];
function setTheme(value) {
  const name = themes.includes(value) ? value : 'violet';
  document.body.dataset.theme = name;
  $('theme').value = name;
}
setTheme(readSetting('theme', 'violet'));
$('theme').onchange = (e) => {
  setTheme(e.target.value);
  saveSetting('theme', e.target.value);
};
const hero = document.querySelector('.hero');
const hardware = hero.querySelector('.device'),
  traces = hero.querySelector('.circuit');
function tilt(x = 0, y = 0) {
  hardware.style.rotate = x * 2 + 'deg';
  hardware.style.translate = x * 12 + 'px ' + y * 12 + 'px';
  traces.style.translate = -x * 16 + 'px ' + -y * 10 + 'px';
  hero.style.setProperty('--tilt-x', x * 30 + 'px');
  hero.style.setProperty('--tilt-y', y * 22 + 'px');
}
hero.addEventListener('pointermove', (ev) => {
  if (paused || reduced.matches || ev.pointerType !== 'mouse') return;
  const r = hero.getBoundingClientRect();
  tilt((ev.clientX - r.left) / r.width - 0.5, (ev.clientY - r.top) / r.height - 0.5);
});
hero.addEventListener('pointerleave', () => tilt());
$('motion').addEventListener('click', () => tilt());
reduced.addEventListener('change', () => tilt());

const tools = [
  ['target', 'Smukk Sight', 'Smukk Sight', 'Crosshair designer', 'Célkereszt-tervező', null],
  ['palette', 'Color picker', 'Színválasztó', 'HEX ↔ RGB', 'HEX ↔ RGB', colorLab],
  ['keyboard', 'Keyboard test', 'Billentyűteszt', 'Test each key', 'Gombok ellenőrzése', keyboardLab],
  ['mouse', 'Reaction test', 'Reakcióteszt', 'Speed & clicks', 'Reakcióidő és kattintás', speedLab],
  ['image', 'Image converter', 'Képátalakító', 'Resize & compress', 'Átméretezés és tömörítés', photoLab],
];
const lab = el('dialog', { id: 'lab' });
lab.setAttribute('aria-labelledby', 'lab-title');
document.body.append(lab);
let cleanup = () => {};
lab.onclose = () => {
  lab.classList.remove('watch');
  cleanup();
  cleanup = () => {};
  lab.replaceChildren();
};
lab.onclick = (e) => {
  if (e.target === lab) lab.close();
};
const action = (text, handler, primary = false) =>
  el('button', { type: 'button', className: 'btn' + (primary ? ' primary' : ''), onclick: handler }, text);
const input = (label, properties) => el('input', { ariaLabel: label, ...properties });
const field = (label, node) => el('label', {}, label, node);
const line = (...children) => el('div', { className: 'labline' }, ...children);
function watchDemo(src, name) {
  if (!validMovie(src) || lab.open) return;
  const builtIn = src.startsWith('assets/');
  const player = demoPlayer(src, name);
  const video = player.querySelector('video');
  const close = action('×', () => lab.close());
  close.className = 'icon-button lab-close';
  close.ariaLabel = t('close');
  lab.classList.add('watch');
  lab.append(
    el(
      'div',
      { className: 'sheet' },
      close,
      el('h2', { id: 'lab-title' }, name, builtIn ? el('small', { className: 'flag' }, 'EN · 0:30') : null),
      player
    )
  );
  cleanup = () => {
    video.pause();
    video.removeAttribute('src');
    video.load();
  };
  lab.showModal();
  player.playDemo();
}
function renderOnline() {
  $('webtools').replaceChildren(
    ...tools.map(([symbol, en, hu, copy, help, callback]) => {
      const text = tr(en, hu);
      const props = callback
        ? {
            type: 'button',
            onclick: () => {
              const content = el('div', { className: 'experiment' });
              const close = action('×', () => lab.close());
              close.className = 'icon-button lab-close';
              close.ariaLabel = t('close');
              lab.append(
                el('div', { className: 'sheet' }, close, el('h2', { id: 'lab-title' }, text), content)
              );
              cleanup = callback(content) || (() => {});
              lab.showModal();
            },
          }
        : { href: 'sight/index.html' };
      return el(
        'div',
        { className: 'web-tile' },
        el(
          callback ? 'button' : 'a',
          { className: 'web-tool', ...props },
          el('span', {}, icon(symbol), icon('external')),
          el('b', {}, text),
          el('small', {}, tr(copy, help))
        ),
        demoButton('assets/' + (symbol === 'target' ? 'sight' : symbol) + '.mp4', text)
      );
    })
  );
}
$('language').addEventListener('change', renderOnline);
renderOnline();

function colorLab(box) {
  const color = input('Color', { type: 'color', value: '#b69aff' });
  const hex = input('HEX', { value: '#B69AFF', maxLength: 7, spellcheck: false });
  const channels = ['R', 'G', 'B'].map((key) => input(key, { type: 'number', min: 0, max: 255 }));
  const status = el('p', { role: 'status' });
  const set = (value) => {
    color.value = value;
    hex.value = value.toUpperCase();
    channels.forEach((c, i) => (c.value = parseInt(value.slice(1 + i * 2, 3 + i * 2), 16)));
    status.textContent = '';
  };
  color.oninput = () => set(color.value);
  hex.onchange = () => {
    const raw = hex.value.trim().replace(/^#/, '');
    if (/^[a-f0-9]{6}$/i.test(raw)) set('#' + raw);
    else status.textContent = tr('Enter six hexadecimal digits.', 'Hat hexadecimális számjegyet adj meg.');
  };
  for (const chan of channels)
    chan.onchange = () =>
      set(
        '#' +
          channels
            .map((c) =>
              Math.round(Math.min(255, Math.max(0, +c.value)))
                .toString(16)
                .padStart(2, '0')
            )
            .join('')
      );
  const copy = action(
    tr('Copy HEX', 'HEX másolása'),
    async () => {
      try {
        await navigator.clipboard.writeText(color.value.toUpperCase());
        status.textContent = tr('Copied', 'Kimásolva');
      } catch {
        hex.select();
      }
    },
    true
  );
  set(color.value);
  box.append(
    color,
    line(field('HEX', hex), copy),
    line(...channels.map((c, i) => field('RGB'[i], c))),
    status
  );
}

function keyboardLab(box) {
  const label = el('output', { className: 'readout' }, '—');
  const log = el('div', { className: 'keylog' });
  const pressed = new Map();
  const down = (e) => {
    if (e.key === 'Escape' || e.key === 'Tab' || (e.ctrlKey && e.key === 'w')) return;
    if (!['Enter', ' '].includes(e.key) || e.target === lab) e.preventDefault();
    if (e.repeat) return;
    const id = e.code || e.key;
    label.textContent = id;
    if (!pressed.has(id)) {
      const key = el('span', {}, id);
      pressed.set(id, key);
      log.append(key);
    }
    pressed.get(id).className = 'down';
  };
  const up = (e) => pressed.get(e.code || e.key)?.classList.remove('down');
  const release = () => pressed.forEach((item) => (item.className = ''));
  document.addEventListener('keydown', down, true);
  document.addEventListener('keyup', up, true);
  window.addEventListener('blur', release);
  box.append(
    el(
      'p',
      {},
      tr(
        'Press keys on your physical keyboard. Tested keys stay on this list until you close it.',
        'Nyomj le gombokat a fizikai billentyűzeteden. A listát az ablak bezárásakor töröljük.'
      )
    ),
    label,
    log,
    action(tr('Clear', 'Törlés'), () => {
      pressed.clear();
      log.replaceChildren();
      label.textContent = '—';
    })
  );
  return () => {
    document.removeEventListener('keydown', down, true);
    document.removeEventListener('keyup', up, true);
    window.removeEventListener('blur', release);
  };
}

function speedLab(box) {
  let mode = 'reaction',
    timer,
    phase,
    start,
    n,
    best;
  const status = el('p', { role: 'status' }),
    pad = el('button', { className: 'reaction', type: 'button' });
  const reset = () => {
    clearTimeout(timer);
    phase = 'idle';
    pad.classList.remove('go');
    pad.textContent = tr('Start', 'Indítás');
    status.textContent =
      mode === 'reaction'
        ? tr('Click when the panel turns green.', 'Kattints, amint zöldre vált a mező.')
        : tr('Click as many times as you can in 5 seconds.', 'Kattints minél többször 5 másodperc alatt.');
  };
  const tap = () => {
    if (mode === 'click') {
      if (phase === 'idle') {
        phase = 'running';
        start = performance.now();
        n = 0;
        timer = setTimeout(() => {
          reset();
          status.textContent = n + tr(' clicks · ', ' kattintás · ') + (n / 5).toFixed(1) + ' CPS';
        }, 5000);
      }
      if (performance.now() - start < 5000) pad.textContent = ++n;
    } else if (phase === 'idle') {
      phase = 'waiting';
      pad.textContent = tr('Wait…', 'Várj…');
      timer = setTimeout(
        () => {
          phase = 'go';
          pad.classList.add('go');
          pad.textContent = tr('Now!', 'Most!');
          start = performance.now();
        },
        950 + Math.random() * 3100
      );
    } else if (phase === 'waiting') {
      reset();
      status.textContent = tr('Too early. Try again.', 'Túl korán kattintottál. Próbáld újra!');
    } else {
      const time = Math.round(performance.now() - start);
      best = Math.min(time, best ?? time);
      reset();
      status.textContent = time + ' ms · ' + tr('Best ', 'Legjobb ') + best + ' ms';
    }
  };
  pad.onpointerdown = (e) => {
    if (e.button === 0) tap();
  };
  pad.onclick = (e) => {
    if (e.detail === 0) tap();
  };
  box.append(
    line(
      action(tr('Reaction', 'Reakcióidő'), () => {
        mode = 'reaction';
        reset();
      }),
      action(tr('Click test', 'Kattintásteszt'), () => {
        mode = 'click';
        reset();
      })
    ),
    status,
    pad
  );
  reset();
  return () => clearTimeout(timer);
}

function photoLab(box) {
  const upload = input(tr('Image', 'Kép'), { type: 'file', accept: 'image/png,image/jpeg,image/webp' });
  const width = input('px', { type: 'number', min: 1, max: 6000, disabled: true });
  const quality = input('Quality', { type: 'range', min: 5, max: 100, value: 83 });
  const fmt = el(
    'select',
    { ariaLabel: tr('Format', 'Formátum') },
    ...['webp', 'jpeg', 'png'].map((ext) => new Option(ext.toUpperCase(), ext))
  );
  const canvas = el('canvas', { hidden: true });
  const btn = el(
    'a',
    { className: 'btn primary', hidden: true },
    icon('download'),
    tr('Download', 'Letöltés')
  );
  const msg = el('p', { role: 'status' }, tr('Images stay on your device.', 'A kép a készülékeden marad.'));
  const q = el('span', {}, '83%');
  let original,
    url,
    version = 0;
  const error = () => {
    btn.hidden = true;
    msg.textContent = tr(
      'Unable to convert. Use a smaller PNG, JPEG or WebP.',
      'Nem sikerült. Próbálj kisebb PNG-, JPEG- vagy WebP-képet.'
    );
  };
  function render() {
    q.textContent = quality.value + '%';
    quality.disabled = fmt.value === 'png';
    if (!original) return;
    const request = ++version;
    btn.hidden = true;
    const w = Number(width.value),
      h = Math.max(1, Math.round((w * original.height) / original.width));
    if (!Number.isInteger(w) || w < 1 || w > 6000 || h > 8192 || w * h > 20000000) return error();
    canvas.width = w;
    canvas.height = h;
    const ctx = canvas.getContext('2d');
    ctx.imageSmoothingQuality = 'high';
    if (fmt.value === 'jpeg') {
      ctx.fillStyle = '#fff';
      ctx.fillRect(0, 0, w, h);
    }
    ctx.drawImage(original, 0, 0, w, h);
    canvas.hidden = false;
    canvas.toBlob(
      (blob) => {
        if (version !== request) return;
        if (!blob || blob.type !== 'image/' + fmt.value) return error();
        if (url) URL.revokeObjectURL(url);
        btn.href = url = URL.createObjectURL(blob);
        btn.download = 'SmukkTools.' + fmt.value;
        msg.textContent =
          w + ' × ' + h + ' px · ' + sizeText(upload.files[0].size) + ' → ' + sizeText(blob.size);
        btn.hidden = false;
      },
      'image/' + fmt.value,
      +quality.value / 100
    );
  }
  upload.onchange = async () => {
    const file = upload.files[0],
      ticket = ++version;
    original?.close();
    original = null;
    btn.hidden = canvas.hidden = width.disabled = true;
    if (
      !file ||
      file.size > 32 * 1024 * 1024 ||
      !['image/png', 'image/jpeg', 'image/webp'].includes(file.type)
    )
      return error();
    try {
      const img = await createImageBitmap(file);
      if (version !== ticket) {
        img.close();
        return;
      }
      original = img;
      width.value = Math.min(
        original.width,
        4096,
        Math.max(1, Math.floor((original.width * 4096) / original.height))
      );
      width.disabled = false;
      render();
    } catch {
      error();
    }
  };
  fmt.onchange = width.onchange = quality.oninput = render;
  box.append(
    upload,
    line(field(tr('Width (px)', 'Szélesség (px)'), width), field(tr('Format', 'Formátum'), fmt)),
    line(quality, q),
    canvas,
    msg,
    btn
  );
  return () => {
    version++;
    if (url) URL.revokeObjectURL(url);
    original?.close();
  };
}
