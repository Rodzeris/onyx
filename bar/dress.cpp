#include "ui.h"
#include "theme.h"
#include <knownfolders.h>
/* The rest of Windows in the same dress. Only settings of this person are touched; what was there before is kept in "was.txt" and put back when switched off. */
extern bool testGrounded; static bool held(const wchar_t *what) { return !testGrounded && dry(what, L"registry"); } /* a test writes nothing of the person */
namespace dress {
bool leaving = false; /* everything is given back at once: consent is asked for last */
static wstring dir() { return home() + L"icons\\"; }
wstring ownExplorer() { return kin(L"Onyx.exe"); }

/* ---- the colour ---- */
static const wchar_t *accentKey = L"Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Accent";
bool windowsAccent(Color &c) { BYTE b[32]; DWORD n = 32; if (RegGetValueW(HKEY_CURRENT_USER, accentKey, L"AccentPalette", RRF_RT_REG_BINARY, nullptr, b, &n) != ERROR_SUCCESS || n < 15) return false; c = {b[12] / 255.f, b[13] / 255.f, b[14] / 255.f}; return true; }
void readAccent() { if (!theme::now.windows) { Ink::accent = theme::lifted(theme::now.own); return; } BYTE b[32]; DWORD n = 32; if (RegGetValueW(HKEY_CURRENT_USER, accentKey, L"AccentPalette", RRF_RT_REG_BINARY, nullptr, b, &n) == ERROR_SUCCESS && n >= 8) { Color c{b[4] / 255.f, b[5] / 255.f, b[6] / 255.f}; float l = c.r * .3f + c.g * .59f + c.b * .11f; if (l < .55f) c = mix(c, Color{1, 1, 1}, (.55f - l) / (1 - l)); Ink::accent = c; } }
/* what Windows had, whole, so that every shade comes back as it was */
static const struct { const wchar_t *k, *n; DWORD t; } shades[] = {{accentKey, L"AccentPalette", REG_BINARY}, {accentKey, L"AccentColorMenu", REG_DWORD}, {accentKey, L"StartColorMenu", REG_DWORD}, {L"Software\\Microsoft\\Windows\\DWM", L"AccentColor", REG_DWORD}, {L"Software\\Microsoft\\Windows\\DWM", L"ColorizationColor", REG_DWORD}, {L"Software\\Microsoft\\Windows\\DWM", L"ColorizationAfterglow", REG_DWORD}, {L"Control Panel\\Desktop", L"AutoColorization", REG_DWORD}};
void accentKeep() { wstring s; for (auto &x : shades) { BYTE b[64]; DWORD n = sizeof b, t = 0; if (!s.empty()) s += L','; if (RegGetValueW(HKEY_CURRENT_USER, x.k, x.n, RRF_RT_ANY, &t, b, &n) != ERROR_SUCCESS || t != x.t) { s += L'-'; continue; } wchar_t h[4]; for (DWORD i = 0; i < n; i++) { swprintf(h, 4, L"%02x", b[i]); s += h; } } keep::set(L"accent.raw", s); }
bool accentBack() { auto s = keep::get(L"accent.raw"); if (s.empty()) return false; if (held(L"accent back")) { keep::set(L"accent.raw", L""); readAccent(); return true; } size_t i = 0; for (auto &x : shades) { auto j = min(s.find(L',', i), s.size()); auto v = s.substr(min(i, s.size()), j - min(i, s.size())); i = j + 1; if (v == L"-") RegDeleteKeyValueW(HKEY_CURRENT_USER, x.k, x.n); else if (v.size() == (x.t == REG_DWORD ? 8u : 64u)) { BYTE b[32]; for (size_t k = 0; k < v.size() / 2; k++) b[k] = (BYTE)wcstoul(v.substr(k * 2, 2).c_str(), nullptr, 16); RegSetKeyValueW(HKEY_CURRENT_USER, x.k, x.n, x.t, b, (DWORD)v.size() / 2); } } keep::set(L"accent.raw", L""); readAccent(); sys::sayColours(true); if (framesOn()) paintFrames(); return true; }

void accent(Color c) {
  if (held(L"accent")) { readAccent(); return; }
  Color k{0, 0, 0}, w{1, 1, 1}; Color p[8] = {mix(c, w, .62f), mix(c, w, .42f), mix(c, w, .20f), c, mix(c, k, .20f), mix(c, k, .40f), mix(c, k, .58f), mix(c, k, .30f)}; BYTE b[32]; for (int i = 0; i < 8; i++) { b[i * 4] = (BYTE)std::lround(p[i].r * 255); b[i * 4 + 1] = (BYTE)std::lround(p[i].g * 255); b[i * 4 + 2] = (BYTE)std::lround(p[i].b * 255); b[i * 4 + 3] = 0; }
  auto abgr = [](Color c) { return (DWORD)(0xff000000u | (DWORD)std::lround(c.b * 255) << 16 | (DWORD)std::lround(c.g * 255) << 8 | (DWORD)std::lround(c.r * 255)); }; auto argb = [](Color c, DWORD a) { return (DWORD)(a << 24 | (DWORD)std::lround(c.r * 255) << 16 | (DWORD)std::lround(c.g * 255) << 8 | (DWORD)std::lround(c.b * 255)); }; DWORD menu = abgr(c), start = abgr(p[4]), z = argb(c, 0xc4); const wchar_t *dwm = L"Software\\Microsoft\\Windows\\DWM";
  RegSetKeyValueW(HKEY_CURRENT_USER, accentKey, L"AccentPalette", REG_BINARY, b, 32); RegSetKeyValueW(HKEY_CURRENT_USER, accentKey, L"AccentColorMenu", REG_DWORD, &menu, 4); RegSetKeyValueW(HKEY_CURRENT_USER, accentKey, L"StartColorMenu", REG_DWORD, &start, 4); RegSetKeyValueW(HKEY_CURRENT_USER, dwm, L"AccentColor", REG_DWORD, &menu, 4); RegSetKeyValueW(HKEY_CURRENT_USER, dwm, L"ColorizationColor", REG_DWORD, &z, 4); RegSetKeyValueW(HKEY_CURRENT_USER, dwm, L"ColorizationAfterglow", REG_DWORD, &z, 4); DWORD no = 0; RegSetKeyValueW(HKEY_CURRENT_USER, L"Control Panel\\Desktop", L"AutoColorization", REG_DWORD, &no, 4);
  readAccent(); sys::sayColours(true); if (framesOn()) paintFrames();
}

/* ---- the edge of every window ---- */
bool framesOn() { return keep::on(L"frames", false); }
static std::map<HWND, COLORREF> painted;
void paintFrames() { if (!framesOn() || shotMode()) return; auto a = Ink::accent; HWND f = GetForegroundWindow(); auto rgb = [](Color c) { return RGB((int)(c.r * 255), (int)(c.g * 255), (int)(c.b * 255)); }; COLORREF on = rgb(mix(a, hex(0x131315), .12f)), off = rgb(hex(0x2C2C30)); for (auto i = painted.begin(); i != painted.end();) i = IsWindow(i->first) ? std::next(i) : painted.erase(i); for (auto &p : apps::list) for (auto &w : p->wins) { COLORREF c = w.h == f ? on : off; auto i = painted.find(w.h); if (i != painted.end() && i->second == c) continue; painted[w.h] = c; DwmSetWindowAttribute(w.h, 34, &c, 4); } }
void frames(bool on) { keep::set(L"frames", on ? L"1" : L"0"); if (on) paintFrames(); else { COLORREF d = 0xFFFFFFFF; for (auto &p : painted) DwmSetWindowAttribute(p.first, 34, &d, 4); painted.clear(); } }
/* the edges go with us, the wish for them stays */
void framesOff() { COLORREF d = 0xFFFFFFFF; for (auto &p : painted) DwmSetWindowAttribute(p.first, 34, &d, 4); painted.clear(); }

/* ---- values with a way back ---- */
static vector<vector<wstring>> was; static bool blind = false; /* the note is there but cannot be read: nothing is changed then */ static void readWas() { was.clear(); auto p = dir() + L"was.txt"; blind = false; FILE *f = nullptr; for (int i = 0; i < 8 && !(f = _wfopen(p.c_str(), L"r, ccs=UTF-8")) && exists(p); i++) Sleep(20); if (!f) { blind = exists(p); return; } wchar_t b[2048]; while (fgetws(b, 2048, f)) { wstring s = b; while (!s.empty() && (s.back() == L'\n' || s.back() == L'\r')) s.pop_back(); vector<wstring> v; size_t i = 0; while (true) { auto j = s.find(L'\t', i); v.push_back(s.substr(i, j == wstring::npos ? j : j - i)); if (j == wstring::npos) break; i = j + 1; } if (v.size() == 4 && !v[3].empty()) was.push_back(v); } blind = ferror(f); fclose(f); }
static bool writeWas() { if (blind) return false; CreateDirectoryW(dir().c_str(), nullptr); wstring o = L"\xFEFF"; for (auto &v : was) o += v[0] + L"\t" + v[1] + L"\t" + v[2] + L"\t" + v[3] + L"\r\n"; return writeSafe(dir() + L"was.txt", utf8(o), true); }
/* does a value lead to a picture of ours, here or from an earlier home? */
static bool points(const wstring &v) { return StrStrIW(v.c_str(), L"\\Onyx\\icons\\") || StrStrIW(v.c_str(), dir().c_str()); }
/* keys that are empty now were ours */
static void prune(wstring k) { for (int n = 0; n < 3; n++) { DWORD sub = 1, val = 1; HKEY h; if (!RegOpenKeyExW(HKEY_CURRENT_USER, k.c_str(), 0, KEY_READ, &h)) { RegQueryInfoKeyW(h, nullptr, nullptr, nullptr, &sub, nullptr, nullptr, &val, nullptr, nullptr, nullptr, nullptr); RegCloseKey(h); if (sub || val) break; RegDeleteKeyW(HKEY_CURRENT_USER, k.c_str()); } auto s = k.rfind(L'\\'); if (s == wstring::npos) break; k = k.substr(0, s); if (k == L"Software\\Classes" || k == L"Software\\Classes\\CLSID" || k == L"Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\CLSID") break; } }
static wstring regGet(const wstring &k, const wstring &n, bool &there) { wchar_t b[1024]; DWORD l = sizeof b; there = RegGetValueW(HKEY_CURRENT_USER, k.c_str(), n.c_str(), RRF_RT_REG_SZ | RRF_RT_REG_EXPAND_SZ | RRF_NOEXPAND, nullptr, b, &l) == ERROR_SUCCESS; return there ? b : L""; }
static bool regSet(const wstring &group, const wstring &k, const wstring &n, const wstring &v) { if (held(k.c_str())) return true; bool known = false; for (auto &w : was) if (w[0] == group && w[1] == k && w[2] == n) known = true; if (!known) { bool there; auto o = regGet(k, n, there); if (there && (points(o) || o == L"OnyxOpen")) there = false; /* ours from before, without its note */ was.push_back({group, k, n, there ? L"=" + o : L"-"}); if (!writeWas()) { was.pop_back(); note("no note, so nothing is changed"); return false; } } return !RegSetKeyValueW(HKEY_CURRENT_USER, k.c_str(), n.empty() ? nullptr : n.c_str(), REG_SZ, v.c_str(), (DWORD)(v.size() + 1) * 2); }
static void regBack(const wstring &group) { if (held(group.c_str())) return; readWas(); for (auto i = was.begin(); i != was.end();) { if ((*i)[0] != group) { ++i; continue; } auto &w = *i; bool is = false; auto now_ = regGet(w[1], w[2], is); if (!is || !(points(now_) || now_ == L"OnyxOpen" || w[1].find(L"\\OnyxOpen") != wstring::npos)) { i = was.erase(i); continue; } /* changed by somebody else since: theirs stays */ if (w[3][0] == L'=') { auto v = w[3].substr(1); RegSetKeyValueW(HKEY_CURRENT_USER, w[1].c_str(), w[2].empty() ? nullptr : w[2].c_str(), v.find(L'%') != wstring::npos ? REG_EXPAND_SZ : REG_SZ, v.c_str(), (DWORD)(v.size() + 1) * 2); } else { RegDeleteKeyValueW(HKEY_CURRENT_USER, w[1].c_str(), w[2].empty() ? nullptr : w[2].c_str()); prune(w[1]); } i = was.erase(i); } writeWas(); }

/* ---- signs of folders ---- */
bool iconsOn() { return keep::on(L"icons", false); }
static const struct { const GUID *g; const wchar_t *n; } known[] = {{&FOLDERID_Desktop, L"desktop"}, {&FOLDERID_Documents, L"documents"}, {&FOLDERID_Downloads, L"downloads"}, {&FOLDERID_Music, L"music"}, {&FOLDERID_Pictures, L"pictures"}, {&FOLDERID_Videos, L"videos"}};
/* a folder of this person; in a test one that stands for it */
static wstring placeOf(int i) { if (testing()) return home() + L"places\\" + known[i].n; PWSTR p = nullptr; wstring s; if (SUCCEEDED(SHGetKnownFolderPath(*known[i].g, 0, nullptr, &p))) s = p; CoTaskMemFree(p); return s; }
static wstring lineOf(const wstring &ini) { wchar_t b[1024] = {}; GetPrivateProfileStringW(L".ShellClassInfo", L"IconResource", L"", b, 1024, ini.c_str()); return b; }
static bool lineTo(const wstring &ini, const wchar_t *v) { DWORD a = GetFileAttributesW(ini.c_str()); if (a == INVALID_FILE_ATTRIBUTES) return false; SetFileAttributesW(ini.c_str(), FILE_ATTRIBUTE_NORMAL); bool ok = WritePrivateProfileStringW(L".ShellClassInfo", L"IconResource", v, ini.c_str()); WritePrivateProfileStringW(nullptr, nullptr, nullptr, ini.c_str()); SetFileAttributesW(ini.c_str(), a); return ok; }
/* only the one line is put back, only when it is still ours, and in the folder it was changed in, wherever that one is now */
static void lineBack(int i) { wstring copy = dir() + known[i].n + L".ini.was", at = dir() + known[i].n + L".ini.path", kept = say::slurp(at), now_ = placeOf(i), old = exists(copy) ? lineOf(copy) : L""; if (points(old)) old.clear(); for (auto &p : {kept, now_}) if (!p.empty() && points(lineOf(p + L"\\desktop.ini"))) lineTo(p + L"\\desktop.ini", old.empty() ? nullptr : old.c_str()); if (points(lineOf(now_ + L"\\desktop.ini"))) return; DeleteFileW(copy.c_str()); DeleteFileW(at.c_str()); }
static void tell() { SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, nullptr, nullptr); for (auto &k : known) { PWSTR p = nullptr; if (SUCCEEDED(SHGetKnownFolderPath(*k.g, 0, nullptr, &p))) SHChangeNotify(SHCNE_UPDATEITEM, SHCNF_PATHW, p, nullptr); CoTaskMemFree(p); } }
/* the colour goes into the name, or Windows would keep showing the old picture */
static wstring common(); static wstring drawn(); void sweep(); static bool has(const wstring &f) { return GetFileAttributesW(f.c_str()) != INVALID_FILE_ATTRIBUTES; }
/* the set of now: one for "by kind", else one for every colour */
static wstring setName() { if (theme::now.folders == L"kind") return L"kind"; auto c = theme::folderTone(); wchar_t t[16]; swprintf(t, 16, L"%02x%02x%02x", (int)(c.r * 255), (int)(c.g * 255), (int)(c.b * 255)); return t; }
wstring signs() { auto d = dir() + setName() + L"\\"; return has(d + L"home.png") ? d : dir(); }
/* our explorer dyes these; a grey cannot be dyed, so then they are blue. The tone is written last. */
static Color rootTone() { float h = 0, s = 0, v = 0; theme::toHsv(Ink::accent, h, s, v); return s < .28f ? hex(0x5AA0F2) : Ink::accent; }
static bool rootFits() { char b[8] = {}; if (FILE *f = _wfopen((dir() + L"tone.txt").c_str(), L"rb")) { fread(b, 1, 6, f); fclose(f); } return theme::six(rootTone()) == wstring(b, b + strlen(b)); }
static wstring drawn() {
  CreateDirectoryW(dir().c_str(), nullptr); wstring d = dir() + setName() + L"\\"; if (!has(d + L"home.ico")) makeIcons(d); if (!rootFits()) { auto t = rootTone(); makeBig(dir(), t); if (FILE *f = _wfopen((dir() + L"tone.txt").c_str(), L"wb")) { for (auto c : theme::six(t)) fputc((char)c, f); fclose(f); } }
  return d;
}
/* The plain folder is one picture for the whole computer, so Windows asks for consent; the picture lies in a place of its own and is changed there with the colour. */
static wstring common() { if (testing()) return home() + L"common\\"; wchar_t b[MAX_PATH]; ExpandEnvironmentStringsW(L"%ProgramData%\\Onyx\\", b, MAX_PATH); return b; }
static const wchar_t *shellIcons = L"SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Shell Icons";
bool plainOn() { wchar_t b[512]; DWORD l = sizeof b; return RegGetValueW(HKEY_LOCAL_MACHINE, shellIcons, L"3", RRF_RT_REG_SZ, nullptr, b, &l) == ERROR_SUCCESS && wcsstr(b, L"\\Onyx\\"); }
int plain(bool on) { /* runs with consent, does only this */
  if (on) { for (auto n : {L"3", L"4"}) { wchar_t b[512]; DWORD l = sizeof b; if (RegGetValueW(HKEY_LOCAL_MACHINE, shellIcons, n, RRF_RT_REG_SZ | RRF_RT_REG_EXPAND_SZ | RRF_NOEXPAND, nullptr, b, &l) == ERROR_SUCCESS && !wcsstr(b, L"\\Onyx\\")) return 2; } for (auto x : {std::pair{L"3", L"folder.ico,0"}, std::pair{L"4", L"open.ico,0"}}) { auto v = common() + x.second; if (RegSetKeyValueW(HKEY_LOCAL_MACHINE, shellIcons, x.first, REG_SZ, v.c_str(), (DWORD)(v.size() + 1) * 2)) return 1; } }
  else if (plainOn()) { RegDeleteKeyValueW(HKEY_LOCAL_MACHINE, shellIcons, L"3"); RegDeleteKeyValueW(HKEY_LOCAL_MACHINE, shellIcons, L"4"); HKEY h; DWORD sub = 1, val = 1; if (!RegOpenKeyExW(HKEY_LOCAL_MACHINE, shellIcons, 0, KEY_READ, &h)) { RegQueryInfoKeyW(h, nullptr, nullptr, nullptr, &sub, nullptr, nullptr, &val, nullptr, nullptr, nullptr, nullptr); RegCloseKey(h); if (!sub && !val) RegDeleteKeyW(HKEY_LOCAL_MACHINE, shellIcons); } } if (!on) sweep(); return 0;
}
/* asks for consent and waits for the answer; true when it is as it should be. Never in a package: there the registry for all people is not ours to touch. */
static bool consent(bool on) { if (plainOn() == on || packaged()) return true; if (on) { wstring d = drawn(); CreateDirectoryW(common().c_str(), nullptr); for (auto n : {L"folder.ico", L"open.ico"}) CopyFileW((d + n).c_str(), (common() + n).c_str(), FALSE); }
  if (dry(L"consent", on ? L"on" : L"off")) { if (_wgetenv(L"ONYX_CONSENT")) plain(on); return plainOn() == on; }
  auto m = self(); SHELLEXECUTEINFOW x{sizeof x}; x.fMask = SEE_MASK_NOCLOSEPROCESS | SEE_MASK_NOASYNC | SEE_MASK_FLAG_NO_UI; x.lpVerb = L"runas"; x.lpFile = m.c_str(); x.lpParameters = on ? L"--dress plain 1" : L"--dress plain 0"; x.nShow = SW_HIDE; if (ShellExecuteExW(&x) && x.hProcess) { WaitForSingleObject(x.hProcess, 30000); CloseHandle(x.hProcess); } if (on && !plainOn()) sweep(); return plainOn() == on; }
