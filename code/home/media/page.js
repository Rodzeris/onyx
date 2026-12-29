const vs = acquireVsCodeApi(), root = document.getElementById('home'); let all = null, chosen = undefined, files = {}, seek = '', asked = null, most = 60;
const el = (tag, set = {}, ...kids) => { const e = document.createElement(tag); for (const [k, v] of Object.entries(set)) if (k.startsWith('on')) e.addEventListener(k.slice(2), v); else if (k === 'class') e.className = v; else if (v !== undefined && v !== null) e.setAttribute(k, v); e.append(...kids.flat().filter(k => k !== null && k !== undefined && k !== '')); return e; };
const send = (what, more) => vs.postMessage({ do: what, ...more });
const SIGN = { window: 'M3.900 2.700h8.200a2 2 0 0 1 2 2v6.600a2 2 0 0 1-2 2H3.900a2 2 0 0 1-2-2V4.700a2 2 0 0 1 2-2ZM1.900 6h12.200', phone: 'M5.500 1.700h5a1.500 1.500 0 0 1 1.500 1.500v9.600a1.500 1.500 0 0 1-1.500 1.500h-5A1.500 1.500 0 0 1 4 12.800V3.200a1.500 1.500 0 0 1 1.500-1.500ZM7 12h2', web: 'M8 2a6 6 0 1 0 0 12A6 6 0 0 0 8 2ZM2 8h12M8 2c2 1.800 2.600 4 2.600 6S10 12.200 8 14c-2-1.800-2.600-4-2.600-6S6 3.800 8 2Z', up: 'M8 13V3M3.5 7.5 8 3l4.5 4.5', find: 'M7 12A5 5 0 1 0 7 2a5 5 0 0 0 0 10ZM10.6 10.6 14 14', term: 'M2.5 4.5 6 8l-3.5 3.5M8.5 12h5', open: 'M1.8 12.5v-9h4l1.6 2h6.8v7Z', lang: 'M5 4.5 1.8 8 5 11.500M11 4.500 14.200 8 11 11.500M9.300 3 6.700 13' };
const sign = n => { const s = document.createElementNS('http://www.w3.org/2000/svg', 'svg'), p = document.createElementNS(s.namespaceURI, 'path'); s.setAttribute('viewBox', '0 0 16 16'); s.setAttribute('class', 'i'); s.setAttribute('aria-hidden', 'true'); p.setAttribute('d', SIGN[n]); s.append(p); return s; };
const pic = src => src ? el('img', { src, alt: '' }) : null;

/* ---- words for time ---- */
const day = t => { const d = new Date(t); d.setHours(0, 0, 0, 0); return +d; };
const dayName = t => { const n = Math.round((day(Date.now()) - day(t)) / 864e5); return n === 0 ? 'Today' : n === 1 ? 'Yesterday' : new Date(t).toLocaleDateString('en-GB', { day: 'numeric', month: 'short' }); };
const clock = t => new Date(t).toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' });
const long = ms => { const m = Math.round(ms / 6e4); if (m < 1) return 'under a minute'; if (m < 60) return m === 1 ? 'a minute' : `${m} minutes`; const h = Math.floor(m / 60), r = m % 60; return (h === 1 ? 'an hour' : `${h} hours`) + (r ? ` and ${r} min` : ''); };
const STATE = { works: 'working', asks: 'needs you', rests: 'open' };
const lastOf = c => c.turns[c.turns.length - 1];

