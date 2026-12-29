// Windows apps in a tab: one that is open already, or the one you are writing. The window stays the app's own, it only lives here for a while.
const vscode = require('vscode'), fs = require('fs'), path = require('path'), os = require('os'), { spawn, execFile } = require('child_process'); const { Link, Next, list } = require('./window/link'); const { projects } = require('./window/projects'); const { beside } = require('./show');
const EDITOR = () => +process.env.VSCODE_PID || process.ppid, ago = t => { const m = Math.round((Date.now() - t) / 6e4); return m < 1 ? 'just now' : m < 60 ? `${m} min ago` : m < 1440 ? `${Math.round(m / 60)} h ago` : new Date(t).toLocaleDateString('en-GB', { day: 'numeric', month: 'short', year: 'numeric' }); };
const inside = (f, d) => !!f && !!d && f.toLowerCase().startsWith(d.toLowerCase().replace(/\\?$/, '\\'));

class Windows {
  constructor(context, show) {
    this.context = context; this.show = show; this.tabs = new Set(); this.out = vscode.window.createOutputChannel('Onyx windows');
    context.subscriptions.push(this.out, { dispose: () => { for (const t of this.tabs) t.let(); } }, vscode.commands.registerCommand('onyx.window', () => this.open()), vscode.commands.registerCommand('onyx.window.run', () => { const t = [...this.tabs].find(t => t.work) || this.open(); return t.run(true); }), vscode.window.registerWebviewPanelSerializer('onyx.window', { deserializeWebviewPanel: async p => { new Tab(this, p); } }));
  }
  open() { const free = [...this.tabs].find(t => !t.link && !t.waits); if (free) { free.panel.reveal(); return free; } const at = [...this.tabs][0], p = vscode.window.createWebviewPanel('onyx.window', 'Windows app', { viewColumn: at ? at.panel.viewColumn : vscode.ViewColumn.Beside }, {}); return new Tab(this, p); }
  get folders() { return (vscode.workspace.workspaceFolders || []).filter(f => f.uri.scheme === 'file').map(f => f.uri.fsPath); }
}

class Tab {
  constructor(home, panel) {
    Object.assign(this, { home, panel, fill: true, state: 'in' }); home.tabs.add(this); const l = [], media = vscode.Uri.joinPath(home.context.extensionUri, 'media'), w = panel.webview, from = f => w.asWebviewUri(vscode.Uri.joinPath(media, f)); w.options = { enableScripts: true, localResourceRoots: [media] }; panel.iconPath = vscode.Uri.joinPath(media, 'window.svg');
    w.html = `<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src ${w.cspSource} blob: data:; style-src ${w.cspSource} 'unsafe-inline'; script-src ${w.cspSource}"><link rel="stylesheet" href="${from('preview.css')}"><title>Windows app</title></head><body><div id="strip"></div><div id="stage"></div><script src="${from('window.js')}"></script></body></html>`;
    l.push(w.onDidReceiveMessage(m => { const f = m && Object.prototype.hasOwnProperty.call(this.does, m.do) && this.does[m.do]; if (f) Promise.resolve().then(() => f(m)).catch(e => this.wrong(e)); }), panel.onDidChangeViewState(() => { if (panel.visible === this.seen) return; this.seen = panel.visible; if (!panel.visible) this.say('hide'); }),
      // writing in the editor while the hand rests on the app: what the editor opens must not lie under it
      vscode.workspace.onDidChangeTextDocument(e => { if (this.state === 'front' && e.contentChanges.length && vscode.window.activeTextEditor && e.document === vscode.window.activeTextEditor.document) this.say('calm'); })); this.seen = true;
    panel.onDidDispose(() => { this.gone = true; this.waits = null; this.let(); l.forEach(x => x.dispose()); home.tabs.delete(this); }); const int = n => Math.round(Number(n)) || 0;
    this.does = {
      ready: () => this.link ? this.live() : this.waits ? this.wait() : this.list(), list: () => { this.waits = null; if (this.work && this.work.next) this.work.next.stop(); this.let(); return this.list(); }, take: m => { this.work = null; return this.take(m); }, run: () => this.run(), again: () => this.run(true), choose: () => this.choose(), claude: () => this.claude(), more: () => this.more(),
      room: m => this.say(`room ${int(m.w)} ${int(m.h)} ${this.fill ? 1 : 0}`, this.room = m), over: m => this.say(`over ${int(m.x)} ${int(m.y)} ${int(m.k)} ${int(m.button)} ${int(m.px)} ${int(m.py)}`), drawn: () => this.say('drawn'), out: () => { this.let(true); return this.list(); }, back: () => this.say('take'), ask: () => this.askCrash(), line: () => this.goLine()
    };
  }
  tell(m) { if (!this.gone) return this.panel.webview.postMessage(m); } say(line) { if (this.link) this.link.say(line); }
  wrong(e) { if (this.gone) return; vscode.window.showErrorMessage(e.message || String(e)); if (!this.link && !this.waits) return this.list(); }
  // the window goes back where it was
  let(front) { const l = this.link; this.link = null; if (l) l.close(front); }

