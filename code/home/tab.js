// Tab: while you type, Claude suggests what comes next, at the cursor or a few lines further. Tab takes it, Esc or typing on leaves it.
const vscode = require('vscode'), path = require('path'); const { Warm } = require('./claude'), { RULES, question, read } = require('./next'), { secret } = require('./copies');
const MOST = 400000, set = k => vscode.workspace.getConfiguration('onyx').get(k), key = d => d.uri.toString();

class Tab {
  constructor(context, { isBusy = () => false, warm } = {}) {
    this.context = context; this.isBusy = isBusy; this.shadow = new Map(); this.edits = []; this.typed = null; this.last = null; this.bad = 0; this.rest = 0; this.why = '';
    this.warm = warm || new Warm({ system: RULES, model: () => set('tabModel') || 'haiku', onUse: () => this.count() });
    this.light = vscode.window.createStatusBarItem('onyx.tab', vscode.StatusBarAlignment.Right, 90); this.light.name = 'Tab suggestions'; this.light.command = 'onyx.tab'; this.show();
    const e = vscode.window.activeTextEditor; if (e) this.remember(e.document);
    context.subscriptions.push(this.light, { dispose: () => this.warm.rest() }, vscode.languages.registerInlineCompletionItemProvider([{ scheme: 'file' }, { scheme: 'untitled' }], { provideInlineCompletionItems: (d, p, c, t) => this.suggest(d, p, c, t) }, { displayName: 'Claude' }),
      vscode.workspace.onDidChangeTextDocument(e => this.follow(e)), vscode.window.onDidChangeTextEditorSelection(e => { if ((e.kind === 1 || e.kind === 2) && set('tab') && Date.now() > this.rest && this.may(e.textEditor.document)) { this.remember(e.textEditor.document); try { this.warm.wake(); } catch { } } }), vscode.workspace.onDidCloseTextDocument(d => this.shadow.delete(key(d))), vscode.window.onDidChangeActiveTextEditor(e => e && this.remember(e.document)),
      vscode.workspace.onDidChangeConfiguration(e => { if (e.affectsConfiguration('onyx.tab') || e.affectsConfiguration('onyx.tabModel')) { this.warm.rest(); this.rest = 0; this.show(); } }), vscode.commands.registerCommand('onyx.tab', () => this.menu()));
  }
  may(d) { return /^(file|untitled)$/.test(d.uri.scheme) && !(set('tabOff') || []).includes(d.languageId) && !secret(path.basename(d.uri.path)); }
  remember(d) { if (!this.may(d) || this.shadow.has(key(d))) return; const t = d.getText(); if (t.length > MOST) return; this.shadow.set(key(d), t); while (this.shadow.size > 6) this.shadow.delete(this.shadow.keys().next().value); }

  /* ---- what was changed last, line by line: it tells what comes next ---- */
  follow({ document: d, contentChanges: list, reason }) {
    if (!list.length || !set('tab')) return; const k = key(d), before = this.shadow.get(k); if (before === undefined) { const e = vscode.window.activeTextEditor; if (e && e.document === d) this.remember(d); return; }
    const now = d.getText(); if (now.length > MOST) { this.shadow.delete(k); return; } this.shadow.set(k, now); const e = vscode.window.activeTextEditor, c = list[0]; if (!e || e.document !== d) return;
    if (reason || list.some(x => x.text.length > 3000 || x.range.end.line - x.range.start.line > 30)) return; this.typed = { k, at: Date.now() }; if (set('tab') && Date.now() > this.rest && this.may(d)) try { this.warm.wake(); } catch { }
    if (c.range.end.line !== c.range.start.line || /\n./.test(c.text)) return; const line = c.range.start.line, was = (before.split('\n', line + 1)[line] || '').replace(/\r$/, ''), is = d.lineAt(line).text; if (was.length > 300 || is.length > 300) return;
    const l = this.edits[this.edits.length - 1]; if (l && l.k === k && l.line === line + 1 && Date.now() - l.at < 60000) { l.is = is; l.at = Date.now(); if (l.is === l.was) this.edits.pop(); } else if (was !== is) this.edits.push({ k, line: line + 1, was, is, at: Date.now() }); this.edits = this.edits.filter(x => Date.now() - x.at < 600000).slice(-6);
  }
  recent(d) { return this.edits.filter(x => x.is.trim() !== x.was.trim()).map(x => x.k === key(d) ? x : { ...x, line: `${x.line} of ${path.basename(vscode.Uri.parse(x.k).path)}` }); }

