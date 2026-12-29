// Runs in the window of Onyx Code: draws the bar that floats in the editor (home/bar.js says what it shows), and puts the box of "Edit with Claude" in the same place.
// The box is the editor's own input box; only its place and look change.
const NAMES = /^(Edit this line|Edit these \d+ lines|Change this file|Claude is on it|A command in plain words)/, OWN = 'onyx.home.onyx.'; let place = null, box = null, on = false, last = null, mode = 'code';
const el = (tag, name, text) => { const e = document.createElement(tag); if (name) e.className = name; if (text) e.textContent = text; return e; };

/* ---- where things are ---- */
document.addEventListener('focusin', e => { const t = e.target; if (!(t instanceof Element) || t.closest('.quick-input-widget') || t.closest('.onyx-bar')) return; const p = t.closest('.monaco-editor') || t.closest('.xterm'); if (p) place = p; }, true);
const seen = l => { let r = null; for (const e of l) { const b = e.getBoundingClientRect(); if (!b.height || !b.width) continue; r = r ? { top: Math.min(r.top, b.top), bottom: Math.max(r.bottom, b.bottom) } : { top: b.top, bottom: b.bottom }; } return r; };
const marked = ed => seen(ed.querySelectorAll('.view-overlays .selected-text')); const visible = e => e.offsetWidth > 0 && e.offsetHeight > 0;
const editor = () => { for (const e of document.querySelectorAll('.editor-group-container.active .editor-instance > .monaco-editor')) if (visible(e)) return e; return null; };
function room(ed) { const a = ed.getBoundingClientRect(), m = ed.querySelector('.margin'), left = a.left + (m ? m.offsetWidth : 0); return { top: a.top, bottom: Math.min(a.bottom, innerHeight), left, right: a.right - 16, width: a.right - 16 - left, height: a.height }; }
const docked = r => { const w = Math.min(540, r.width - 32); return { x: r.left + (r.width - w) / 2, bottom: r.bottom - 18, w }; };
// above the lines, or below them, or at the edge when they fill everything
const beside = (at, r, h) => { let y = at.top - h - 8; if (y < r.top + 2) y = at.bottom + 8; return Math.max(r.top + 6, Math.min(y, r.bottom - h - 14)); };

/* ---- the bar ---- */
const bar = el('div', 'onyx-bar'); bar.hidden = true; let state = ['off'], held = null, wait = 0; const press = n => { const s = document.getElementById(OWN + n), a = s && (s.querySelector('a') || s.firstElementChild); if (a) a.click(); };
bar.addEventListener('mousedown', e => e.preventDefault()); // the keys, and the marked lines, stay with the code
const scrolls = new MutationObserver(() => { if (!bar.hidden && state[0] === 'lines') sit(); }), sizes = new ResizeObserver(() => { if (!bar.hidden) sit(); });
function hold(ed) { if (ed === held) return; scrolls.disconnect(); sizes.disconnect(); held = ed; if (!ed) return; sizes.observe(ed); const l = ed.querySelector('.lines-content'); if (l) scrolls.observe(l, { attributes: true, attributeFilter: ['style'] }); }
function sit() {
  const ed = on ? null : editor(); hold(ed); const r = ed && room(ed); if (!r || state[0] === 'off' || r.width < 320 || r.height < 140) { bar.hidden = true; lay(); return; }
  let at = state[0] === 'lines' ? marked(ed) : null; if (at && (at.bottom < r.top + 4 || at.top > r.bottom - 4)) at = null; const d = docked(r); bar.classList.toggle('at', !!at); bar.style.width = at ? 'auto' : d.w + 'px'; bar.hidden = false; const h = bar.offsetHeight;
  bar.style.left = Math.round(at ? r.left : d.x) + 'px'; bar.style.top = Math.round(at ? beside(at, r, h) : d.bottom - h) + 'px'; lay();
}
function draw() {
  const [is, , n, files] = state; if (is === 'off') { sit(); return; } bar.classList.toggle('review', is === 'review'); const icon = el('span', 'codicon codicon-sparkle');
  if (is === 'review') { const b = (n, c, t) => { const x = el('button', c, t); x.addEventListener('click', () => press(n)); return x; }, N = +n; bar.replaceChildren(icon, el('span', 'words', (N === 0 ? 'Claude removed something' : N === 1 ? 'Claude changed 1 line' : `Claude changed ${N} lines`) + (+files > 1 ? ` in ${files} files` : '')), ...(+files > 1 ? [b('next', '', 'Next file')] : []), b('compare', '', 'Compare'), b('undo', '', 'Undo'), b('keep', 'main', 'Keep')); }
  else { const x = el('button', 'ask'); x.append(icon, el('span', 'words', is === 'lines' ? (+n === 1 ? 'What should change in this line?' : `What should change in these ${n} lines?`) : is === 'line' || is === 'file' ? 'Ask, or say what should change' : ''), el('kbd', '', 'Ctrl+I')); x.addEventListener('click', () => press('here')); bar.replaceChildren(x); } sit();
}
// marking with the mouse goes through many states: wait until it is calm
function hear() { const s = document.getElementById(OWN + 'here'), t = s ? s.textContent.trim() : 'off'; if (t === hear.was) return; hear.was = t; clearTimeout(wait); wait = setTimeout(() => { state = t.split(':'); requestAnimationFrame(() => requestAnimationFrame(draw)); }, t.startsWith('lines') ? 200 : 30); }