/* only from its own switch: never comes up by itself */
void plainAsk(bool on) { apart([on] { consent(on); SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, nullptr, nullptr); ui([] { settingsPoke(L"look"); }); }); }
/* the last step of giving back; the one who waits for us has no more than a minute */
bool plainBack() { if (packaged()) return true; auto done = std::make_shared<std::atomic<int>>(0); apart([done] { *done = consent(false) ? 1 : 2; }); for (int i = 0; i < 400 && !*done; i++) Sleep(100); bool ok = *done == 1; if (ok) sweep(); SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST | SHCNF_FLUSHNOWAIT, nullptr, nullptr); if (!ok) note("the picture of plain folders was not given back"); return ok; }
static const wchar_t *own_[][2] = {{L"desktop", L"{B4BFCC3A-DB2C-424C-B029-7FE99A87C641}"}, {L"documents", L"{d3162b92-9365-467a-956b-92703aca08af}"}, {L"downloads", L"{088e3905-0323-4b02-9826-5d99428e115f}"}, {L"music", L"{3dfdf296-dbec-4fb4-81d1-6a3438bcf4de}"}, {L"pictures", L"{24ad3ad4-a569-4530-98e1-ab02f9417aa8}"}, {L"videos", L"{f86fa3ab-70d2-4fc7-9c99-fcbf05467f3a}"}};
/* every value of ours in the registry of this person that leads to us goes, with or without a note */
bool clean() {
  const wstring c = L"Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\CLSID\\", bin = c + L"{645FF040-5081-101B-9F08-00AA002F954E}\\DefaultIcon"; vector<std::pair<wstring, wstring>> v{{L"Software\\Classes\\Directory\\DefaultIcon", L""}, {L"Software\\Classes\\Folder\\DefaultIcon", L""}, {c + L"{20D04FE0-3AEA-1069-A2D8-08002B30309D}\\DefaultIcon", L""}, {bin, L""}, {bin, L"empty"}, {bin, L"full"}}; for (auto &o : own_) v.push_back({wstring(L"Software\\Classes\\CLSID\\") + o[1] + L"\\DefaultIcon", L""});
  bool is = false, ok = true; for (auto &x : v) if (auto now_ = regGet(x.first, x.second, is); is && points(now_)) { ok = !RegDeleteKeyValueW(HKEY_CURRENT_USER, x.first.c_str(), x.second.empty() ? nullptr : x.second.c_str()) && ok; prune(x.first); }
  for (wstring k : {L"Software\\Classes\\Directory\\shell", L"Software\\Classes\\Drive\\shell"}) { if (regGet(k, L"", is) == L"OnyxOpen" && is) ok = !RegDeleteKeyValueW(HKEY_CURRENT_USER, k.c_str(), nullptr) && ok; auto r = RegDeleteTreeW(HKEY_CURRENT_USER, (k + L"\\OnyxOpen").c_str()); ok = (!r || r == ERROR_FILE_NOT_FOUND || r == ERROR_PATH_NOT_FOUND) && ok; prune(k); }
  for (int i = 0; i < (int)std::size(known); i++) { lineBack(i); if (points(lineOf(placeOf(i) + L"\\desktop.ini"))) ok = false; } if (!ok) note("something of ours could not be given back"); return ok;
}
void icons(bool on) {
  if (on) {
    readWas(); if (blind) { note("was.txt cannot be read"); return; } wstring d = drawn(); if (plainOn()) for (auto n : {L"folder.ico", L"open.ico"}) CopyFileW((d + n).c_str(), (common() + n).c_str(), FALSE); for (auto k : {L"Software\\Classes\\Directory\\DefaultIcon", L"Software\\Classes\\Folder\\DefaultIcon"}) regSet(L"icons", k, L"", d + L"folder.ico"); const wstring c = L"Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\CLSID\\"; regSet(L"icons", c + L"{20D04FE0-3AEA-1069-A2D8-08002B30309D}\\DefaultIcon", L"", d + L"pc.ico"); const wstring bin = c + L"{645FF040-5081-101B-9F08-00AA002F954E}\\DefaultIcon"; SHQUERYRBINFO q{sizeof q}; SHQueryRecycleBinW(nullptr, &q); regSet(L"icons", bin, L"", d + (q.i64NumItems ? L"binfull.ico,0" : L"bin.ico,0")); regSet(L"icons", bin, L"empty", d + L"bin.ico,0"); regSet(L"icons", bin, L"full", d + L"binfull.ico,0");
    for (auto &o : own_) regSet(L"icons", wstring(L"Software\\Classes\\CLSID\\") + o[1] + L"\\DefaultIcon", L"", d + o[0] + L".ico");
    for (int i = 0; i < (int)std::size(known); i++) { wstring p = placeOf(i), ini = p + L"\\desktop.ini", copy = dir() + known[i].n + L".ini.was", at = dir() + known[i].n + L".ini.path", kept = say::slurp(at); if (!kept.empty() && _wcsicmp(kept.c_str(), p.c_str())) lineBack(i); /* the folder has moved */ if (!exists(ini)) continue; if (!exists(copy)) { CopyFileW(ini.c_str(), copy.c_str(), TRUE); SetFileAttributesW(copy.c_str(), FILE_ATTRIBUTE_NORMAL); } if (!exists(copy) || (!exists(at) && !writeSafe(at, utf8(p), true))) continue; lineTo(ini, (d + known[i].n + L".ico,0").c_str()); }
  } else { regBack(L"icons"); for (int i = 0; i < (int)std::size(known); i++) lineBack(i); }
  keep::set(L"icons", on ? L"1" : L"0"); tell(); if (!on && !leaving && plainOn()) plainAsk(false);
}
/* pictures that are missing are made once, in a process of its own */
void bigSigns(bool here) { if (here) { drawn(); return; } if (!has(dir() + setName() + L"\\home.ico") || !rootFits()) newSigns(); }
/* the two pictures that lie where all people of the computer can see them */
void sweep() { if (plainOn()) return; for (auto n : {L"folder.ico", L"open.ico"}) DeleteFileW((common() + n).c_str()); RemoveDirectoryW(common().c_str()); }
/* a new colour: the pictures are drawn by a process of their own, the bar only puts them in place; colours of long ago are thrown away */
int signsRound = 0; static wstring sixOf() { return setName(); }
void newSigns() {
  static wstring last, was; auto six = sixOf(); if (has(dir() + six + L"\\home.ico") && rootFits() && (last.empty() || last == six)) { last = six; return; } was = last; last = six;
  aside([six, old = was] { wchar_t me[MAX_PATH], c[MAX_PATH + 32]; GetModuleFileNameW(nullptr, me, MAX_PATH); swprintf(c, MAX_PATH + 32, L"\"%ls\" --dress signs", me); STARTUPINFOW si{sizeof si}; PROCESS_INFORMATION pi{}; if (CreateProcessW(nullptr, c, nullptr, nullptr, FALSE, CREATE_NO_WINDOW, nullptr, nullptr, &si, &pi)) { WaitForSingleObject(pi.hProcess, 20000); CloseHandle(pi.hThread); CloseHandle(pi.hProcess); }
    ui([six, old] { if (sixOf() != six) return; signsRound++; if (old != six) redrawIcons(); aside([six, old] { WIN32_FIND_DATAW f; HANDLE h = FindFirstFileW((dir() + L"*").c_str(), &f); if (h == INVALID_HANDLE_VALUE) return; vector<wstring> gone; do { wstring n = f.cFileName; Color c; if ((f.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY) && theme::parse(n, c) && n != six && n != old) gone.push_back(dir() + n + L"\\"); } while (FindNextFileW(h, &f)); FindClose(h); for (auto &d : gone) { for (auto g : {L"*.ico", L"*.png"}) { HANDLE k = FindFirstFileW((d + g).c_str(), &f); if (k == INVALID_HANDLE_VALUE) continue; do DeleteFileW((d + f.cFileName).c_str()); while (FindNextFileW(k, &f)); FindClose(k); } RemoveDirectoryW(d.c_str()); } }); }); });
}
void redrawIcons() { drawn(); if (iconsOn()) icons(true); }

