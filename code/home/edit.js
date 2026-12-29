// Ctrl+I, or the bar in the editor: say what should change, or ask. Claude sees the open file and looks through the project itself when it has to (reach.js).
// Changes, in one file or in several, are put in here and wait for Keep or Undo. Words come in a panel over the bar (said).
const vscode = require('vscode'), path = require('path'), fs = require('fs'), { question, reach, land, placed } = require('./reach'), { secret } = require('./copies');

// what is the same at both ends does not count as changed
function changedLines(before, after) { const a = before.split('\n'), b = after.split('\n'); let s = 0, e = 0; while (s < a.length && s < b.length && a[s] === b[s]) s++; while (e < a.length - s && e < b.length - s && a[a.length - 1 - e] === b[b.length - 1 - e]) e++; return { from: s, to: b.length - e }; }

function ask(words, doc, range, { signal, folder, model }) {
  const text = doc.getText(), a = doc.offsetAt(range.start), b = doc.offsetAt(range.end), from = Math.max(0, a - AROUND), to = Math.min(text.length, b + AROUND);
  const prompt = `File: ${folder ? path.relative(folder, doc.uri.fsPath) : path.basename(doc.uri.fsPath)} (${doc.languageId})\n\n<file>\n${from ? '…\n' : ''}${text.slice(from, a)}<marked>${text.slice(a, b)}</marked>${text.slice(b, to)}${to < text.length ? '\n…' : ''}\n</file>\n\nRequest: ${words}`;
  return once(RULES, prompt, { signal, folder, model }).then(r => { const t = answer(r); if (t === null) throw new Error(r.slice(0, 300) || 'Claude gave no answer.'); return t; });
}

// which lines of "after" are new, line by line
function freshLines(before, after) {
  const a = before.split('\n'), b = after.split('\n'), { from, to } = changedLines(before, after), endA = a.length - (b.length - to), n = endA - from, m = to - from; if (n * m > 4e6 || n <= 0) return Array.from({ length: m }, (_, i) => from + i);
  const t = Array.from({ length: n + 1 }, () => new Uint16Array(m + 1)); for (let i = n - 1; i >= 0; i--) for (let j = m - 1; j >= 0; j--) t[i][j] = a[from + i] === b[from + j] ? t[i + 1][j + 1] + 1 : Math.max(t[i + 1][j], t[i][j + 1]); const out = []; let i = 0, j = 0; while (j < m) { if (i < n && a[from + i] === b[from + j]) { i++; j++; } else if (i < n && t[i + 1][j] >= t[i][j + 1]) i++; else out.push(from + j++); } return out;
}

// from the first to the last line that differs: what to put where, to make "old" into "now"
function span(old, now) {
  const l = changedLines(old, now), a = old.split('\n'), b = now.split('\n'), last = a.length - (b.length - l.to), start = a.slice(0, l.from).join('\n').length + (l.from ? 1 : 0); let from = start, to = start, text = b.slice(l.from, l.to).join('\n');
  if (last > l.from) { to = start + a.slice(l.from, last).join('\n').length; if (l.to <= l.from) { if (to < old.length) to++; else if (from) from--; } } else if (l.to > l.from) { if (from > old.length) { from = to = old.length; text = '\n' + text; } else text += '\n'; } return { from, to, text };
}

