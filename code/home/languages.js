// The languages: what helps with each, what is there already, and what is one click away.
// Rows: name | file endings | what helps (add-ons) | what you get | program it needs on this PC. "+" = comes with Onyx Code. Helpers sleep until such a file is open.
const vscode = require('vscode'), fs = require('fs'), path = require('path'), { execFile } = require('child_process');
const T = { // programs: what to look for, how Windows gets it
  dotnet: ['.NET', 'dotnet', 'Microsoft.DotNet.SDK.10'], java: ['Java', 'java', 'EclipseAdoptium.Temurin.21.JDK'], flutter: ['Flutter', 'flutter', null, 'https://docs.flutter.dev/get-started'], python: ['Python', 'python', 'Python.Python.3.13'], go: ['Go', 'go', 'GoLang.Go'], rust: ['Rust', 'cargo', 'Rustlang.Rustup'], php: ['PHP', 'php', 'PHP.PHP.8.4'], ruby: ['Ruby', 'ruby', 'RubyInstallerTeam.RubyWithDevKit.3.4'],
  swift: ['Swift', 'swift', 'Swift.Toolchain'], haskell: ['Haskell', 'ghcup', null, 'https://www.haskell.org/ghcup/'], elixir: ['Elixir', 'elixir', 'Elixir.Elixir'], erlang: ['Erlang', 'erl', 'Erlang.ErlangOTP'], ocaml: ['OCaml', 'opam', 'OCaml.opam'], zig: ['Zig', 'zig', 'zig.zig'], nim: ['Nim', 'nim', 'nim.nim'], crystal: ['Crystal', 'crystal', 'CrystalLang.Crystal'], dlang: ['D', 'dmd', 'Dlang.DMD'], odin: ['Odin', 'odin', null, 'https://odin-lang.org/docs/install/'],
  gleam: ['Gleam', 'gleam', 'Gleam.Gleam'], elm: ['Elm', 'elm', null, 'https://guide.elm-lang.org/install/elm.html'], julia: ['Julia', 'julia', 'Julialang.Julia'], r: ['R', 'Rscript', 'RProject.R'], perl: ['Perl', 'perl', 'StrawberryPerl.StrawberryPerl'], godot: ['Godot', 'godot', 'GodotEngine.GodotEngine'], docker: ['Docker', 'docker', 'Docker.DockerDesktop'], cmake: ['CMake', 'cmake', 'Kitware.CMake'], terraform: ['Terraform', 'terraform', 'Hashicorp.Terraform'], latex: ['LaTeX', 'latexmk pdflatex', 'MiKTeX.MiKTeX'], deno: ['Deno', 'deno', 'DenoLand.Deno'], buf: ['Buf', 'buf', 'bufbuild.buf'], fortran: ['Fortran', 'gfortran', null, 'https://fortran-lang.org/learn/os_setup/install_gfortran/']
};
const ALL = 'completion, errors, debugging', SOME = 'completion, errors';
const ROWS = `
+TypeScript | ts tsx mts cts | dbaeumer.vscode-eslint esbenp.prettier-vscode | ${ALL}, formatting
+JavaScript | js jsx mjs cjs | dbaeumer.vscode-eslint esbenp.prettier-vscode | ${ALL}, formatting
+HTML | html htm | | completion, colours
+CSS, SCSS and Less | css scss less | | ${SOME}
+Tailwind | | bradlc.vscode-tailwindcss | completion, colours, errors
+JSON | json jsonc | | ${SOME}
+C# | cs csx csproj | muhammad-sammy.csharp | ${ALL}, renaming | dotnet
+XAML, XML and SVG | xaml xml svg xsd xsl | redhat.vscode-xml | completion, errors, formatting
+C and C++ | cpp cc cxx c h hpp | llvm-vs-code-extensions.vscode-clangd llvm-vs-code-extensions.lldb-dap | ${ALL}, renaming
+Shaders: HLSL, GLSL, WGSL | hlsl glsl wgsl vert frag comp fx | antaalt.shader-validator | ${SOME}
+Java | java | redhat.java vscjava.vscode-java-debug | ${ALL}, renaming
+Dart and Flutter | dart | Dart-Code.dart-code Dart-Code.flutter | ${ALL}, hot reload | flutter
+Python | py pyi | detachhead.basedpyright | completion, errors, renaming
+PowerShell | ps1 psm1 psd1 | ms-vscode.powershell | ${ALL}
+Shell | sh bash zsh | mads-hartmann.bash-ide-vscode timonwong.shellcheck | ${SOME}
+Go | go | golang.Go | ${ALL} | go
+Rust | rs | rust-lang.rust-analyzer llvm-vs-code-extensions.lldb-dap | ${ALL} | rust
+PHP | php | bmewburn.vscode-intelephense-client xdebug.php-debug | ${ALL} | php
+Ruby | rb erb rake | Shopify.ruby-lsp | ${ALL} | ruby
+Lua | lua | sumneko.lua | ${SOME}
+YAML | yml yaml | redhat.vscode-yaml | ${SOME}
+TOML | toml | tamasfe.even-better-toml | ${SOME}
+GraphQL | graphql gql | GraphQL.vscode-graphql-syntax | colours
+SQL | sql | | colours
+SQLite databases | sqlite sqlite3 db | qwtel.sqlite-viewer | tables you can look through
+Markdown | md markdown | | preview, links
+Batch, INI, Make, Groovy and Gradle | bat cmd ini gradle groovy | | colours
Python debugging | | ms-python.python ms-python.debugpy | debugging, environments | python
Jupyter notebooks | ipynb | ms-toolsai.jupyter | running notebooks | python
Kotlin | kt kts | JetBrains.kotlin-server | ${ALL} | java
Swift | swift | swiftlang.swift-vscode | ${ALL} | swift
Vue | vue | Vue.volar | ${SOME}
Svelte | svelte | svelte.svelte-vscode | ${SOME}
Astro | astro | astro-build.astro-vscode | ${SOME}
Angular | | Angular.ng-template | ${SOME} in templates
MDX | mdx | unifiedjs.vscode-mdx | ${SOME}
Prisma | prisma | Prisma.prisma | ${SOME}, formatting
Deno | | denoland.vscode-deno | ${ALL} | deno
Scala | scala sbt | scalameta.metals | ${ALL} | java
Clojure | clj cljs cljc edn | betterthantomorrow.calva | ${ALL} | java
F# | fs fsx fsi | Ionide.Ionide-fsharp | ${ALL} | dotnet
Zig | zig zon | ziglang.vscode-zig | ${SOME} | zig
Odin | odin | DanielGavin.ols | ${SOME} | odin
Nim | nim nimble | nimsaem.nimvscode | ${SOME} | nim
Crystal | cr | crystal-lang-tools.crystal-lang | ${SOME} | crystal
D | d di | webfreak.code-d | ${ALL} | dlang
Gleam | gleam | gleam.gleam | ${SOME} | gleam
Elixir | ex exs heex | elixir-lsp.elixir-ls | ${ALL} | elixir
Erlang | erl hrl | erlang-ls.erlang-ls | ${ALL} | erlang
Haskell | hs lhs cabal | haskell.haskell | ${SOME} | haskell
OCaml | ml mli | ocamllabs.ocaml-platform | ${ALL} | ocaml
Elm | elm | elmTooling.elm-ls-vscode | ${SOME} | elm
Julia | jl | julialang.language-julia | ${ALL} | julia
R | r rmd | REditorSupport.r | ${SOME} | r
Perl | pl pm | richterger.perl | ${ALL} | perl
Fortran | f90 f95 f03 f08 f | fortran-lang.linter-gfortran | ${SOME} | fortran
Verilog and VHDL | sv svh vhd vhdl | mshr-h.veriloghdl | colours, outline
Solidity | sol | JuanBlanco.solidity | ${SOME}
Godot (GDScript) | gd tscn tres gdshader | geequlim.godot-tools | ${ALL} | godot
Docker | dockerfile | ms-azuretools.vscode-containers | completion, running containers | docker
CMake | cmake | ms-vscode.cmake-tools | completion, building | cmake
Terraform | tf tfvars hcl | hashicorp.terraform | ${SOME} | terraform
Protocol Buffers | proto | bufbuild.vscode-buf | ${SOME} | buf
Nix | nix | jnoortheen.nix-ide | colours, formatting
LaTeX | tex bib cls | James-Yu.latex-workshop | completion, preview | latex
Typst | typ | myriad-dreamin.tinymist | ${SOME}, preview
CSV tables | csv tsv | mechatroner.rainbow-csv | coloured columns, sorting
`.trim().split('\n').map(l => { const [name, ends, helpers, gives, needs] = l.split('|').map(s => (s || '').trim()); return { name: name.replace(/^\+/, ''), with: name[0] === '+', ends: ends.split(' ').filter(Boolean), helpers: helpers.split(' ').filter(Boolean), gives, needs: needs || null }; });
const COMES_WITH = [...new Set(ROWS.filter(r => r.with).flatMap(r => r.helpers))];

