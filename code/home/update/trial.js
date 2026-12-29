// Starts a new version where nobody sees it, with an empty user but our look, Home and Claude, and looks whether everything is there.
const fs = require('fs'), path = require('path'), { spawn } = require('child_process'); const { MARK, said, stopped, plain } = require('./get'); const wait = ms => new Promise(r => setTimeout(r, ms));

// the big files of the add-ons are not copied: they get a second name, which costs nothing, and only that name is deleted afterwards. Small ones are real copies, for the editor may write into them
function lend(from, to) { fs.mkdirSync(to, { recursive: true }); for (const e of fs.readdirSync(from, { withFileTypes: true })) { const a = path.join(from, e.name), b = path.join(to, e.name); if (e.isDirectory()) lend(a, b); else if (e.isFile()) try { if (fs.statSync(a).size < 1e6) throw 0; fs.linkSync(a, b); } catch { fs.copyFileSync(a, b); } } }

// a program made with Electron puts itself into the Start menu when it shows its first notification. Yours must not lead to the trial afterwards
const START = path.join(process.env.APPDATA || '', 'Microsoft', 'Windows', 'Start Menu', 'Programs', 'Onyx Code.lnk'), bytes = f => { try { return fs.readFileSync(f); } catch { return null; } };
function keepLink(dir, file = START) { const had = bytes(file), leads = b => !!b && ['utf16le', 'latin1'].some(c => b.toString('latin1').toLowerCase().includes(Buffer.from(dir, c).toString('latin1').toLowerCase())); return () => { if (!leads(bytes(file)) || leads(had)) return false; if (had) fs.writeFileSync(file, had); else fs.rmSync(file, { force: true }); return true; }; }

// what the window must have
const LOOK = `(() => { const q = s => document.querySelector(s), l = []; const w = q('.monaco-workbench'); if (!w || !q('.part.statusbar') || !q('.part.editor')) return null; const link = q('link[href*="onyx.css"]'); let rules = 0; try { rules = link.sheet.cssRules.length; } catch { }
  if (rules < 30) l.push('our stylesheet isn’t loaded'); if (!q('.onyx-bar')) l.push('our script doesn’t run'); if (!/onyx-home/.test(w.className)) l.push('the Onyx colours aren’t used'); if (!w.matches('.modern-ui.floating-panels')) l.push('the panels don’t float'); const t = q('.part.titlebar'); if (!t || t.offsetHeight < 38) l.push('the title bar isn’t ours'); if (t && !t.querySelector('.command-center')) l.push('the search field at the top is missing');
  for (const e of [document.documentElement, document.body, w]) if (!/^(rgba\\(.*, 0(\\.\\d+)?\\)|transparent)$/.test(getComputedStyle(e).backgroundColor)) { l.push('something is painted over the glass'); break; } const n = [...document.querySelectorAll('.notification-toast, .notification-list-item')].map(x => x.innerText).find(x => /corrupt|not start|failed to|cannot activate|can’t activate/i.test(x)); if (n) l.push('it says: ' + n.replace(/\\s+/g, ' ').slice(0, 200)); return l; })()`;
const HOME = `(() => { const h = document.getElementById('home'); return h && h.innerText.trim().length > 5 ? 'home' : undefined; })()`, CLAUDE = `document.querySelector('link[href*="anthropic.claude-code"]') ? (document.getElementById('onyx') && document.body.innerText.trim().length > 5 ? 'claude' : 'plain') : undefined`;

class Eyes {
  constructor(port) { this.port = port; this.n = 0; this.asked = new Map(); this.on = new Map(); }
  async open() { const v = await (await fetch(`http://127.0.0.1:${this.port}/json/version`, { signal: AbortSignal.timeout(5000) })).json(); this.ws = new WebSocket(v.webSocketDebuggerUrl); await new Promise((ok, no) => { this.ws.onopen = ok; this.ws.onerror = () => no(new Error('no connection')); }); this.ws.onmessage = m => { const d = JSON.parse(m.data), a = this.asked.get(d.id); if (a) { this.asked.delete(d.id); d.error ? a[1](new Error(d.error.message)) : a[0](d.result); } }; this.ws.onclose = () => { for (const a of this.asked.values()) a[1](new Error('it closed')); this.asked.clear(); }; }
  call(method, params = {}, sessionId) { return new Promise((ok, no) => { const id = ++this.n; this.asked.set(id, [ok, no]); setTimeout(() => { if (this.asked.delete(id)) no(new Error('no answer')); }, 8000); try { this.ws.send(JSON.stringify({ id, method, params, sessionId })); } catch (e) { no(e); } }); }
  async at(t) { if (!this.on.has(t.targetId)) this.on.set(t.targetId, (await this.call('Target.attachToTarget', { targetId: t.targetId, flatten: true })).sessionId); return this.on.get(t.targetId); }
  async all() { return (await this.call('Target.getTargets', { filter: [{ type: 'browser', exclude: true }, {}] })).targetInfos; }
  async ask(t, js) { const s = await this.at(t), r = await this.call('Runtime.evaluate', { expression: js, returnByValue: true }, s); return r.exceptionDetails ? undefined : r.result.value; }
  // a page of an add-on is a page in a page in a page
  async within(t, js) { const s = await this.at(t), l = [], { frameTree } = await this.call('Page.getFrameTree', {}, s), walk = q => { l.push(q.frame.id); (q.childFrames || []).forEach(walk); }; walk(frameTree); for (const frameId of l) try { const w = await this.call('Page.createIsolatedWorld', { frameId }, s), r = await this.call('Runtime.evaluate', { expression: js, contextId: w.executionContextId, returnByValue: true }, s); if (!r.exceptionDetails && r.result.value !== undefined && r.result.value !== null) return r.result.value; } catch { } }
  async picture(t, file) { const r = await this.call('Page.captureScreenshot', { format: 'png' }, await this.at(t)); fs.writeFileSync(file, Buffer.from(r.data, 'base64')); }
}