  /* ---- the suggestion ---- */
  async suggest(d, pos, context, token) {
    const asked = context.triggerKind === vscode.InlineCompletionTriggerKind.Invoke; if (!this.may(d) || this.isBusy() || (!asked && (!set('tab') || Date.now() < this.rest))) return; let text = d.getText(), at = d.offsetAt(pos); if (text.length > MOST || /-----BEGIN [A-Z ]*PRIVATE KEY/.test(text)) return;
    // a word chosen in the list counts as typed already
    const pick = context.selectedCompletionInfo; let from = null; if (pick) { from = d.offsetAt(pick.range.start); const to = d.offsetAt(pick.range.end); text = text.slice(0, from) + pick.text + text.slice(to); at = from + pick.text.length; }
    const old = this.still(d, text, at); if (old) return this.item(d, old, pick, from, text);
    if (!asked) { if (!this.typed || this.typed.k !== key(d) || Date.now() - this.typed.at > 2500 || !text.trim() || /^\w/.test(text.slice(at, at + 1))) return; await new Promise(r => setTimeout(r, /\n[ \t]*$/.test(text.slice(0, at)) ? 160 : 260)); if (token.isCancellationRequested) return; }
    const home = vscode.workspace.getWorkspaceFolder(d.uri), name = home ? path.posix.relative(home.uri.path, d.uri.path) : path.posix.basename(d.uri.path);
    try {
      this.busy(1); const a = await this.warm.ask(question({ name, language: d.languageId, text, at, edits: this.recent(d) }), token); this.bad = 0; this.why = ''; const r = read(a, text, at); this.last = { k: key(d), text, at, r }; if (!r || token.isCancellationRequested) return; return this.item(d, r, pick, from, text);
    } catch (e) { if (!e.stopped) this.failed(e); } finally { this.busy(-1); }
  }
  // typed along the last suggestion: it stays, without asking again
  still(d, text, at) {
    const l = this.last; if (!l || !l.r || l.k !== key(d)) return null; if (l.text === text && (l.at === at || l.r.jump)) return l.r; const { r } = l; if (r.jump || at < r.at) return null;
    const typed = text.slice(r.at, at); return text.slice(0, r.at) === l.text.slice(0, r.at) && text.slice(at) === l.text.slice(r.at) && r.text.startsWith(typed) && r.text.length > typed.length ? { at, end: at, text: r.text.slice(typed.length), jump: false } : null;
  }
  item(d, r, pick, from, text) {
    if (pick) { if (r.jump) return; const i = new vscode.InlineCompletionItem(text.slice(from, r.at) + r.text, pick.range); return [i]; }
    const range = new vscode.Range(d.positionAt(r.at), d.positionAt(r.end)), i = new vscode.InlineCompletionItem(r.text, range); if (r.jump) { i.isInlineEdit = true; i.showRange = new vscode.Range(Math.max(0, range.start.line - 60), 0, range.end.line + 60, 0); } return [i];
  }

  /* ---- the sign at the bottom ---- */
  busy(n) { this.at = Math.max(0, (this.at || 0) + n); this.show(); }
  failed(e) { this.bad++; this.why = String(e.message || e).slice(0, 200); const limit = /limit|quota|credit/i.test(this.why), login = /log ?in|auth|sign/i.test(this.why); if (limit || login || this.bad >= 3) { this.rest = Date.now() + (limit || login ? 600000 : 120000); this.bad = 0; this.warm.rest(); setTimeout(() => this.show(), this.rest - Date.now() + 500).unref?.(); } this.show(); }
  count() { const day = new Date().toDateString(), c = this.context.globalState.get('tab') || {}; this.context.globalState.update('tab', { day, n: (c.day === day ? c.n : 0) + 1 }); }
  today() { const c = this.context.globalState.get('tab') || {}; return c.day === new Date().toDateString() ? c.n : 0; }
  show() { const on = set('tab'), resting = Date.now() < this.rest; this.light.text = !on ? '$(circle-slash) Tab' : resting ? '$(debug-pause) Tab' : this.at ? '$(ellipsis) Tab' : '$(sparkle) Tab'; this.light.tooltip = !on ? 'Claude makes no suggestions while you type. Click to change.' : resting ? 'Suggestions are pausing: ' + this.why : `Claude suggests what comes next while you type. Press Tab to take it.\nAsked ${this.today()} times today; this uses a little of your Claude plan.`; this.light.show(); }
  async menu() {
    const c = vscode.workspace.getConfiguration('onyx'), G = vscode.ConfigurationTarget.Global, on = set('tab'), e = vscode.window.activeTextEditor, lang = e && /^(file|untitled)$/.test(e.document.uri.scheme) ? e.document.languageId : null, off = set('tabOff') || [], now = set('tabModel') || 'haiku';
    const l = [{ label: on ? '$(circle-slash) Turn suggestions off' : '$(sparkle) Turn suggestions on', description: on ? 'Alt+\\ still asks for one' : '', run: () => c.update('tab', !on, G) }]; if (on && lang) l.push(off.includes(lang) ? { label: `$(check) Also suggest in ${lang} files`, run: () => c.update('tabOff', off.filter(x => x !== lang), G) } : { label: `$(circle-slash) Not in ${lang} files`, run: () => c.update('tabOff', [...off, lang], G) });
    if (on) l.push({ label: now === 'haiku' ? '$(rocket) Use a cleverer Claude (Sonnet)' : '$(zap) Use the quickest Claude (Haiku)', description: now === 'haiku' ? 'a little slower, and uses more of your plan' : 'uses the least of your plan', run: () => c.update('tabModel', now === 'haiku' ? 'sonnet' : 'haiku', G) }); if (on && Date.now() < this.rest) l.push({ label: '$(refresh) Try again now', description: this.why, run: () => { this.rest = 0; this.show(); } });
    const p = await vscode.window.showQuickPick(l, { title: 'Suggestions while you type', placeHolder: `Asked ${this.today()} times today` }); if (p) await p.run();
  }
}
module.exports = { Tab };
