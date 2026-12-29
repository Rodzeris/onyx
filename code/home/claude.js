// Claude Code's own program, asked from the editor with your own sign-in and without any tools: it can only answer with text.
// once: one question, one answer. Warm: a program that is already awake, for answers that must come within a second (Tab).
const fs = require('fs'), path = require('path'), os = require('os'), { spawn } = require('child_process');
const program = () => { let x = null; try { x = require('vscode').extensions.getExtension('anthropic.claude-code'); } catch { } const dir = x ? x.extensionPath : process.env.ONYX_CLAUDE; if (!dir) return null; const f = path.join(dir, 'resources', 'native-binary', process.platform === 'win32' ? 'claude.exe' : 'claude'); return fs.existsSync(f) ? f : null; };
const clean = () => { const env = {}; for (const k of Object.keys(process.env)) if (!/^(ELECTRON_|VSCODE_|CLAUDE_CODE_|CLAUDECODE)/i.test(k)) env[k] = process.env[k]; return env; };
const BASE = ['-p', '--tools', '', '--strict-mcp-config', '--disable-slash-commands', '--no-session-persistence'];
const stopped = () => Object.assign(new Error('Stopped'), { stopped: true });

function once(system, prompt, { signal, folder, model } = {}) {
  return new Promise((ok, no) => {
    const exe = program(); if (!exe) return no(new Error('The Claude Code add-on isn’t installed.'));
    const p = spawn(exe, [...BASE, '--output-format', 'json', '--setting-sources', 'user', '--system-prompt', system, ...(model ? ['--model', model] : [])], { cwd: folder || undefined, env: clean(), windowsHide: true });
    let out = '', err = ''; if (signal) signal.onCancellationRequested(() => { p.kill(); no(stopped()); });
    p.stdout.on('data', d => out += d); p.stderr.on('data', d => err += d); p.on('error', no); p.stdin.on('error', () => { }); p.stdin.end(prompt);
    p.on('close', code => { let r = null; try { r = JSON.parse(out); } catch { } if (!r || r.is_error || code) return no(new Error((r && r.result) || err.trim().split('\n').pop() || 'Claude gave no answer.')); ok(String(r.result)); });
  });
}

// One question, for which Claude may read in one folder first. deny: what it must not read. Its steps and its words are told as they come.
function lookAround(system, prompt, { signal, folder, model, deny = [], onTool = () => { }, onText = () => { } } = {}) {
  return new Promise((ok, no) => {
    const exe = program(); if (!exe) return no(new Error('The Claude Code add-on isn’t installed.')); const may = folder ? 'Read,Grep,Glob' : '';
    const p = spawn(exe, ['-p', '--restricted', '--tools', may, ...(may ? ['--allowedTools', may] : []), '--permission-mode', 'dontAsk', '--strict-mcp-config', '--disable-slash-commands', '--no-session-persistence', '--output-format', 'stream-json', '--verbose', '--include-partial-messages', '--settings', JSON.stringify({ permissions: { deny } }), '--system-prompt', system, ...(model ? ['--model', model] : [])], { cwd: folder || os.tmpdir(), env: clean(), windowsHide: true });
    let buf = '', err = '', text = '', end = null; if (signal) signal.onCancellationRequested(() => { p.kill(); no(stopped()); }); p.on('error', no); p.stdin.on('error', () => { }); p.stdin.end(prompt); p.stderr.on('data', d => err = (err + d).slice(-600)); p.stdout.setEncoding('utf8');
    const hear = m => { if (m.type === 'result') end = m; else if (m.type === 'assistant') { for (const b of (m.message && m.message.content) || []) if (b.type === 'tool_use') onTool(b.name, b.input); } else if (m.type === 'stream_event' && !m.parent_tool_use_id) { const e = m.event || {}; if (e.type === 'message_start') text = ''; else if (e.type === 'content_block_delta' && e.delta && e.delta.type === 'text_delta') { text += e.delta.text; onText(text); } } };
    p.stdout.on('data', d => { buf += d; let i; while ((i = buf.indexOf('\n')) >= 0) { const l = buf.slice(0, i); buf = buf.slice(i + 1); if (l.startsWith('{')) { let m; try { m = JSON.parse(l); } catch { continue; } hear(m); } } });
    p.on('close', () => { if (!end || end.is_error || typeof end.result !== 'string') return no(new Error((end && end.result) || err.trim().split('\n').pop() || 'Claude gave no answer.')); ok(end.result); });
  });
}