// add-ons: folders to lend; settings: the user's own file, so that the look is tried the way it is used
async function trial({ dir, helper, addons, settings, picture, signal, most = 120000 }) {
  const data = path.join(dir, 'data'), user = path.join(data, 'user-data'); if (fs.existsSync(data)) throw said('There is data in the new version already.'); fs.mkdirSync(path.join(user, 'User'), { recursive: true }); fs.writeFileSync(path.join(data, MARK), 'This data is only from a trial and can be deleted.');
  let p = null, eyes = null; const l = [], back = keepLink(dir); try {
    for (const a of addons) lend(a, path.join(data, 'extensions', path.basename(a))); fs.writeFileSync(path.join(data, 'argv.json'), '{\n\t"enable-proposed-api": ["onyx.home"]\n}\n'); let own = ''; try { own = fs.readFileSync(settings, 'utf8').trim(); JSON.parse(own); } catch { own = '{ "workbench.colorTheme": "Onyx", "workbench.iconTheme": "onyx-icons", "workbench.experimental.modernUI": true }'; }
    fs.writeFileSync(path.join(user, 'User', 'settings.json'), JSON.stringify({ ...JSON.parse(own), 'extensions.autoUpdate': false, 'extensions.autoCheckUpdates': false, 'extensions.ignoreRecommendations': true, 'update.mode': 'none', 'telemetry.telemetryLevel': 'off', 'security.workspace.trust.enabled': false, 'onyx.homeOnStart': true }));
    const env = {}; for (const k of Object.keys(process.env)) if (!/^(ELECTRON_|VSCODE_|CLAUDE|CURSOR)/i.test(k)) env[k] = process.env[k]; env.ONYX_TRIAL = '1'; env.CLAUDE_CONFIG_DIR = path.join(data, 'claude'); fs.mkdirSync(env.CLAUDE_CONFIG_DIR); const empty = path.join(data, 'empty'); fs.mkdirSync(empty);
    p = spawn(helper, ['trial', path.join(dir, 'Onyx Code.exe'), '-n', '--remote-debugging-port=0', '--disable-features=CalculateNativeWinOcclusion', empty], { env, windowsHide: true, stdio: ['pipe', 'pipe', 'ignore'] }); let word = '', gone = false; p.stdout.on('data', d => word += d); p.on('error', e => { word = e.message; gone = true; }); p.on('exit', () => gone = true); p.stdin.on('error', () => { });
    const end = Date.now() + most, file = path.join(user, 'DevToolsActivePort'); let look = null, home = false, claude = null, page = null, seen = 0, was = '', since = 0;
    while (Date.now() < end) {
      if (signal && signal.aborted) throw stopped(); if (gone) { l.push('it doesn’t start' + (/^no/.test(word) ? ` (${word.trim()})` : '')); break; } await wait(700);
      try {
        if (!eyes) { const port = +fs.readFileSync(file, 'utf8').split('\n')[0]; if (!port) continue; const e = new Eyes(port); await e.open(); eyes = e; } const all = await eyes.all(); page = all.find(t => t.type === 'page' && /workbench\.html/.test(t.url)); if (!page) continue; look = await eyes.ask(page, LOOK) || null;
        for (const t of all) if (t.type === 'iframe' && /^vscode-webview:/.test(t.url)) { if (!home) home = await eyes.within(t, HOME) === 'home'; if (claude !== 'claude') claude = await eyes.within(t, CLAUDE) || claude; }
      } catch { if (eyes && eyes.ws.readyState > 1) { eyes = null; } continue; } // it is still starting
      if (look && !look.length && home && claude === 'claude' && ++seen > 2) break; // three times in a row, so that a message that comes late is seen too
      const now = JSON.stringify([look, home, claude]); if (now !== was) { was = now; since = Date.now(); } else if (look && Date.now() - since > 40000) break; // nothing more is coming
    }
    if (!l.length) { if (!look) l.push('no window came up'); else l.push(...look); if (look && !home) l.push('Home stays empty'); if (look && claude !== 'claude') l.push(claude ? 'our style isn’t on Claude’s page' : 'Claude doesn’t open'); } if (picture && eyes && page) await eyes.picture(page, picture).catch(() => { });
    if (page && eyes) await Promise.race([eyes.call('Browser.close').catch(() => { }), wait(3000)]);
  } finally { if (eyes) try { eyes.ws.close(); } catch { } if (p) { p.stdin.end(); await Promise.race([new Promise(r => p.exitCode !== null ? r() : p.once('exit', r)), wait(12000)]); } try { back(); } catch { } await plain.promises.rm(data, { recursive: true, force: true, maxRetries: 20, retryDelay: 400 }); }
  return l;
}
module.exports = { trial, keepLink };
