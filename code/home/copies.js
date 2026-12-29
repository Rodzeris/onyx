// Safety copies. A git store of our own, outside the project, keeps its text files as they were before and after each piece of work.
// The project's own git, if it has one, is never touched.
const fs = require('fs'), path = require('path'), { execFile } = require('child_process');
const MOST_FILES = 6000, MOST_BYTES = 1.5e6;
const SECRET = ['.env', '.env.*', '*.pem', '*.key', '*.pfx', '*.p12', '*.jks', '*.keystore', 'credentials*.json', 'secrets*.json', 'client_secret*.json', 'service-account*.json', 'google-services.json', 'GoogleService-Info.plist', 'key.properties', 'keystore.properties', '*.ppk', '.netrc', '.pypirc', '.npmrc', 'id_rsa*', 'id_ed25519*'];
// may this file never leave the computer, nor be copied?
const secret = name => SECRET.some(p => new RegExp('^' + p.replace(/[.]/g, '\\.').replace(/\*/g, '.*') + '$', 'i').test(name));
const LEAVE = ['.git', 'node_modules/', 'bin/', 'obj/', 'out/', 'dist/', 'target/', '.next/', '.gradle/', '.venv/', '__pycache__/', 'Pods/', 'DerivedData/',
  // secrets are not copied anywhere
  ...SECRET,
  ...'exe dll pdb lib so dylib node wasm class jar zip 7z rar gz tar vsix msi iso png jpg jpeg webp gif bmp tif tiff psd ico heic mp4 mov mkv webm mp3 wav flac ogg ttf otf woff woff2 pdf onnx bin dat db sqlite log'.split(' ').map(x => '*.' + x)];
const GIT = ['C:\\Program Files\\Git\\cmd\\git.exe', path.join(process.env.LOCALAPPDATA || '', 'Programs\\Git\\cmd\\git.exe')].find(f => fs.existsSync(f)) || 'git';

class Copies {
  constructor(store, folder, name) { this.folder = folder; this.dir = path.join(store, 'copies', name); this.git = path.join(this.dir, 'git'); this.list = path.join(this.dir, 'checks.txt'); this.why = null; this.line = Promise.resolve(); this.checks = []; this.ready = false; }
  run(args, input) {
    const env = {}; for (const k of Object.keys(process.env)) if (!/^GIT_/i.test(k)) env[k] = process.env[k];
    Object.assign(env, { GIT_DIR: this.git, GIT_WORK_TREE: this.folder, GIT_CONFIG_NOSYSTEM: '1', GIT_CONFIG_GLOBAL: 'NUL', GIT_TERMINAL_PROMPT: '0', GIT_OPTIONAL_LOCKS: '0' });
    const set = ['core.autocrlf=false', 'core.quotepath=false', 'core.longpaths=true', 'core.fsmonitor=false', 'core.hooksPath=NUL', 'user.name=Onyx', 'user.email=onyx@localhost', 'commit.gpgsign=false'].flatMap(s => ['-c', s]);
    return new Promise((ok, no) => { const p = execFile(GIT, [...set, '--literal-pathspecs', ...args], { cwd: this.folder, env, windowsHide: true, maxBuffer: 1 << 26, encoding: 'buffer' }, (e, out, err) => e ? no(Object.assign(e, { said: String(err) })) : ok(out)); if (input !== undefined) p.stdin.end(input); });
  }
  async start() {
    if (this.ready || this.why) return;
    try {
      if (!fs.existsSync(path.join(this.git, 'HEAD'))) { fs.mkdirSync(this.dir, { recursive: true }); await this.run(['init', '-q']); }
      fs.mkdirSync(path.join(this.git, 'info'), { recursive: true }); fs.writeFileSync(path.join(this.git, 'info', 'exclude'), LEAVE.join('\n') + '\n'); fs.writeFileSync(path.join(this.git, 'info', 'attributes'), '* -text -filter\n');
      try { this.checks = fs.readFileSync(this.list, 'utf8').split('\n').filter(Boolean).map(l => l.split(' ')).filter(l => l.length === 3).map(([t, d, h]) => ({ at: +t, done: +d, hash: h })); } catch { }
      this.ready = true;
    } catch (e) { this.why = e.code === 'ENOENT' ? 'Safety copies need Git, and it isn’t installed here.' : 'Safety copies couldn’t start: ' + (e.said || e.message).trim().split('\n')[0]; }
  }
  check() { return this.line = this.line.catch(() => { }).then(() => this._check()); }
  async _check() {
    await this.start(); if (this.why) return null; const at = Date.now();
    const names = String(await this.run(['ls-files', '-z', '-o', '-m', '--exclude-standard'])).split('\0').filter(Boolean);
    if (names.length > MOST_FILES) { this.why = `This project has more than ${MOST_FILES} text files, so safety copies are off for it.`; return null; }
    const small = [...new Set(names)].filter(n => { try { const s = fs.statSync(path.join(this.folder, n)); return s.isFile() && s.size <= MOST_BYTES; } catch { return true; } });
    const note = hash => { const c = { at, done: Date.now(), hash }; this.head = hash; this.checks.push(c); fs.appendFileSync(this.list, `${at} ${c.done} ${hash}\n`); return c; };
    if (!small.length && this.head) return note(this.head);
    if (small.length) await this.run(['add', '-A', '--pathspec-from-file=-', '--pathspec-file-nul'], small.join('\0'));
    let head = null; try { head = String(await this.run(['rev-parse', '-q', '--verify', 'HEAD'])).trim(); } catch { }
    const same = head && await this.run(['diff', '--cached', '--quiet', 'HEAD']).then(() => true, e => { if (e.code === 1) return false; throw e; });
    if (!same) { await this.run(['commit', '-q', '--allow-empty', '--no-verify', '-m', 'copy']); head = String(await this.run(['rev-parse', 'HEAD'])).trim(); }
    return note(head);
  }
  // the copies on both sides of a piece of work, if we were there to make them. The first must have been finished before Claude's first step:
  // one that was made later may already hold Claude's own changes, and nothing is better than a wrong "before"
  sides(from, to, going, first = Infinity) {
    const l = this.checks, before = l.find(c => c.at >= from && c.at <= from + 6000 && c.done <= first) || l.filter(c => c.at < from && c.at >= from - 15000 && c.done <= first).pop(); if (!before) return null;
    const after = going ? l[l.length - 1] : l.find(c => c.at >= to && c.at <= to + 60000 && c.at >= before.at); return after ? { before: before.hash, after: after.hash } : null;
  }
  async changes({ before, after }) {
    if (before === after) return [];
    const kinds = {}; const k = String(await this.run(['diff', '--no-renames', '--name-status', '-z', before, after])).split('\0'); for (let i = 0; i + 1 < k.length; i += 2) kinds[k[i + 1]] = k[i];
    return String(await this.run(['diff', '--no-renames', '--numstat', '-z', before, after])).split('\0').filter(Boolean).map(l => { const [plus, minus, ...n] = l.split('\t'); const file = n.join('\t'); return { file, plus: +plus || 0, minus: +minus || 0, kind: kinds[file] === 'A' ? 'new' : kinds[file] === 'D' ? 'gone' : 'changed' }; }).sort((a, b) => b.plus + b.minus - a.plus - a.minus);
  }
  show(hash, file) { return this.run(['cat-file', 'blob', `${hash}:${file}`]); }
}
module.exports = { Copies, secret, SECRET };
