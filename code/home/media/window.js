// The inside of the "Windows app" tab: the windows there are, or one of them, live. Where the hand goes, the real window comes up from behind.
const vs = acquireVsCodeApi(), strip = document.getElementById('strip'), stage = document.getElementById('stage'), send = (what, more) => vs.postMessage({ do: what, ...more });
const el = (tag, set = {}, ...kids) => { const e = document.createElement(tag); for (const [k, v] of Object.entries(set)) if (k.startsWith('on')) e.addEventListener(k.slice(2), v); else if (k === 'class') e.className = v; else if (v !== undefined && v !== null && v !== false) e.setAttribute(k, v); e.append(...kids.flat().filter(k => k !== null && k !== undefined && k !== '')); return e; };
const SIGN = { window: 'M3.900 2.700h8.200a2 2 0 0 1 2 2v6.600a2 2 0 0 1-2 2H3.900a2 2 0 0 1-2-2V4.700a2 2 0 0 1 2-2ZM1.900 6h12.200', list: 'M10 3.500 5.500 8l4.500 4.500', play: 'M5 3.200v9.600L12.800 8Z', open: 'M1.800 12.500v-9h4l1.600 2h6.800v7Z', out: 'M9 2.500h4.500V7M13.500 2.500 8 8M11.500 9.500v3a1 1 0 0 1-1 1h-7a1 1 0 0 1-1-1v-7a1 1 0 0 1 1-1h3', more: 'M3.500 8h.01M8 8h.01M12.500 8h.01', claude: 'M8 2.500v11M2.500 8h11M4.200 4.200l7.600 7.600M11.800 4.200l-7.600 7.600', again: 'M13 8a5 5 0 1 1-1.500-3.600M13 2.500V5h-2.500' };
const sign = n => { const N = 'http://www.w3.org/2000/svg', s = document.createElementNS(N, 'svg'), p = document.createElementNS(N, 'path'); s.setAttribute('viewBox', '0 0 16 16'); s.setAttribute('class', 'i' + (n === 'more' ? ' dots' : '')); s.setAttribute('aria-hidden', 'true'); p.setAttribute('d', SIGN[n]); s.append(p); return s; };
const tool = (icon, name, on, label) => el('button', { class: 'tool' + (label ? ' wide' : ''), title: name, 'aria-label': name, onclick: on }, sign(icon), label ? el('span', {}, label) : ''), chip = (name, on, main) => el('button', { class: 'chip' + (main ? ' main' : ''), onclick: on }, name);
const note = (text, more, acts) => { leave(); strip.replaceChildren(el('span', { class: 'title' }, 'Windows app')); stage.className = ''; stage.replaceChildren(el('div', { class: 'note' }, el('p', {}, text), el('p', { class: 'quiet' }, more || ''), el('div', { class: 'acts' }, acts || []))); };

/* ---- the list ---- */
function list(m) {
  leave(); strip.replaceChildren(el('span', { class: 'title' }, 'Windows app'), el('span', { class: 'gap' }), tool('again', 'Look again', () => send('list'))); stage.className = 'phones'; const row = (pic, name, say, act, on) => el('li', {}, el('button', { class: 'pick', disabled: on ? undefined : '', onclick: on }, pic, el('span', { class: 'who' }, el('b', {}, name), el('span', { class: 'quiet' }, say)), on ? el('span', { class: 'act' }, act) : ''));
  stage.replaceChildren(el('div', { class: 'in' }, m.trouble ? el('p', { class: 'said' }, m.trouble) : '', el('ul', {},
    m.last ? row(sign('play'), m.last, 'The same as last time', 'Start', () => send('again')) : '', m.folder ? row(sign(m.last ? 'window' : 'play'), m.last ? 'Another app of this folder' : 'Run your app', 'Builds what is in this folder and shows its window here', 'Choose', () => send('run')) : '', row(sign('open'), 'Start a program', 'Any program on this PC', 'Choose', () => send('choose')),
    m.windows.map(w => row(w.icon ? el('img', { src: 'data:image/png;base64,' + w.icon, alt: '', width: 22, height: 22 }) : sign('window'), w.title, w.high ? `${w.name}, runs as administrator. Onyx Code can’t hold it` : w.own ? `${w.name}, from this folder` : w.small ? `${w.name}, minimised` : w.name, 'Show', w.high ? null : () => send('take', { window: w.window, title: w.title, file: w.file, name: w.name })))),
    el('p', { class: 'quiet' }, 'The window lives in this tab until you take it out or close the tab. Then it goes back where it was.')));
}

