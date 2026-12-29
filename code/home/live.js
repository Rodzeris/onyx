// The small server behind the previews. It shows a folder as a site, with what is in the editor right now instead of what was saved last,
// or stands in front of a project's own server. It answers only on this PC, and only to addresses that carry its secret name: <secret>.localhost.
const http = require('http'), net = require('net'), fs = require('fs'), path = require('path'), crypto = require('crypto'); const { secret } = require('./copies');
const TYPES = { html: 'text/html', htm: 'text/html', xhtml: 'application/xhtml+xml', css: 'text/css', js: 'text/javascript', mjs: 'text/javascript', cjs: 'text/javascript', json: 'application/json', map: 'application/json', webmanifest: 'application/manifest+json', svg: 'image/svg+xml', png: 'image/png', jpg: 'image/jpeg', jpeg: 'image/jpeg', gif: 'image/gif', webp: 'image/webp', avif: 'image/avif', ico: 'image/x-icon', bmp: 'image/bmp', woff: 'font/woff', woff2: 'font/woff2', ttf: 'font/ttf', otf: 'font/otf', mp4: 'video/mp4', webm: 'video/webm', mov: 'video/quicktime', mp3: 'audio/mpeg', wav: 'audio/wav', ogg: 'audio/ogg', m4a: 'audio/mp4', wasm: 'application/wasm', xml: 'text/xml', txt: 'text/plain', md: 'text/plain', csv: 'text/csv', pdf: 'application/pdf' };
const ending = f => path.extname(f).slice(1).toLowerCase(), typeOf = f => { const t = TYPES[ending(f)] || 'application/octet-stream'; return /^text|json|xml|javascript/.test(t) ? t + '; charset=utf-8' : t; };
const key = f => path.resolve(f).toLowerCase(), inside = (dir, f) => { const r = path.relative(dir, f); return !r || (!r.startsWith('..') && !path.isAbsolute(r)); };

