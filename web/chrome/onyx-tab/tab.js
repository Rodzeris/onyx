'use strict';
/* The page asks nobody outside: sites, bookmarks and signs come from the browser itself, what is chosen here stays here. */
const $ = id => document.getElementById(id), say = (k, ...a) => chrome.i18n.getMessage(k, a) || k, lang = chrome.i18n.getUILanguage();
const kept = (k, d) => { try { return JSON.parse(localStorage.getItem(k)) ?? d; } catch { return d; } }, keep = (k, v) => localStorage.setItem(k, JSON.stringify(v));
const make = (tag, cls, text) => { const e = document.createElement(tag); if (cls) e.className = cls; if (text != null) e.textContent = text; return e; };
const sign = name => { const s = document.createElementNS('http://www.w3.org/2000/svg', 'svg'), u = document.createElementNS(s.namespaceURI, 'use'); s.setAttribute('class', 'i'); u.setAttribute('href', '#i-' + name); s.append(u); return s; };
const icon = (url, size) => chrome.runtime.getURL('/_favicon/') + '?pageUrl=' + encodeURIComponent(url) + '&size=' + Math.min(128, Math.ceil(size * devicePixelRatio / 16) * 16);
const host = url => { try { return new URL(url).hostname.replace(/^www\./, ''); } catch { return ''; } }, same = url => { try { const u = new URL(url); return u.host.replace(/^www\./, '') + u.pathname.replace(/\/$/, '') + u.search; } catch { return url; } };
const MOST = 12;

/* ---- words ---- */
document.documentElement.lang = lang; document.title = say('tab'); for (const e of document.querySelectorAll('[data-say]')) e.textContent = say(e.dataset.say);
$('ask').placeholder = say('seek'); $('ask').setAttribute('aria-label', say('seek')); $('found').setAttribute('aria-label', say('seek')); document.querySelector('#sites h2').textContent = say('sites'); document.querySelector('#marks h2').textContent = say('marks'); $('none').textContent = say('noMarks'); $('bare').textContent = say('bare'); $('eNo').textContent = say('cancel'); $('eYes').textContent = say('save'); document.querySelector('#toast button').textContent = say('undo');
const named = (id, k) => { $(id).title = say(k); $(id).setAttribute('aria-label', say(k)); }; named('set', 'customise'); named('go', 'seek'); named('plus', 'add'); $('panel').setAttribute('aria-label', say('customise'));

/* ---- time: one look a minute ---- */
function tick() { const d = new Date(); $('clock').textContent = d.toLocaleTimeString(lang, { hour: 'numeric', minute: '2-digit' }); $('clock').dateTime = d.toISOString(); $('date').textContent = d.toLocaleDateString(lang, { weekday: 'long', day: 'numeric', month: 'long' }); clearTimeout(tick.next); if (!document.hidden) tick.next = setTimeout(tick, 60050 - d.getSeconds() * 1000 - d.getMilliseconds()); }
document.addEventListener('visibilitychange', () => { if (!document.hidden) tick(); });

