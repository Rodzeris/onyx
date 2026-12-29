const vscode = require('vscode'), fs = require('fs'), path = require('path'), os = require('os'), { execFile } = require('child_process');
const { Layers, open, notes, nameOf, CLAUDE } = require('./layers'); const { Copies } = require('./copies'); const { Edits } = require('./edit'); const { Trail } = require('./trail'); const { Tab } = require('./tab'); const { Help } = require('./help'); const { Languages } = require('./languages'); const { Bar } = require('./bar'); const { Preview } = require('./preview'); const { Show } = require('./show'); const { Phones } = require('./phone'); const { Windows } = require('./window'); const { Updates, onTrial } = require('./update');
const set = k => vscode.workspace.getConfiguration('onyx').get(k);

exports.activate = context => {
  const store = context.globalStorageUri.fsPath, layers = new Layers(store); const at = vscode.workspace.workspaceFolders && vscode.workspace.workspaceFolders[0]; const folder = at && at.uri.scheme === 'file' ? at.uri.fsPath : null;
  const copies = folder && set('safetyCopies') ? new Copies(store, folder, nameOf(folder).toLowerCase()) : null; let page = null, watch = null, was = '', later = null;
  const mine = () => open().filter(s => !folder || path.resolve(s.folder || '').toLowerCase() === path.resolve(folder).toLowerCase());
  const keep = () => copies ? copies.check().catch(e => { console.error('onyx copies', e.said || e); return null; }) : Promise.resolve(null);

  const trail = copies ? new Trail({ copies, folder, layers, isOpen: open, context }) : null, edits = new Edits(context, { model: () => set('editModel') }), tab = new Tab(context, { isBusy: () => edits.busy || !!edits.of() }), languages = new Languages(context); new Help(context, { edits }); new Bar(context, edits); const preview = new Preview(context), show = new Show(context), phones = new Phones(context, show), windows = new Windows(context, show); preview.phones = phones;
  const updates = process.env.ONYX_TRIAL ? onTrial() : new Updates(context, { working: () => open().some(s => s.state === 'works') });
  const kept = () => keep().then(c => { if (trail) trail.look(); return c; });

  /* ---- the light at the bottom: is Claude at work, or is it your turn ---- */
  const light = vscode.window.createStatusBarItem('onyx.light', vscode.StatusBarAlignment.Left, 1000); light.name = 'Claude'; light.command = 'onyx.home'; context.subscriptions.push(light);
  function shine(all) {
    const asks = all.filter(s => s.state === 'asks'), works = all.filter(s => s.state === 'works'); const name = l => l.length === 1 ? l[0].name || 'one chat' : `${l.length} chats`;
    light.text = asks.length ? `$(bell-dot) Claude needs you: ${name(asks)}` : works.length ? `$(circle-filled) Claude is working: ${name(works)}` : '$(circle-outline) Home';
    light.color = asks.length ? '#E8B65A' : works.length ? '#5EA8FF' : undefined; light.tooltip = asks.length ? 'Claude is waiting for your answer. Click for Home.' : 'Open Home'; light.show();
  }
  function look() {
    const all = mine(), now = JSON.stringify(all.map(s => [s.id, s.state, s.name])); if (now === was) return; was = now; shine(all); kept().then(() => tell());
  }
  const soon = () => { clearTimeout(later); later = setTimeout(look, 150); };
  try { watch = fs.watch(path.join(CLAUDE, 'sessions'), soon); watch.on('error', () => { }); context.subscriptions.push({ dispose: () => watch.close() }); } catch { }
  context.subscriptions.push({ dispose: () => clearTimeout(later) }); look(); if (!was || was === '[]') { shine([]); kept(); }
  // what is saved shows in the marks a moment later
  let calm = null; if (copies) context.subscriptions.push(vscode.workspace.onDidSaveTextDocument(() => { clearTimeout(calm); calm = setTimeout(kept, 1200); }), { dispose: () => clearTimeout(calm) });

  /* ---- a copy, shown beside the file ---- */
  const at_ = (file, hash) => vscode.Uri.from({ scheme: 'onyx-copy', path: '/' + file, query: hash || 'none' });
  context.subscriptions.push(vscode.workspace.registerTextDocumentContentProvider('onyx-copy', { provideTextDocumentContent: u => copies && /^[0-9a-f]{40}$/.test(u.query) ? copies.show(u.query, u.path.slice(1)).then(String, () => '') : '' }));

  /* ---- Home ---- */
  const pics = (() => { try { return JSON.parse(fs.readFileSync(path.join(__dirname, 'icons', 'onyx-icon-theme.json'), 'utf8')); } catch { return null; } })();
  const picOf = file => { if (!page || !pics) return null; const n = path.basename(file).toLowerCase(), d = n.split('.').slice(1), k = (pics.fileNames || {})[n] || d.map((_, i) => (pics.fileExtensions || {})[d.slice(i).join('.')]).find(Boolean) || pics.file; return pic(k); };
  const pic = k => { const p = pics && pics.iconDefinitions[k]; return p ? String(page.webview.asWebviewUri(vscode.Uri.joinPath(context.extensionUri, 'icons', p.iconPath))) : null; };
  let round = 0;
  async function tell() {
    if (!page || !page.visible) return; const my = ++round; const live = open(); const [chats, kept] = await Promise.all([layers.read(folder), folder ? notes(folder) : []]); if (my !== round || !page) return;
    const state = id => (live.find(s => s.id === id) || {}).state || null;
    page.webview.postMessage({ is: 'all', icon: pic(pics && pics.folder), project: folder ? path.basename(folder) : null, folder, copies: !folder ? null : copies ? copies.why : 'Safety copies are turned off in Settings.', notes: kept,
      chats: chats.map(c => ({ id: c.id, title: c.named || c.title || c.turns[0].words.slice(0, 60), project: c.cwd ? path.basename(c.cwd) : c.dir, folder: c.cwd || null, state: state(c.id), turns: c.turns })) });
  }
  const turnOf = async (chat, id) => { const all = await layers.read(folder), c = all.find(x => x.id === chat), t = c && c.turns.find(x => x.id === id); return t ? { t, going: c.turns[c.turns.length - 1] === t && open().some(s => s.id === chat && s.state !== 'rests') } : null; };
  async function sidesOf(m) { if (!copies || !folder) return null; const f = await turnOf(m.chat, m.turn); if (!f) return null; if (f.going) await keep(); return copies.sides(f.t.at, f.t.end, f.going, f.t.first); }

  // a chat that is open in another program must not be opened here as well without a word
  const parent = pid => new Promise(ok => execFile('powershell.exe', ['-NoProfile', '-NonInteractive', '-Command', `(Get-CimInstance Win32_Process -Filter 'ProcessId=${+pid}').ParentProcessId`], { windowsHide: true, timeout: 8000 }, (e, out) => ok(e ? 0 : +String(out).trim())));
  async function openChat(id) {
    if (!/^[0-9a-f-]{36}$/i.test(id)) return; const s = open().find(x => x.id === id);
    if (s && await parent(s.pid) !== process.pid) { const go = 'Open here too'; if (await vscode.window.showWarningMessage('This chat is already open in another window.', { modal: true, detail: 'It may be in Cursor. Working in the same chat from two places can mix up its history, so close it there first.' }, go) !== go) return; }
    await vscode.commands.executeCommand('claude-vscode.editor.open', id, undefined, vscode.ViewColumn.Beside);
  }
  const does = {
    ready: tell,
    chat: m => openChat(m.chat),
    start: m => vscode.commands.executeCommand('claude-vscode.editor.open', undefined, String(m.words || '').trim() || undefined, vscode.ViewColumn.Beside),
    project: m => m.folder && fs.existsSync(m.folder) ? vscode.commands.executeCommand('vscode.openFolder', vscode.Uri.file(m.folder)) : vscode.window.showInformationMessage('That folder isn’t there any more.'),
    file: () => vscode.commands.executeCommand('workbench.action.quickOpen'), search: () => vscode.commands.executeCommand('workbench.action.findInFiles'), terminal: () => vscode.commands.executeCommand('workbench.action.terminal.toggleTerminal'),
    folder: () => vscode.commands.executeCommand('workbench.action.files.openFolder'), languages: () => languages.open(), browser: () => preview.browse(), phone: () => phones.open(), window: () => windows.open(),
    note: async m => { const n = folder && (await notes(folder)).find(x => x.file === m.file); if (n) await vscode.window.showTextDocument(vscode.Uri.file(n.file), { preview: true, viewColumn: vscode.ViewColumn.Beside }); },
    files: async m => { const s = await sidesOf(m).catch(() => null); const files = s ? await copies.changes(s).catch(() => null) : null; page && page.webview.postMessage({ is: 'files', turn: m.turn, files: files && files.map(f => ({ ...f, icon: picOf(f.file) })) }); },
    compare: async m => { const s = await sidesOf(m); if (!s) return; const f = (await copies.changes(s)).find(x => x.file === m.file); if (f) await vscode.commands.executeCommand('vscode.diff', at_(f.file, f.kind === 'new' ? null : s.before), at_(f.file, f.kind === 'gone' ? null : s.after), `${path.basename(f.file)}: before and after`, { preview: true }); },
    back: async m => {
      const s = await sidesOf(m); if (!s) return; return bringBack(s, m.file);
    }
  };
  async function bringBack(s, file) {
      const f = (await copies.changes(s)).find(x => x.file === file); if (!f || f.kind === 'new') return; const to = path.join(folder, f.file), yes = 'Bring it back';
      if (await vscode.window.showWarningMessage(`Bring back ${f.file} as it was before this work?`, { modal: true, detail: 'Everything changed in this file since then is replaced. The file as it is now is kept as a safety copy first.' }, yes) !== yes) return;
      if (vscode.workspace.textDocuments.some(d => d.isDirty && d.uri.scheme === 'file' && path.resolve(d.uri.fsPath).toLowerCase() === path.resolve(to).toLowerCase())) return vscode.window.showWarningMessage(`${f.file} has unsaved changes. Save or undo them first.`);
      if (!await keep()) return vscode.window.showErrorMessage('The file was left as it is, because a safety copy of it couldn’t be made.');
      await fs.promises.mkdir(path.dirname(to), { recursive: true }); await fs.promises.writeFile(to, await copies.show(s.before, f.file)); await keep(); vscode.window.showInformationMessage(`${f.file} is back as it was.`); if (trail) trail.look(); tell();
  }
  const media = vscode.Uri.joinPath(context.extensionUri, 'media'), may = { enableScripts: true, localResourceRoots: [media, vscode.Uri.joinPath(context.extensionUri, 'icons')] };
  function home() { if (page) page.reveal(); else furnish(vscode.window.createWebviewPanel('onyx.home', 'Home', vscode.ViewColumn.One, may)); }
  function furnish(p) {
    page = p; page.webview.options = may; page.iconPath = vscode.Uri.joinPath(media, 'home.svg'); const w = page.webview, from = f => w.asWebviewUri(vscode.Uri.joinPath(media, f));
    w.html = `<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src ${w.cspSource}; style-src ${w.cspSource}; script-src ${w.cspSource}"><meta name="viewport" content="width=device-width"><link rel="stylesheet" href="${from('page.css')}"><title>Home</title></head><body><main id="home"></main><script src="${from('page.js')}"></script></body></html>`;
    w.onDidReceiveMessage(m => { const f = Object.prototype.hasOwnProperty.call(does, m && m.do) && does[m.do]; if (f) Promise.resolve(f(m)).catch(e => vscode.window.showErrorMessage('That didn’t work: ' + (e.said || e.message || e))); });
    page.onDidChangeViewState(() => tell()); page.onDidDispose(() => { if (page === p) page = null; });
  }
  context.subscriptions.push(vscode.commands.registerCommand('onyx.home', home), vscode.commands.registerCommand('onyx.keep', async () => { const c = await keep(); vscode.window.showInformationMessage(c ? 'A safety copy is kept.' : (copies && copies.why) || 'Open a project first.'); }));
  const now = () => { const l = copies && copies.checks; return trail && trail.before && l && l.length ? { before: trail.before, after: l[l.length - 1].hash } : null; };
  context.subscriptions.push(vscode.commands.registerCommand('onyx.trail.open', r => trail ? trail.openOne(r) : vscode.window.showInformationMessage('Open a project first.')), vscode.commands.registerCommand('onyx.trail.back', async r => { const x = trail && trail.find(r); if (!x || !x.f) return; await keep(); const s = now(); if (s) await bringBack(s, x.n); }),
    vscode.commands.registerCommand('onyx.trail.all', () => { const s = now(); if (s && trail.files.length) return vscode.commands.executeCommand('vscode.changes', trail.group.label, trail.files.map(f => { const u = vscode.Uri.file(path.join(folder, f.file)); return [u, f.kind === 'new' ? undefined : trail.at(f.file, s.before), f.kind === 'gone' ? undefined : u]; })); }), vscode.commands.registerCommand('onyx.trail.file', r => { const x = trail && trail.find(r); if (x) return vscode.window.showTextDocument(x.u, { preview: true }); }));
  // after a restart Home comes back where it was; with nothing in the main place, it is what greets you
  context.subscriptions.push(vscode.window.registerWebviewPanelSerializer('onyx.home', { deserializeWebviewPanel: async p => { if (page) p.dispose(); else furnish(p); } }), vscode.window.registerWebviewPanelSerializer('onyx.languages', { deserializeWebviewPanel: async p => { if (languages.page) p.dispose(); else languages.furnish(p); } }));
  if (set('homeOnStart') && !vscode.window.tabGroups.all[0].tabs.length) home();
  return { does, copies, layers, home, edits, trail, tab, languages, preview, show, phones, windows, updates };
};
exports.deactivate = () => { };
