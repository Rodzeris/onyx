/* Onyx mail: reads the list of unread letters with the sign-in this browser already has and hands it to the bar on this computer. Nothing goes anywhere else. */
const api = globalThis.browser?.runtime ? globalThis.browser : globalThis.chrome; /* Firefox has the same doors under another name */
const HOST = 'app.onyx.mail', SITES = ['https://outlook.live.com/*', 'https://outlook.office.com/*', 'https://outlook.office365.com/*', 'https://outlook.cloud.microsoft/*'];
if (globalThis.skipWaiting) globalThis.addEventListener('install', () => globalThis.skipWaiting()); /* a newer helper does not wait for the old one */
let port = null, last = '', tabsSeen = new Map();
const clean = (s) => String(s ?? '').replace(/[\t\r\n\u200b-\u200f\u034f\u00ad\ufeff]+/g, ' ').replace(/ {2,}/g, ' ').trim();
const plain = (s) => clean(String(s ?? '').replace(/&#x([0-9a-f]+);/gi, (_, n) => String.fromCodePoint(parseInt(n, 16))).replace(/&#(\d+);/g, (_, n) => String.fromCodePoint(+n)).replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&apos;/g, "'").replace(/&nbsp;/g, ' ').replace(/&amp;/g, '&'));
const tag = (x, t) => (x.match(new RegExp('<' + t + '(?:\\s[^>]*)?>([\\s\\S]*?)</' + t + '>')) || [])[1] || '';
export function readFeed(xml, u) {
  const head = xml.split('<entry>')[0], mail = (plain(tag(head, 'title')).match(/[^\s<>"]+@[^\s<>"]+/) || [])[0]; if (!mail || !/<fullcount>/.test(head)) return null;
  const letters = [...xml.matchAll(/<entry>([\s\S]*?)<\/entry>/g)].map(([, e]) => { const link = plain((e.match(/<link[^>]*href="([^"]*)"/) || [])[1]), id = (link.match(/message_id=([0-9a-f]+)/i) || [])[1] || ''; const who = tag(e, 'author'); return { id: id || plain(tag(e, 'id')), from: plain(tag(who, 'name')) || plain(tag(who, 'email')), title: plain(tag(e, 'title')), text: plain(tag(e, 'summary')).slice(0, 220), when: Math.floor(Date.parse(plain(tag(e, 'issued')) || plain(tag(e, 'modified'))) / 1000) || 0, url: `https://mail.google.com/mail/u/${u}/#inbox${id ? '/' + id : ''}` }; });
  return { service: 'Gmail', mail, count: +plain(tag(head, 'fullcount')) || 0, url: `https://mail.google.com/mail/u/${u}/#inbox`, write: `https://mail.google.com/mail/u/${u}/#inbox?compose=new`, letters };
}
/* only the main tab of the inbox: what Google puts under Promotions, Social, Updates and Forums is not asked for, spam never was */
const tabbed = new Set();
async function feed(u, label = '') { const r = await fetch(`https://mail.google.com/mail/u/${u}/feed/atom${label && '/%5E' + label}`, { credentials: 'include', cache: 'no-store' }); return { status: r.status, box: r.ok ? readFeed(await r.text(), u) : null }; }
async function inbox(u) {
  const main = await feed(u, 'sq_ig_i_personal'); if (main.status >= 500) return main; if (main.box && (main.box.count || tabbed.has(main.box.mail))) { tabbed.add(main.box.mail); return main; }
  const all = await feed(u); if (!all.box || !all.box.count) return all; /* nothing in the main tab: is it empty, or is this an inbox without tabs? */
  if (main.box && (await Promise.all(['promo', 'social', 'notification', 'group'].map((s) => feed(u, 'sq_ig_i_' + s)))).some((s) => s.box?.count)) { tabbed.add(main.box.mail); return main; }
  const not = new Set((await Promise.all(['promo', 'social'].map((s) => feed(u, 'smartlabel_' + s)))).flatMap((s) => s.box?.letters.map((l) => l.id) || [])), few = all.box.count <= all.box.letters.length; all.box.letters = all.box.letters.filter((l) => !not.has(l.id)); if (few) all.box.count = all.box.letters.length; return all;
}
async function gmail() {
  const boxes = [], had = new Set();
  for (let u = 0; u < 6; u++) { let r; try { r = await inbox(u); } catch { return u ? boxes : null; } if (r.status >= 500) return null; if (!r.box || had.has(r.box.mail)) break; had.add(r.box.mail); boxes.push(r.box); }
  return boxes;
}
/* loaded from a folder (Chrome and its kin): when Onyx has put a newer helper there, it starts itself anew */
async function renewed() { if (globalThis.browser?.runtime?.getBrowserInfo) return false; try { const v = (await (await fetch(api.runtime.getURL('manifest.json'), { cache: 'no-store' })).json()).version; if (v && v !== api.runtime.getManifest().version) { api.runtime.reload(); return true; } } catch { } return false; }
let kept = [];
const lines = (boxes) => boxes.flatMap((b) => [['A', b.service, b.mail, b.count, b.url, b.write].map(clean).join('\t'), ...b.letters.slice(0, 20).map((m) => ['M', m.id, m.from, m.title, m.text, m.when, m.url].map(clean).join('\t'))]).join('\n');
async function look(always) {
  if (await renewed()) return;
  const g = await gmail(); if (g) kept = g; const open = new Set((await api.tabs.query({ url: SITES })).map((t) => t.id)); for (const id of tabsSeen.keys()) if (!open.has(id)) tabsSeen.delete(id);
  const other = new Map([...tabsSeen.values()].map((b) => [b.mail, b])), now = lines([...kept, ...other.values()]); connect(); if (port && (always || now !== last)) { try { port.postMessage('N\n' + now); last = now; } catch { port = null; } }
}
function connect() {
  if (port) return; try { port = api.runtime.connectNative(HOST); } catch { return; }
  port.onMessage.addListener((m) => { if (m === 'ask') look(true); else if (typeof m === 'string' && m.startsWith('open ')) go(m.slice(5)); });
  port.onDisconnect.addListener(() => { void api.runtime.lastError; port = null; last = ''; });
}
async function go(url) {
  let u; try { u = new URL(url); } catch { return; } if (u.protocol !== 'https:' || !(u.hostname === 'mail.google.com' || SITES.some((s) => new URL(s.replace('*', '')).hostname === u.hostname))) return;
  const home = u.origin + (u.pathname.match(/^\/mail\/u\/\d+\//) || ['/'])[0], tab = (await api.tabs.query({ url: home + '*' }))[0];
  const t = tab ? await api.tabs.update(tab.id, tab.url === url ? { active: true } : { active: true, url }) : await api.tabs.create({ url }); api.windows.update(t.windowId, { focused: true, ...((await api.windows.get(t.windowId)).state === 'minimized' ? { state: 'normal' } : {}) }); setTimeout(() => look(), 4000);
}
api.runtime.onMessage.addListener((m, from) => { if (m?.box && from.tab) { tabsSeen.set(from.tab.id, m.box); look(); } });
api.alarms.onAlarm.addListener(() => look()); api.alarms.create('look', { periodInMinutes: 0.5 });
api.runtime.onStartup.addListener(() => look(true)); api.runtime.onInstalled.addListener(() => look(true));
/* a Gmail tab shows the count in its name: when it changes, look at once */
api.tabs.onUpdated.addListener((id, c, t) => { if (c.title && t.url?.startsWith('https://mail.google.com/')) look(); });
look(true);