/* ---- going somewhere ---- */
const web = url => /^https?:/i.test(url), dead = url => /^(javascript|data|vbscript):/i.test(url);
/* the browser's own pages and files open only when the browser is asked to */
function goes(a, url) { a.href = url; a.addEventListener('click', e => { if (web(url)) return; e.preventDefault(); if (dead(url)) return; e.ctrlKey || e.shiftKey ? chrome.tabs.create({ url, active: e.shiftKey }) : chrome.tabs.update({ url }); }); }
function addressOf(t) { t = t.trim(); if (!t || /\s/.test(t)) return ''; if (/^https?:\/\//i.test(t)) { try { return new URL(t).href; } catch { return ''; } } if (/^(localhost|\d{1,3}(\.\d{1,3}){3})(:\d+)?(\/.*)?$/i.test(t)) return 'http://' + t; if (/^[\p{L}\d-]+(\.[\p{L}\d-]+)*\.\p{L}{2,}(:\d+)?([/?#].*)?$/iu.test(t)) { try { return new URL('https://' + t).href; } catch { return ''; } } return ''; }

/* ---- a sign's colour, for the ground it stands on ---- */
const tones = kept('tones', {});
function toneOf(img, key, into) {
  if (tones[key]) { into.style.setProperty('--tone', tones[key]); return; }
  const look = () => { const c = document.createElement('canvas'); c.width = c.height = 24; const g = c.getContext('2d', { willReadFrequently: true }); g.drawImage(img, 0, 0, 24, 24); let d; try { d = g.getImageData(0, 0, 24, 24).data; } catch { return; }
    /* the most frequent colour that is a colour at all; a black and white sign gets plain graphite */
    const bins = new Map(); for (let i = 0; i < d.length; i += 4) { if (d[i + 3] < 128) continue; const r = d[i], a = d[i + 1], b = d[i + 2], hi = Math.max(r, a, b), lo = Math.min(r, a, b); if (hi - lo < 36) continue; const h = hi === r ? ((a - b) / (hi - lo) + 6) % 6 : hi === a ? (b - r) / (hi - lo) + 2 : (r - a) / (hi - lo) + 4, k = Math.round(h * 2) % 12, q = bins.get(k) || [0, 0, 0, 0], w = (hi - lo) / 255; q[0] += r * w; q[1] += a * w; q[2] += b * w; q[3] += w; bins.set(k, q); }
    const top = [...bins.values()].sort((a, b) => b[3] - a[3])[0]; let t = '84 86 92'; if (top && top[3] > 9) { let c = top.slice(0, 3).map(x => x / top[3]); const hi = Math.max(...c), m = (c[0] + c[1] + c[2]) / 3; c = c.map(x => (m + (x - m) * .72) * 150 / hi); t = c.map(Math.round).join(' '); }
    tones[key] = t; keep('tones', Object.fromEntries(Object.entries(tones).slice(-120))); into.style.setProperty('--tone', t); };
  img.complete && img.naturalWidth ? look() : img.addEventListener('load', look, { once: true });
}

/* ---- favourite sites: what was pinned first, then what is opened most ---- */
let top_ = kept('top', []), shown = [];
/* a title carries the name of the site somewhere among other words */
function nameOf(title, url) { const h = host(url), stem = h.split('.').slice(0, -1).pop() || h, parts = (title || '').replace(/^\(\d+\+?\)\s*/, '').split(/\s+[-–—|•·:]\s+|:\s+/).map(s => s.trim()).filter(Boolean), flat = s => s.toLowerCase().replace(/[^\p{L}\d]/gu, ''); return parts.find(p => flat(p) === flat(stem)) || parts.find(p => flat(p).startsWith(flat(stem)) && p.length < 22) || parts[0] || h; }
function sites() { const pins = kept('pins', []), gone = new Set(kept('gone', [])), seen = new Set(pins.map(p => same(p.u))), rest = []; for (const t of top_) { const k = same(t.u); if (seen.has(k) || gone.has(k) || dead(t.u) || /^https:\/\/(chrome\.google\.com\/webstore|chromewebstore\.google\.com)/.test(t.u)) continue; seen.add(k); rest.push(t); } return [...pins.map(p => ({ ...p, pinned: true })), ...rest].slice(0, Math.max(MOST, pins.length)); }
function tile(s, i) {
  const li = make('li', 'site'), a = make('a'), face = make('div', 'face'), img = make('img'), dots = make('button', 'dots round'); img.alt = ''; img.draggable = false; img.src = icon(s.u, 32); face.append(img); toneOf(img, host(s.u), face); a.append(face, make('p', 'name', s.t), make('p', 'host', host(s.u) || s.u)); goes(a, s.u); a.title = s.t + '\n' + s.u;
  dots.append(sign('dots')); dots.setAttribute('aria-label', say('moreOf', s.t)); dots.setAttribute('aria-haspopup', 'menu'); dots.onclick = () => menuFor(dots, [[s.pinned ? 'unpin' : 'pin', () => s.pinned ? unpin(i) : pinAt(i, i)], ['edit', () => edit(i)], ['remove', () => remove(i)]]);
  li.append(a, dots); if (s.pinned) { const h = make('span', 'held'); h.title = say('pinned'); h.append(sign('pin')); li.append(h); }
  li.draggable = true; li.addEventListener('dragstart', e => { held = i; e.dataTransfer.effectAllowed = 'copyMove'; e.dataTransfer.setData('text/uri-list', s.u); e.dataTransfer.setData('text/plain', s.u); requestAnimationFrame(() => li.classList.add('goes')); }); li.addEventListener('dragend', () => { held = -1; for (const x of document.querySelectorAll('.goes,.here')) x.classList.remove('goes', 'here'); });
  li.addEventListener('dragover', e => { if (held < 0) return; e.preventDefault(); for (const x of document.querySelectorAll('.here')) x.classList.remove('here'); if (held !== i) li.classList.add('here'); }); li.addEventListener('drop', e => { if (held < 0) return; e.preventDefault(); const f = held; held = -1; pinAt(f, f < i ? i - 1 : i); }); return li;
}
let held = -1;
function drawSites() { shown = sites(); const l = shown.map(tile); if (!l.length) { const add = make('li', 'site add'), b = make('button'); b.append(sign('plus'), make('span', '', say('add'))); b.onclick = () => edit(-1); add.append(b); l.push(add); } $('tiles').replaceChildren(...l); }
$('plus').onclick = () => edit(-1);
/* a place in the row can only be held when everything before it is held too */
function pinAt(from, to) { const l = shown.slice(), [s] = l.splice(from, 1); l.splice(to, 0, { ...s, pinned: true }); let last = to; l.forEach((x, i) => { if (x.pinned) last = Math.max(last, i); }); keep('pins', l.slice(0, last + 1).map(x => ({ u: x.u, t: x.t }))); drawSites(); }
function unpin(i) { const p = kept('pins', []); p.splice(i, 1); keep('pins', p); drawSites(); }
function remove(i) { const was = [kept('pins', []), kept('gone', [])], s = shown[i], p = kept('pins', []); if (s.pinned) p.splice(i, 1); keep('pins', p); keep('gone', [...was[1].filter(x => x !== same(s.u)), same(s.u)].slice(-200)); drawSites(); toast(say('removed', s.t), () => { keep('pins', was[0]); keep('gone', was[1]); drawSites(); }); }
function edit(i) { const s = shown[i], d = $('edit'); d.querySelector('h2').textContent = say(s ? 'editSite' : 'add'); $('eName').value = s ? s.t : ''; $('eUrl').value = s ? s.u : ''; $('wrong').hidden = true; d.showModal(); (s ? $('eName') : $('eUrl')).focus();
  $('eNo').onclick = () => d.close(); d.querySelector('form').onsubmit = e => { const raw = $('eUrl').value.trim(), u = s && raw === s.u ? s.u : addressOf(raw); if (!u) { e.preventDefault(); $('wrong').textContent = say('badAddress'); $('wrong').hidden = false; $('eUrl').focus(); return; } const t = $('eName').value.trim() || nameOf('', u), p = kept('pins', []); keep('gone', kept('gone', []).filter(x => x !== same(u)));
    if (s && s.pinned) p[i] = { u, t }; else if (s) { const l = shown.slice(0, i + 1).map(x => ({ u: x.u, t: x.t })); l[i] = { u, t }; if (same(u) !== same(s.u)) keep('gone', [...kept('gone', []), same(s.u)]); keep('pins', l); drawSites(); return; } else { const k = p.findIndex(x => same(x.u) === same(u)); if (k < 0) p.push({ u, t }); else p[k] = { u, t }; } keep('pins', p); drawSites(); }; }

/* ---- bookmarks ---- */
const wide = new Set(kept('open', [])); let flat = [], drawn = '';
const markName = n => n.title || host(n.url) || n.url || '', fits = n => n.children || (n.url && !dead(n.url));
function markRow(n, deep) {
  const li = make('li'); let b; if (n.url) { b = make('a', 'mark'); goes(b, n.url); const i = make('img'); i.alt = ''; i.loading = 'lazy'; i.src = icon(n.url, 16); b.title = markName(n) + '\n' + n.url; b.append(i, make('span', '', markName(n))); }
  else { b = make('button', 'mark'); const c = sign('chev'); c.classList.add('chev'); b.append(c, sign('folder'), make('span', '', n.title)); b.dataset.id = n.id; b.setAttribute('aria-expanded', String(wide.has(n.id))); b.onclick = async () => { wide.has(n.id) ? wide.delete(n.id) : wide.add(n.id); keep('open', [...wide].slice(-200)); await drawMarks(); const again = [...document.querySelectorAll('.mark[data-id]')].find(x => x.dataset.id === n.id); if (again) again.focus({ focusVisible: false }); }; }
  b.style.setProperty('--deep', deep); li.append(b); return li;
}
async function drawMarks() {
  const [root] = await chrome.bookmarks.getTree(), homes = (root.children || []).filter(f => f.children), bar = homes.find(f => f.folderType === 'bookmarks-bar') || homes[0], rest = homes.filter(f => f !== bar && f.children.length); flat = []; (function walk(n) { if (n.url && !dead(n.url)) flat.push({ u: n.url, t: markName(n) }); (n.children || []).forEach(walk); })(root);
  const rows = []; (function lay(l, deep) { for (const n of l.filter(fits)) { rows.push([n, deep]); if (n.url || !wide.has(n.id)) continue; n.children.some(fits) ? lay(n.children, deep + 1) : rows.push([null, deep]); } })([...(bar ? bar.children : []), ...rest], 0);
  const key = JSON.stringify(rows.map(([n, d]) => n ? [d, n.id, n.title, n.url, wide.has(n.id)] : 0)); if (key === drawn && $('list').childElementCount) return; drawn = key; $('none').hidden = rows.length > 0;
  $('list').replaceChildren(...rows.map(([n, d]) => { if (n) return markRow(n, d); const e = make('li', 'empty', say('noneHere')); e.style.setProperty('--deep', d); return e; }));
}
let soon = 0; const later = () => { clearTimeout(soon); soon = setTimeout(drawMarks, 120); }; for (const e of ['onCreated', 'onRemoved', 'onChanged', 'onMoved', 'onChildrenReordered']) chrome.bookmarks[e].addListener(later);

/* ---- search: with the engine the browser uses, and through what is already known here ---- */
let at = -1, hits = [];
function seek() { const q = $('ask').value.trim().toLowerCase(), seen = new Set(); hits = []; at = -1; if (q) for (const s of [...shown, ...flat]) { const k = same(s.u); if (seen.has(k) || !(s.t.toLowerCase().includes(q) || host(s.u).includes(q))) continue; seen.add(k); hits.push(s); if (hits.length === 6) break; } $('found').hidden = !hits.length; $('ask').setAttribute('aria-expanded', String(!!hits.length)); $('ask').removeAttribute('aria-activedescendant');
  $('found').replaceChildren(...hits.map((s, i) => { const li = make('li'), img = make('img'); li.id = 'f' + i; li.setAttribute('role', 'option'); img.alt = ''; img.src = icon(s.u, 16); li.append(img, make('span', '', s.t), make('span', '', host(s.u))); li.onmousedown = e => { e.preventDefault(); open_(s.u); }; return li; })); }
function open_(url) { web(url) ? location.assign(url) : chrome.tabs.update({ url }); }
$('ask').oninput = seek; $('ask').onfocus = seek; $('ask').onblur = () => { $('found').hidden = true; $('ask').setAttribute('aria-expanded', 'false'); };
$('ask').onkeydown = e => { if (e.key === 'Escape') { $('ask').value = ''; seek(); return; } if ((e.key !== 'ArrowDown' && e.key !== 'ArrowUp') || !hits.length) return; e.preventDefault(); at = e.key === 'ArrowDown' ? (at + 1) % hits.length : at < 1 ? hits.length - 1 : at - 1; [...$('found').children].forEach((li, i) => li.setAttribute('aria-selected', String(i === at))); $('ask').setAttribute('aria-activedescendant', 'f' + at); };
$('seek').onsubmit = e => { e.preventDefault(); const t = $('ask').value.trim(); if (at >= 0) return open_(hits[at].u); if (!t) return; const u = addressOf(t); u ? location.assign(u) : chrome.search.query({ text: t, disposition: 'CURRENT_TAB' }); };

/* ---- menu, word at the bottom ---- */
let from = null; function shut() { if ($('menu').hidden) return; $('menu').hidden = true; if (from) from.setAttribute('aria-expanded', 'false'); from = null; }
function menuFor(b, rows) { const open = from === b; shut(); if (open) return; from = b; b.setAttribute('aria-expanded', 'true'); $('menu').replaceChildren(...rows.map(([k, f]) => { const x = make('button', '', say(k)); x.setAttribute('role', 'menuitem'); x.onclick = () => { shut(); f(); }; return x; })); $('menu').hidden = false; const r = b.getBoundingClientRect(), m = $('menu').getBoundingClientRect(); $('menu').style.left = Math.max(8, Math.min(r.left, innerWidth - m.width - 8)) + 'px'; $('menu').style.top = (r.bottom + 6 + m.height > innerHeight ? r.top - m.height - 6 : r.bottom + 6) + 'px'; $('menu').firstChild.focus({ focusVisible: false }); }
$('menu').onkeydown = e => { const l = [...$('menu').children], i = l.indexOf(document.activeElement); if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); l[(i + (e.key === 'ArrowDown' ? 1 : l.length - 1)) % l.length].focus(); } };
function toast(t, undo) { const b = $('toast'); b.firstElementChild.textContent = t; b.hidden = false; clearTimeout(toast.t); toast.t = setTimeout(() => b.hidden = true, 7000); b.lastElementChild.onclick = () => { b.hidden = true; undo(); }; }