const reg = (k, v) => new Promise(ok => execFile('reg.exe', ['query', k, '/v', v], { windowsHide: true, timeout: 4000 }, (e, out) => ok(e ? '' : (/REG_\w+\s+(.*)/.exec(out) || [])[1] || '')));
class Languages {
  constructor(context) {
    this.context = context; this.page = null; const again = () => { clearTimeout(this.soon); this.soon = setTimeout(() => this.tell(), 200); };
    context.subscriptions.push(vscode.commands.registerCommand('onyx.languages', () => this.open()), vscode.extensions.onDidChange(again), vscode.window.onDidChangeActiveTextEditor(e => e && this.offer(e.document)), vscode.window.onDidChangeWindowState(s => { if (s.focused && this.page && this.page.visible) { this.paths = null; again(); } })); const e = vscode.window.activeTextEditor; if (e) setTimeout(() => this.offer(e.document), 3000).unref?.();
  }
  has(id) { return !!vscode.extensions.getExtension(id); }
  // programs installed a moment ago are in the registry before this window knows of them
  async where() { if (this.paths && Date.now() - this.paths.at < 20000) return this.paths.list; const more = process.platform === 'win32' ? await Promise.all([reg('HKCU\\Environment', 'Path'), reg('HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Environment', 'Path')]) : []; const list = [...new Set([process.env.PATH || '', ...more].join(path.delimiter).split(path.delimiter).map(p => p.trim().replace(/%([^%]+)%/g, (m, n) => process.env[n] || m)).filter(Boolean))]; this.paths = { at: Date.now(), list }; return list; }
  async found(tool) {
    if (!tool) return true; if (tool === 'flutter') { const s = vscode.workspace.getConfiguration('dart').get('flutterSdkPath') || ''; if (s && fs.existsSync(path.join(s, 'bin'))) return true; }
    const dirs = await this.where(), ends = process.platform === 'win32' ? ['.exe', '.bat', '.cmd'] : ['']; for (const n of T[tool][1].split(' ')) for (const d of dirs) for (const x of ends) { try { if (fs.statSync(path.join(d, n + x)).size > 0) return true; } catch { } } return false; // an empty file is only Windows' shortcut to its shop
  }
  async rows() { return Promise.all(ROWS.map(async (r, i) => { const there = r.helpers.filter(h => this.has(h)).length; return { i, name: r.name, ends: r.ends, gives: r.gives, helped: there === r.helpers.length, needs: r.needs && !await this.found(r.needs) ? T[r.needs][0] : null }; })); }

