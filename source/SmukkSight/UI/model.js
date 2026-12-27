'use strict';
const defaults = {
  SchemaVersion: 2,
  Name: 'Pulse',
  Shape: 'Classic',
  Color: '#55FFB6',
  Size: 11,
  Thickness: 2,
  Gap: 4,
  DotSize: 2,
  Outline: 1,
  Opacity: 100,
  OffsetX: 0,
  OffsetY: 0,
  DotEnabled: true,
  OutlineEnabled: true,
  TopArm: true,
  BottomArm: true,
  LeftArm: true,
  RightArm: true,
  TStyle: false,
};
const ranges = {
  Size: [1, 100, 'Méret', 'Size'],
  Thickness: [1, 20, 'Vastagság', 'Thickness'],
  Gap: [0, 100, 'Hézag', 'Gap'],
  Opacity: [0, 100, 'Láthatóság', 'Opacity'],
  DotSize: [1, 20, 'Pontméret', 'Dot size'],
  Outline: [0, 10, 'Körvonal', 'Outline'],
  OffsetX: [-8192, 8192],
  OffsetY: [-8192, 8192],
};
const armIds = ['TopArm', 'RightArm', 'BottomArm', 'LeftArm'];
const shapes = [
  'Classic',
  'Dot',
  'Hollow circle',
  'Circle',
  'X-shape',
  'Four squares',
  'T-shape',
  'Tiny cross',
  'Plus',
  'Cross with center dot',
];
const huShapes = [
  'Klasszikus',
  'Pont',
  'Gyűrű',
  'Kör',
  'X alak',
  'Négy négyzet',
  'T alak',
  'Kis kereszt',
  'Plusz',
  'Pontos kereszt',
];
const clamp = (n, min, max) => Math.min(max, Math.max(min, n));
const presets = [
  defaults,
  { ...defaults, Name: 'Pin', Shape: 'Dot', DotSize: 5, Color: '#FF617F' },
  { ...defaults, Name: 'Orbit', Shape: 'Hollow circle', Size: 9, Color: '#FFF07A' },
  { ...defaults, Name: 'Frost', Shape: 'X-shape', Color: '#56DCFA', Size: 6, Gap: 3, DotEnabled: false },
  { ...defaults, Name: 'Quartz', Shape: 'Four squares', Color: '#FEFEFF', Gap: 6 },
];
function parseProfile(data) {
  if (!data || typeof data !== 'object' || Array.isArray(data)) throw Error('profile');
  const src = Object.fromEntries(Object.entries(data).map(([k, v]) => [k.toLowerCase(), v]));
  const out = { ...defaults };
  if (typeof src.name !== 'string' || !src.name.trim() || !src.shape || !src.color) throw Error('profile');
  for (const [key, base] of Object.entries(defaults)) {
    const value = src[key.toLowerCase()];
    if (value === undefined) continue;
    if (typeof base !== typeof value) throw Error('type');
    if (ranges[key]) {
      const [min, max] = ranges[key];
      if (!Number.isFinite(value) || value < min || value > max) throw Error('range');
      out[key] = key.startsWith('Offset') ? Math.round(value) : value;
    } else out[key] = value;
  }
  if (
    ![1, 2].includes(out.SchemaVersion) ||
    !shapes.includes(out.Shape) ||
    !/^#(?:[\da-f]{2})?[\da-f]{6}$/i.test(out.Color)
  )
    throw Error('profile');
  // The legacy renderer overwrote the alpha channel with Opacity.
  out.Color = '#' + out.Color.slice(-6).toUpperCase();
  out.Name = out.Name.trim()
    .slice(0, 48)
    .replace(/^NEXUS Default$/i, 'Classic');
  out.SchemaVersion = 2;
  return out;
}

// A single pixel surface drives the preview, PNG export and native overlay.
function drawReticle(canvas, p) {
  const ctx = canvas.getContext('2d');
  ctx.clearRect(0, 0, canvas.width, canvas.height);
  ctx.save();
  ctx.translate(canvas.width / 2, canvas.height / 2);
  const s = p.Shape,
    dot = s === 'Dot',
    t = p.Thickness;
  const length = s === 'Tiny cross' ? Math.max(3, p.Size * 0.55) : p.Size;
  const gap = ['Tiny cross', 'Plus'].includes(s) ? 0 : p.Gap;
  const circle = (r, fill, line) => {
    ctx.beginPath();
    ctx.arc(0, 0, r, 0, Math.PI * 2);
    if (fill) ctx.fill();
    if (line) ctx.stroke();
  };
  function pass(extra, colour) {
    ctx.fillStyle = ctx.strokeStyle = colour;
    ctx.lineWidth = t + 2 * extra;
    if (s === 'Circle' || s === 'Hollow circle') {
      circle(length, s === 'Circle', true);
    } else if (!dot) {
      armIds.forEach((key, i) => {
        if (!p[key] || (i === 0 && (p.TStyle || s === 'T-shape'))) return;
        ctx.save();
        ctx.rotate((i * Math.PI) / 2);
        if (s === 'Four squares') {
          ctx.fillRect(-t - extra, -gap - 2 * t - extra, t * 2 + 2 * extra, t * 2 + 2 * extra);
        } else if (s === 'X-shape') {
          ctx.beginPath();
          ctx.lineCap = 'square';
          ctx.moveTo(-gap, -gap);
          ctx.lineTo(-gap - length, -gap - length);
          ctx.stroke();
        } else {
          ctx.fillRect(-t / 2 - extra, -gap - length - extra, t + 2 * extra, length + 2 * extra);
        }
        ctx.restore();
      });
    }
    if (dot || p.DotEnabled || s === 'Cross with center dot') circle(p.DotSize / 2 + extra, true, false);
  }
  if (p.OutlineEnabled && p.Outline) pass(p.Outline, '#090915');
  pass(0, p.Color);
  if (p.Opacity < 100) {
    ctx.globalCompositeOperation = 'destination-in';
    ctx.fillStyle = 'rgba(0,0,0,' + p.Opacity / 100 + ')';
    ctx.fillRect(-canvas.width / 2, -canvas.height / 2, canvas.width, canvas.height);
  }
  ctx.restore();
}