class Edits {
  constructor(context, options) {
    this.open = new Map(); this.options = options; this.changed = new vscode.EventEmitter(); this.last = ''; this.busy = false; this.said = null; this.talk = [];
    const green = 'rgba(111,207,151,', deco = o => vscode.window.createTextEditorDecorationType({ isWholeLine: true, ...o });
    this.fresh = deco({ backgroundColor: green + '.11)', overviewRulerColor: green + '.7)', borderColor: green + '.75)', borderStyle: 'solid', borderWidth: '0 0 0 2px' }); this.waiting = deco({ backgroundColor: 'rgba(94,168,255,.10)', borderColor: 'rgba(94,168,255,.8)', borderStyle: 'solid', borderWidth: '0 0 0 2px' });
    context.subscriptions.push(this.fresh, this.waiting, this.changed,
      vscode.languages.registerCodeLensProvider([{ scheme: 'file' }, { scheme: 'untitled' }], { onDidChangeCodeLenses: this.changed.event, provideCodeLenses: d => this.lenses(d) }),
      vscode.workspace.registerTextDocumentContentProvider('onyx-before', { provideTextDocumentContent: u => { const e = this.open.get(u.query); return e ? e.all : ''; } }),
      vscode.workspace.onDidChangeTextDocument(e => this.follow(e)), vscode.workspace.onDidCloseTextDocument(d => { if (this.open.delete(d.uri.toString())) this.show(d); }), vscode.window.onDidChangeVisibleTextEditors(l => l.forEach(e => this.paint(e))), vscode.window.onDidChangeActiveTextEditor(() => this.tellKeys()),
      ...[['onyx.edit', w => this.start(typeof w === 'string' ? w : undefined)], ['onyx.edit.keep', k => this.keep(k)], ['onyx.edit.undo', k => this.undo(k)], ['onyx.edit.compare', k => this.compare(k)], ['onyx.edit.again', k => this.again(k)], ['onyx.edit.next', () => this.next()], ['onyx.said.close', () => this.hush()], ['onyx.said.chat', () => this.toChat()], ['onyx.said.go', i => this.go(i)]].map(([n, f]) => vscode.commands.registerCommand(n, f)));
  }
  of(key) { const e = vscode.window.activeTextEditor; return this.open.get(typeof key === 'string' ? key : e && e.document.uri.toString()); }
  // all files that one request changed; with a key only that one
  list(key) { const e = this.of(key); return !e ? [] : typeof key === 'string' ? [e] : [...this.open.values()].filter(x => x.job === e.job).sort((a, b) => (b === e) - (a === e)); }
  range(e) { return new vscode.Range(e.doc.positionAt(e.at), e.doc.positionAt(e.at + e.after.length)); }
  lenses(doc) {
    const e = this.open.get(doc.uri.toString()); if (!e) return []; const at = new vscode.Range(doc.positionAt(e.at), doc.positionAt(e.at)), k = [doc.uri.toString()];
    return [['$(check) Keep', 'onyx.edit.keep', 'Keep the change (Ctrl+Enter)'], ['$(discard) Undo', 'onyx.edit.undo', 'Put back what was here'], ['$(diff) Compare', 'onyx.edit.compare', 'See before and after side by side'], ['$(refresh) Say it differently', 'onyx.edit.again', 'Put back what was here and ask again']].map(([title, command, tooltip]) => new vscode.CodeLens(at, { title, command, tooltip, arguments: k }));
  }
  fresh_(e) { if (e.of !== e.after) { e.of = e.after; e.rows = freshLines(e.before, e.after); } return e.rows; }
  count(e) { return this.fresh_(e).length; }
  show(doc) { this.changed.fire(); if (this.onChange) this.onChange(); for (const e of vscode.window.visibleTextEditors) if (!doc || e.document === doc) this.paint(e); this.tellKeys(); }
  tellKeys() { vscode.commands.executeCommand('setContext', 'onyx.review', !!this.of()); }
  paint(ed) {
    const e = this.open.get(ed.document.uri.toString()); if (!e) return ed.setDecorations(this.fresh, []); const first = ed.document.positionAt(e.at).line, rows = []; for (const i of this.fresh_(e)) rows.push(ed.document.lineAt(Math.min(first + i, ed.document.lineCount - 1)).range); ed.setDecorations(this.fresh, rows);
  }
  // typing elsewhere moves the changed part; typing inside it becomes part of it; anything across its edge ends the review
  follow({ document: doc, contentChanges }) {
    const key = doc.uri.toString(), e = this.open.get(key); if (!e || e.own) return;
    for (const c of contentChanges) { const a = c.rangeOffset, b = a + c.rangeLength, end = e.at + e.after.length, by = c.text.length - c.rangeLength; if (b <= e.at && !(a === e.at && !e.after.length)) e.at += by; else if (a >= end) continue; else if (a >= e.at && b <= end) e.after = e.after.slice(0, a - e.at) + c.text + e.after.slice(b - e.at); else { this.open.delete(key); break; } }
    if (this.open.has(key) && (e.after === e.before || doc.getText(this.range(e)) !== e.after)) this.open.delete(key); this.show(doc);
  }
  // words: what is wanted, if it is known already; label: how the box says it
  start(words, given, label) {
    const ed = vscode.window.activeTextEditor; if (!ed || this.busy || this.box) return Promise.resolve(); const doc = ed.document; if (this.open.has(doc.uri.toString())) this.keep(doc.uri.toString());
    let range = given || new vscode.Range(ed.selection.start, ed.selection.end); if (!given && !range.isEmpty) { const end = range.end.character === 0 && range.end.line > range.start.line ? doc.lineAt(range.end.line - 1).range.end : doc.lineAt(range.end.line).range.end; range = new vscode.Range(new vscode.Position(range.start.line, 0), end); }
    const lines = range.end.line - range.start.line + 1, title = range.isEmpty ? 'Change this file, or ask' : lines === 1 ? 'Edit this line with Claude' : `Edit these ${lines} lines with Claude`; ed.setDecorations(this.waiting, range.isEmpty ? [] : [range]);
    // one small box at the code (app/onyx.js puts it there): first your words, then Claude at work, then it is gone
    const b = this.box = vscode.window.createInputBox(), GO = { iconPath: new vscode.ThemeIcon('arrow-up'), tooltip: 'Send (Enter)' }, CHAT = { iconPath: new vscode.ThemeIcon('comment-discussion'), tooltip: 'Take this to a chat instead' }, STOP = { iconPath: new vscode.ThemeIcon('debug-stop'), tooltip: 'Stop (Esc)' }; let stop = null, gone = false; b.ignoreFocusOut = true; b.placeholder = range.isEmpty ? 'Ask, or say what should change' : lines === 1 ? 'What should change in this line?' : `What should change in these ${lines} lines?`; b.value = typeof words === 'string' ? label || words.split('\n')[0] : this.last;
    const rest = () => { b.title = title; b.busy = false; b.buttons = typeof words === 'string' ? [GO] : [CHAT, GO]; };
    const step = t => { if (!gone && this.busy) b.title = 'Claude is on it' + (t ? ': ' + t : ''); }, work = async w => {
      if (this.busy || !w.trim()) return; this.busy = true; stop = new vscode.CancellationTokenSource(); b.title = 'Claude is on it'; b.busy = true; b.buttons = [STOP]; b.validationMessage = undefined; if (typeof words !== 'string') this.last = w;
      try { if (await this.put(w, doc, range, stop.token, step) !== false) this.last = ''; b.hide(); } catch (x) { if (x.stopped) { if (!gone) b.hide(); } else if (gone) { vscode.window.showErrorMessage('Claude couldn’t do it: ' + (x.message || x)); } else { rest(); b.validationMessage = 'Claude couldn’t do it: ' + (x.message || x); } } finally { this.busy = false; }
    };
    return new Promise(done => {
      b.onDidAccept(() => work(typeof words === 'string' ? words : b.value)); b.onDidTriggerButton(k => k === STOP ? b.hide() : k === CHAT ? this.chat(b, doc, range) : work(typeof words === 'string' ? words : b.value)); b.onDidChangeValue(() => { if (b.validationMessage) b.validationMessage = undefined; });
      b.onDidHide(() => { if (gone) return; gone = true; if (stop) stop.cancel(); this.box = null; b.dispose(); if (this.onChange) this.onChange(); for (const e of vscode.window.visibleTextEditors) if (e.document === doc) e.setDecorations(this.waiting, []); done(); }); rest(); b.show(); if (this.onChange) this.onChange(); if (typeof words === 'string') work(words);
    });
  }
  toChat() { const t = this.talk[this.talk.length - 1]; if (!t) return; this.hush(); return vscode.commands.executeCommand('claude-vscode.editor.open', undefined, `I asked in the editor: ${t.words}\n\nYour answer was:\n${t.said}\n\n`, vscode.ViewColumn.Beside); }
  chat(b, doc, range) { const home = vscode.workspace.getWorkspaceFolder(doc.uri), name = home ? path.relative(home.uri.fsPath, doc.uri.fsPath) : doc.uri.fsPath, w = b.value.trim(); this.last = ''; b.hide(); return vscode.commands.executeCommand('claude-vscode.editor.open', undefined, `In ${name}${range.isEmpty ? '' : range.end.line > range.start.line ? `, lines ${range.start.line + 1} to ${range.end.line + 1}` : `, line ${range.start.line + 1}`}: ${w}`, vscode.ViewColumn.Beside); }
  // what Claude knows of the place: the file as it is now, what is wrong in it, what else is open and not saved
  about(doc, range, folder) {
    const name = u => (folder ? path.relative(folder, u.fsPath) : path.basename(u.fsPath || u.path)).split(path.sep).join('/'), inside = u => u.scheme === 'file' && folder && !name(u).startsWith('..') && !secret(path.basename(u.fsPath)); const text = doc.getText();
    const problems = vscode.languages.getDiagnostics(doc.uri).filter(p => p.severity <= 1).slice(0, 15).map(p => ({ line: p.range.start.line + 1, text: p.message.split('\n')[0].slice(0, 200) })); const tabs = [], groups = (vscode.window.tabGroups && vscode.window.tabGroups.all) || []; for (const g of groups) for (const t of g.tabs) { const u = t.input && t.input.uri; if (u && inside(u) && u.fsPath !== doc.uri.fsPath && !tabs.includes(name(u))) tabs.push(name(u)); }
    const unsaved = vscode.workspace.textDocuments.filter(d => d.isDirty && d !== doc && inside(d.uri) && d.getText().length < 60000).slice(0, 4).map(d => ({ name: name(d.uri), text: d.getText() }));
    return { name: name(doc.uri), language: doc.languageId, text, at: doc.offsetAt(range.start), marked: range.isEmpty ? null : [doc.offsetAt(range.start), doc.offsetAt(range.end)], problems, tabs: tabs.slice(0, 12), unsaved, past: this.talk.slice(-4) };
  }
  // words in the panel; going: Claude is still writing
  tell(words, text, going) { this.said = text ? { words, text, going: !!going, places: going ? [] : this.placesIn(text), n: (this.said ? this.said.n : 0) + (going ? 0 : 1) } : null; if (this.onChange) this.onChange(); }
  hush() { this.said = null; this.talk = []; if (this.onChange) this.onChange(); }
  // files that are named in the words, so a click can open them
  placesIn(text) { const f = this.root, out = []; if (!f) return out; for (const m of text.matchAll(/`([^`\n]+?\.\w{1,8})(?::(\d+)(?:[-–]\d+)?)?`/g)) { if (out.length === 12) break; const p = placed(f, m[1]); if (p && !out.some(o => o.word === m[0].slice(1, -1)) && fs.existsSync(p)) out.push({ word: m[0].slice(1, -1), file: p, line: m[2] ? +m[2] - 1 : null }); } return out; }
  async go(i) { const p = this.said && this.said.places[i]; if (!p) return; const at = p.line === null ? undefined : new vscode.Range(p.line, 0, p.line, 0); await vscode.window.showTextDocument(vscode.Uri.file(p.file), { selection: at, preview: true }); }
  // asks, and puts the answer in; false: nothing was put in, but there is nothing to say again either
  async put(words, doc, range, signal, step = () => { }) {
    const version = doc.version, home = vscode.workspace.getWorkspaceFolder(doc.uri), folder = home && home.uri.scheme === 'file' ? home.uri.fsPath : doc.uri.scheme === 'file' ? path.dirname(doc.uri.fsPath) : null; this.root = folder; const about = this.about(doc, range, folder); let shown = 0;
    const r = await (this.options.reach || reach)(question(words, about), { signal, folder, model: this.options.model(), onStep: step, onSay: t => { const n = Date.now(); if (n - shown > 90 && !signal.isCancellationRequested) { shown = n; this.tell(words, t, true); } } }).catch(e => { if (this.said && this.said.going) this.tell(words, ''); throw e; });
    if (doc.isClosed) return this.tell(words, r.say);
    // the new text of every file, before anything is touched: all of it fits, or nothing is put in
    const same = (a, b) => path.resolve(a).toLowerCase() === path.resolve(b).toLowerCase(), files = new Map(); for (const f of r.files) {
      const p = f.file ? placed(folder, f.file) : null, own = !f.file || (p && doc.uri.scheme === 'file' && same(p, doc.uri.fsPath)); if (!own && !p) throw new Error(`${f.file} is outside this project, or a file with secrets, so nothing was changed.`); const k = own ? '' : p.toLowerCase(); let x = files.get(k);
      if (!x) { let d = doc; if (!own) { d = null; if (fs.existsSync(p)) try { d = await vscode.workspace.openTextDocument(vscode.Uri.file(p)); } catch { } if (!d && f.create === null) throw new Error(`there is no ${f.file} here, so nothing was changed.`); } x = { doc: d, uri: d ? d.uri : vscode.Uri.file(p), old: d ? d.getText() : null, own }; x.now = x.old === null ? '' : x.old; x.version = d ? d.version : 0; files.set(k, x); }
      x.now = f.create !== null ? (x.doc && x.doc.eol === vscode.EndOfLine.CRLF ? f.create.replace(/\r?\n/g, '\r\n') : f.create) : land(f, x.now, own ? about : {});
    }
    const all = [...files.values()].filter(x => x.now !== x.old); if (all.some(x => x.doc && x.doc.version !== (x.own ? version : x.version))) throw new Error('you changed the file meanwhile, so nothing was put in. Ask again.');
    this.tell(words, r.say || (all.length ? '' : 'I would leave this as it is.')); if (r.say) this.talk.push({ words, said: r.say.slice(0, 3000) }); else if (all.length) this.talk.push({ words, said: 'Changed ' + all.map(x => path.basename(x.uri.fsPath || x.uri.path)).join(', ') + '.' }); if (!all.length) return;
    const job = { words, doc, from: about.at, to: about.marked ? about.marked[1] : about.at }, w = new vscode.WorkspaceEdit(), put = []; for (const x of all) if (x.doc && this.open.has(x.uri.toString())) this.keep(x.uri.toString());
    for (const x of all) { if (!x.doc) { w.createFile(x.uri, { contents: Buffer.from(x.now) }); put.push({ x }); continue; } const s = span(x.old, x.now), at = new vscode.Range(x.doc.positionAt(s.from), x.doc.positionAt(s.to)), e = { doc: x.doc, at: s.from, before: x.old.slice(s.from, s.to), after: s.text, all: x.old, job, aside: !x.own && !x.doc.isDirty, own: true }; this.open.set(x.uri.toString(), e); w.replace(x.uri, at, s.text); put.push({ x, e }); }
    const done = await vscode.workspace.applyEdit(w); for (const { e } of put) if (e) e.own = false; if (!done) { for (const { x } of put) this.open.delete(x.uri.toString()); throw new Error('the file can’t be changed.'); }
    for (const { x } of put) if (!x.doc) { const d = await vscode.workspace.openTextDocument(x.uri), t = d.getText(); this.open.set(x.uri.toString(), { doc: d, at: 0, before: '', after: t, all: '', job, aside: true, made: true, own: false }); }
    for (const { x } of put) this.show(this.open.get(x.uri.toString()).doc); if (put.some(p => p.x.own)) this.stand(this.open.get(doc.uri.toString())); else await this.next();
  }
  // the cursor goes where the change begins
  stand(e) { const d = e.doc, place = d.positionAt(e.at + (/^\s*/.exec(e.after) || [''])[0].length); for (const v of vscode.window.visibleTextEditors) if (v.document === d && vscode.Selection) v.selection = new vscode.Selection(place, place); }
  // the next file of the same request
  async next() { const now = this.of(), all = [...this.open.values()], job = now ? now.job : all.length && all[all.length - 1].job, l = all.filter(e => e.job === job); if (!l.length) return; const e = l[(l.indexOf(now) + 1) % l.length], at = e.doc.positionAt(e.at + (/^\s*/.exec(e.after) || [''])[0].length); await vscode.window.showTextDocument(e.doc, { preview: false, selection: new vscode.Range(at, at) }); if (this.onChange) this.onChange(); }
  // files that were only changed along with the open one are saved right away when kept: nobody would think of them later
  async keep(key) { const l = this.list(key); for (const e of l) { this.open.delete(e.doc.uri.toString()); this.show(e.doc); } for (const e of l) if (e.aside && e.doc.isDirty) await e.doc.save(); }
  async undo(key) {
    const l = this.list(key); if (!l.length) return null; const w = new vscode.WorkspaceEdit(), saved = []; let r = null; for (const e of l) { const at = this.range(e); this.open.delete(e.doc.uri.toString()); if (e.made) w.deleteFile(e.doc.uri, { ignoreIfNotExists: true }); else { w.replace(e.doc.uri, at, e.before); if (e.aside) saved.push(e.doc); } }
    await vscode.workspace.applyEdit(w); for (const d of saved) if (d.isDirty) await d.save(); for (const e of l) if (!e.made) { this.show(e.doc); if (!r || e.doc === l[0].job.doc) r = new vscode.Range(e.doc.positionAt(e.at), e.doc.positionAt(e.at + e.before.length)); } if (this.onChange) this.onChange(); return r;
  }
  was(e) { return vscode.Uri.from({ scheme: 'onyx-before', path: e.doc.uri.path, query: e.doc.uri.toString() }); }
  compare(key) { const l = this.list(key); if (l.length > 1) return vscode.commands.executeCommand('vscode.changes', 'What Claude changed', l.map(e => [e.doc.uri, e.made ? undefined : this.was(e), e.doc.uri])); const e = l[0]; if (e) return vscode.commands.executeCommand('vscode.diff', this.was(e), e.doc.uri, `${path.basename(e.doc.uri.fsPath)}: before and now`, { preview: true }); }
  async again(key) { const e = this.of(key); if (!e) return; const { words, doc, from, to } = e.job; await this.undo(); this.last = words; if (vscode.window.activeTextEditor && vscode.window.activeTextEditor.document !== doc) await vscode.window.showTextDocument(doc); return this.start(undefined, new vscode.Range(doc.positionAt(from), doc.positionAt(to))); }
}
module.exports = { Edits, changedLines, freshLines, span };
