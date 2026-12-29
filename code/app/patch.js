// Gives VSCodium the body of Onyx Code: glass from Windows, room around the panels, our stylesheet.
// Always starts from the untouched files (kept in resources/app/before-onyx), so it can run as often as one likes, also on a newer version.
// The short names in VSCodium's code are others in each version, so places are found by the shape of the code around them.
// node patch.js <folder of the program> [folder with argv.json]. Run by app/patch.ps1 and by the updater (home/update).
const fs = require('fs'), path = require('path'), crypto = require('crypto'); const root = process.argv[2], app = require('./where').app(root), data = process.argv[3] || path.join(root, 'data'), keep = path.join(app, 'before-onyx'); const product = path.join(app, 'product.json'); let bad = 0;
const first = f => { const k = path.join(keep, f.replace(/[\\/]/g, '__')); if (!fs.existsSync(k)) { fs.mkdirSync(keep, { recursive: true }); fs.copyFileSync(path.join(app, f), k); } return fs.readFileSync(k, 'utf8'); };
// one change: [what, from, to, 'small']; from: text or pattern. A small one may be missing, everything else must fit exactly once
function change(f, list) {
  let s = ''; try { s = first(f); } catch (e) { console.log(`NOT DONE  ${list[0][0]} (${e.code}: ${f})`); bad++; return; }
  for (const [what, from, to, small] of list) { const l = !from ? [] : typeof from === 'string' ? Array(s.split(from).length - 1) : [...s.matchAll(new RegExp(from.source, 'g'))], n = l.length; if (n !== 1) { console.log(`${small ? 'LEFT OUT ' : 'NOT DONE '} ${what} (found ${n} times)`); if (!small) bad++; continue; } s = s.replace(from, typeof to === 'function' ? to : () => to); console.log('done      ' + what); } fs.writeFileSync(path.join(app, f), s);
}
const V = '([\\w$]+)', own = n => n && n.replace(/\$/g, '\\$&'), only = l => { const s = new Set(l); return s.size === 1 ? own([...s][0]) : null; };

// the window itself is see-through, and Windows lays its own glass behind it; it can be turned off in Settings
const main = ['out/mainImpl.js', 'out/main.js'].find(f => fs.existsSync(path.join(app, f)) && first(f).includes('titleBarOverlay={')) || 'out/mainImpl.js';
{ const s = fs.existsSync(path.join(app, main)) ? first(main) : '', m = new RegExp(`${V}=${V}\\.getValue\\("window"\\),${V}=\\{backgroundColor:`).exec(s), conf = m && m[2], win = m && own(m[3]);
  change(main, [
    ['glass behind the window', win && new RegExp(`(?<![\\w$.])(${win})\\.titleBarOverlay=\\{height:(\\d+),color:${V},symbolColor:${V}\\}`), (_, w, h) => `${w}.titleBarOverlay={height:${h},color:"#00000000",symbolColor:"#E8E9EB"};let onyx=${conf}.getValue("onyx.glass");onyx!=="off"&&(${w}.backgroundMaterial=onyx==="soft"?"mica":"acrylic",${w}.backgroundColor="#00000000")`],
    ['window buttons on the glass', new RegExp(`\\.setTitleBarOverlay\\(\\{color:${V}\\?\\.trim\\(\\)===""\\?void 0:\\1,`), () => '.setTitleBarOverlay({color:"#00000000",'],
    ['nothing painted over the glass', new RegExp(`${V}\\.setBackgroundColor\\(${V}\\.colorInfo\\.background\\);break`), 'break']
  ]); }
const W = 'out/vs/workbench/workbench.desktop.main.js'; { const s = first(W), title = only([...s.matchAll(new RegExp(`isCommandCenterVisible\\|\\|${V}\\?${V}:30[;,]`, 'g'))].map(m => m[2])), room = only([...s.matchAll(new RegExp(`\\.isModernUICompact\\(\\)\\?${V}:${V}\\}`, 'g'))].map(m => m[2]));
  change(W, [
    ['taller title bar', title && new RegExp(`(?<=[\\s,;{}]|var )(${title})=35(?=[,;])`), (_, n) => `${n}=44`],
    ['room between the panels', room && new RegExp(`(?<=[\\s,;{}]|var )(${room})=4(?=[,;])`), (_, n) => `${n}=8`],
    // the preview has its own way into the browser
    ['one globe is enough', new RegExp(`,\\{id:${V}\\.EditorTitle,group:"navigation",order:99,when:${V}\\}\\]`), ']', 'small']
  ]); }