/* ---- Claude's words, in a panel over the bar ---- */
const said = el('section', 'onyx-said'), text = el('div', 'text'), asked = el('span', 'q'); said.hidden = true; said.setAttribute('aria-label', 'Claude’s answer'); text.tabIndex = -1; let words = null;
{ const b = (icon, name, does) => { const x = el('button', 'codicon codicon-' + icon); x.title = name; x.setAttribute('aria-label', name); x.addEventListener('mousedown', e => e.preventDefault()); x.addEventListener('click', does); return x; }, h = el('header');
  h.append(asked, b('copy', 'Copy the answer', e => { navigator.clipboard.writeText(words.a); const t = e.currentTarget; t.classList.replace('codicon-copy', 'codicon-check'); setTimeout(() => t.classList.replace('codicon-check', 'codicon-copy'), 1200); }), b('comment-discussion', 'Go on in a chat', () => press('tochat')), b('close', 'Close (Esc)', () => press('said'))); said.append(h, text); said.addEventListener('keydown', e => { if (e.key === 'Escape') { e.stopPropagation(); press('said'); } }); }
// the small part of markdown an answer uses; everything goes in as text, never as HTML
function inline(to, s) {
  const re = /`([^`]+)`|\*\*([^*]+(?:\*[^*]+)*)\*\*|(?<![\w*])\*([^*\s][^*]*)\*(?![\w*])|\[([^\]]+)\]\(([^)\s]+)\)/g; let at = 0, m; while ((m = re.exec(s))) {
    to.append(s.slice(at, m.index)); at = re.lastIndex; if (m[1]) { const i = words.p.indexOf(m[1]), c = el(i < 0 ? 'code' : 'button', i < 0 ? '' : 'place', m[1]); if (i >= 0) { c.title = 'Open'; c.addEventListener('click', () => press('go' + i)); } to.append(c); } else if (m[2]) { const b = el('b'); inline(b, m[2]); to.append(b); } else if (m[3]) to.append(el('i', '', m[3])); else to.append(m[4]);
  } to.append(s.slice(at));
}
function prose(s) {
  const out = [], lines = s.split('\n'); let par = null, lists = []; const end = () => { par = null; lists = []; };
  for (let i = 0; i < lines.length; i++) {
    const l = lines[i], f = /^\s*(```+|~~~+)\s*(\S*)/.exec(l); if (f) { const code = []; while (++i < lines.length && !lines[i].trim().startsWith(f[1])) code.push(lines[i]); const p = el('pre', '', code.join('\n')); (lists.length ? lists[lines.length ? lists.length - 1 : 0].item : { append: x => out.push(x) }).append(p); par = null; continue; }
    if (!l.trim()) { par = null; continue; } const h = /^#{1,6}\s+(.*)/.exec(l); if (h) { end(); const e = el('h4'); inline(e, h[1]); out.push(e); continue; } if (/^\s*([-*_])(\s*\1){2,}\s*$/.test(l)) { end(); out.push(el('hr')); continue; }
    if (/^\s*\|.*\|\s*$/.test(l)) { end(); const rows = []; for (; i < lines.length && /^\s*\|.*\|\s*$/.test(lines[i]); i++) if (!/^[\s|:-]+$/.test(lines[i])) rows.push(lines[i].trim().slice(1, -1).split('|')); i--; const t = el('table'); rows.forEach((r, k) => { const tr = el('tr'); for (const c of r) { const d = el(k ? 'td' : 'th'); inline(d, c.trim()); tr.append(d); } t.append(tr); }); out.push(t); continue; }
    const q = /^(\s*)([-*+]|(\d+)[.)])\s+(.*)/.exec(l); if (q) { const deep = q[1].length; while (lists.length && lists[lists.length - 1].deep > deep) lists.pop(); let t = lists[lists.length - 1]; if (!t || t.deep < deep) { const e = el(q[3] ? 'ol' : 'ul'); if (q[3]) e.start = +q[3]; if (t) t.item.append(e); else out.push(e); t = { e, deep }; lists.push(t); } t.item = el('li'); t.e.append(t.item); par = el('span'); t.item.append(par); inline(par, q[4]); continue; }
    if (par) { par.append(' '); inline(par, l.trim()); continue; } if (lists.length && /^\s/.test(l)) { par = el('p'); lists[lists.length - 1].item.append(par); } else { lists = []; par = el('p'); out.push(par); } inline(par, l.trim().replace(/^>\s?/, ''));
  } return out;
}
function talk() {
  const s = document.getElementById(OWN + 'said'), t = s ? s.textContent.trim() : '-'; if (t === talk.was) return; talk.was = t; let w = null; try { w = t && t !== '-' ? JSON.parse(decodeURIComponent(t)) : null; } catch { return; } const fresh = !words || !w || words.q !== w.q || (!words.going && w.going); words = w; if (!w) { said.hidden = true; return; }
  asked.textContent = w.q.split('\n')[0]; said.classList.toggle('going', w.going); const top = text.scrollTop; text.replaceChildren(...prose(w.a)); text.scrollTop = fresh ? 0 : top; lay();
}
function lay() {
  const ed = words && editor(), r = ed && room(ed); if (!r || r.width < 320 || r.height < 160) { said.hidden = true; return; } const w = Math.min(720, r.width - 32); let low = r.bottom - 18; const b = box && on && mode === 'dock' ? box.getBoundingClientRect() : !on && !bar.hidden && !bar.classList.contains('at') ? bar.getBoundingClientRect() : null; if (b && b.height) low = b.top - 8;
  const s = [Math.round(r.left + (r.width - w) / 2), Math.round(w), Math.round(innerHeight - low), Math.round(Math.max(120, Math.min(600, (low - r.top) - 14)))].join(); said.hidden = false; if (s === lay.was) return; lay.was = s; const [x, W, y, h] = s.split(','); said.style.cssText = `left:${x}px;width:${W}px;bottom:${y}px;max-height:${h}px`;
}