  async get(i) {
    const r = ROWS[i]; if (!r) return; const miss = r.helpers.filter(h => !this.has(h));
    await vscode.window.withProgress({ location: vscode.ProgressLocation.Notification, title: `Getting help for ${r.name}` }, async () => { for (const id of miss) await vscode.commands.executeCommand('workbench.extensions.installExtension', id, { donotSync: true }); }); await new Promise(ok => setTimeout(ok, 400)); this.tell();
    if (r.needs && !await this.found(r.needs)) { const n = T[r.needs][0], go = `Get ${n}`; if (await vscode.window.showInformationMessage(`${r.name} is in. To run and check code it also needs ${n} on this PC.`, go) === go) this.tool(r.needs); }
  }
  tool(k) { const [name, , winget, url] = T[k] || []; if (!name) return; if (!winget) return vscode.env.openExternal(vscode.Uri.parse(url)); const t = vscode.window.createTerminal({ name: `Getting ${name}` }); t.show(); t.sendText(`winget install --id ${winget} -e`); vscode.window.showInformationMessage(`When ${name} is in, close Onyx Code and start it again, so it finds ${name}.`); }

  // a file of a language that could be helped more: said once for each language
  async offer(d) {
    if (d.uri.scheme !== 'file' || !vscode.workspace.getConfiguration('onyx').get('offerLanguages')) return; const n = path.basename(d.uri.path).toLowerCase(), end = n.split('.').pop(), r = ROWS.find(r => !r.with && (r.ends.includes(end) || r.ends.includes(n))); if (!r || r.helpers.every(h => this.has(h))) return;
    const said = this.context.globalState.get('offered') || []; if (said.includes(r.name)) return; await this.context.globalState.update('offered', [...said, r.name]); const yes = 'Get it', all = 'All languages'; const a = await vscode.window.showInformationMessage(`There is help for ${r.name}: ${r.gives}.`, yes, all); if (a === yes) return this.get(ROWS.indexOf(r)); if (a === all) this.open();
  }