/* ---- folders open in our own explorer ---- */
/* our explorer waits ready, so that the first folder opens at once */
/* what Windows starts when a folder is opened: the small starter that only tells our explorer the way, where it is there */
static wstring opener() { auto x = ownExplorer(), o = x.substr(0, x.rfind(L'\\') + 1) + L"onyx-open.exe"; if (x.empty() || GetFileAttributesW(x.c_str()) == INVALID_FILE_ATTRIBUTES) return L""; if (GetFileAttributesW(o.c_str()) == INVALID_FILE_ATTRIBUTES) o = kin(L"onyx-open.exe"); return o.empty() ? x : o; }
/* whoever had folders on before gets the newer command; only our own entry is written, and only when it is another one */
static void refit() { auto x = opener(); if (x.empty()) return; for (auto k : {L"Software\\Classes\\Directory\\shell\\OnyxOpen\\command", L"Software\\Classes\\Drive\\shell\\OnyxOpen\\command"}) { bool there; auto o = regGet(k, L"", there); wstring v = L"\"" + x + L"\" \"%1\""; if (!there || o == v || held(k)) continue; RegSetKeyValueW(HKEY_CURRENT_USER, k, nullptr, REG_SZ, v.c_str(), (DWORD)(v.size() + 1) * 2); note("folders: now opened by %ls", x.c_str()); } }
void readyExplorer() { if (!foldersOn()) return; refit(); aside([] { if (HANDLE m = OpenMutexW(SYNCHRONIZE, FALSE, L"Onyx.One")) { CloseHandle(m); return; } auto x = ownExplorer(); if (GetFileAttributesW(x.c_str()) != INVALID_FILE_ATTRIBUTES) ShellExecuteW(nullptr, nullptr, x.c_str(), L"--quiet", nullptr, SW_SHOWNORMAL); }); }
bool foldersOn() { return keep::on(L"folders", false); }
void folders(bool on) { readWas(); if (on) { if (blind) return; auto x = opener(); if (x.empty()) return; for (auto k : {L"Software\\Classes\\Directory\\shell", L"Software\\Classes\\Drive\\shell"}) { regSet(L"folders", wstring(k) + L"\\OnyxOpen\\command", L"", L"\"" + x + L"\" \"%1\""); regSet(L"folders", wstring(k) + L"\\OnyxOpen", L"", tr(L"Atidaryti")); regSet(L"folders", k, L"", L"OnyxOpen"); } } else regBack(L"folders"); keep::set(L"folders", on ? L"1" : L"0"); if (on) readyExplorer(); SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, nullptr, nullptr); }
}
