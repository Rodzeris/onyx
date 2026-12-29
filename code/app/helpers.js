// The helpers for languages that come with Onyx Code. Prints the ones that are not in yet; run by app/helpers.ps1.
const Module = require('module'), load = Module._load; Module._load = (n, ...a) => n === 'vscode' ? {} : load(n, ...a); // the list needs no editor
const have = new Set(require('fs').readdirSync(process.argv[2]).map(d => d.toLowerCase().replace(/-\d[^/]*$/, ''))); console.log(require('../home/languages.js').COMES_WITH.filter(x => !have.has(x.toLowerCase())).join('\n'));
