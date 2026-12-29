// New versions of VSCodium: is there one, fetch it, check it, unpack it. Knows nothing of the editor, so it can be tested on its own.
const fs = require('fs'), path = require('path'), os = require('os'), crypto = require('crypto'), { spawn } = require('child_process');
// inside the editor fs takes *.asar for folders and can never delete one; this is the plain one
const plain = (() => { try { return require('original-fs'); } catch { return fs; } })();
const NEWEST = 'https://api.github.com/repos/VSCodium/vscodium/releases/latest', FROM = 'https://github.com/VSCodium/vscodium/releases/download/', HEAD = { 'user-agent': 'editor-updater' };
const parts = v => String(v).split('.').map(Number); const newer = (a, b) => { const x = parts(a), y = parts(b); for (let i = 0; i < 3; i++) if ((x[i] || 0) !== (y[i] || 0)) return (x[i] || 0) > (y[i] || 0); return false; };
const said = (text, more) => Object.assign(new Error(text), more), stopped = () => said('Stopped', { stopped: true }), MB = n => Math.round(n / 1048576);

// { version, url, size, sha } or null while the new one has no file for Windows yet
async function newest(api = NEWEST, from = FROM) {
  const r = await fetch(api, { headers: { ...HEAD, accept: 'application/vnd.github+json' }, signal: AbortSignal.timeout(20000) }).catch(e => { throw said('There is no connection to GitHub.', { net: true, cause: e }); }); if (!r.ok) throw said(`GitHub answered with ${r.status}.`, { net: true });
  const j = await r.json(), v = String(j.tag_name || ''); if (!/^\d+\.\d+\.\d+$/.test(v) || j.draft || j.prerelease) return null; const a = (j.assets || []).find(a => a.name === `VSCodium-win32-x64-${v}.zip`), s = (j.assets || []).find(a => a.name === `VSCodium-win32-x64-${v}.zip.sha256`); if (!a || a.state && a.state !== 'uploaded' || !a.browser_download_url.startsWith(from)) return null;
  const sha = /^sha256:([0-9a-f]{64})$/i.exec(a.digest || ''); return { version: v, url: a.browser_download_url, size: a.size, sha: sha ? sha[1].toLowerCase() : null, list: s && s.browser_download_url.startsWith(from) ? s.browser_download_url : null };
}

// goes on where it stopped, also after the editor was closed in between
async function fetchTo(url, file, size, tell = () => { }, signal) {
  const part = file + '.part'; for (let tries = 0; ; tries++) {
    if (signal && signal.aborted) throw stopped(); let have = fs.existsSync(part) ? fs.statSync(part).size : 0; if (size && have > size) { fs.unlinkSync(part); have = 0; } if (size && have === size) break; const quiet = new AbortController(); let calm = null; const alive = () => { clearTimeout(calm); calm = setTimeout(() => quiet.abort(), 45000); }; let out = null;
    try {
      alive(); const r = await fetch(url, { headers: have ? { ...HEAD, range: `bytes=${have}-` } : HEAD, signal: signal ? AbortSignal.any([signal, quiet.signal]) : quiet.signal }); if (!r.ok) throw said(`The download answered with ${r.status}.`); if (have && r.status !== 206) have = 0;
      out = fs.createWriteStream(part, { flags: have ? 'a' : 'w' }); const broke = new Promise((_, no) => out.on('error', no)); broke.catch(() => { }); for await (const b of r.body) { alive(); have += b.length; if (!out.write(b)) await Promise.race([new Promise(ok => out.once('drain', ok)), broke]); tell(have, size); } await Promise.race([new Promise(ok => out.end(ok)), broke]); if (!size || have === size) break; throw said('The download broke off.');
    } catch (e) { if (out) await new Promise(ok => { out.once('close', ok); out.destroy(); }); if (signal && signal.aborted) throw stopped(); if (e.code === 'ENOSPC') throw said('The disk is full.'); if (tries >= 4) throw said('The download didn’t come through. It goes on from here next time.', { net: true, cause: e }); await new Promise(ok => setTimeout(ok, 1500 * 2 ** tries)); }
    finally { clearTimeout(calm); }
  }
  fs.renameSync(part, file); return file;
}
const sum = file => new Promise((ok, no) => { const h = crypto.createHash('sha256'); fs.createReadStream(file, { highWaterMark: 1 << 20 }).on('data', b => h.update(b)).on('error', no).on('end', () => ok(h.digest('hex'))); });
// the fingerprint GitHub worked out itself, and the one the makers put beside the file: every one there is must fit, and one there must be
async function genuine(file, v) {
  const want = v.sha ? [v.sha] : []; if (v.list) { const r = await fetch(v.list, { headers: HEAD, signal: AbortSignal.timeout(20000) }).catch(() => null), m = r && r.ok ? /^([0-9a-f]{64})\b/i.exec((await r.text()).trim()) : null; if (m) want.push(m[1].toLowerCase()); else if (!want.length) throw said('The fingerprint of the download can’t be fetched.', { net: true }); }
  if (!want.length) throw said('There is no fingerprint to check the download with.'); const is = await sum(file); if (want.some(w => w !== is)) { fs.unlinkSync(file); throw said('The download isn’t the file its makers put there, so it was deleted.', { bad: true }); }
}