/* ---- how it looks ---- */
const show = () => ({ clock: true, sites: true, marks: true, ...kept('show', {}) });
function dress() { const s = show(); $('now').style.visibility = s.clock ? '' : 'hidden'; $('sites').hidden = !s.sites; $('marks').hidden = !s.marks; document.body.classList.toggle('alone', !s.marks); for (const c of document.querySelectorAll('[data-show]')) c.checked = s[c.dataset.show]; const v = kept('veiled', false); document.body.classList.toggle('veiled', v); $('eye').firstElementChild.firstElementChild.setAttribute('href', v ? '#i-shut' : '#i-eye'); named('eye', v ? 'unveil' : 'veil'); }
for (const c of document.querySelectorAll('[data-show]')) c.onchange = () => { keep('show', { ...show(), [c.dataset.show]: c.checked }); dress(); }; $('eye').onclick = () => { keep('veiled', !kept('veiled', false)); dress(); };
const panel = v => { const p = $('panel'); p.hidden = !v; $('set').setAttribute('aria-expanded', String(v)); if (v) { const r = $('set').getBoundingClientRect(); p.style.top = r.bottom + scrollY + 8 + 'px'; p.style.left = Math.max(8, r.right + scrollX - 292) + 'px'; } }; $('set').onclick = () => panel($('panel').hidden);
document.addEventListener('pointerdown', e => { if (!$('menu').contains(e.target) && !(from && from.contains(e.target))) shut(); if (!$('panel').contains(e.target) && !$('set').contains(e.target)) panel(false); }); document.addEventListener('keydown', e => { if (e.key !== 'Escape') return; if (from) { const b = from; shut(); b.focus(); } else if (!$('panel').hidden) { panel(false); $('set').focus(); } }); addEventListener('resize', () => { shut(); panel(false); }); addEventListener('scroll', shut, { passive: true, capture: true });

