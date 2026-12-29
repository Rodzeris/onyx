// Onyx Code brings itself up to date: a new VSCodium is fetched, gets our name and look, is tried out of sight, and takes over when the editor is closed next.
// The version before stays until the update after, so there is always a way back. What is where: update/get.js, update/trial.js, and update/update.cpp for the change itself.
const vscode = require('vscode'), fs = require('fs'), path = require('path'), os = require('os'), { spawn } = require('child_process'); const G = require('./update/get'), { trial } = require('./update/trial'); const { beside } = require('./show');
const DAY = 22 * 36e5, short = v => String(v).split('.').slice(0, 2).join('.'), alive = pid => { try { process.kill(pid, 0); return true; } catch (e) { return e.code === 'EPERM'; } };
const UNDER = 'code/app/patch.js and code/app/brand.js in the Onyx project';

class Updates {
  constructor(context, { working = () => false } = {}) {
    this.context = context; this.working = working; this.root = path.dirname(process.execPath); this.work = this.root + '.update'; this.new = path.join(this.work, 'new'); this.old = path.join(this.work, 'old'); this.file = path.join(context.globalStorageUri.fsPath, 'update.json'); this.runs = G.versionOf(this.root) || vscode.version;
    const i = this.item = vscode.window.createStatusBarItem('onyx.update', vscode.StatusBarAlignment.Left, 999); i.name = 'Updates of Onyx Code'; i.command = 'onyx.update'; const on = context.subscriptions; on.push(i, vscode.commands.registerCommand('onyx.update', () => this.menu()), vscode.commands.registerCommand('onyx.update.back', () => this.back()));
    // every window shows the same; only one does the work
    fs.mkdirSync(path.dirname(this.file), { recursive: true }); let soon = null; try { const w = fs.watch(path.dirname(this.file), (_, n) => { if (n !== 'update.json') return; clearTimeout(soon); soon = setTimeout(() => this.show(), 120); }); w.on('error', () => { }); on.push({ dispose: () => { w.close(); clearTimeout(soon); } }); } catch { }
    on.push({ dispose: () => { if (this.stop) this.stop.abort(); } }); this.begin().catch(e => console.error('onyx updates', e)); const first = setTimeout(() => this.daily(), 45000), every = setInterval(() => this.daily(), 36e5); on.push({ dispose: () => { clearTimeout(first); clearInterval(every); clearTimeout(this.look); } });
  }
  get state() { try { return JSON.parse(fs.readFileSync(this.file, 'utf8')) || {}; } catch { return {}; } }
  set(more) { const s = { ...this.state, ...more }; fs.writeFileSync(this.file + '.tmp', JSON.stringify(s)); fs.renameSync(this.file + '.tmp', this.file); this.show(); return s; }
  // the name of a version: short, unless that is what runs already
  name(v) { return short(v) === short(this.runs) ? v : short(v); }

  /* ---- after a start: what happened while the editor was closed ---- */
  async begin() {
    let s = this.state, word = ''; const told = path.join(this.work, 'switched'); try { word = fs.readFileSync(told, 'utf8').trim(); } catch { }
    if (s.ran && G.newer(s.ran, this.runs)) { s = this.set({ stage: '', skip: s.ran, ran: this.runs, found: null }); this.well(told); vscode.window.showInformationMessage(`Onyx Code ${this.name(this.runs)} is back. The update you left isn’t offered again.`); }
    else if (s.ran && G.newer(this.runs, s.ran)) { const was = s.ran; s = this.set({ stage: 'fresh', since: Date.now(), ran: this.runs, found: null, skip: null }); this.greet(was); }
    else if (s.ran !== this.runs) s = this.set({ ran: this.runs });
    if (word && !/^failed/.test(word)) setTimeout(() => this.well(told), 15000); // also when the first start was a short one
    if (['misfit', 'failed'].includes(s.stage) && s.by !== this.context.extension.packageJSON.version) s = this.set({ stage: s.found ? 'found' : '' }); // we learned something since then
    s = this.orphan();
    if (s.stage !== 'working') this.tidy = G.clear(path.join(this.work, 'half')).catch(() => { }); // begun in a window that was closed
    if (s.stage === 'ready') { if (fs.existsSync(path.join(this.work, 'ready')) && G.versionOf(this.new) === (s.found || {}).version) { if (/^failed/.test(word)) { fs.rmSync(told, { force: true }); vscode.window.showWarningMessage('The update couldn’t take over yet, because something still used the files of Onyx Code. It tries again the next time you close it.'); } this.waiter(); } else s = this.set({ stage: s.found ? 'found' : '' }); }
    this.show();
  }
  // this version started well: the way back in the Start menu isn't needed any more, and leftovers can go
  well(told) { fs.rmSync(told, { force: true }); fs.rm(path.join(process.env.ONYX_LINKS || path.join(process.env.APPDATA || '', 'Microsoft', 'Windows', 'Start Menu', 'Programs'), 'Onyx Code (go back).lnk'), { force: true }, () => { }); }
  async greet(was) { const l = ['What’s new', ...(G.versionOf(this.old) ? ['Go back'] : [])], a = await vscode.window.showInformationMessage(`Onyx Code is now ${short(this.runs) === short(was) ? this.runs : short(this.runs)}.`, ...l); if (a === l[0]) this.news(this.runs); if (a === 'Go back') this.back(); }

