// Reads Claude Code's own chat files and turns them into layers: one for every message the user sent.
// Files only grow, so each one is read from where the last reading stopped.
const fs = require('fs'), path = require('path'), os = require('os');
const CLAUDE = process.env.CLAUDE_CONFIG_DIR || path.join(os.homedir(), '.claude');
const FORM = 6;
// some chats are gigabytes long: of those only the newest part is read, and less of it when no project is open
const MOST = 200e6, LITTLE = 6e6;
const nameOf = folder => folder.replace(/[^a-zA-Z0-9]/g, '-');

// what the editor and the app put around the user's own words
const AROUND = ['ide_opened_file', 'ide_selection', 'ide_diagnostics', 'browser_instruction', 'system-reminder', 'command-message', 'command-args', 'command-name', 'local-command-stdout', 'local-command-caveat', 'pasted_content'];
const around = new RegExp(AROUND.map(t => `<${t}[^>]*>[\\s\\S]*?</${t}[^>]*>`).join('|'), 'g');
function ownWords(content) {
  const s = typeof content === 'string' ? content : Array.isArray(content) && !content.some(c => c.type === 'tool_result') ? content.filter(c => c.type === 'text').map(c => c.text).join('\n') : null;
  return s === null ? null : s.replace(around, ' ').replace(/\[Image:[^\]]*\]/g, ' ').replace(/[ \t]+/g, ' ').replace(/\s*\n\s*/g, '\n').trim();
}

function take(line, chat) {
  let o; try { o = JSON.parse(line); } catch { return; }
  if (o.isSidechain) return;
  if (o.cwd && (!chat.cwd || !chat.sure)) { chat.sure = nameOf(o.cwd).toLowerCase() === chat.dir.toLowerCase(); if (chat.sure || !chat.cwd) chat.cwd = o.cwd; } // work may begin in a folder inside the project
  if (o.type === 'ai-title' || o.type === 'custom-title') { if (o.type === 'custom-title') chat.named = o.customTitle; else chat.title = o.aiTitle; return; }
  const at = Date.parse(o.timestamp); const last = chat.turns[chat.turns.length - 1];
  if (o.type === 'user') {
    if (o.isMeta || o.isCompactSummary || (o.origin && o.origin.kind !== 'human')) return;
    const words = ownWords(o.message && o.message.content);
    if (words === null || (!o.origin && /^</.test(words))) return;
    if (!at || (last && last.id === o.uuid)) return;
    chat.turns.push({ id: o.uuid, at, end: at, steps: 0, words: words.slice(0, 600) || 'A picture' });
  } else if (o.type === 'assistant' && last && at) {
    last.end = Math.max(last.end, at);
    for (const c of (o.message && Array.isArray(o.message.content) ? o.message.content : [])) if (c.type === 'tool_use') { last.steps++; last.first = last.first || at; }
  }
}

async function readOn(file, chat) {
  let cutLine = chat.read > 0 && chat.read === chat.from;
  const h = await fs.promises.open(file, 'r');
  try {
    const block = Buffer.allocUnsafe(1 << 20); let parts = [], at = chat.read;
    for (;;) {
      const { bytesRead: n } = await h.read(block, 0, block.length, at); if (!n) break; at += n; let from = 0;
      for (;;) {
        const i = block.subarray(0, n).indexOf(10, from);
        if (i < 0) { parts.push(Buffer.from(block.subarray(from, n))); break; }
        const end = block.subarray(from, i); const whole = parts.length ? Buffer.concat([...parts, end]) : end;
        parts = []; chat.read = at - n + i + 1; if (cutLine) cutLine = false; else take(whole.toString('utf8'), chat); from = i + 1;
      }
    }
  } finally { await h.close(); }
}

class Layers {
  constructor(store) { this.file = path.join(store, 'layers.json'); this.chats = {}; try { const k = JSON.parse(fs.readFileSync(this.file, 'utf8')); if (k.form === FORM) this.chats = k.chats; } catch { } }
  // folder = the project that is open, or null for all of them
  read(folder) { return this.busy = (this.busy || Promise.resolve()).catch(() => { }).then(() => this._read(folder)); }
  async _read(folder) {
    const root = path.join(CLAUDE, 'projects'); let dirs = []; const seen = new Set(); let grew = false;
    try { dirs = (await fs.promises.readdir(root, { withFileTypes: true })).filter(d => d.isDirectory()).map(d => d.name); } catch { }
    if (folder) { const want = nameOf(folder).toLowerCase(); dirs = dirs.filter(d => d.toLowerCase() === want); }
    for (const d of dirs) for (const f of await fs.promises.readdir(path.join(root, d)).catch(() => [])) {
      if (!f.endsWith('.jsonl')) continue; const file = path.join(root, d, f), key = d + '/' + f; seen.add(key);
      let size; try { size = (await fs.promises.stat(file)).size; } catch { continue; }
      const first = Math.max(0, size - (folder ? MOST : LITTLE)); let c = this.chats[key]; if (!c || c.read > size || c.from > first) c = this.chats[key] = { id: f.slice(0, -6), dir: d, from: first, read: first, turns: [] };
      if (c.read < size) { const was = c.read; await readOn(file, c).catch(() => { }); grew = grew || c.read !== was; }
    }
    for (const k of Object.keys(this.chats)) if (!seen.has(k) && (!folder || dirs.includes(this.chats[k].dir))) { delete this.chats[k]; grew = true; }
    if (grew) { await fs.promises.mkdir(path.dirname(this.file), { recursive: true }); await fs.promises.writeFile(this.file, JSON.stringify({ form: FORM, chats: this.chats })).catch(() => { }); }
    return Object.entries(this.chats).filter(([k]) => seen.has(k)).map(([, c]) => c).filter(c => c.turns.length);
  }
}

// which chats are open right now, and whether Claude is at work in them
function open() {
  const dir = path.join(CLAUDE, 'sessions'), all = []; let names = []; try { names = fs.readdirSync(dir); } catch { }
  for (const n of names) if (/^\d+\.json$/.test(n)) try {
    const s = JSON.parse(fs.readFileSync(path.join(dir, n), 'utf8')); process.kill(s.pid, 0);
    all.push({ pid: s.pid, id: s.sessionId, folder: s.cwd, name: s.name, state: s.status === 'waiting' ? 'asks' : s.status === 'busy' || s.status === 'shell' ? 'works' : 'rests' });
  } catch { }
  return all;
}

// the notes Claude keeps about a project, in the words of its own index
async function notes(folder) {
  const root = path.join(CLAUDE, 'projects'); const want = nameOf(folder).toLowerCase();
  const d = (await fs.promises.readdir(root).catch(() => [])).find(x => x.toLowerCase() === want); if (!d) return [];
  const dir = path.join(root, d, 'memory'); const s = await fs.promises.readFile(path.join(dir, 'MEMORY.md'), 'utf8').catch(() => ''); const out = [];
  for (const m of s.matchAll(/^- \[([^\]]+)\]\(([^)]+)\)\s*(?:[—–-]+\s*(.*))?$/gm)) { const file = path.resolve(dir, m[2]); if (file.startsWith(dir + path.sep) && fs.existsSync(file)) out.push({ title: m[1], about: m[3] || '', file }); }
  return out;
}
module.exports = { Layers, open, notes, nameOf, CLAUDE };
