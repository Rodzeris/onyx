// Speaks with the helper program: it holds one window of another app under the tab and sends its picture.
const { spawn, execFile } = require('child_process'), path = require('path'); const EXE = path.join(__dirname, 'onyx-window.exe');

// every window there is, the front one first
const list = editor => new Promise((ok, no) => execFile(EXE, ['list', String(editor)], { windowsHide: true, maxBuffer: 1 << 26, timeout: 15000 }, (e, o) => { if (e) return no(e); try { ok(JSON.parse(o)); } catch (x) { no(x); } }));

// the next window of what is about to be started. The helper sees it the moment it appears
class Next {
  constructor(editor, dir, all) { let t = Buffer.alloc(0); this.c = spawn(EXE, ['wait', String(editor), dir, ...(all ? ['all'] : [])], { windowsHide: true }); this.c.stdin.on('error', () => { }); this.ready = new Promise(ok => { this.isReady = ok; }); this.found = new Promise(ok => { const end = v => { this.isReady(); ok(v); }; this.c.on('error', () => end(null)); this.c.on('close', () => end(null)); this.c.stdout.on('data', d => { t = Buffer.concat([t, d]); while (t.length >= 4 && t.length >= 4 + t.readUInt32LE(0)) { const n = t.readUInt32LE(0), m = JSON.parse(t.subarray(5, 4 + n)); t = t.subarray(4 + n); if (m.is === 'ready') this.isReady(); if (m.is === 'found') end(m); } }); }); }
  pid(n) { if (n) this.c.stdin.write(`pid ${n}\n`); } stop() { this.c.stdin.end(); }
}

class Link {
  constructor(window, editor, on, young) {
    this.window = window; this.on = on; const c = this.c = spawn(EXE, ['show', String(window), String(editor), ...(young ? ['young'] : [])], { windowsHide: true }); let have = [], size = 0, need = 4; c.stdin.on('error', () => { }); c.on('error', e => this.done(e.message));
    c.stdout.on('data', d => { have.push(d); size += d.length; while (size >= need) { const b = have.length > 1 ? Buffer.concat(have) : have[0], n = b.readUInt32LE(0); if (b.length < 4 + n) { have = [b]; need = 4 + n; return; } this.hear(String.fromCharCode(b[4]), b.subarray(5, 4 + n)); have = [b.subarray(4 + n)]; size = have[0].length; need = 4; } });
    c.on('close', code => this.done(code ? 'code ' + code : null));
  }
  hear(kind, d) {
    if (this.over) return; if (kind === 'p') return this.on.squares(new Uint8Array(d.subarray(3))); if (kind === 'i') { const w = this.asks; this.asks = null; if (w) w(d.length > 3 ? Buffer.from(d.subarray(3)) : null); return; }
    const m = JSON.parse(d.toString()); if (m.is === 'before') this.was = m.was; if (m.is === 'gone') { this.gone = true; this.done(null, m); return; } this.on.word(m);
  }
  // a helper that was killed can't bring the window back itself
  done(why, m) { if (this.over) return; this.over = true; if (this.asks) this.asks(null); if (why && this.was && !this.gone) execFile(EXE, ['back', this.window, this.was], { windowsHide: true }, () => { }); this.on.over(why, m); }
  say(line) { if (!this.over) this.c.stdin.write(line + '\n'); }
  picture() { return new Promise((ok, no) => { if (this.over) return no(new Error('The window isn’t there any more.')); this.asks = b => { clearTimeout(t); b ? ok(b) : no(new Error('Windows gave no picture of it.')); }; const t = setTimeout(() => this.asks && this.asks(null), 5000); this.say('picture'); }); }
  close(front) { if (this.over) return; if (front) this.say('give'); this.over = true; this.c.stdin.end(); }
}
module.exports = { Link, Next, list, EXE };