  // the window that did the work is gone: offered again, and what it left half done goes
  orphan() { const s = this.state; if (s.stage !== 'working' || alive(s.owner)) return s; this.tidy = G.clear(path.join(this.work, 'half')).catch(() => { }); return this.set({ stage: s.found ? 'found' : '', step: '' }); }

  /* ---- is there something new ---- */
  // no connection: again in an hour, not tomorrow
  daily() { if (this.orphan().stage === 'fresh') this.show(); if (!vscode.workspace.getConfiguration('onyx').get('updates')) return; const s = this.state; if (Date.now() - (s.checked || 0) > DAY && !['working', 'ready'].includes(s.stage)) return this.check().catch(() => this.set({ checked: Date.now() - DAY + 35e5 })); }
  async check(byHand) {
    this.set({ checked: Date.now() }); const v = await G.newest(); const s = this.state; if (['working', 'ready'].includes(s.stage)) return s.found;
    if (!v || !G.newer(v.version, this.runs) || (!byHand && v.version === s.skip)) { if (!['misfit', 'failed'].includes(s.stage) || !v || s.found.version !== v.version) this.set({ stage: '', found: null }); return null; } if (['misfit', 'failed'].includes(s.stage) && s.found && s.found.version === v.version && !byHand) return v; this.set({ stage: 'found', found: v }); return v;
  }