change('out/vs/code/electron-browser/workbench/workbench.html', [['our stylesheet', '<link rel="stylesheet" href="../../../workbench/workbench.desktop.main.css">', '<link rel="stylesheet" href="../../../workbench/workbench.desktop.main.css">\n\t\t<link rel="stylesheet" href="../../../../onyx/onyx.css">'], ['our script', '<script src="./workbench.js" type="module"></script>', '<script src="./workbench.js" type="module"></script>\n\t<script src="../../../../onyx/onyx.js" type="module"></script>']]);
fs.mkdirSync(path.join(app, 'out', 'onyx'), { recursive: true }); fs.copyFileSync(path.join(__dirname, 'onyx.css'), path.join(app, 'out', 'onyx', 'onyx.css')); fs.copyFileSync(path.join(__dirname, 'onyx.js'), path.join(app, 'out', 'onyx', 'onyx.js'));

// pages of add-ons: Claude's get our style on top
{ const f = 'out/vs/workbench/contrib/webview/browser/pre/index.html', css = fs.readFileSync(path.join(__dirname, 'claude.css'), 'utf8').replace(/\/\*[\s\S]*?\*\//g, '').replace(/\s*\n\s*/g, ' ');
  change(f, [['our style on Claude\'s pages', 'newDocument.head.prepend(defaultStyles.cloneNode(true));', `newDocument.head.prepend(defaultStyles.cloneNode(true));\n\t\t\tif (newDocument.querySelector('link[href*="anthropic.claude-code"]')) { const onyx = newDocument.createElement('style'); onyx.id = 'onyx'; onyx.textContent = ${JSON.stringify(css)}; newDocument.head.append(onyx); }`]]);
  // the page only runs scripts whose fingerprint it names; it is taken with plain line ends
  const print = t => { const m = /<script async type="module">([\s\S]*?)<\/script>/.exec(t); return m && `'sha256-${crypto.createHash('sha256').update(m[1].replace(/\r\n/g, '\n')).digest('base64')}'`; }, was = print(first(f)), at = path.join(app, f), now = fs.readFileSync(at, 'utf8');
  if (!was || !first(f).includes(was)) { console.log('NOT DONE  fingerprint of the page host'); bad++; fs.writeFileSync(at, first(f)); } else { fs.writeFileSync(at, now.replace(was, () => print(now))); console.log('done      fingerprint of the page host'); } }

// our own add-on may use what the editor still calls experimental: suggestions a few lines away, and a button in the commit box
if (fs.existsSync(data)) { const argv = path.join(data, 'argv.json'); let t = fs.existsSync(argv) ? fs.readFileSync(argv, 'utf8') : '{\n}'; if (!/^\s*"enable-proposed-api"/m.test(t)) { t = t.replace('{', () => '{\n\t"enable-proposed-api": ["onyx.home"],'); fs.writeFileSync(argv, t.replace(/,(\s*)\}\s*$/, '$1}\n')); } console.log('done      experimental parts for our own add-on'); }

// the program checks its own files and complains about changed ones: these changes are ours
let p = fs.readFileSync(product, 'utf8'); for (const f of Object.keys(JSON.parse(p).checksums || {})) { const h = crypto.createHash('sha256').update(fs.readFileSync(path.join(app, 'out', f))).digest('base64').replace(/=+$/, ''); p = p.replace(new RegExp(`("${f.replace(/[.\\]/g, '\\$&')}": )"[^"]*"`), (_, a) => `${a}"${h}"`); } JSON.parse(p); fs.writeFileSync(product, p);
console.log(bad ? `${bad} not done` : 'all done'); process.exit(bad ? 1 : 0);