// One question at a time; a newer one takes the place of the one before. After a few answers a fresh program takes over, so the talk never grows long.
class Warm {
  constructor({ system, model, rounds = 8, idle = 180000, onUse = () => { } }) { Object.assign(this, { system, model, rounds, idle, onUse }); this.now = null; this.next = null; this.wait = null; }
  wake() { clearTimeout(this.sleepy); this.sleepy = setTimeout(() => this.rest(), this.idle); if (this.sleepy.unref) this.sleepy.unref(); if (!this.now) { this.now = this.next || this.begin(); this.next = null; } return this.now; }
  rest() { clearTimeout(this.sleepy); for (const c of [this.now, this.next]) if (c) this.end(c); this.now = this.next = null; if (this.wait) { this.wait.no(stopped()); this.wait = null; } }
  end(c) { c.over = true; try { c.p.stdin.end(); c.p.kill(); } catch { } }
  begin() {
    const exe = program(); if (!exe) throw new Error('The Claude Code add-on isn’t installed.');
    const p = spawn(exe, [...BASE, '--input-format', 'stream-json', '--output-format', 'stream-json', '--verbose', '--safe-mode', '--system-prompt', this.system, '--model', this.model()], { cwd: os.tmpdir(), env: clean(), windowsHide: true }), c = { p, done: 0, job: null, err: '' }; let buf = '';
    p.stdin.on('error', () => { }); p.stderr.on('data', d => c.err = (c.err + d).slice(-600));
    p.stdout.on('data', d => { buf += d; let i; while ((i = buf.indexOf('\n')) >= 0) { const line = buf.slice(0, i); buf = buf.slice(i + 1); if (line.startsWith('{')) { let m; try { m = JSON.parse(line); } catch { continue; } if (m.type === 'result') this.answered(c, m); } } });
    const gone = e => { if (c.over && !c.job) return; c.over = true; if (this.now === c) this.now = null; if (this.next === c) this.next = null; const j = c.job; c.job = null; if (j) j.no(new Error(e.message || c.err.trim().split('\n').pop() || 'Claude stopped.')); this.pump(); }; p.on('error', gone); p.on('close', () => gone({})); return c;
  }
  answered(c, m) {
    const j = c.job; c.job = null; c.done++; this.onUse({ usd: (m.total_cost_usd || 0) - (c.usd || 0) }); c.usd = m.total_cost_usd || 0;
    if (j) { if (j.left) j.no(stopped()); else if (m.is_error || typeof m.result !== 'string') j.no(new Error(m.result || 'Claude gave no answer.')); else j.ok(m.result); }
    if (c.done >= this.rounds && this.now === c) { this.end(c); this.now = this.next; this.next = null; } else if (c.done >= this.rounds - 2 && !this.next && this.now === c) try { this.next = this.begin(); } catch { }
    this.pump();
  }
  ask(text, signal) {
    return new Promise((ok, no) => {
      const j = { text, ok, no }; if (this.wait) this.wait.no(stopped()); this.wait = j;
      if (signal) signal.onCancellationRequested(() => { if (this.wait === j) { this.wait = null; no(stopped()); } else if (!j.left && this.now && this.now.job === j) this.leave(this.now); });
      try { this.pump(); } catch (e) { this.wait = null; no(e); }
    });
  }
  // the answer is not wanted any more: tell the program to stop writing
  leave(c) { c.job.left = true; c.p.stdin.write(JSON.stringify({ type: 'control_request', request_id: 'stop' + c.done, request: { subtype: 'interrupt' } }) + '\n'); }
  pump() { if (!this.wait) return; const c = this.wake(); if (c.job) { if (!c.job.left) this.leave(c); return; } const j = this.wait; this.wait = null; c.job = j; c.p.stdin.write(JSON.stringify({ type: 'user', message: { role: 'user', content: [{ type: 'text', text: j.text }] } }) + '\n'); }
}
module.exports = { program, once, lookAround, Warm, stopped };
