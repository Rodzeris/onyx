// "Show Claude": a picture of what is on the page, its address and what went wrong there, put into a new chat. You add the words and send it yourself.
const vscode = require('vscode'), fs = require('fs'), path = require('path');

// a Claude chat already stands somewhere: the new one goes next to it, not into yet another column
const beside = () => { const g = vscode.window.tabGroups.all.find(g => g.tabs.some(t => t.input && /claude/i.test(t.input.viewType || ''))); return g ? g.viewColumn : vscode.ViewColumn.Beside; };
// pages of our own previews have an address nobody can read: only the file is left of it
const plain = t => String(t).replace(/http:\/\/[0-9a-f]{24}\.localhost:\d+\//g, '');

class Show {
  constructor(context) {
    this.dir = path.join(context.globalStorageUri.fsPath, 'shown');
    context.subscriptions.push(vscode.commands.registerCommand('onyx.show', () => vscode.window.withProgress({ location: vscode.ProgressLocation.Window, title: 'Taking a picture for Claude' }, () => this.page()).then(undefined, e => vscode.window.showErrorMessage('The picture couldn’t be taken: ' + (e.message || e)))));
  }
  // the picture stays on this PC; the newest twenty are kept
  async give(png, words) {
    await fs.promises.mkdir(this.dir, { recursive: true }); const f = path.join(this.dir, `${new Date().toISOString().replace(/[:.]/g, '-').slice(0, 19)}.png`); await fs.promises.writeFile(f, png);
    for (const old of (await fs.promises.readdir(this.dir)).filter(n => n.endsWith('.png')).sort().slice(0, -20)) await fs.promises.unlink(path.join(this.dir, old)).catch(() => { });
    await vscode.commands.executeCommand('claude-vscode.editor.open', undefined, `@"${f.replace(/\\/g, '/')}" ${words}\n\n`, beside()); return f;
  }
  async page() {
    const tab = vscode.window.activeBrowserTab; if (!tab) return vscode.window.showInformationMessage('Open a page in the browser first.'); const s = await tab.startCDPSession(); let n = 0; const wait = new Map(), wrong = [], add = t => { t = plain(t).replace(/\s+/g, ' ').trim().slice(0, 300); if (t && !wrong.includes(t)) wrong.push(t); };
    const l = s.onDidReceiveMessage(m => {
      if (m.id && wait.has(m.id)) { const [ok, no] = wait.get(m.id); wait.delete(m.id); return m.error ? no(new Error(m.error.message)) : ok(m.result || {}); } const p = m.params || {};
      if (m.method === 'Runtime.exceptionThrown') { const d = p.exceptionDetails || {}; add(`${(d.exception && d.exception.description || d.text || '').split('\n').slice(0, 2).join(' ')}${d.url ? ` (${d.url}:${d.lineNumber + 1})` : ''}`); }
      if (m.method === 'Runtime.consoleAPICalled' && p.type === 'error') add((p.args || []).map(a => a.value !== undefined ? a.value : a.description || a.type).join(' '));
      if (m.method === 'Log.entryAdded' && p.entry && p.entry.level === 'error') add(`${p.entry.text}${p.entry.url ? ` (${p.entry.url})` : ''}`);
    });
    const call = (method, params = {}, sessionId) => new Promise((ok, no) => { const id = ++n, t = setTimeout(() => { wait.delete(id); no(new Error('the page didn’t answer.')); }, 8000), end = f => x => { clearTimeout(t); f(x); }; wait.set(id, [end(ok), end(no)]); s.sendMessage({ id, method, params, ...(sessionId ? { sessionId } : {}) }).then(undefined, end(no)); });
    const title = tab.title.replace(` (${tab.url})`, '').replace(/\s+/g, ' ').slice(0, 80);
    try {
      const { targetInfos } = await call('Target.getTargets'), t = targetInfos.find(t => t.type === 'page') || targetInfos[0]; if (!t) throw new Error('the page isn’t there.'); const { sessionId } = await call('Target.attachToTarget', { targetId: t.targetId, flatten: true });
      await Promise.all([call('Runtime.enable', {}, sessionId), call('Log.enable', {}, sessionId)]).catch(() => { }); const { data } = await call('Page.captureScreenshot', { format: 'png' }, sessionId); await new Promise(r => setTimeout(r, 150));
      return await this.give(Buffer.from(data, 'base64'), `This is ${title ? `“${title}”, ` : ''}${plain(tab.url).slice(0, 500)} as it looks now.${wrong.length ? '\nThe page reports:\n' + wrong.slice(0, 12).map(w => '- ' + w).join('\n') : ''}`);
    } finally { l.dispose(); s.close().then(undefined, () => { }); }
  }
}
module.exports = { Show, beside };