  /* ---- what you see ---- */
  show() {
    const s = this.state, i = this.item, v = s.found ? this.name(s.found.version) : short(this.runs); const [text, tip, warn] = { fresh: Date.now() - s.since < DAY && [`$(check) Updated to ${v}`, `Onyx Code ${this.runs}. Click for what’s new, or to go back.`], found: [`$(arrow-circle-down) Update ${v}`, `Onyx Code ${v} is out. Click to get it ready; you can go on working.`], working: [`$(sync~spin) Update ${v}: ${s.step || 'starting'}`, 'You can go on working. Click to stop.'], ready: [`$(check) Update ${v} ready`, 'It takes over the next time you close Onyx Code. Click to restart now.'], misfit: [`$(warning) Update ${v} doesn’t fit yet`, 'Your version stays as it is. Click to see why.', true], failed: [`$(warning) Update ${v} didn’t work`, `${s.why || ''} Your version stays as it is.`.trim(), true] }[s.stage] || [];
    clearTimeout(this.look); if (s.stage === 'working' && s.owner !== process.pid) this.look = setTimeout(() => { this.orphan(); this.show(); }, 5000);
    if (!text) return i.hide(); i.text = text; i.tooltip = tip; i.color = warn ? '#E8B65A' : undefined; i.show();
  }
  news(v) { return vscode.env.openExternal(vscode.Uri.parse(`https://code.visualstudio.com/updates/v${short(v).replace('.', '_')}`)); }
  async menu() {
    const s = this.orphan(), f = s.found, v = f && this.name(f.version), l = [], add = (label, on, description) => l.push({ label, on, description }), back = G.versionOf(this.old); let title = `Onyx Code ${this.runs}`; if (s.stage === 'fresh') { add('$(check) All good', () => this.set({ stage: '' }), 'takes this off the bar'); add('$(book) What’s new', () => this.news(this.runs)); }
    if (s.stage === 'found') { title = `Onyx Code ${v} is out`; add('$(arrow-circle-down) Get it ready', () => this.prepare(), `downloads ${G.MB(f.size)} MB, you can go on working`); }
    if (s.stage === 'working') { title = `Update ${v}: ${s.step || 'starting'}`; add('$(debug-stop) Stop', () => { if (this.stop) this.stop.abort(); else vscode.window.showInformationMessage('Another window of Onyx Code is doing this. Stop it there.'); }, 'what is downloaded stays for the next time'); }
    if (s.stage === 'ready') { title = `Onyx Code ${v} is ready`; add('$(debug-restart) Restart now', () => this.restart(), 'or just close Onyx Code when it suits you'); }
    if (s.stage === 'misfit') { title = `Onyx Code ${v} doesn’t fit our look yet`; add('$(sparkle) Ask Claude to fix it', () => this.ask()); add('$(refresh) Try again', () => this.prepare()); }
    if (s.stage === 'failed') { title = `Update ${v}: ${s.why || 'it didn’t work'}`; add('$(refresh) Try again', () => this.prepare()); }
    if (f) add('$(book) What’s new', () => this.news(f.version)); if (f && s.stage !== 'working') add('$(circle-slash) Not this version', () => this.leave(), 'the next one is offered again');
    if (!f) add('$(search) Look for a new version', async () => { const n = await this.check(true); if (n) return this.menu(); vscode.window.showInformationMessage(`Onyx Code ${this.runs} is the newest version.`); }); if (back && s.stage !== 'working') add(`$(discard) Go back to ${short(back) === short(this.runs) ? back : short(back)}`, () => this.back(), 'the version before the last update');
    if (s.stage === 'misfit') l.push({ label: 'What doesn’t fit', kind: vscode.QuickPickItemKind.Separator }, ...(s.list || []).map(x => ({ label: (x[0].toUpperCase() + x.slice(1)).replace(/ \(found \d+ times\)$/, '') })));
    const c = await vscode.window.showQuickPick(l, { title }); if (!c || !c.on) return; try { await c.on(); } catch (e) { if (!e.stopped) vscode.window.showErrorMessage(e.message); }
  }
  async leave() { const v = this.state.found; fs.rmSync(path.join(this.work, 'ready'), { force: true }); this.set({ stage: '', found: null, skip: v && v.version }); await G.clear(this.new).catch(() => { }); fs.rmSync(path.join(this.work, 'dl'), { recursive: true, force: true }); }
  ask() {
    const s = this.state, pic = path.join(this.work, 'trial.png'); return vscode.commands.executeCommand('claude-vscode.editor.open', undefined, `Onyx Code (our own VSCodium) can't take the new version ${s.found.version} yet. The program I use (${this.runs}) is untouched. This didn't fit:\n${(s.list || []).map(x => '- ' + x).join('\n')}\n\nName and look are put into a plain VSCodium by ${UNDER}. Download ${s.found.url} into a temporary folder, find out what changed there, and adapt them so that they fit both versions. Then run code/build.ps1, and I can press "Try again" on the update at the bottom.${fs.existsSync(pic) ? `\nA picture from the trial: ${pic}` : ''}\n`, beside());
  }