// a program of ours beside the work of the user: with less right to the processor
function run(exe, args, { env, signal, cwd } = {}) {
  return new Promise((ok, no) => { if (signal && signal.aborted) return no(stopped()); const p = spawn(exe, args, { env, cwd, windowsHide: true, stdio: ['ignore', 'pipe', 'pipe'] }); try { os.setPriority(p.pid, os.constants.priority.PRIORITY_BELOW_NORMAL); } catch { } let out = ''; const hear = d => out = (out + d).slice(-20000); p.stdout.on('data', hear); p.stderr.on('data', hear); const end = () => p.kill(); if (signal) signal.addEventListener('abort', end, { once: true }); p.on('error', no); p.on('close', code => { if (signal) { signal.removeEventListener('abort', end); if (signal.aborted) return no(stopped()); } ok({ code, out }); }); });
}
async function unpack(zip, dir, version, signal) {
  await clear(dir); fs.mkdirSync(dir, { recursive: true }); const r = await run(path.join(process.env.SystemRoot || 'C:\\Windows', 'System32', 'tar.exe'), ['-xf', zip, '-C', dir], { signal }); if (r.code) throw said('The new version couldn’t be unpacked.', { more: r.out.trim().slice(-600) });
  const app = require('./body/where').app(dir), is = app && JSON.parse(fs.readFileSync(path.join(app, 'package.json'), 'utf8')).version; if (is !== version || !fs.existsSync(path.join(dir, 'VSCodium.exe'))) throw said(`The download holds ${is || 'something else'} instead of ${version}.`);
}
// name, icon and look. What doesn't fit comes back as a list
async function dress(dir, node, signal) {
  const body = path.join(__dirname, 'body'), env = { ...process.env, ELECTRON_RUN_AS_NODE: '1' }, l = []; for (const f of ['brand.js', 'patch.js']) { const r = await run(node, [path.join(body, f), dir], { env, signal }); const bad = [...r.out.matchAll(/^NOT DONE\s+(.*)$/gm)].map(m => m[1].trim()); l.push(...bad); if (r.code && !bad.length) l.push(`${f}: ${r.out.trim().split('\n').filter(x => /Error|error/.test(x))[0] || 'ended with ' + r.code}`); } return l;
}

const MARK = 'onyx-trial';
// a version folder with data in it that isn't a trial's is never deleted: it could be the user's own
async function clear(dir) { if (!fs.existsSync(dir)) return; const d = path.join(dir, 'data'); if (fs.existsSync(d) && !fs.existsSync(path.join(d, MARK))) throw said(`${d} holds data that isn’t from a trial, so it was left alone.`); await plain.promises.rm(dir, { recursive: true, force: true, maxRetries: 10, retryDelay: 300 }); }
const versionOf = dir => { try { return JSON.parse(fs.readFileSync(path.join(require('./body/where').app(dir), 'package.json'), 'utf8')).version; } catch { return null; } };
const room = async dir => { while (!fs.existsSync(dir)) dir = path.dirname(dir); const s = await fs.promises.statfs(dir); return s.bavail * s.bsize; };
module.exports = { plain, newest, newer, fetchTo, genuine, unpack, dress, clear, versionOf, room, run, said, stopped, sum, MB, MARK };
