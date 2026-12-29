// The bar that floats in the editor: ask or say what should change, at marked lines too, or Keep and Undo after a change. Over it, the panel with Claude's words.
// It is drawn by app/onyx.js. The two talk through signs in the status bar that nobody sees: their text says what to show, a click on them runs the command.
const vscode = require('vscode');
class Bar {
  constructor(context, edits) {
    this.edits = edits; const sign = (id, command) => { const s = vscode.window.createStatusBarItem(id, vscode.StatusBarAlignment.Right, -1000); s.name = 'Onyx: floating bar'; s.command = command; s.text = id.split('.').pop(); s.show(); context.subscriptions.push(s); return s; };
    this.here = sign('onyx.here', 'onyx.edit'); sign('onyx.keep', 'onyx.edit.keep'); sign('onyx.undo', 'onyx.edit.undo'); sign('onyx.compare', 'onyx.edit.compare'); sign('onyx.next', 'onyx.edit.next');
    this.said = sign('onyx.said', 'onyx.said.close'); this.said.text = '-'; sign('onyx.tochat', 'onyx.said.chat'); this.go = Array.from({ length: 12 }, (_, i) => { const s = sign('onyx.go' + i, { command: 'onyx.said.go', title: 'Open', arguments: [i] }); s.hide(); return s; }); edits.onChange = () => { this.tell(); this.talk(); };
    context.subscriptions.push(vscode.window.onDidChangeTextEditorSelection(e => { if (e.textEditor === vscode.window.activeTextEditor) this.tell(); }), vscode.window.onDidChangeActiveTextEditor(() => this.tell()), vscode.workspace.onDidChangeConfiguration(e => { if (e.affectsConfiguration('onyx.bar')) this.tell(); })); this.tell();
  }
  state() {
    const e = vscode.window.activeTextEditor, how = vscode.workspace.getConfiguration('onyx').get('bar') || 'always'; if (!e || how === 'off' || this.edits.box || !/^(file|untitled)$/.test(e.document.uri.scheme)) return 'off'; const at = e.viewColumn || 1, open = this.edits.open.get(e.document.uri.toString()); if (open) { const l = this.edits.list(); return `review:${at}:${l.reduce((n, x) => n + this.edits.count(x), 0)}:${l.length}`; }
    const s = e.selection; if (s.start.line === s.end.line && s.start.character === s.end.character) return how === 'always' ? `file:${at}` : 'off'; const last = s.end.character === 0 && s.end.line > s.start.line ? s.end.line - 1 : s.end.line, n = last - s.start.line + 1, whole = s.start.character <= e.document.lineAt(s.start.line).firstNonWhitespaceCharacterIndex && (s.end.line > s.start.line || s.end.character >= e.document.lineAt(last).text.trimEnd().length);
    return n > 1 || whole ? `lines:${at}:${n}:${s.start.line}-${s.end.line}` : how === 'always' ? `line:${at}` : 'off';
  }
  // the words go over as one word without any sign the status bar would read
  talk() { const s = this.edits.said, t = s ? encodeURIComponent(JSON.stringify({ q: s.words, a: s.text, going: s.going, p: s.places.map(p => p.word), n: s.n })) : '-'; if (t === this.said.text) return; this.go.forEach((g, i) => s && s.places[i] ? g.show() : g.hide()); this.said.text = t; }
  tell() { const t = this.state(); if (t !== this.was) { this.was = t; this.here.text = t; } }
}
module.exports = { Bar };