  /* ---- the list ---- */
  async list(trouble) { this.panel.title = 'Windows app'; const mine = this.home.folders, all = await list(EDITOR()).catch(e => { trouble = trouble || e.message; return []; }), taken = new Set([...this.home.tabs].map(t => t.link && t.link.window)); const l = all.filter(w => !taken.has(w.window)).map(w => ({ window: w.window, title: w.title, icon: w.icon, high: w.high, small: w.small, own: mine.some(d => inside(w.file, d)), file: w.file, name: path.basename(w.file).replace(/\.exe$/i, '') })); l.sort((a, b) => b.own - a.own); const last = this.home.context.workspaceState.get('onyx.window.run'); return this.tell({ is: 'list', trouble, windows: l, folder: mine.length > 0, last: last && last.label }); }
  take(m, young) {
    this.let(); this.crash = null; this.state = 'in'; this.about = { title: m.title, file: m.file, name: m.name }; const link = this.link = new Link(m.window, EDITOR(), {
      squares: data => this.link === link && this.tell({ is: 'squares', data }), word: w => this.link === link && this.word(w), over: (why, end) => { if (this.link !== link) return; this.link = null; if (!this.gone) return this.ended(why, end); }
    }, young); this.waits = null; return this.live();
  }
  live() { this.panel.title = this.about.title || this.about.name; this.tell({ is: 'screen', title: this.about.title, name: this.about.name, work: !!this.work, state: this.state }); if (this.room) this.say(`room ${Math.round(this.room.w)} ${Math.round(this.room.h)} ${this.fill ? 1 : 0}`); this.say('show'); }
  word(w) {
    if (w.is === 'before') { this.about.pid = w.pid; this.about.dpi = w.dpi; return; } if (w.is === 'title') { if (w.text) { this.about.title = this.panel.title = w.text; this.tell({ is: 'title', text: w.text }); } return; }
    if (w.is === 'state') { this.state = w.state; return this.tell(w); } if (w.is === 'wanted') return this.panel.reveal(undefined, true); if (w.is === 'hung') return this.tell(w); if (w.is === 'wrong') { this.let(); return this.list(w.text); }
  }