  /* ---- getting it ready ---- */
  async prepare() {
    const s = this.state, v = s.found; if (!v || (s.stage === 'working' && alive(s.owner))) return; this.stop = new AbortController(); const signal = this.stop.signal; let last = 0; const step = (t, always = true) => { if (!always && Date.now() - last < 900) return; last = Date.now(); this.set({ stage: 'working', owner: process.pid, step: t }); }; const dl = path.join(this.work, 'dl'), zip = path.join(dl, v.version + '.zip'), half = path.join(this.work, 'half');
    step('starting'); try {
      await this.tidy; fs.mkdirSync(dl, { recursive: true }); if (await G.room(this.work) < 2.4e9) throw G.said('There isn’t enough room on the disk. It needs about 2.4 GB for a while.'); for (const f of fs.readdirSync(dl)) if (!f.startsWith(v.version)) fs.rmSync(path.join(dl, f), { force: true });
      if (!fs.existsSync(zip)) await G.fetchTo(v.url, zip, v.size, (have, all) => step(`${Math.floor(have / all * 100)} %`, false), signal); step('checking it'); await G.genuine(zip, v); step('unpacking'); fs.rmSync(path.join(this.work, 'ready'), { force: true }); await G.clear(this.new); await G.unpack(zip, half, v.version, signal);
      step('putting on our look'); const l = await G.dress(half, process.execPath, signal); if (l.length) return await this.misfit(half, l);
      step('trying it out'); const ext = id => { const x = vscode.extensions.getExtension(id); return x && x.extensionPath; }, settings = path.join(this.context.globalStorageUri.fsPath, '..', '..', 'settings.json'); const helper = this.helper(), bad = await trial({ dir: half, helper, addons: [this.context.extensionPath, ext('anthropic.claude-code')].filter(Boolean), settings, picture: path.join(this.work, 'trial.png'), signal });
      if (bad.length) return await this.misfit(half, bad);
      for (let i = 0; ; i++) try { fs.renameSync(half, this.new); break; } catch (e) { if (i > 20) throw e; await new Promise(r => setTimeout(r, 500)); } fs.writeFileSync(path.join(this.work, 'ready'), v.version); fs.rmSync(dl, { recursive: true, force: true }); this.set({ stage: 'ready', step: '' }); this.waiter();
      const now = 'Restart now'; vscode.window.showInformationMessage(`Onyx Code ${this.name(v.version)} is ready. It takes over the next time you close Onyx Code.`, now).then(a => a === now && this.restart());
    } catch (e) { await G.clear(half).catch(() => { }); if (signal.aborted || e.stopped) { this.set({ stage: 'found', step: '' }); return; } console.error('onyx updates', e, e.cause || '', e.more || ''); this.set({ stage: 'failed', step: '', why: e.message, by: this.context.extension.packageJSON.version }); vscode.window.showWarningMessage(`Update: ${e.message}`); } finally { this.stop = null; }
  }
  async misfit(half, list) { await G.clear(half); this.set({ stage: 'misfit', step: '', list, by: this.context.extension.packageJSON.version }); this.tellMisfit(); }
  async tellMisfit() { const a = 'Ask Claude to fix it'; if (await vscode.window.showWarningMessage(`Onyx Code ${this.name(this.state.found.version)} doesn’t fit our look yet, so you stay on your version.`, a) === a) this.ask(); }

  /* ---- the change, by a small program that waits until the editor is closed ---- */
  // it can't stand in the add-on's folder, which moves along
  helper() { fs.mkdirSync(this.work, { recursive: true }); const from = path.join(__dirname, 'update', 'onyx-update.exe'), to = path.join(this.work, 'onyx-update.exe'); try { if (!fs.existsSync(to) || !fs.readFileSync(from).equals(fs.readFileSync(to))) fs.copyFileSync(from, to); } catch (e) { if (!fs.existsSync(to)) throw e; } return to; }
  waiter() { const env = {}; for (const k of Object.keys(process.env)) if (!/^(ELECTRON_|VSCODE_|CLAUDE_CODE|CLAUDECODE)/i.test(k)) env[k] = process.env[k]; const p = spawn(this.helper(), ['wait', String(+process.env.VSCODE_PID || process.ppid), this.root, this.work], { cwd: this.work, env, detached: true, stdio: 'ignore' }); p.on('error', e => console.error('onyx updates', e)); p.unref(); }
  async sure(text) { if (!this.working()) return true; const go = 'Restart anyway'; return await vscode.window.showWarningMessage(text, { modal: true, detail: 'Claude is working right now. If that is in Onyx Code, it stops in the middle.' }, go) === go; }
  async restart() { if (!await this.sure('Restart Onyx Code now?')) return; await this.leaveNow(['start']); }
  // when the editor stays open after all, because someone said no, nothing may happen later out of the blue
  async leaveNow(marks) { for (const m of marks) fs.writeFileSync(path.join(this.work, m), '1'); this.waiter(); setTimeout(() => { for (const m of marks) fs.rmSync(path.join(this.work, m), { force: true }); }, 60000); await vscode.commands.executeCommand('workbench.action.quit'); }
  async back() {
    const v = G.versionOf(this.old); if (!v) return vscode.window.showInformationMessage('There is no earlier version to go back to.'); const go = 'Go back and restart'; if (await vscode.window.showWarningMessage(`Go back to Onyx Code ${short(v) === short(this.runs) ? v : short(v)}?`, { modal: true, detail: `Your files, settings and extensions stay. ${this.runs} isn’t offered again.${this.working() ? '\n\nClaude is working right now. If that is in Onyx Code, it stops in the middle.' : ''}` }, go) !== go) return;
    fs.rmSync(path.join(this.work, 'ready'), { force: true }); await this.leaveNow(['goback', 'start']);
  }
}
// in a trial nothing is looked for; Claude is opened, so that it can be seen whether that works
const onTrial = () => { setTimeout(() => vscode.commands.executeCommand('claude-vscode.editor.open', undefined, undefined, vscode.ViewColumn.Beside).then(() => { }, () => { }), 2500); };
module.exports = { Updates, onTrial };
