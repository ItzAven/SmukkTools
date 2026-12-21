
'use strict';

const $ = id => document.getElementById(id);

const el = (tag, props = {}, ...kids) => {
  const node = Object.assign(document.createElement(tag), props);

  node.append(...kids.filter(Boolean));

  return node;
};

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

const safeUrl = value =>
  /^https:\/\/github\.com\//i.test(clean(value));

let items = [];
let category = 'All';

function normalizeTool(tool) {
  const result = {};

  [
    'name',
    'category',
    'type',
    'version',
    'date',
    'description',
    'usage',
    'url',
    'sha256'
  ].forEach(key => {
    result[key] = clean(tool?.[key]);
  });

  result.id = clean(tool?.id);

  return result;
}

function makeDownload(tool) {
  if (!safeUrl(tool.url)) return null;

  return el('a', {
    className: 'btn',
    href: tool.url,
    target: '_blank',
    rel: 'noopener noreferrer',
    textContent: '↓ Download tool'
  });
}

function showInfo(tool) {
  const dialog = $('info');
  const content = $('info-content');

  const metadata = [
    tool.category,
    tool.type,
    tool.version,
    tool.date
  ].filter(Boolean).join(' · ');

  const nodes = [
    el('h2', {
      textContent: tool.name || 'Untitled tool'
    })
  ];

  if (metadata) {
    nodes.push(el('p', {
      textContent: metadata
    }));
  }

  if (tool.description) {
    nodes.push(el('p', {
      textContent: tool.description
    }));
  }

  if (tool.usage) {
    nodes.push(
      el('h4', {
        textContent: 'How to use'
      }),

      el('pre', {
        textContent: tool.usage
      })
    );
  }

  if (tool.sha256) {
    nodes.push(
      el('p', {},
        'SHA-256: ',
        el('code', {
          textContent: tool.sha256
        })
      )
    );
  }

  const download = makeDownload(tool);

  if (download) {
    nodes.push(
      el('div', {
        className: 'card-actions'
      }, download)
    );
  }

  content.replaceChildren(...nodes);

  dialog.showModal();
}

function render() {
  const categories = [
    'All',
    ...new Set(
      items.map(tool => clean(tool.category)).filter(Boolean)
    )
  ].sort((a, b) =>
    a === 'All' ? -1 :
    b === 'All' ? 1 :
    a.localeCompare(b)
  );

  if (!categories.includes(category)) {
    category = 'All';
  }

  $('chips').replaceChildren(
    ...categories.map(value =>
      el('button', {
        type: 'button',
        textContent: value,
        'aria-pressed': String(value === category),
        onclick: () => {
          category = value;
          render();
        }
      })
    )
  );

  const terms = $('q')
    .value
    .trim()
    .toLocaleLowerCase()
    .split(/\s+/)
    .filter(Boolean);

  const hits = items.filter(tool => {
    if (category !== 'All' && tool.category !== category) {
      return false;
    }

    const searchable = [
      tool.name,
      tool.description,
      tool.category,
      tool.type,
      tool.version,
      tool.usage
    ].join(' ').toLocaleLowerCase();

    return terms.every(term => searchable.includes(term));
  });

  $('count').textContent =
    `${hits.length} ${hits.length === 1 ? 'tool' : 'tools'} available`;

  $('list').replaceChildren(
    ...hits.map((tool, index) => {
      const initial = (tool.name || '?')
        .trim()
        .charAt(0)
        .toUpperCase();

      const download = makeDownload(tool);

      return el('article', {
        className: 'card',
        style: `animation-delay:${Math.min(index * 35, 280)}ms`
      },

        el('div', {
          className: 'card-top'
        },

          el('span', {
            className: 'tool-icon',
            textContent: initial
          }),

          el('div', {
            className: 'tags'
          },

            tool.category
              ? el('span', {
                  className: 'tag',
                  textContent: tool.category
                })
              : null,

            tool.type
              ? el('span', {
                  className: 'tag',
                  textContent: tool.type
                })
              : null
          )
        ),

        el('h3', {
          textContent: tool.name || 'Untitled tool'
        }),

        el('p', {
          className: 'card-description',
          textContent: tool.description || 'No description available.'
        }),

        el('div', {
          className: 'card-bottom'
        },

          el('span', {
            className: 'version',
            textContent: tool.version
              ? `VERSION ${tool.version}`
              : 'SMUKK TOOLS'
          }),

          el('div', {
            className: 'card-actions'
          },

            el('button', {
              type: 'button',
              className: 'secondary-btn',
              textContent: 'View details',
              onclick: () => showInfo(tool)
            }),

            download
          )
        )
      );
    })
  );

  $('msg').hidden = hits.length !== 0;

  $('msg').textContent = items.length
    ? 'No tools match your search. Try a different keyword or category.'
    : 'No tools are available yet. Check back soon!';

  $('clear').hidden = !$('q').value;
}

$('q').addEventListener('input', render);

$('clear').addEventListener('click', () => {
  $('q').value = '';
  category = 'All';

  render();

  $('q').focus();
});

$('info').querySelector('.dialog-close')
  .addEventListener('click', () => $('info').close());

$('info').addEventListener('click', event => {
  if (event.target === $('info')) {
    $('info').close();
  }
});

document.addEventListener('keydown', event => {
  if (
    event.key === '/' &&
    !['INPUT', 'TEXTAREA'].includes(document.activeElement.tagName)
  ) {
    event.preventDefault();
    $('q').focus();
  }

  if (event.key === 'Escape' && $('info').open) {
    $('info').close();
  }
});

fetch('programs.json', {
  cache: 'no-store'
})
  .then(response => {
    if (!response.ok) {
      throw new Error('HTTP ' + response.status);
    }

    return response.json();
  })

  .then(data => {
    items = Array.isArray(data)
      ? data.map(normalizeTool)
      : [];

    render();
  })

  .catch(error => {
    console.error('Could not load tools:', error);

    $('count').textContent = 'Library unavailable';
    $('msg').hidden = false;
    $('msg').textContent =
      'Could not load the tool list. Please try again later.';
  });
