const $ = id => document.getElementById(id);
const el = (tag, props = {}, ...kids) => {
  const node = Object.assign(document.createElement(tag), props);
  node.append(...kids.filter(Boolean));
  return node;
};
const safeUrl = value => /^https:\/\/github\.com\//i.test(value || '');
let items = [];
let category = 'All';

function makeDownload(tool) {
  if (!safeUrl(tool.url)) return null;
  return el('a', { className: 'btn', href: tool.url, target: '_blank', rel: 'noopener noreferrer', textContent: '↓ Download' });
}
function showInfo(tool) {
  const dialog = $('info');
  const content = $('info-content');
  content.replaceChildren(
    el('h2', { textContent: tool.name || 'Untitled tool' }),
    el('p', { textContent: [tool.category, tool.type, tool.version, tool.date].filter(Boolean).join(' · ') }),
    el('p', { textContent: tool.description || '' }),
    tool.usage ? el('h4', { textContent: 'How to use' }) : null,
    tool.usage ? el('pre', { textContent: tool.usage }) : null,
    tool.sha256 ? el('p', {}, 'SHA-256: ', el('code', { textContent: tool.sha256 })) : null,
    el('div', { className: 'card-actions' }, makeDownload(tool))
  );
  dialog.showModal();
}
function render() {
  const categories = ['All', ...new Set(items.map(x => x.category).filter(Boolean))]
    .sort((a, b) => a === 'All' ? -1 : b === 'All' ? 1 : a.localeCompare(b));
  if (!categories.includes(category)) category = 'All';

  $('chips').replaceChildren(...categories.map(value => el('button', {
    type: 'button', textContent: value, 'aria-pressed': String(value === category),
    onclick: () => { category = value; render(); }
  })));

  const terms = $('q').value.trim().toLocaleLowerCase().split(/\s+/).filter(Boolean);
  const hits = items.filter(tool => (category === 'All' || tool.category === category) &&
    terms.every(term => [tool.name, tool.description, tool.category, tool.type, tool.version, tool.usage]
      .join(' ').toLocaleLowerCase().includes(term)));

  $('count').textContent = `${hits.length} ${hits.length === 1 ? 'tool' : 'tools'} available`;
  $('list').replaceChildren(...hits.map((tool, index) => {
    const initial = (tool.name || '?').trim().charAt(0).toUpperCase();
    return el('article', { className: 'card', style: `animation-delay:${Math.min(index * 35, 280)}ms` },
      el('div', { className: 'card-top' },
        el('span', { className: 'tool-icon', textContent: initial }),
        el('div', { className: 'tags' },
          tool.category ? el('span', { className: 'tag', textContent: tool.category }) : null,
          tool.type ? el('span', { className: 'tag', textContent: tool.type }) : null
        )
      ),
      el('h3', { textContent: tool.name || 'Untitled tool' }),
      el('p', { className: 'card-description', textContent: tool.description || 'No description provided.' }),
      el('div', { className: 'card-bottom' },
        el('span', { className: 'version', textContent: tool.version ? `VERSION ${tool.version}` : 'SMUKK TOOLS' }),
        el('div', { className: 'card-actions' },
          el('button', { type: 'button', className: 'secondary-btn', textContent: 'Details', onclick: () => showInfo(tool) }),
          makeDownload(tool)
        )
      )
    );
  }));
  $('msg').hidden = hits.length !== 0;
  $('msg').textContent = items.length ? 'No matching tools. Try another search or category.' : 'No tools have been published yet. Check back soon.';
  $('clear').hidden = !$('q').value;
}
$('q').addEventListener('input', render);
$('clear').addEventListener('click', () => { $('q').value = ''; category = 'All'; render(); $('q').focus(); });
$('info').querySelector('.dialog-close').addEventListener('click', () => $('info').close());
$('info').addEventListener('click', event => { if (event.target === $('info')) $('info').close(); });
document.addEventListener('keydown', event => {
  if (event.key === '/' && !['INPUT', 'TEXTAREA'].includes(document.activeElement.tagName)) {
    event.preventDefault(); $('q').focus();
  }
  if (event.key === 'Escape' && $('info').open) $('info').close();
});
fetch('programs.json', { cache: 'no-store' })
  .then(response => { if (!response.ok) throw new Error('HTTP ' + response.status); return response.json(); })
  .then(data => { items = Array.isArray(data) ? data : []; render(); })
  .catch(() => { $('count').textContent = 'Library unavailable'; $('msg').hidden = false; $('msg').textContent = 'Could not load the tool list. Please try again later.'; });
