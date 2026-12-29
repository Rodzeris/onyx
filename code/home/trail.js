// What Claude's last piece of work changed, shown by the editor's own means: a list at the side, marks at the edge of the code, and before/after.
// It compares with our safety copies, so it also works in projects without git.
const vscode = require('vscode'), path = require('path');
class Trail {
  constructor({ copies, folder, layers, isOpen, context }) {
    Object.assign(this, { copies, folder, layers, isOpen }); this.before = null; this.files = [];
    this.scm = vscode.scm.createSourceControl('onyx', 'Claude', vscode.Uri.file(folder)); this.scm.inputBox.visible = false; this.scm.quickDiffProvider = { provideOriginalResource: u => this.original(u) }; this.group = this.scm.createResourceGroup('changed', 'Changed by the last work'); this.group.hideWhenEmpty = true; context.subscriptions.push(this.scm, this.group);
  }
  name(u) { const r = path.relative(this.folder, u.fsPath); return r && !r.startsWith('..') && !path.isAbsolute(r) ? r.replace(/\\/g, '/') : null; }
  at(file, hash) { return vscode.Uri.from({ scheme: 'onyx-copy', path: '/' + file, query: hash || 'none' }); }
  original(u) { if (u.scheme !== 'file' || !this.before) return null; const n = this.name(u), f = n && this.files.find(x => x.file === n); return f && f.kind !== 'new' ? this.at(n, this.before) : null; }
  // the newest piece of work that changed something and has a copy from before it began
  async look() {
    if (this.busy) { this.again = true; return; } this.busy = true;
    try {
      const chats = await this.layers.read(this.folder), open = this.isOpen(); const turns = chats.flatMap(c => c.turns.map(t => ({ t, going: c.turns[c.turns.length - 1] === t && open.some(s => s.id === c.id && s.state !== 'rests') }))).sort((a, b) => b.t.at - a.t.at).slice(0, 25); let found = null; const now = this.copies.checks[this.copies.checks.length - 1];
      if (now) for (const { t, going } of turns) { const s = this.copies.sides(t.at, t.end, going, t.first); if (!s) continue; const mine = await this.copies.changes(s); if (!mine.length) continue; const names = new Set(mine.map(f => f.file)); found = { t, before: s.before, files: (await this.copies.changes({ before: s.before, after: now.hash })).filter(f => names.has(f.file)) }; break; }
      this.before = found && found.before; this.files = found ? found.files : []; if (found) { const w = found.t.words.replace(/\s+/g, ' '); this.group.label = `Changed after “${w.length > 60 ? w.slice(0, 60).trimEnd() + '…' : w}”`; }
      this.group.resourceStates = this.files.map(f => { const uri = vscode.Uri.file(path.join(this.folder, f.file)); return { resourceUri: uri, contextValue: f.kind, command: { command: 'onyx.trail.open', title: 'Before and after', arguments: [{ resourceUri: uri }] }, decorations: { strikeThrough: f.kind === 'gone', tooltip: f.kind === 'new' ? 'New' : f.kind === 'gone' ? 'Deleted' : `${f.plus} lines added, ${f.minus} removed` } }; }); this.scm.count = this.files.length; vscode.commands.executeCommand('setContext', 'onyx.changed', this.files.filter(f => f.kind !== 'gone').map(f => vscode.Uri.file(path.join(this.folder, f.file)).fsPath));
    } catch (e) { console.error('onyx trail', e.said || e); } finally { this.busy = false; if (this.again) { this.again = false; this.look(); } }
  }
  find(r) { const u = (r && r.resourceUri) || (vscode.window.activeTextEditor && vscode.window.activeTextEditor.document.uri); const n = u && u.scheme === 'file' && this.name(u); return n ? { n, u, f: this.files.find(x => x.file === n) } : null; }
  openOne(r) {
    const x = this.find(r); if (!x) return; if (!x.f) return vscode.window.showInformationMessage(this.copies.why || (this.before ? 'Claude’s last work didn’t change this file.' : 'There is nothing to compare with yet. Copies are made while Claude works with Onyx Code open.'));
    return vscode.commands.executeCommand('vscode.diff', this.at(x.n, x.f.kind === 'new' ? null : this.before), x.f.kind === 'gone' ? this.at(x.n, null) : x.u, `${path.basename(x.n)}: before and now`, { preview: true });
  }
}
module.exports = { Trail };
