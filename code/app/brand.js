// Makes an untouched VSCodium (unpacked zip) into Onyx Code: name, icon, logos. After it comes patch.js for the look.
// node brand.js <folder of the program>. Each change must fit exactly once, or it says NOT DONE and ends with 1.
const fs = require('fs'), path = require('path'), { execFileSync } = require('child_process'); const root = process.argv[2], NAME = 'Onyx Code'; let bad = 0; const done = (what, ok, more = '') => { console.log(`${ok ? 'done      ' : 'NOT DONE  '}${what}${ok ? '' : more}`); if (!ok) bad++; };
const app = require('./where').app(root); if (!app) { console.log('NOT DONE  finding the program in ' + root); process.exit(1); } const at = (...p) => path.join(root, ...p), marks = path.join(__dirname, 'marks');
const change = (f, what, list) => { let s; try { s = fs.readFileSync(f, 'utf8'); } catch (e) { return done(what, false, `: ${e.code} ${path.relative(root, f)}`); } const miss = []; for (const [from, to] of list) { const n = [...s.matchAll(new RegExp(from.source, from.flags.replace('g', '') + 'g'))].length; if (n !== 1) miss.push(`${from.source} (found ${n} times)`); else s = s.replace(from, to); } if (!miss.length) fs.writeFileSync(f, s); done(what, !miss.length, ': ' + miss.join('; ')); };
const move = (a, b) => { if (fs.existsSync(at(a))) fs.renameSync(at(a), at(b)); };

/* ---- the program file ---- */
if (fs.existsSync(at('VSCodium.exe'))) {
  let why = ''; try { execFileSync(path.join(__dirname, 'tools', 'rcedit-x64.exe'), [at('VSCodium.exe'), '--set-icon', path.join(marks, 'onyx.ico'), ...['FileDescription', 'ProductName', 'InternalName'].flatMap(k => ['--set-version-string', k, NAME]), '--set-version-string', 'CompanyName', 'Onyx', '--set-version-string', 'OriginalFilename', NAME + '.exe'], { windowsHide: true, stdio: 'pipe' }); } catch (e) { why = ': ' + (String(e.stderr || '').trim() || e.message); }
  done('icon and name in the program file', !why, why); move('VSCodium.exe', NAME + '.exe');
}
move('VSCodium.VisualElementsManifest.xml', NAME + '.VisualElementsManifest.xml'); if (fs.existsSync(at(NAME + '.VisualElementsManifest.xml')) && !fs.readFileSync(at(NAME + '.VisualElementsManifest.xml'), 'utf8').includes(NAME)) change(at(NAME + '.VisualElementsManifest.xml'), 'name of the tile', [[/ShortDisplayName="VSCodium"/, `ShortDisplayName="${NAME}"`]]);

/* ---- the commands ---- */
if (fs.existsSync(at('bin', 'codium.cmd'))) { move('bin/codium', 'bin/onyx-code'); move('bin/codium.cmd', 'bin/onyx-code.cmd'); move('bin/codium-tunnel.exe', 'bin/onyx-code-tunnel.exe'); change(at('bin', 'onyx-code.cmd'), 'command for Windows', [[/VSCodium\.exe/, NAME + '.exe']]); change(at('bin', 'onyx-code'), 'command for bash', [[/^NAME="VSCodium"/m, `NAME="${NAME}"`], [/^APP_NAME="codium"/m, 'APP_NAME="onyx-code"']]); }

/* ---- the names in the program: what the server on the other end of Remote SSH needs (serverApplicationName, serverDataFolderName, commit) stays VSCodium's ---- */
const product = path.join(app, 'product.json'), is = JSON.parse(fs.readFileSync(product, 'utf8')); if (is.nameLong !== NAME) {
  const set = (k, v) => [new RegExp(`^  "${k}": "[^"]*"`, 'm'), () => `  "${k}": "${v}"`];
  change(product, 'names in the program', [...['nameShort', 'nameLong', 'win32DirName', 'win32NameVersion', 'win32RegValueName', 'win32ShellNameShort'].map(k => set(k, NAME)), set('applicationName', 'onyx-code'), set('tunnelApplicationName', 'onyx-code-tunnel'), set('win32MutexName', 'onyxcode'), set('win32AppUserModelId', 'Onyx.Code'), set('win32TunnelServiceMutex', 'onyxcode-tunnelservice'), set('win32TunnelMutex', 'onyxcode-tunnel'), set('urlProtocol', 'onyx-code')]);
  // its own updater would bring the old name back
  const s = fs.readFileSync(product, 'utf8'), t = s.replace(/^  "updateUrl": .*\r?\n/m, ''); fs.writeFileSync(product, t); let ok = false; try { ok = !JSON.parse(t).updateUrl; } catch { } done('VSCodium’s own updater off', ok);
}

/* ---- the pictures ---- */
let n = 0; const put = (from, to) => { const f = path.join(app, to); if (!fs.existsSync(f)) return; fs.copyFileSync(path.join(marks, from), f); n++; };
for (const f of ['code-icon', 'vscode-icon']) put('mark.svg', `out/media/${f}.svg`); for (const f of ['dark', 'light', 'hcDark', 'hcLight']) put('letterpress.svg', `out/media/letterpress-${f}.svg`); put('onyx.ico', 'resources/win32/code.ico'); for (const f of ['code_70x70.png', 'code_150x150.png']) put(f, 'resources/win32/' + f); done('logos', n > 0, ': none of the pictures is where it was');
console.log(bad ? `${bad} not done` : 'all done'); process.exit(bad ? 1 : 0);
