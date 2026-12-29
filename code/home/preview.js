// Code | Preview: the switch over the editor. A page, a picture or a table is shown as it will look, and follows every letter you type.
// For the files of an app (tsx, css, ...) the app itself is shown: its own server is started when Preview is clicked, and stopped when nobody looks any more.
const vscode = require('vscode'), fs = require('fs'), path = require('path'), http = require('http'), { spawn, execFileSync, execFile } = require('child_process'); const { Live, pieces, ending } = require('./live');
const VIEW = 'onyx.preview', WORDS = 'vscode.markdown.preview.editor', OWN = { html: 'page', htm: 'page', svg: 'picture', csv: 'table', tsv: 'table', md: 'words', markdown: 'words' }, APP = /^(m?[jt]sx?|vue|svelte|astro|css|scss|less)$/;
const TOOLS = /\b(vite|next|nuxt|astro|react-scripts|webpack(?:-dev-server)?|webpack serve|ng serve|vue-cli-service|parcel|svelte-kit|remix|gatsby|expo|rsbuild|farm|vinxi|react-router)\b/;
const real = f => { try { return fs.statSync(f).isFile(); } catch { return false; } };

/* ---- which app does a file belong to ---- */
function appOf(file, top) {
  for (let d = path.dirname(file), n = 0; n < 40; n++) {
    if (/[\\/]node_modules([\\/]|$)/.test(d)) return null; const p = path.join(d, 'package.json');
    if (real(p)) try { const j = JSON.parse(fs.readFileSync(p, 'utf8')), s = j.scripts || {}, k = ['dev', 'start', 'serve'].find(k => TOOLS.test(s[k] || '')); if (k) return { dir: d, script: k, runs: s[k], name: j.displayName || path.basename(d) }; } catch { }
    for (const i of ['index.html', 'public/index.html']) if (real(path.join(d, i))) return { dir: d, page: path.join(d, i), name: path.basename(d) }; const up = path.dirname(d); if (up === d || (top && path.relative(top, d) === '')) return null; d = up;
  } return null;
}