/* ---- one window ---- */
let shown = null, canvas = null, pen = null, name = null, size = null, W = 0, H = 0, k = 1, state = 'in', barred = false, soon = null, told = '', later = null, turn = Promise.resolve(), round = 0, hint = null;
function leave() { shown = canvas = pen = name = size = hint = null; clearTimeout(soon); soon = null; told = ''; round++; }
function screen(m) {
  leave(); shown = m; W = H = 0; state = m.state; barred = false; canvas = el('canvas', { 'aria-label': `The window of ${m.name}` }); canvas.hidden = true; pen = canvas.getContext('2d'); stage.className = 'one real'; hint = el('div', { class: 'note wait' }, el('p', { class: 'quiet' }, 'Waiting for the picture')); stage.replaceChildren(canvas, hint); hands(); name = el('span', {}, m.title || m.name); size = el('span', { class: 'quiet size' });
  strip.replaceChildren(el('button', { class: 'tool wide named', title: 'All windows', 'aria-label': 'All windows', onclick: () => send('list') }, sign('list'), name), size, el('span', { class: 'gap' }), m.work ? tool('again', 'Close it, build it and start it again', () => send('again'), 'Start again') : '', tool('out', 'Take it out, back to the desktop', () => send('out')), tool('claude', 'Show Claude this window', () => send('claude')), tool('more', 'More', () => send('more'))); shape(); shift(m);
}
// the picture stands on whole pixels of the screen, or it would be soft
const EDGE = 12; let off = { x: 0, y: 0 };
function shape() {
  if (!shown) return; const d = devicePixelRatio, R = stage.getBoundingClientRect(), w = Math.floor((R.width - EDGE * 2) * d), h = Math.floor((R.height - EDGE * 2) * d); if (w < 80 || h < 80) return; const key = w + 'x' + h; if (key !== told) { clearTimeout(later); const go = () => { told = key; send('room', { w, h }); }; if (told) later = setTimeout(go, 140); else go(); } if (!W) return;
  k = Math.min(1, w / W, h / H); const x = Math.round((R.width * d - W * k) / 2), y = Math.round((R.height * d - H * k) / 2); canvas.style.cssText = `left:${(x - off.x) / d}px;top:${(y - off.y) / d}px;width:${W * k / d}px;height:${H * k / d}px;border-radius:${8 * k * (shown.square ? 0 : 1)}px`; size.textContent = `${W} × ${H}${k < 1 ? `, shown at ${Math.round(k * 100)} %` : ''}`;
}
async function squares(data) {
  const at = round, v = new DataView(data.buffer, data.byteOffset, data.byteLength), n = v.getUint32(8, true); const w = v.getUint32(0, true), h = v.getUint32(4, true); let o = 12; const l = []; for (let i = 0; i < n; i++) { const [x, y, a, b, how, len] = [0, 4, 8, 12, 16, 20].map(j => v.getUint32(o + j, true)); o += 24; l.push({ x, y, a, b, how, d: data.subarray(o, o + len) }); o += len + (4 - len % 4) % 4; }
  const pics = await Promise.all(l.map(q => q.how ? createImageBitmap(new Blob([q.d], { type: q.how === 1 ? 'image/jpeg' : 'image/png' })).catch(() => null) : new ImageData(new Uint8ClampedArray(q.d.buffer, q.d.byteOffset, q.d.byteLength), q.a, q.b))); if (at !== round || !canvas) return;
  if (w !== W || h !== H) { W = canvas.width = w; H = canvas.height = h; shape(); } l.forEach((q, i) => { const p = pics[i]; if (!p) return; if (q.how) { if (q.how === 2) pen.clearRect(q.x, q.y, q.a, q.b); pen.drawImage(p, q.x, q.y); p.close(); } else pen.putImageData(p, q.x, q.y); }); if (canvas.hidden && state !== 'out' && state !== 'small' && state !== 'large') { canvas.hidden = false; hint.hidden = true; } requestAnimationFrame(() => send('drawn'));
}
// the window can also be somewhere else for a while
function shift(m) {
  if (!shown) return; state = m.state; if (m.barred) barred = true; clearTimeout(soon); soon = null; const say = { out: ['The window is on its own now.', 'Put it back here'], small: ['The window is minimised.', 'Show it here'], large: ['The window is as large as the screen.', 'Put it back here'] }[state]; canvas.hidden = !!say || !W; hint.hidden = !say && !!W; hint.classList.toggle('wait', !say); if (say) hint.replaceChildren(el('p', {}, say[0]), el('div', { class: 'acts' }, chip(say[1], () => send('back'), true), chip('All windows', () => send('list')))); else hint.replaceChildren(el('p', { class: 'quiet' }, 'Waiting for the picture'));
}