  /* ---- the page ---- */
  open() { if (this.page) return this.page.reveal(); const u = vscode.Uri.joinPath(this.context.extensionUri, 'media'); this.furnish(vscode.window.createWebviewPanel('onyx.languages', 'Languages', vscode.ViewColumn.One, { enableScripts: true, localResourceRoots: [u, vscode.Uri.joinPath(this.context.extensionUri, 'icons')] })); }
  furnish(p) {
    this.page = p; const media = vscode.Uri.joinPath(this.context.extensionUri, 'media'), w = p.webview, from = f => w.asWebviewUri(vscode.Uri.joinPath(media, f)); p.iconPath = vscode.Uri.joinPath(media, 'languages.svg');
    w.html = `<!DOCTYPE html><html lang="en"><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src ${w.cspSource}; style-src ${w.cspSource}; script-src ${w.cspSource}"><meta name="viewport" content="width=device-width"><link rel="stylesheet" href="${from('page.css')}"><title>Languages</title></head><body><main id="home" class="langs"></main><script src="${from('languages.js')}"></script></body></html>`;
    const does = { ready: () => this.tell(), get: m => this.get(m.i), tool: m => ROWS[m.i] && this.tool(ROWS[m.i].needs), more: m => vscode.commands.executeCommand('workbench.extensions.search', String(m.words || '').slice(0, 60)) };
    w.onDidReceiveMessage(m => { const f = m && Object.prototype.hasOwnProperty.call(does, m.do) && does[m.do]; if (f) Promise.resolve(f(m)).catch(e => { vscode.window.showErrorMessage('That didn’t work: ' + (e.message || e)); this.tell(); }); }); p.onDidChangeViewState(() => this.tell()); p.onDidDispose(() => { if (this.page === p) this.page = null; });
  }
  icons() { if (this.theme === undefined) try { this.theme = JSON.parse(fs.readFileSync(path.join(__dirname, 'icons', 'onyx-icon-theme.json'), 'utf8')); } catch { this.theme = null; } return this.theme; }
  picture(r) { const t = this.icons(); if (!t) return null; const like = { Tailwind: ['tailwind.config.js'], Angular: ['html'], Deno: ['ts'], 'Python debugging': ['py'] }[r.name] || r.ends, k = like.map(e => (t.fileNames || {})[e] || (t.fileExtensions || {})[e]).find(Boolean) || t.file, d = t.iconDefinitions[k]; return d ? String(this.page.webview.asWebviewUri(vscode.Uri.joinPath(this.context.extensionUri, 'icons', d.iconPath))) : null; }
  async tell() { if (!this.page || !this.page.visible) return; const rows = await this.rows(); if (this.page) this.page.webview.postMessage({ is: 'rows', rows: rows.map(r => ({ ...r, icon: this.picture(r) })) }); }
}
module.exports = { Languages, ROWS, COMES_WITH, TOOLS: T };