  /* ---- the app you are writing ---- */
  async run(last) {
    if (!vscode.workspace.isTrusted) return vscode.window.showInformationMessage('This folder isn’t trusted yet, so nothing in it is started.'); const memory = this.home.context.workspaceState; let c = last && (this.work && this.work.what || memory.get('onyx.window.run')); if (c && !fs.existsSync(c.exe || c.dir)) c = null;
    if (!c) { const p = projects().then(({ run, made }) => { const l = [...run]; if (made.length) l.push({ label: 'Already built', kind: vscode.QuickPickItemKind.Separator }, ...made.map(m => ({ ...m, description: ago(m.when) }))); l.push({ label: '', kind: vscode.QuickPickItemKind.Separator }, { label: 'Choose a program…', other: true }); return l; }); c = await vscode.window.showQuickPick(p, { title: 'Your app in this tab', placeHolder: 'Build and start it, or take one that is already built' }); if (!c) return; if (c.other) return this.choose(); }
    c = { label: c.label, name: c.name, dir: c.dir, cmd: c.cmd, args: c.args, exe: c.exe, follow: c.follow }; await memory.update('onyx.window.run', c); return this.start(c);
  }
  async choose() { const f = await vscode.window.showOpenDialog({ filters: { Programs: ['exe'] }, openLabel: 'Start it here' }); if (!f) return; const exe = f[0].fsPath, c = { label: path.basename(exe), name: path.basename(exe, '.exe'), dir: path.dirname(exe), exe }; await this.home.context.workspaceState.update('onyx.window.run', c); return this.start(c); }
  // the one from before is closed first, the way its own × does it
  async start(c) {
    const old = this.work; if (this.link && old) { this.closing = true; const l = this.link; l.say('close'); for (let i = 0; i < 40 && this.link === l; i++) await new Promise(r => setTimeout(r, 100)); this.closing = false; if (this.link === l) return vscode.window.showInformationMessage('The app is still open. It may be asking something.'); } if (old && old.stop) old.stop(); this.let();
    if (old && old.next) old.next.stop(); const work = this.work = { what: c, pid: 0, on: true, next: new Next(EDITOR(), c.exe ? '' : c.dir) }, started = n => { work.pid = n; if (work.next) work.next.pid(n); }; this.crash = null; this.about = { title: c.name, name: c.name }; this.panel.title = c.name; this.waits = c.cmd ? `Starting ${c.name}` : `Opening ${c.name}`; this.wait(); await work.next.ready;
    if (c.exe) { const o = this.home.out, p = spawn(c.exe, [], { cwd: c.dir, stdio: ['ignore', 'pipe', 'pipe'] }); started(p.pid); const hear = d => o.append(String(d)); p.stdout.on('data', hear); p.stderr.on('data', hear); p.on('error', e => { work.why = e.message; this.finish(work); }); p.on('exit', n => { work.code = n; this.finish(work); }); work.words = () => o.show(true); }
    else {
      const e = new vscode.ShellExecution(process.platform === 'win32' && /^(npm|npx|flutter)$/.test(c.cmd) ? c.cmd + '.cmd' : c.cmd, c.args, { cwd: c.dir, env: c.follow ? { DOTNET_WATCH_RESTART_ON_RUDE_EDIT: '1' } : undefined }); if (c.cmd === 'flutter') e.command = 'flutter.bat'; const task = new vscode.Task({ type: 'onyx-window' }, vscode.TaskScope.Workspace, c.name, 'Onyx', e, []); task.presentationOptions = { reveal: vscode.TaskRevealKind.Silent, panel: vscode.TaskPanelKind.Dedicated, focus: false, clear: true };
      const l = [vscode.tasks.onDidStartTaskProcess(x => { if (x.execution === work.task) started(x.processId); }), vscode.tasks.onDidEndTask(x => { if (x.execution !== work.task) return; l.forEach(d => d.dispose()); this.finish(work); }), vscode.tasks.onDidEndTaskProcess(x => { if (x.execution === work.task) work.code = x.exitCode; })]; work.task = await vscode.tasks.executeTask(task); work.stop = () => { if (work.on) work.task.terminate(); }; work.words = () => { const t = vscode.window.terminals.find(t => t.name.includes(c.name)); if (t) t.show(true); };
      if (c.follow) this.follow(work);
    }
    return this.seek(work);
  }
  // dotnet watch brings changed code into the running app, but passes over changed layouts: for those it is told to start the app anew
  follow(work) {
    const c = work.what, w = work.files = vscode.workspace.createFileSystemWatcher(new vscode.RelativePattern(vscode.Uri.file(c.dir), '**/*.{xaml,resx,axaml}')); let soon = null; const hit = u => { if (/[\\/](obj|bin)[\\/]/.test(u.fsPath)) return; clearTimeout(soon); soon = setTimeout(() => { const t = vscode.window.terminals.find(t => t.name.includes(c.name) && t.exitStatus === undefined && t.creationOptions.name !== 'powershell'); if (t && work.on) t.sendText('\u0012', false); }, 500); }; w.onDidChange(hit); w.onDidCreate(hit);
  }
  // its window: made since then, by what was started, or by a program out of its folder
  async seek(work, all) {
    const next = work.next && !all ? work.next : new Next(EDITOR(), work.what.exe ? '' : work.what.dir, all); work.next = next; next.pid(work.pid); const m = await next.found; if (work.next === next) work.next = null; if (this.work !== work || !this.waits || this.gone) return; if (m) return this.take({ window: m.window, title: m.title, file: m.file, name: path.basename(m.file).replace(/\.exe$/i, '') }, true);
    this.waits = null; if (work.words) work.words(); return this.tell({ is: 'ended', text: work.why || (work.code ? `It stopped with code ${work.code} before it had a window.` : 'It ended without opening a window.'), more: work.why ? '' : work.what.cmd ? 'What it said is in the terminal.' : 'What it said is in the Output panel.', again: true });
  }
  // it ended: a last look, some hand their window to a program that was there already
  finish(work) { work.on = false; if (work.next) setTimeout(() => { if (work.next) work.next.stop(); }, 1500); if (work.files) work.files.dispose(); work.files = null; }
  wait() { return this.tell({ is: 'wait', text: this.waits, more: this.work && this.work.what.cmd ? `${this.work.what.cmd} ${this.work.what.args.map(a => path.isAbsolute(a) ? path.basename(a) : a).join(' ')}` : '' }); }