/* ---- the hand comes: the real window goes under it ---- */
function hands() {
  const c = canvas, over = (e, button = 0) => { if (state !== 'in' || !W) return; clearTimeout(soon); soon = null; const d = devicePixelRatio, r = c.getBoundingClientRect(), z = where(e); send('over', { x: z.x + r.left * d, y: z.y + r.top * d, k: k * 1000, button, px: (e.clientX - r.left) * d, py: (e.clientY - r.top) * d }); };
  // a short rest first: the hand may only be passing, on its way to something of the editor that lies here
  let last = null; const near = e => { last = e; if (state !== 'in' || barred || soon) return; soon = setTimeout(() => { soon = null; if (last) over(last); }, 160); }; c.addEventListener('pointermove', near); c.addEventListener('pointerenter', near); c.addEventListener('pointerleave', () => { last = null; barred = false; clearTimeout(soon); soon = null; });
  c.addEventListener('pointerdown', e => { e.preventDefault(); over(e, e.button === 2 ? 2 : e.button === 1 ? 3 : 1); }); c.addEventListener('wheel', e => { e.preventDefault(); if (!e.ctrlKey) over(e); }, { passive: false }); c.addEventListener('dragenter', e => over(e)); c.addEventListener('contextmenu', e => e.preventDefault());
}
// where this page stands on the screen, in its pixels. The browser cuts places down to 1/64, so a half must still go up, as it does for the picture
function where(e) { const d = devicePixelRatio, whole = v => Math.round(v * d + .03); return { x: whole(e.screenX - e.clientX), y: whole(e.screenY - e.clientY) }; }

addEventListener('message', e => {
  const m = e.data; if (!m || typeof m.is !== 'string') return; if (m.is === 'squares') { if (shown) turn = turn.then(() => squares(m.data instanceof Uint8Array ? m.data : new Uint8Array(m.data))).catch(() => { }); return; }
  if (m.is === 'list') list(m); if (m.is === 'screen') screen(m); if (m.is === 'state') shift(m); if (m.is === 'title' && name) name.textContent = m.text; if (m.is === 'wait') note(m.text, m.more, [chip('Stop waiting', () => send('list'))]); if (m.is === 'ended') note(m.text, m.more, [m.line ? chip('Show the line', () => send('line'), true) : '', m.ask ? chip('Ask Claude', () => send('ask'), !m.line) : '', m.again ? chip('Start again', () => send('again'), !m.ask) : '', chip('All windows', () => send('list'))]);
  if (m.is === 'hung' && shown && !document.querySelector('.trouble')) { const t = el('div', { class: 'trouble' }, `${shown.name} isn’t answering. It may be standing at a breakpoint.`); document.body.append(t); setTimeout(() => t.remove(), 3500); }
});
new ResizeObserver(shape).observe(stage); send('ready');