/* ---- what was asked, newest first, and what came of it ---- */
function work(t) {
  const c = t.chat, going = c.state && c.state !== 'rests' && lastOf(c).id === t.id, open = chosen === t.id, steps = t.steps === 1 ? '1 step' : `${t.steps} steps`, line = t.words.replace(/\s+/g, ' ');
  const row = el('li', { class: 'work' + (open ? ' open' : '') }, el('button', { id: 'w' + t.id, 'aria-expanded': String(open), onclick: () => { chosen = open ? null : t.id; works(); const b = document.getElementById('w' + t.id); if (b) b.focus(); } }, el('span', { class: 'dot ' + (going ? c.state : t.steps ? 'did' : '') }), el('span', { class: 't' }, open ? t.words : line), el('span', { class: 's' }, going ? STATE[c.state] : clock(t.at))));
  if (!open) return row;
  const how = going ? (c.state === 'asks' ? 'Claude is waiting for your answer.' : `Claude is on it, ${steps} so far.`) : t.steps ? `Worked for ${long(t.end - t.at)}, ${steps}.` : 'Answered without touching anything.'; const box = el('div'); row.append(el('div', { class: 'in' }, el('p', {}, how), box, el('div', { class: 'row' }, el('button', { class: 'chip', onclick: () => send('chat', { chat: c.id }) }, 'Open this chat'))));
  if (files[t.id] === undefined || (going && asked !== t.id)) { asked = t.id; send('files', { chat: c.id, turn: t.id }); } showFiles(box, t); return row;
}
function showFiles(box, t) {
  const f = files[t.id]; if (f === undefined || (!t.steps && !f)) return; const say = s => box.replaceChildren(el('p', {}, s)); if (!f) return say(all.copies || 'Its changes can’t be shown, because Onyx Code wasn’t open when this work began.'); if (!f.length) return say('No files changed.');
  const ask = x => ({ chat: t.chat.id, turn: t.id, file: x.file });
  box.replaceChildren(el('ul', { class: 'files', 'aria-label': 'Files that changed meanwhile' }, f.slice(0, 40).map(x => el('li', {}, el('button', { class: 'f', onclick: () => send('compare', ask(x)), title: 'Before and after' }, pic(x.icon), el('span', { class: 't' }, x.file), x.kind === 'new' ? el('span', { class: 's' }, 'new') : x.kind === 'gone' ? el('span', { class: 's' }, 'deleted') : el('span', { class: 's' }, el('span', { class: 'plus' }, `+${x.plus}`), ' ', el('span', { class: 'minus' }, `−${x.minus}`))), x.kind === 'new' ? null : el('button', { class: 'back', onclick: () => send('back', ask(x)), 'aria-label': `Bring back ${x.file} as it was` }, 'Bring back')))), f.length > 40 ? el('p', {}, `And ${f.length - 40} more.`) : '');
}
let list;
function works() {
  let turns = all.chats.flatMap(c => c.turns.map(t => ({ ...t, chat: c }))).sort((a, b) => b.at - a.at); if (chosen === undefined && turns.length) chosen = turns[0].id; const s = seek.trim().toLowerCase(); if (s) turns = turns.filter(t => t.words.toLowerCase().includes(s) || t.chat.title.toLowerCase().includes(s));
  const out = []; let name = null; for (const t of turns.slice(0, most)) { const n = dayName(t.at); if (n !== name) { out.push(el('li', {}, el('h3', {}, n))); name = n; } out.push(work(t)); }
  if (!turns.length) out.push(el('li', { class: 'none' }, s ? 'Nothing you asked has these words.' : 'What you ask Claude in this project shows up here, with the files that changed.')); else if (turns.length > most) out.push(el('li', {}, el('button', { class: 'chip', style: undefined, onclick: () => { most += 120; works(); } }, `Show older (${turns.length - most})`))); list.replaceChildren(...out);
}