/* ---- running it ---- */
class Runner {
  constructor(context, out) { this.on = new Map(); this.out = out; this.store = context.globalStorageUri.fsPath; }
  // a PC without Node: the editor's own program is one
  node() { const l = (process.env.PATH || '').split(path.delimiter).map(d => path.join(d.trim(), process.platform === 'win32' ? 'node.exe' : 'node')).find(real); if (l) return { exe: l, env: {} }; const bin = path.join(this.store, 'bin'); fs.mkdirSync(bin, { recursive: true }); const f = path.join(bin, 'node.cmd'), t = `@set ELECTRON_RUN_AS_NODE=1\r\n@"${process.execPath}" %*\r\n`; if (!real(f) || fs.readFileSync(f, 'utf8') !== t) fs.writeFileSync(f, t); return { exe: process.execPath, env: { ELECTRON_RUN_AS_NODE: '1', PATH: bin + path.delimiter + (process.env.PATH || '') } }; }
  // → { url, stop } ; say tells how far it is
  use(app, say) {
    const k = app.dir.toLowerCase(); let r = this.on.get(k); if (!r) { r = this.begin(app); this.on.set(k, r); r.gone = () => this.on.delete(k); } clearTimeout(r.rest); r.users = (r.users || 0) + 1; r.say.add(say); let left = false;
    return { url: r.url, leave: () => { if (left) return; left = true; r.say.delete(say); if (--r.users < 1) { r.rest = setTimeout(() => r.stop(), 45000); r.rest.unref?.(); } } };
  }
  begin(app) {
    if (!real(path.join(app.dir, 'node_modules', '.package-lock.json')) && !fs.existsSync(path.join(app.dir, 'node_modules'))) return { say: new Set(), stop() { }, url: Promise.reject(Object.assign(new Error('The packages of this app aren’t installed yet.'), { missing: app })) };
    const n = this.node(), env = { ...process.env, ...n.env, BROWSER: 'none', NO_COLOR: '1', FORCE_COLOR: '0' }; for (const x of Object.keys(env)) if (/^VSCODE_|^ELECTRON_(?!RUN_AS)/.test(x)) delete env[x]; if (!n.env.ELECTRON_RUN_AS_NODE) delete env.ELECTRON_RUN_AS_NODE; const vite = path.join(app.dir, 'node_modules', 'vite', 'bin', 'vite.js'), plain = /^\s*vite(\s+dev|\s+serve)?\s*$/.test(app.runs) && real(vite);
    const p = spawn(n.exe, plain ? [vite] : ['--run', app.script], { cwd: app.dir, env, windowsHide: true }), r = { say: new Set(), p }; let all = ''; this.out.appendLine(`\n${app.name}: ${plain ? 'vite' : app.script}`);
    r.stop = () => { clearTimeout(r.rest); if (r.gone) r.gone(); if (r.over) return; r.over = true; if (process.platform === 'win32') try { execFileSync('taskkill', ['/PID', String(p.pid), '/T', '/F'], { windowsHide: true, timeout: 4000, stdio: 'ignore' }); } catch { } else p.kill(); };
    r.url = new Promise((ok, no) => {
      const wait = setTimeout(() => no(new Error('The app didn’t say its address within a minute. What it said is in the Output panel, under Onyx previews.')), 60000), hear = d => { const t = String(d).replace(/\x1b\[[0-9;]*m/g, ''); this.out.append(t); if (r.ready) return; all = (all + t).slice(-8000); const l = t.trim().split('\n').pop().trim(); if (l) for (const s of r.say) s(l.slice(0, 160)); const m = /https?:\/\/(?:localhost|127\.0\.0\.1|0\.0\.0\.0|\[::1?\])(?::\d+)?[^\s"')]*/.exec(all); if (m) { r.ready = true; clearTimeout(wait); ok(m[0].replace('0.0.0.0', 'localhost').replace('[::]', 'localhost')); } };
      p.stdout.on('data', hear); p.stderr.on('data', hear); p.on('error', e => { clearTimeout(wait); no(e); }); p.on('close', c => { clearTimeout(wait); r.over = true; if (r.gone) r.gone(); no(new Error((all.trim().split('\n').filter(l => /error|cannot|not found/i.test(l)).slice(0, 3).join('\n') || `The app’s server stopped (${c}).`).slice(0, 600))); });
    }); r.url.catch(() => { }); return r;
  }
  dispose() { for (const r of [...this.on.values()]) r.stop(); }
}

/* ---- from a place in what the server sends back to the place in your file ---- */
function original(code, line, column) {
  const m = /\/\/# sourceMappingURL=data:application\/json;(?:charset=[^;,]+;)?base64,([A-Za-z0-9+/=]+)\s*$/.exec(code); if (!m) return null; const map = JSON.parse(Buffer.from(m[1], 'base64').toString('utf8')), B = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/'; let src = 0, l = 0, c = 0, hit = null; const rows = map.mappings.split(';');
  for (let i = 0; i < Math.min(rows.length, line); i++) { let col = 0; for (const seg of rows[i].split(',')) { if (!seg) continue; const v = []; let n = 0, s = 0; for (const ch of seg) { const d = B.indexOf(ch); n |= (d & 31) << s; if (d & 32) s += 5; else { v.push(n & 1 ? -(n >> 1) : n >> 1); n = s = 0; } } col += v[0]; if (v.length > 1) { src += v[1]; l += v[2]; c += v[3]; if (i === line - 1 && col <= column) hit = { source: map.sources[src], line: l, column: c }; } } } return hit;
}
const take = url => new Promise((ok, no) => http.get(url, r => { let t = ''; r.setEncoding('utf8'); r.on('data', d => t += d); r.on('end', () => ok(t)); }).on('error', no));

class Preview {
  constructor(context) {
    this.context = context; const out = vscode.window.createOutputChannel('Onyx previews'); this.now = f => { const k = f.toLowerCase(), d = vscode.workspace.textDocuments.find(d => d.isDirty && d.uri.scheme === 'file' && path.resolve(d.uri.fsPath).toLowerCase() === k); return d ? d.getText() : undefined; };
    this.live = new Live(this.now); this.runner = new Runner(context, out); this.views = new Set(); this.apps = {}; const text = { resolveCustomTextEditor: (d, p) => new View(this, d, p) };
    context.subscriptions.push(out, this.live, this.runner, vscode.window.registerCustomEditorProvider(VIEW, text, { supportsMultipleEditorsPerDocument: true, webviewOptions: { retainContextWhenHidden: false } }),
      vscode.window.registerCustomEditorProvider('onyx.font', { openCustomDocument: uri => ({ uri, dispose() { } }), resolveCustomEditor: (d, p) => this.font(d, p) }),
      vscode.workspace.onDidChangeTextDocument(e => { if (e.contentChanges.length && e.document.uri.scheme === 'file') this.live.changed(path.resolve(e.document.uri.fsPath)); }), vscode.workspace.onDidSaveTextDocument(d => { if (d.uri.scheme === 'file') this.live.changed(path.resolve(d.uri.fsPath)); }),
      ...Object.entries({ 'onyx.view.code': () => this.turn('default'), 'onyx.view.preview': () => this.turn(), 'onyx.view.toggle': () => this.turn(this.shown() ? 'default' : undefined), 'onyx.view.beside': u => this.beside(u), 'onyx.browser': u => this.browse(typeof u === 'string' ? u : undefined) }).map(([n, f]) => vscode.commands.registerCommand(n, f)), vscode.window.onDidChangeActiveTextEditor(e => e && this.look(e.document)));
    vscode.commands.executeCommand('setContext', 'onyx.exts', Object.keys(OWN).map(x => '.' + x)); const e = vscode.window.activeTextEditor; if (e) this.look(e.document);
  }
  top(uri) { const w = vscode.workspace.getWorkspaceFolder(uri); return w && w.uri.scheme === 'file' ? w.uri.fsPath : null; }
  // files of an app get the switch too
  look(d) { if (d.uri.scheme !== 'file' || !APP.test(ending(d.uri.fsPath)) || d.uri.fsPath in this.apps) return; const a = appOf(d.uri.fsPath, this.top(d.uri)); this.apps[d.uri.fsPath] = !!a; if (a) vscode.commands.executeCommand('setContext', 'onyx.apps', Object.fromEntries(Object.entries(this.apps).filter(([, v]) => v))); }
  tab() { const t = vscode.window.tabGroups.activeTabGroup.activeTab; return t && t.input && t.input.uri ? t.input : null; }
  shown() { const t = this.tab(); return !!t && (t.viewType === VIEW || t.viewType === WORDS); }
  turn(to) { const t = this.tab(); if (!t) return; return vscode.commands.executeCommand('reopenActiveEditorWith', to || (OWN[ending(t.uri.path)] === 'words' ? WORDS : VIEW)); }
  beside(uri) { const t = uri instanceof vscode.Uri ? uri : (this.tab() || {}).uri; if (t) return vscode.commands.executeCommand('vscode.openWith', t, OWN[ending(t.path)] === 'words' ? WORDS : VIEW, { viewColumn: vscode.ViewColumn.Beside, preserveFocus: true }); }
  async browse(url, viewColumn = vscode.ViewColumn.Active) { if (url && vscode.window.openBrowserTab) return vscode.window.openBrowserTab(url, { viewColumn }); return vscode.commands.executeCommand('workbench.action.browser.open', url); }
  furnish(p, kind, more = '') {
    const media = vscode.Uri.joinPath(this.context.extensionUri, 'media'), w = p.webview, from = f => w.asWebviewUri(vscode.Uri.joinPath(media, f)); w.options = { enableScripts: true, localResourceRoots: [media, ...(this.roots || [])] };
    w.html = `<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src ${w.cspSource} blob: data:; font-src ${w.cspSource} blob:; connect-src ${w.cspSource}; style-src ${w.cspSource} 'unsafe-inline'; script-src ${w.cspSource}; frame-src http://*.localhost:* http://localhost:* http://127.0.0.1:* https://localhost:*"><link rel="stylesheet" href="${from('preview.css')}"><title>Preview</title></head><body data-kind="${kind}"${more}><div id="strip"></div><div id="stage"></div><script src="${from('preview.js')}"></script></body></html>`;
  }
  font(d, p) { const dir = vscode.Uri.file(path.dirname(d.uri.fsPath)); this.roots = [dir]; this.furnish(p, 'font', ` data-src="${String(p.webview.asWebviewUri(d.uri)).replace(/"/g, '&quot;')}" data-name="${path.basename(d.uri.fsPath).replace(/[&"<>]/g, '')}"`); this.roots = []; }
}

class View {
  constructor(home, doc, panel) {
    Object.assign(this, { home, doc, panel }); this.kind = OWN[ending(doc.uri.path)] || 'app'; home.views.add(this); const l = []; home.furnish(panel, this.kind); let soon = null; const w = panel.webview;
    l.push(w.onDidReceiveMessage(m => { const f = m && Object.prototype.hasOwnProperty.call(this.does, m.do) && this.does[m.do]; if (f) Promise.resolve(f(m)).catch(e => vscode.window.showErrorMessage('That didn’t work: ' + (e.message || e))); }));
    if (this.kind === 'picture' || this.kind === 'table') l.push(vscode.workspace.onDidChangeTextDocument(e => { if (e.document !== doc) return; clearTimeout(soon); soon = setTimeout(() => this.text(), this.kind === 'table' ? 250 : 60); })); panel.onDidDispose(() => { clearTimeout(soon); l.forEach(x => x.dispose()); home.views.delete(this); if (this.run) this.run.leave(); });
    this.does = { ready: () => this.fill(), phone: m => this.url && home.phones && home.phones.page(this.url, m.to === 'iphone' ? 'iphone' : 'android'), browser: () => this.url && home.browse(this.url, panel.viewColumn), beside: () => vscode.window.showTextDocument(doc, { viewColumn: panel.viewColumn === vscode.ViewColumn.One ? vscode.ViewColumn.Beside : vscode.ViewColumn.One }), again: () => { if (this.run) this.run.leave(); this.run = null; return this.fill(); }, output: () => vscode.commands.executeCommand('workbench.action.output.show.Onyx previews').then(undefined, () => { }), picked: m => this.picked(m), place: m => this.place(m), install: () => this.install(), outside: m => /^https?:\/\//.test(m.url || '') && vscode.env.openExternal(vscode.Uri.parse(m.url)) };
  }
  tell(m) { return this.panel.webview.postMessage(m); }
  text() { return this.tell({ is: this.kind, text: this.doc.getText(), name: path.basename(this.doc.uri.path) }); }
  async fill() {
    if (this.kind === 'picture' || this.kind === 'table') return this.text(); if (this.doc.uri.scheme !== 'file') return this.tell({ is: 'trouble', text: 'Save the file first, then it can be shown.' }); const f = path.resolve(this.doc.uri.fsPath), top = this.home.top(this.doc.uri);
    try {
      if (this.kind === 'page') { this.dir = top || path.dirname(f); this.url = await this.home.live.file(f, this.dir); return this.tell({ is: 'page', url: this.url }); } const app = this.app = appOf(f, top); if (!app) return this.tell({ is: 'trouble', text: 'There is no page here that uses this file: no index.html, and no app with a dev script.' });
      if (app.page) { this.dir = app.dir; this.url = await this.home.live.file(app.page, app.dir); return this.tell({ is: 'page', url: this.url }); } if (!vscode.workspace.isTrusted) return this.tell({ is: 'trouble', text: 'This folder isn’t trusted, so its programs aren’t started.' });
      this.tell({ is: 'wait', text: `Starting ${app.name}` }); this.dir = app.dir; this.run = this.home.runner.use(app, t => this.tell({ is: 'wait', text: `Starting ${app.name}`, more: t })); const url = await this.run.url; this.url = url.startsWith('http:') ? await this.home.live.front(url) : url; this.server = url; return this.tell({ is: 'page', url: this.url, served: true });
    } catch (e) { return this.tell({ is: 'trouble', text: e.message || String(e), install: !!e.missing }); }
  }
  install() { const t = vscode.window.createTerminal({ name: `Packages for ${this.app.name}`, cwd: this.app.dir }); t.show(); t.sendText('npm install'); }

  /* ---- pointed at a piece of the page: its code comes up, marked ---- */
  async show(file, range) { const d = await vscode.workspace.openTextDocument(vscode.Uri.file(file)); const v = vscode.window.visibleTextEditors.find(e => e.document === d), on = v ? v.viewColumn : this.panel.viewColumn === vscode.ViewColumn.One ? vscode.ViewColumn.Beside : vscode.ViewColumn.One; const e = await vscode.window.showTextDocument(d, { viewColumn: on }); const r = typeof range === 'function' ? await range(d) : range; e.selection = new vscode.Selection(r.start, r.end); e.revealRange(r, vscode.TextEditorRevealType.InCenterIfOutsideViewport); }
  async picked(m) {
    if (Number.isInteger(m.at)) { const f = this.app && this.app.page ? this.app.page : this.doc.uri.fsPath; return this.show(f, d => { const p = pieces(d.getText()).find(p => p.start === m.at); if (!p) throw new Error('that piece isn’t in the file any more.'); return new vscode.Range(d.positionAt(p.start), d.positionAt(p.end)); }); }
    for (const p of (Array.isArray(m.made) ? m.made : []).slice(0, 12)) { const w = await this.whence(p).catch(() => null); if (w) return this.show(w.file, w.range); } return vscode.window.showInformationMessage('This piece doesn’t say where it was made. Pick one next to it.');
  }
  async whence({ file, url, line, column }) {
    const ok = f => { const r = path.relative(this.dir, f); return !r.startsWith('..') && !path.isAbsolute(r) && !/(^|[\\/])node_modules[\\/]/.test(r) && real(f); }; let at = null, f = file ? path.resolve(this.dir, file) : null;
    if (!f) { const u = new URL(url), n = decodeURIComponent(u.pathname); f = n.startsWith('/@fs/') ? path.resolve(n.slice(5)) : path.join(this.dir, n); if (!ok(f)) return null; at = original(await take(new URL(u.pathname + u.search, this.server)), line, column); if (!at) return { file: f, range: new vscode.Range(0, 0, 0, 0) }; } else if (!ok(f)) return null; else at = { line: line - 1, column: null };
    return { file: f, range: async d => { const l = d.lineAt(Math.min(at.line, d.lineCount - 1)), c = at.column === null ? l.firstNonWhitespaceCharacterIndex : at.column, p = new vscode.Position(l.lineNumber, c); const s = await vscode.commands.executeCommand('vscode.executeSelectionRangeProvider', d.uri, [new vscode.Position(l.lineNumber, c + 1)]).then(x => x, () => null); let best = null; for (let r = s && s[0]; r; r = r.parent) if (r.range.start.isEqual(p)) best = r.range; return best || new vscode.Range(p, l.range.end); } };
  }
  // a message from the page, with the place it came from
  async place({ url, line, column }) { if (!url || !this.dir) return; const u = new URL(url); if (this.server) { const w = await this.whence({ url, line, column: column || 1 }); if (w) return this.show(w.file, w.range); return; } const f = path.resolve(this.dir, '.' + decodeURIComponent(u.pathname)); if (real(f)) return this.show(f, d => d.lineAt(Math.max(0, Math.min(line, d.lineCount) - 1)).range); }
}
module.exports = { Preview, appOf, original };