/* ---- where each piece of a page is written ---- */
const EMPTY = /^(area|base|br|col|embed|hr|img|input|link|meta|param|source|track|wbr)$/, RAW = /^(script|style|textarea|title|xmp|iframe|noembed|noframes)$/, PLAIN = /^(html|head|meta|link|base|title|style|script|noscript)$/;
function pieces(text) {
  const out = [], open = [], tag = /<!--[\s\S]*?(?:-->|$)|<[!?][^>]*>|<(\/?)([a-zA-Z][^\s/>]*)((?:"[^"]*"|'[^']*'|[^'">])*)>/g; let m;
  while ((m = tag.exec(text))) {
    if (!m[2]) continue; const name = m[2].toLowerCase(), end = tag.lastIndex; if (m[1]) { for (let i = open.length - 1; i >= 0; i--) if (open[i].name === name) { for (const p of open.splice(i)) p.end = p.name === name ? end : m.index; break; } continue; }
    const p = { name, start: m.index, head: m.index + 1 + m[2].length, close: end, end }; out.push(p); if (EMPTY.test(name) || /\/\s*$/.test(m[3])) continue;
    if (RAW.test(name)) { const stop = new RegExp(`</${name}[^>]*>`, 'gi'); stop.lastIndex = end; const s = stop.exec(text); p.end = tag.lastIndex = s ? stop.lastIndex : text.length; continue; } open.push(p);
  }
  for (const p of open) p.end = text.length; return out;
}
// every piece gets its place in the file, and the page our own script, before any other
function dress(text, marks = true) {
  const all = pieces(text); let at = 0, out = '', put = false; const own = '<script src="/.onyx/page.js"></script>', first = all.find(p => p.name === 'head') || all.find(p => p.name === 'html');
  for (const p of all) { if (marks && !PLAIN.test(p.name)) { out += text.slice(at, p.head) + ` data-onyx="${p.start}"`; at = p.head; } if (p === first) { out += text.slice(at, p.close) + own; at = p.close; put = true; } }
  out += text.slice(at); if (put) return out; const d = /^\s*(?:<!--[\s\S]*?-->\s*)*<!doctype[^>]*>/i.exec(out); return d ? d[0] + own + out.slice(d[0].length) : own + out;
}
// the edges of a phone: a page reads them from env(), and only a real phone fills that in
const edges = text => text.replace(/env\(\s*safe-area-inset-(top|right|bottom|left)/g, 'var(--onyx-safe-$1');

class Live {
  // now(file): the text of a file as the editor has it, or undefined
  constructor(now = () => undefined) { this.now = now; this.sites = new Map(); this.watched = new Map(); this.page = fs.readFileSync(path.join(__dirname, 'media', 'inpage.js')); }
  start() {
    return this.ready ??= new Promise((ok, no) => {
      this.server = http.createServer((q, a) => this.answer(q, a).catch(e => { if (!a.headersSent) a.writeHead(500, { 'content-type': 'text/plain' }); a.end(String(e && e.message || e)); })); this.server.on('upgrade', (q, s, h) => this.upgrade(q, s, h)); this.server.on('error', no); this.server.on('clientError', (e, s) => s.destroy());
      this.server.listen(0, '127.0.0.1', () => { this.port = this.server.address().port; this.server.unref(); ok(this.port); });
    });
  }
  site(find, make) { for (const s of this.sites.values()) if (find(s)) return s; const s = { name: crypto.randomBytes(12).toString('hex'), used: new Set(), ears: new Set(), ...make }; this.sites.set(s.name, s); return s; }
  origin(s) { return `http://${s.name}.localhost:${this.port}`; }
  // the address of a file; dir is the folder that "/" means
  async file(file, dir) { await this.start(); const s = this.site(s => s.dir && key(s.dir) === key(dir), { dir: path.resolve(dir) }); return this.origin(s) + '/' + path.relative(dir, file).split(path.sep).map(encodeURIComponent).join('/'); }
  // the address of a server that runs already, with our script in its pages
  async front(url) { await this.start(); const u = new URL(url), s = this.site(s => s.to && s.to.origin === u.origin, { to: u }); return this.origin(s) + u.pathname + u.search; }
  whose(q) { const m = /^([0-9a-f]{24})\.localhost:(\d+)$/i.exec(q.headers.host || ''); return m && +m[2] === this.port ? this.sites.get(m[1].toLowerCase()) : null; }

  async answer(q, a) {
    const s = this.whose(q); if (!s) { a.writeHead(404); return a.end(); } const where = q.url.split('?')[0];
    if (where === '/.onyx/page.js') { a.writeHead(200, { 'content-type': 'text/javascript; charset=utf-8', 'cache-control': 'no-store' }); return a.end(this.page); }
    if (where === '/.onyx/news') { a.writeHead(200, { 'content-type': 'text/event-stream', 'cache-control': 'no-store' }); a.write(': here\n\n'); s.ears.add(a); q.on('close', () => s.ears.delete(a)); return; }
    if (s.to) return this.pass(s, q, a); if (q.method !== 'GET' && q.method !== 'HEAD') { a.writeHead(405); return a.end(); }
    let name; try { name = decodeURIComponent(where); } catch { a.writeHead(400); return a.end(); } const f = this.find(s, name, q.headers.referer); const none = (c, t) => { a.writeHead(c, { 'content-type': 'text/plain; charset=utf-8', 'cache-control': 'no-store' }); a.end(t); };
    if (!f) return none(404, `There is no ${name} here.`); if (secret(path.basename(f))) return none(403, `${path.basename(f)} looks like a file with secrets, so the preview leaves it out.`); this.use(s, f); const head = { 'content-type': typeOf(f), 'cache-control': 'no-store', 'accept-ranges': 'bytes' }, end = ending(f);
    if (/^(html?|xhtml|css|svg|m?js|json|txt|md|xml|csv)$/.test(end)) { let t = this.now(f); if (t === undefined) t = await fs.promises.readFile(f, 'utf8'); if (/^html?$/.test(end) && !/^(script|style|empty)$/.test(q.headers['sec-fetch-dest'] || '') || q.headers['x-onyx']) t = dress(t); if (/^(html?|css|m?js)$/.test(end)) t = edges(t); a.writeHead(200, head); return a.end(q.method === 'HEAD' ? undefined : t); }
    const { size } = await fs.promises.stat(f), r = /^bytes=(\d*)-(\d*)$/.exec(q.headers.range || ''); let from = 0, to = size - 1; if (r && (r[1] || r[2])) { if (r[1]) { from = +r[1]; if (r[2]) to = Math.min(to, +r[2]); } else from = Math.max(0, size - +r[2]); if (from > to) { a.writeHead(416, { 'content-range': `bytes */${size}` }); return a.end(); } head['content-range'] = `bytes ${from}-${to}/${size}`; }
    head['content-length'] = size ? to - from + 1 : 0; a.writeHead(head['content-range'] ? 206 : 200, head); if (q.method === 'HEAD' || !size) return a.end(); fs.createReadStream(f, { start: from, end: to }).on('error', () => a.destroy()).pipe(a);
  }
  // "/pic.png" is looked for in the folder first, then beside the page that asks and in the folders above it: a site often lies deeper in a project
  find(s, name, from) {
    const is = f => { try { const t = fs.statSync(f); return t.isDirectory() ? is(path.join(f, 'index.html')) : f; } catch { return this.now(f) !== undefined ? f : null; } }, rel = '.' + path.posix.normalize('/' + name.replace(/\\/g, '/')); let f = path.resolve(s.dir, rel); if (!inside(s.dir, f)) return null; let r = is(f); if (r) return this.real(s, r);
    let d = null; try { d = path.dirname(path.resolve(s.dir, '.' + decodeURIComponent(new URL(from).pathname))); } catch { } while (d && inside(s.dir, d) && d !== s.dir) { r = is(path.resolve(d, rel)); if (r && inside(s.dir, r)) return this.real(s, r); d = path.dirname(d); } return null;
  }
  // a link that leads out of the folder is not followed
  real(s, f) { try { return inside(fs.realpathSync.native(s.dir), fs.realpathSync.native(f)) ? f : null; } catch { return f; } }

  /* ---- a project's own server, with us in front ---- */
  pass(s, q, a) {
    const h = { ...q.headers, host: s.to.host, 'accept-encoding': 'identity' }, mine = this.origin(s); for (const n of ['origin', 'referer']) if (h[n]) h[n] = h[n].replace(mine, s.to.origin); delete h['if-none-match']; delete h['if-modified-since'];
    return new Promise(ok => {
      const r = http.request({ hostname: s.to.hostname, port: s.to.port || 80, path: q.url, method: q.method, headers: h }, b => {
        const o = { ...b.headers }, type = o['content-type'] || '', page = /text\/html/.test(type); if (o.location) o.location = o.location.replace(s.to.origin, mine); a.on('close', () => { b.destroy(); ok(); });
        if (!page && !/text\/css|javascript/.test(type)) { a.writeHead(b.statusCode, o); return b.pipe(a); } const l = []; b.on('data', d => l.push(d)); b.on('end', () => { let t = edges(Buffer.concat(l).toString('utf8')); if (page) { t = dress(t, false); delete o['content-security-policy']; } delete o['content-length']; delete o['transfer-encoding']; delete o.etag; delete o['content-encoding']; a.writeHead(b.statusCode, o); a.end(t); });
      });
      r.on('error', () => { if (!a.headersSent) a.writeHead(502, { 'content-type': 'text/html; charset=utf-8' }); a.end('<script src="/.onyx/page.js"></script><style>body{font:14px "Segoe UI",sans-serif;color:#989ca4;background:#121316;display:grid;place-items:center;height:90vh}</style>The project’s server doesn’t answer.'); ok(); }); q.pipe(r);
    });
  }
  upgrade(q, s, first) {
    const t = this.whose(q); if (!t || !t.to) return s.destroy(); const mine = this.origin(t), up = net.connect(+t.to.port || 80, t.to.hostname, () => { let h = `${q.method} ${q.url} HTTP/1.1\r\n`; for (let i = 0; i < q.rawHeaders.length; i += 2) { const n = q.rawHeaders[i]; let v = q.rawHeaders[i + 1]; if (/^host$/i.test(n)) v = t.to.host; if (/^origin$/i.test(n)) v = v.replace(mine, t.to.origin); h += `${n}: ${v}\r\n`; } up.write(h + '\r\n'); if (first.length) up.write(first); up.pipe(s); s.pipe(up); });
    up.on('error', () => s.destroy()); s.on('error', () => up.destroy()); s.on('close', () => up.destroy()); up.on('close', () => s.destroy());
  }

  /* ---- a file changed: tell the pages that use it ---- */
  use(s, f) {
    s.used.add(key(f)); const d = path.dirname(f), k = key(d); if (this.watched.has(k) || this.watched.size > 200) return;
    try { const w = fs.watch(d, (e, n) => n && this.changed(path.join(d, n), true)); w.unref?.(); w.on('error', () => { w.close(); this.watched.delete(k); }); this.watched.set(k, w); } catch { }
  }
  changed(file, saved) {
    const k = key(file); if (saved && this.now(file) !== undefined) return; // the editor has newer text than the disk
    this.waits ??= new Map(); clearTimeout(this.waits.get(k)); this.waits.set(k, setTimeout(() => { this.waits.delete(k); for (const s of this.sites.values()) if (s.dir && s.used.has(k)) this.tell(s, { file: '/' + path.relative(s.dir, file).split(path.sep).join('/'), kind: ending(file) }); }, 110));
  }
  tell(s, m) { for (const e of s.ears) e.write(`data: ${JSON.stringify(m)}\n\n`); }
  dispose() { for (const w of this.watched.values()) w.close(); if (this.waits) for (const t of this.waits.values()) clearTimeout(t); if (this.server) { this.server.close(); this.server.closeAllConnections(); } }
}
module.exports = { Live, pieces, dress, edges, typeOf, ending };