/* ---- the box ---- */
function target() {
  if (mode === 'dock') { const ed = editor(); if (ed) { const r = room(ed); return { dock: docked(r) }; } } if (!place || !place.isConnected) return null; const area = place.getBoundingClientRect(); if (area.width < 200 || area.height < 60) return null;
  if (place.classList.contains('xterm')) { const c = place.querySelector('.xterm-helper-textarea'), b = c && c.getBoundingClientRect(); return { r: { top: area.top, bottom: area.bottom, left: area.left + 4, right: area.right }, at: b && b.top >= area.top && b.top < area.bottom ? { top: b.top, bottom: b.top + Math.max(16, b.height) } : { top: area.bottom - 24, bottom: area.bottom - 4 } }; }
  const at = marked(place) || seen(place.querySelectorAll('.cursors-layer > .cursor')); if (at) last = at; return last && { r: room(place), at: last };
}
function put() {
  const t = target(); if (!t) return box.classList.remove('onyx-at'); const h = box.offsetHeight; let x, y, w; if (t.dock) { w = t.dock.w; x = t.dock.x; y = t.dock.bottom - h; } else { w = Math.max(280, Math.min(540, t.r.right - t.r.left - 14)); x = Math.max(8, Math.min(t.r.left, innerWidth - w - 8)); y = Math.min(beside(t.at, t.r, h), innerHeight - h - 10); }
  const s = [x, y, w].map(Math.round).join(); if (s !== put.was) { put.was = s; ['--at-x', '--at-y', '--at-w'].forEach((n, i) => box.style.setProperty(n, s.split(',')[i] + 'px')); } if (!box.classList.contains('onyx-at')) box.classList.add('onyx-at');
}
const follow = () => { if (on) { put(); lay(); requestAnimationFrame(follow); } };
function look() {
  const t = box.querySelector('.quick-input-title'), name = t ? t.textContent.trim() : '', open = box.style.display !== 'none' && NAMES.test(name); if (open === on) return; on = open;
  if (on) { last = null; put.was = ''; mode = name.startsWith('Change this file') ? 'dock' : 'code'; bar.hidden = true; follow(); } else { box.classList.remove('onyx-at'); sit(); }
}
function find(root) { const b = root.querySelector(':scope > .quick-input-widget'); if (!b || b === box) return; box = b; const o = new MutationObserver(look); o.observe(b, { attributes: true, attributeFilter: ['style'] }); const t = b.querySelector('.quick-input-titlebar'); if (t) o.observe(t, { childList: true, characterData: true, subtree: true }); look(); }

const begin = setInterval(() => {
  const root = document.querySelector('.monaco-workbench'), foot = document.querySelector('.part.statusbar'); if (!root || !foot) return; clearInterval(begin); root.append(said, bar); new MutationObserver(() => find(root)).observe(root, { childList: true }); find(root); new MutationObserver(() => { hear(); talk(); }).observe(foot, { childList: true, characterData: true, subtree: true }); hear(); talk();
}, 250);
