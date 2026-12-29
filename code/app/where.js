// Where the program's own files are: beside the exe, or in a folder of their version, as VS Code's installer lays them out.
const fs = require('fs'), path = require('path');
exports.app = root => { const has = d => fs.existsSync(path.join(d, 'product.json')) ? d : null; let l = []; try { l = fs.readdirSync(root, { withFileTypes: true }).filter(e => e.isDirectory() && e.name !== 'data').map(e => path.join(root, e.name, 'resources', 'app')); } catch { } return has(path.join(root, 'resources', 'app')) || l.map(has).find(Boolean) || null; };