  /* ---- the end of it ---- */
  async ended(why, end) {
    const w = this.work, code = end && end.code, name = this.about.name; this.state = 'in'; if (this.closing) return; if (why) return this.tell({ is: 'ended', text: 'The picture stopped.', more: 'The window is back where it was.', again: !!w }); const bad = code !== undefined && code !== 0;
    if (w && w.on && w.what.cmd && (w.what.follow || w.what.args.includes('dev'))) { this.waits = `Waiting for the next window of ${w.what.name}`; this.wait(); this.seek(w, true); return bad ? this.reason(name, code) : undefined; }
    this.tell({ is: 'ended', text: bad ? `${name} stopped with code ${code > 0x7fffffff ? '0x' + code.toString(16).toUpperCase() : code}.` : `${name} was closed.`, again: !!w }); if (bad) return this.reason(name, code);
  }
  // Windows writes down why a program fell over
  async reason(name, code) {
    const exe = path.basename(this.about.file || name); let t = ''; for (let i = 0; i < 4 && !t; i++) { await new Promise(r => setTimeout(r, i ? 1200 : 500)); t = await new Promise(ok => execFile('wevtutil.exe', ['qe', 'Application', '/c:6', '/rd:true', '/f:xml', '/uni:true', '/q:*[System[Provider[@Name=".NET Runtime" or @Name="Application Error"] and TimeCreated[timediff(@SystemTime) <= 60000]]]'], { windowsHide: true, encoding: 'buffer', timeout: 8000 }, (e, o) => { const x = o ? o.toString('utf16le') : ''; const hit = x.split('</Event>').filter(e => e.includes(exe)).sort((a, b) => /\.NET Runtime/.test(b) - /\.NET Runtime/.test(a))[0]; ok(hit ? [...hit.matchAll(/<Data[^>]*>([\s\S]*?)<\/Data>/g)].map(m => m[1]).join('\n').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&quot;/g, '"').replace(/&apos;/g, '\'').replace(/&amp;/g, '&').replace(/\r/g, '').trim() : ''); })); }
    if (!t && (code < 0x80000000 || code === 0xffffffff)) return; // ended by somebody, not fallen over
    this.crash = { name, code, text: t.slice(0, 6000) }; const line = (t.split('\n').find(l => /Exception:|Exception Info|Message:/.test(l)) || '').replace(/^.*?(Exception Info|Message):\s*/, '').replace(/^([\w$]+\.)+(?=[\w$]+Exception)/, '').trim().slice(0, 240); if (this.gone || this.link) { const c = 'Ask Claude'; if (await vscode.window.showWarningMessage(`${name} crashed.${line ? ' ' + line : ''}`, c) === c) await this.askCrash(); return; } return this.tell({ is: 'ended', text: `${name} crashed.`, more: (line || `Code 0x${code.toString(16).toUpperCase()}`) + (this.waits ? '\nIt starts again when you save a change.' : ''), again: !!this.work, ask: true, line: !!(this.crash.at = this.place(t)) });
  }
  // the first line of our own in what .NET says
  place(t) { for (const m of t.matchAll(/ in ([a-z]:\\[^\n]*?):line (\d+)/gi)) if (this.home.folders.some(d => inside(m[1], d)) && fs.existsSync(m[1])) return { file: m[1], line: +m[2] - 1 }; return null; }
  goLine() { const p = this.crash && this.crash.at; if (p) return vscode.window.showTextDocument(vscode.Uri.file(p.file), { viewColumn: this.panel.viewColumn === vscode.ViewColumn.One ? vscode.ViewColumn.Beside : vscode.ViewColumn.One, selection: new vscode.Range(p.line, 0, p.line, 0) }); }
  askCrash() { const c = this.crash; if (c) return vscode.commands.executeCommand('claude-vscode.editor.open', undefined, `My Windows app ${c.name} crashed with code 0x${c.code.toString(16).toUpperCase()}.${c.text ? '\nWindows wrote down:\n' + c.text : ''}\n\nFind the cause in this project.\n`, beside()); }

  /* ---- more ---- */
  async claude() { if (!this.link) return; const png = await this.link.picture(), w = png.readUInt32BE(16), h = png.readUInt32BE(20); return this.home.show.give(png, `This is the window “${String(this.about.title).slice(0, 120)}” of the Windows app ${this.about.name} as it looks now, ${w} × ${h} pixels at ${Math.round((this.about.dpi || 96) / .96)} %.`); }
  async more() {
    const l = this.link; if (!l) return; const others = (await list(EDITOR())).filter(w => w.pid === this.about.pid && w.window !== l.window); const items = [{ label: this.fill ? 'Keep its own size' : 'Fill the tab', on: () => { this.fill = !this.fill; if (this.room) this.does.room(this.room); } }, { label: 'As large as the screen', on: () => this.say('large') }, ...(this.work && this.work.words ? [{ label: 'What the app says', description: this.work.what.cmd ? 'in the terminal' : 'in the Output panel', on: () => this.work.words() }] : []), { label: 'Save a picture…', on: () => this.save() }, { label: 'Close the app', on: () => this.say('close') }];
    if (others.length) items.push({ label: 'Its other windows', kind: vscode.QuickPickItemKind.Separator }, ...others.map(w => ({ label: w.title, on: () => this.take({ window: w.window, title: w.title, file: w.file, name: this.about.name }) }))); const c = await vscode.window.showQuickPick(items, { title: this.about.title }); if (c) await c.on();
  }
  async save() { const png = await this.link.picture(), to = await vscode.window.showSaveDialog({ defaultUri: vscode.Uri.file(path.join(os.homedir(), 'Pictures', `${this.about.name}.png`)), filters: { Picture: ['png'] } }); if (to) await fs.promises.writeFile(to.fsPath, png); }
}
module.exports = { Windows };