/* ---- an own picture, kept in this browser ---- */
const store = (mode, f) => new Promise((yes, no) => { const o = indexedDB.open('onyx', 1); o.onupgradeneeded = () => o.result.createObjectStore('p'); o.onerror = () => no(o.error); o.onsuccess = () => { const t = o.result.transaction('p', mode), r = f(t.objectStore('p')); t.oncomplete = () => { o.result.close(); yes(r.result); }; t.onerror = t.onabort = () => no(t.error); }; });
let url_ = ''; function ground() { const d = kept('dim', 30) / 100; $('ground').style.backgroundImage = url_ ? `linear-gradient(rgb(14 14 16 / ${d}), rgb(14 14 16 / ${d})), url("${url_}")` : ''; document.body.classList.toggle('pictured', !!url_); $('dimRow').hidden = $('bare').hidden = !url_; $('dim').value = kept('dim', 30); $('pick').textContent = say(url_ ? 'other' : 'choose'); }
async function picture() { if (kept('pictured', false)) { const b = await store('readonly', s => s.get('ground')).catch(() => null); if (url_) URL.revokeObjectURL(url_); url_ = b ? URL.createObjectURL(b) : ''; } else { if (url_) URL.revokeObjectURL(url_); url_ = ''; } ground(); }
$('pick').onclick = () => $('file').click(); $('file').onchange = async () => { const f = $('file').files[0]; $('file').value = ''; if (!f) return; try { /* no larger than any screen needs */ const b = await createImageBitmap(f), k = Math.min(1, 3840 / b.width), c = new OffscreenCanvas(Math.round(b.width * k), Math.round(b.height * k)); c.getContext('2d').drawImage(b, 0, 0, c.width, c.height); b.close(); const out = await c.convertToBlob({ type: 'image/webp', quality: .9 }); await store('readwrite', s => s.put(out, 'ground')); keep('pictured', true); picture(); } catch { toast(say('badPicture'), () => {}); } };
$('dim').oninput = () => { keep('dim', +$('dim').value); ground(); }; $('bare').onclick = async () => { keep('pictured', false); picture(); store('readwrite', s => s.delete('ground')).catch(() => {}); };

/* ---- at once from what was known last time, then what is new ---- */
tick(); dress(); ground(); picture(); drawSites(); drawMarks();
chrome.topSites.get(l => { const n = (l || []).map(t => ({ u: t.url, t: nameOf(t.title, t.url) })); if (JSON.stringify(n) === JSON.stringify(top_)) return; top_ = n; keep('top', n); drawSites(); });
addEventListener('storage', e => { if (e.key === 'pins' || e.key === 'gone' || e.key === 'top') { top_ = kept('top', []); drawSites(); } else if (e.key === 'pictured' || e.key === 'dim') picture(); else dress(); });
