const vs = acquireVsCodeApi(), root = document.getElementById('home'); let rows = null, seek = '', busy = new Set();
const el = (tag, set = {}, ...kids) => { const e = document.createElement(tag); for (const [k, v] of Object.entries(set)) if (k.startsWith('on')) e.addEventListener(k.slice(2), v); else if (k === 'class') e.className = v; else if (v !== undefined && v !== null) e.setAttribute(k, v); e.append(...kids.flat().filter(k => k !== null && k !== undefined && k !== '')); return e; };
const SVG = 'http://www.w3.org/2000/svg', sign = d => { const s = document.createElementNS(SVG, 'svg'), p = document.createElementNS(SVG, 'path'); s.setAttribute('viewBox', '0 0 16 16'); s.setAttribute('class', 'i'); s.setAttribute('aria-hidden', 'true'); p.setAttribute('d', d); s.append(p); return s; };
const big = s => s.charAt(0).toUpperCase() + s.slice(1);
function row(r) {
  const act = busy.has(r.i) && !r.helped ? el('span', { class: 's' }, 'Getting it') : !r.helped ? el('button', { class: 'chip', onclick: () => { busy.add(r.i); list(); vs.postMessage({ do: 'get', i: r.i }); }, 'aria-label': `Get help for ${r.name}` }, 'Get it') : r.needs ? el('button', { class: 'chip', onclick: () => vs.postMessage({ do: 'tool', i: r.i }), title: `${r.needs} isn’t on this PC yet` }, `Get ${r.needs}`) : el('span', { class: 'ok', title: 'Ready' }, sign('m3.5 8.5 3 3 6-7'));
  return el('li', {}, r.icon ? el('img', { src: r.icon, alt: '' }) : el('span'), el('div', {}, el('span', { class: 't' }, r.name), el('span', { class: 'a' }, big(r.gives) + (r.needs && !r.helped ? `. Also needs ${r.needs} on this PC` : ''))), act);
}
let box, found;
function build() {
  box = el('div'); root.replaceChildren(el('header', {}, el('div', { class: 'who' }, el('h1', {}, 'Languages'), el('p', {}, 'Each helper sleeps until you open a project or a file that needs it.')), el('label', { class: 'find' }, sign('M7 12A5 5 0 1 0 7 2a5 5 0 0 0 0 10ZM10.6 10.6 14 14'), el('input', { type: 'text', placeholder: 'Find a language', 'aria-label': 'Find a language', oninput: e => { seek = e.target.value; list(); } }))), box);
}
function list() {
  const s = seek.trim().toLowerCase().replace(/^\./, ''), hit = rows.filter(r => !s || r.name.toLowerCase().includes(s) || r.ends.some(e => e.startsWith(s))), part = (name, l) => l.length ? el('section', {}, el('div', { class: 'head' }, el('h2', {}, name), el('span', { class: 's' }, String(l.length))), el('ul', { class: 'grid' }, l.map(row))) : '';
  const ready = hit.filter(r => r.helped && !r.needs), tool = hit.filter(r => r.helped && r.needs), more = hit.filter(r => !r.helped);
  box.replaceChildren(...[part('Ready', ready), part('Ready once the program is on this PC', tool), part('One click away', more), el('p', { class: 'none last' }, hit.length ? 'Something else? ' : 'Not in this list. ', el('button', { class: 'link', onclick: () => vs.postMessage({ do: 'more', words: seek }) }, s ? `Look for “${seek.trim()}” among all add-ons` : 'Look among all add-ons'))].filter(Boolean));
}
addEventListener('message', ({ data: m }) => { if (m.is !== 'rows') return; rows = m.rows; busy = new Set([...busy].filter(i => !rows[i].helped)); if (!box) build(); list(); });
vs.postMessage({ do: 'ready' });