/* ---- the page ---- */
function build() {
  if (all.project) {
    const text = el('textarea', { rows: 1, 'aria-label': 'Start a new chat with Claude', placeholder: 'What are we making?', oninput: () => { text.style.height = '36px'; text.style.height = Math.min(180, text.scrollHeight) + 'px'; }, onkeydown: e => { if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) { e.preventDefault(); go(); } } }), go = () => { send('start', { words: text.value }); text.value = ''; text.style.height = '36px'; };
    list = el('ul', { 'aria-label': 'Work, newest first' }); build.side = el('aside');
    root.replaceChildren(el('header', {}, pic(all.icon), el('div', { class: 'who' }, el('h1', {}, all.project), el('p', { title: all.folder }, all.folder.replace(/^[a-z]:/, d => d.toUpperCase()))), el('div', { class: 'tools' }, ...[['open', 'Open a file', 'file'], ['find', 'Search', 'search'], ['term', 'Terminal', 'terminal'], ['web', 'Browser', 'browser'], ['phone', 'Phone', 'phone'], ['window', 'Windows app', 'window'], ['lang', 'Languages', 'languages']].map(([i, n, d]) => el('button', { class: 'chip', title: n, onclick: () => send(d) }, sign(i), el('span', {}, n))))),
      el('div', { class: 'ask' }, text, el('button', { class: 'go', onclick: go }, 'Start', sign('up'))),
      el('div', { class: 'two' }, el('section', {}, el('div', { class: 'head' }, el('h2', {}, 'Work'), el('label', { class: 'find' }, sign('find'), el('input', { type: 'text', placeholder: 'Find what you asked', 'aria-label': 'Find what you asked', oninput: e => { seek = e.target.value; works(); } }))), list), build.side));
  } else { build.side = el('div', { class: 'tiles' }); root.replaceChildren(el('header', {}, el('div', { class: 'who' }, el('h1', {}, 'Projects')), el('div', { class: 'tools' }, el('button', { class: 'chip', onclick: () => send('languages') }, sign('lang'), 'Languages'), el('button', { class: 'chip', onclick: () => send('folder') }, sign('open'), 'Open a folder'))), build.side); }
  build.of = all.project;
}
function side() {
  const chats = [...all.chats].sort((a, b) => lastOf(b).at - lastOf(a).at);
  if (!all.project) { const seen = new Map(); for (const c of chats) if (c.folder && !seen.has(c.folder.toLowerCase())) seen.set(c.folder.toLowerCase(), c); const tiles = [...seen.values()].map(c => el('button', { onclick: () => send('project', { folder: c.folder }), title: c.folder }, pic(all.icon), el('div', {}, el('span', { class: 't n' }, c.project), el('span', { class: 'a' }, c.state && c.state !== 'rests' ? `Claude is ${STATE[c.state] === 'working' ? 'working here' : 'waiting for you here'}` : `Last used ${dayName(lastOf(c).at).toLowerCase()}`)))); build.side.replaceChildren(...(tiles.length ? tiles : [el('p', { class: 'none' }, 'Open a folder to begin. Your projects then show up here.')])); return; }
  build.side.replaceChildren(...[el('section', {}, el('div', { class: 'head' }, el('h2', {}, 'Chats')), chats.length ? el('ul', { class: 'list' }, chats.slice(0, 8).map(c => el('li', {}, el('button', { onclick: () => send('chat', { chat: c.id }), title: c.title }, el('span', { class: 'dot ' + (c.state || '') }), el('span', { class: 't' }, c.title), el('span', { class: 's' }, c.state ? STATE[c.state] : dayName(lastOf(c).at)))))) : el('p', { class: 'none' }, 'No chats yet.')),
    all.notes.length ? el('section', {}, el('div', { class: 'head' }, el('h2', {}, 'What Claude remembers')), el('ul', { class: 'list notes' }, all.notes.map(n => el('li', {}, el('button', { onclick: () => send('note', { file: n.file }), title: n.about }, el('span', { class: 't' }, n.title), n.about ? el('span', { class: 'a' }, n.about) : null))))) : null].filter(Boolean));
}
addEventListener('message', ({ data: m }) => { if (m.is === 'all') { all = m; asked = null; if (build.of !== all.project || !build.side) build(); if (all.project) works(); side(); } else if (m.is === 'files') { files[m.turn] = m.files; if (all && all.project && chosen === m.turn) works(); } });
send('ready');
