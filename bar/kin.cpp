#include "ui.h"
#include "theme.h"
#include "winrt.h"
#include <appmodel.h>
#include <wtsapi32.h>
#include <tlhelp32.h>
/* The programs of Onyx among each other: where each of them lies, starting with Windows, the language of all, and giving everything back. */
wstring grown(const wchar_t *s) { wchar_t b[1024] = {}; DWORD n = ExpandEnvironmentStringsW(s, b, 1024); return n && n <= 1024 ? b : L""; }
wstring self() { static const wstring p = [] { wstring b(1024, 0); DWORD n = GetModuleFileNameW(nullptr, b.data(), 1024); b.resize(n); return b; }(); return p; }
bool exists(const wstring &p) { return !p.empty() && GetFileAttributesW(p.c_str()) != INVALID_FILE_ATTRIBUTES; } static bool there(const wstring &p) { return exists(p); }
std::string utf8(const wstring &s) { int n = WideCharToMultiByte(CP_UTF8, 0, s.c_str(), (int)s.size(), nullptr, 0, nullptr, nullptr); std::string b(n, 0); WideCharToMultiByte(CP_UTF8, 0, s.c_str(), (int)s.size(), b.data(), n, nullptr, nullptr); return b; }
bool writeSafe(const wstring &p, const std::string &b, bool sure) {
  auto t = p + L".new"; HANDLE f = CreateFileW(t.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr); if (f == INVALID_HANDLE_VALUE) return false; DWORD n = 0; bool ok = WriteFile(f, b.data(), (DWORD)b.size(), &n, nullptr) && n == b.size(); if (ok && sure) FlushFileBuffers(f); ok = CloseHandle(f) && ok;
  for (int i = 0; ok && i < 5; i++) { if (MoveFileExW(t.c_str(), p.c_str(), MOVEFILE_REPLACE_EXISTING)) return true; Sleep(8); /* another of us reads it just now */ } DeleteFileW(t.c_str()); return false;
}
/* ---- one bar only ---- */
static const wstring &oneName() { static const wstring n = [] { wstring s = L"Local\\Onyx.Bar"; if (testing()) s += L"." + std::to_wstring(id("home", home())); return s; }(); return n; }
/* held until the end of the process, from before anything is shown; who comes after waits for it */
bool theOne(int ms) { static HANDLE m = CreateMutexW(nullptr, FALSE, oneName().c_str()); if (!m) return true; auto r = WaitForSingleObject(m, ms); return r == WAIT_OBJECT_0 || r == WAIT_ABANDONED; }
bool oneLives() { HANDLE m = OpenMutexW(SYNCHRONIZE | MUTEX_MODIFY_STATE, FALSE, oneName().c_str()); if (!m) return false; auto r = WaitForSingleObject(m, 0); if (r != WAIT_TIMEOUT) ReleaseMutex(m); CloseHandle(m); return r == WAIT_TIMEOUT; }
/* found from our own place upwards, as installed (view\onyx-view.exe) or as built (view\out\onyx-view.exe); empty when it is not here */
wstring kin(const wstring &what) {
  static std::mutex m; static std::map<wstring, wstring> kept; std::lock_guard<std::mutex> g(m); if (auto i = kept.find(what); i != kept.end()) return i->second;
  vector<wstring> rest{what}; if (what == L"Onyx.exe") rest.push_back(L"explorer\\bin\\Release\\net9.0-windows10.0.22621.0\\Onyx.exe"); else if (what.rfind(L"onyx-", 0) == 0) { auto n = what.substr(5, what.size() - 9); rest = {n + L"\\" + what, n + L"\\out\\" + what}; }
  wstring d = self(); if (auto e = _wgetenv(L"ONYX_ROOT")) d = wstring(e) + L"\\x"; for (int i = 0; i < 5; i++) { auto j = d.find_last_of(L'\\'); if (j == wstring::npos) break; d.resize(j); for (auto &r : rest) if (there(d + L"\\" + r)) return kept[what] = d + L"\\" + r; } return L"";
}
bool packaged() { static const bool p = [] { UINT32 n = 0; return GetCurrentPackageFullName(&n, nullptr) == ERROR_INSUFFICIENT_BUFFER; }(); return p; }
/* starts one of us; with ms > 0 waits for its end */
/* a test with its own home: what would be started or written outside it is only noted */
bool testing() { static const bool d = _wgetenv(L"ONYX_HOME") && _wgetenv(L"ONYX_DRY"); return d; }
bool dry(const wchar_t *what, const wstring &more) { const bool d = testing(); if (d) note("dry: %ls %ls", what, more.c_str()); return d; }
static bool run_(const wstring &exe, const wchar_t *what, int ms) { if (dry(L"run", exe.empty() ? L"(missing)" : wstring(PathFindFileNameW(exe.c_str())) + L" " + what)) return !exe.empty(); if (exe.empty()) return false; wstring c = L"\"" + exe + L"\" " + what; STARTUPINFOW si{sizeof si}; PROCESS_INFORMATION pi{}; if (!CreateProcessW(nullptr, c.data(), nullptr, nullptr, FALSE, 0, nullptr, nullptr, &si, &pi)) return false; AllowSetForegroundWindow(pi.dwProcessId); if (ms) WaitForSingleObject(pi.hProcess, ms); CloseHandle(pi.hThread); CloseHandle(pi.hProcess); return true; }
static bool deskRuns() { HANDLE m = OpenMutexW(SYNCHRONIZE, FALSE, L"Onyx.One"); if (m) CloseHandle(m); return m; } static bool wallRuns() { return FindWindowW(L"Onyx.Wall", nullptr) != nullptr; }
/* Our explorer is asked to end. 0: it has ended; 1: it copies files and stays; else it did not end. Now: it ends its copying cleanly first, for that it may take 25 s. Idle: it ends only when no window of the person is open. */
enum How { Plain, Now, Idle }; static int endDesk(How how, int ms) {
  if (testing()) { static bool busy = _wgetenv(L"ONYX_BUSY"); if (how == Now) busy = false; dry(L"end the explorer", how == Now ? L"now" : busy ? L"it copies" : L""); return busy; } auto o = kin(L"Onyx.exe"); if (o.empty() || !deskRuns()) return 0;
  wstring c = L"\"" + o + (how == Now ? L"\" --quit --now" : how == Idle ? L"\" --quit --idle" : L"\" --quit"); STARTUPINFOW si{sizeof si}; PROCESS_INFORMATION pi{}; if (!CreateProcessW(nullptr, c.data(), nullptr, nullptr, FALSE, 0, nullptr, nullptr, &si, &pi)) return 2; DWORD e = 2; if (WaitForSingleObject(pi.hProcess, ms) == WAIT_OBJECT_0) GetExitCodeProcess(pi.hProcess, &e); CloseHandle(pi.hThread); CloseHandle(pi.hProcess); if (!e) for (int i = 0; i < 100 && deskRuns(); i++) Sleep(60); return e ? (int)e : deskRuns() ? 2 : 0;
}
bool deskBusy() { return endDesk(Plain, 12000) == 1; }
static bool gone(bool (*f)(), int ms) { for (; ms > 0 && f(); ms -= 60) Sleep(60); return !f(); }

/* ---- starting with Windows ----
   In a package only its own StartupTask counts (the manifest names it "Onyx"); else a line in Run for each part of us. Windows may switch either off, and that is respected. */
static const wchar_t *runKey = L"Software\\Microsoft\\Windows\\CurrentVersion\\Run", *okKey = L"Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\Run";
static const GUID iidTasks = {0xee5b60bd, 0xa148, 0x41a7, {0xb2, 0x6e, 0xe8, 0xb8, 0x8a, 0x1e, 0x62, 0xf8}}, iidInstance = {0x9d11e77f, 0x9ea6, 0x47af, {0xa6, 0xec, 0x46, 0x78, 0x4c, 0x5b, 0xa2, 0x54}};
static bool task(Ref<IUnknown> &t) { Ref<IUnknown> st, op; HSTRING n; WindowsCreateString(L"Onyx", 4, &n); bool ok = SUCCEEDED(factory(L"Windows.ApplicationModel.StartupTask", iidTasks, (void **)&st)) && SUCCEEDED(call(st, 7, n, &op)) && wait(op, (void **)&t) && t; WindowsDeleteString(n); return ok; }
static std::atomic<int> state{-1}; static double looked = -9; /* 2 and 4: on */
static void askTask() { aside([] { Ref<IUnknown> t; int s = 0; if (task(t)) call(t, 8, &s); if (state.exchange(s) != s) ui([] { looked = -9; settingsPoke(L"onyx"); }); }); }
static vector<wstring> lines() { /* the names under which we stand in Run, whoever wrote them */
  vector<wstring> v; HKEY k; if (RegOpenKeyExW(HKEY_CURRENT_USER, runKey, 0, KEY_READ, &k)) return v; auto desk = kin(L"Onyx.exe"); for (DWORD i = 0;; i++) { wchar_t n[256], d[1024]; DWORD nl = 256, dl = sizeof d - 2, t = 0; auto r = RegEnumValueW(k, i, n, &nl, nullptr, &t, (BYTE *)d, &dl); if (r == ERROR_NO_MORE_ITEMS) break; if (r || t != REG_SZ) continue; d[dl / 2] = 0; wstring c = d; if (!c.empty() && c[0] == L'"') c = c.substr(1, c.find(L'"', 1) - 1); auto f = PathFindFileNameW(c.c_str()); if (!_wcsicmp(f, L"onyx-bar.exe") || !_wcsicmp(f, L"onyx-guard.exe") || !_wcsicmp(f, L"onyx-wall.exe") || (!desk.empty() && !_wcsicmp(c.c_str(), desk.c_str()))) v.push_back(n); } RegCloseKey(k); return v;
}
static bool allowed(const wstring &n) { BYTE d[12] = {}; DWORD l = 12; return RegGetValueW(HKEY_CURRENT_USER, okKey, n.c_str(), RRF_RT_REG_BINARY, nullptr, d, &l) != ERROR_SUCCESS || !(d[0] & 1); }
bool startsWith() { static bool is = false; double t = seconds(); if (t - looked < 1.5) return is; looked = t; if (packaged()) { int s = state; askTask(); return is = s == 2 || s == 4; } is = false; for (auto &n : lines()) if (allowed(n)) is = true; return is; }
static void startWith(bool on, bool bar_, bool desk, bool wall) { if (dry(L"autostart", (on ? L"on" : L"off") + wstring(bar_ ? L" bar" : L"") + (desk ? L" desk" : L"") + (wall ? L" wall" : L""))) return;
  looked = -9; if (packaged()) { aside([on] { Ref<IUnknown> t; if (!task(t)) return; int s = 0; if (!on) call(t, 7); else { call(t, 8, &s); if (s == 1 || s == 3) { /* switched off in Windows: only there it can be switched on */ ui([] { ShellExecuteW(nullptr, nullptr, L"ms-settings:startupapps", nullptr, nullptr, SW_SHOWNORMAL); }); } else if (s == 0) { Ref<IUnknown> op; int got = 0; if (SUCCEEDED(call(t, 6, &op))) wait(op, (void **)&got, 60000); } } askTask(); }); return; }
  for (auto &n : lines()) { RegDeleteKeyValueW(HKEY_CURRENT_USER, runKey, n.c_str()); RegDeleteKeyValueW(HKEY_CURRENT_USER, okKey, n.c_str()); } if (!on) return;
  auto put = [](const wchar_t *n, const wstring &exe, const wchar_t *how) { if (exe.empty()) return; wstring v = L"\"" + exe + L"\"" + how; RegSetKeyValueW(HKEY_CURRENT_USER, runKey, n, REG_SZ, v.c_str(), (DWORD)(v.size() + 1) * 2); }; if (bar_) put(L"Onyx juosta", self(), L""); if (desk) put(L"Onyx", kin(L"Onyx.exe"), L" --quiet"); if (wall) put(L"Onyx fonas", kin(L"onyx-wall.exe"), L" --quiet");
}
/* from the settings: all of us that are here now */
void startWith(bool on) { startWith(on, true, deskRuns(), wallRuns()); }
/* did Windows start us by itself, inside a package? */
bool byWindows() { if (!packaged()) return false; Ref<IUnknown> st, a; int k = 0; return SUCCEEDED(factory(L"Windows.ApplicationModel.AppInstance", iidInstance, (void **)&st)) && SUCCEEDED(call(st, 7, &a)) && a && SUCCEEDED(call(a, 6, &k)) && k == 1020; }

/* ---- the others, as they were chosen on the first page ---- */
bool partOn(const wchar_t *k) { return keep::get(wstring(L"part.") + k) == L"1"; }
/* who never saw the first page has no choice of parts written down: then the switch of the desktop in settings.txt tells */ static bool deskMeant() { return partOn(L"desk") || (keep::get(L"asked").empty() && keep::get(L"part.desk").empty() && (L"\n" + say::slurp(home() + L"settings.txt")).find(L"\ndesk=1") != wstring::npos); }
void wakeKin() { if (deskMeant() && !deskRuns()) run_(kin(L"Onyx.exe"), L"--quiet", 0); /* also one chosen in the gallery later */ bool film = (L"\n" + say::slurp(home() + L"wall.txt")).find(L"\non\t1") != wstring::npos; if ((partOn(L"wall") || film) && !wallRuns()) run_(kin(L"onyx-wall.exe"), L"--quiet", 0); }
/* At the sign-in everything of the computer wants the disk and the card at once, and one of us may fall over that: we look again when it is calmer, twice, and never later: who ends one of us by hand wants it so. */
void kinAgain() { apart([] { for (int ms : {20000, 40000}) { Sleep(ms); ui([] { wakeKin(); }); } }); }
/* seconds since the person signed in; -1 when Windows does not say */
int sinceSignIn() { WTSINFOW *i = nullptr; DWORD n = 0; int s = -1; if (WTSQuerySessionInformationW(nullptr, WTS_CURRENT_SESSION, WTSSessionInfo, (LPWSTR *)&i, &n) && i && n >= sizeof *i && i->LogonTime.QuadPart > 0) s = (int)std::clamp<long long>((i->CurrentTime.QuadPart - i->LogonTime.QuadPart) / 10000000, 0, 1 << 30); if (i) WTSFreeMemory(i); return s; }
void choseParts(bool bar_, bool desk, bool wall, bool boot) {
  bool hadDesk = partOn(L"desk"), hadWall = partOn(L"wall"); auto set = [](const wchar_t *k, bool v) { keep::set(wstring(L"part.") + k, v ? L"1" : L"0"); }; set(L"bar", bar_); set(L"desk", desk); set(L"wall", wall); keep::set(L"asked", L"1"); setLine(L"desk", desk ? L"1" : L"0"); startWith(boot, bar_, desk, wall);
  auto o = kin(L"Onyx.exe"), w = kin(L"onyx-wall.exe"); if (desk && !deskRuns()) run_(o, L"--quiet", 0); if (!desk && hadDesk && deskRuns() && endDesk(Plain, 6000)) { keep::set(L"desk.later", L"end"); deskLater(); } if (wall) run_(w, hadWall ? L"--quiet" : L"--set scene:onyx", 0); else if (hadWall) { run_(w, L"--off", 6000); run_(w, L"--quit", 6000); }
}

/* What our explorer could not do at once, because it was copying files, is done when it has nothing to do and no window of it is open: it begins anew ("anew") or ends ("end"). */
static bool deskShown() { bool any = false; EnumWindows([](HWND h, LPARAM l) -> BOOL { if (!IsWindowVisible(h) || (GetWindowLongW(h, GWL_EXSTYLE) & WS_EX_TOOLWINDOW)) return TRUE; DWORD p = 0; GetWindowThreadProcessId(h, &p); if (_wcsicmp(PathFindFileNameW(apps::processPath(p).c_str()), L"Onyx.exe")) return TRUE; *(bool *)l = true; return FALSE; }, (LPARAM)&any); return any; }
void deskLater() { static bool waits = false; auto what = keep::get(L"desk.later"); if (waits || what.empty() || shotMode()) return; waits = true; apart([what] { int e = 1, rest = 20000; while (deskRuns()) { Sleep(testing() ? 1000 : rest); if (deskShown()) continue; e = endDesk(Idle, 12000); if (e != 1) break; rest = 60000; } ui([what, e] { waits = false; keep::set(L"desk.later", L""); if (what == L"anew" && !e) run_(kin(L"Onyx.exe"), L"--quiet", 0); }); }); }

/* ---- settings.txt is read by all of us: one line is changed, the others stay ---- */
void setLine(const wstring &k, const wstring &v) {
  if (shotMode()) return; auto f = home() + L"settings.txt", s = say::slurp(f), o = wstring(); { WIN32_FILE_ATTRIBUTE_DATA a{}; if (s.empty() && GetFileAttributesExW(f.c_str(), GetFileExInfoStandard, &a) && a.nFileSizeLow > 3) return; /* it is there but cannot be read: never written over */ } bool did = false; for (size_t i = 0; i < s.size();) { auto e = s.find(L'\n', i); if (e == wstring::npos) e = s.size(); auto l = s.substr(i, e - i); i = e + 1; while (!l.empty() && l.back() == L'\r') l.pop_back(); if (l.rfind(k + L"=", 0) == 0) { if (did) continue; l = k + L"=" + v; did = true; } if (!l.empty()) o += l + L"\r\n"; } if (!did) o += k + L"=" + v + L"\r\n";
  writeSafe(f, utf8(o), true);
}

/* ---- the language ---- */
wstring spoken() { auto s = L"\n" + say::slurp(home() + L"settings.txt"); auto k = s.find(L"\nlang="); if (k == wstring::npos) return L"auto"; k += 6; auto v = say::plain(s.substr(k, s.find_first_of(L"\r\n", k) - k)); return v.empty() || !say::have(v) ? L"auto" : v; }
/* every language that lies in lang\, under its own name */
vector<std::pair<wstring, wstring>> tongues() {
  vector<std::pair<wstring, wstring>> v; vector<wstring> c{L"lt"}; WIN32_FIND_DATAW f; if (!say::folder().empty()) { HANDLE h = FindFirstFileW((say::folder() + L"*.txt").c_str(), &f); if (h != INVALID_HANDLE_VALUE) { do { wstring n = f.cFileName; n.resize(n.size() - 4); if (n.size() == 2 && n != L"lt") c.push_back(n); } while (FindNextFileW(h, &f)); FindClose(h); } }
  for (auto &x : c) { wchar_t b[80] = {}, u[4] = {}; GetLocaleInfoEx(x.c_str(), LOCALE_SNATIVELANGUAGENAME, b, 80); wstring n = b; if (n.empty()) continue; if (x == L"nb") n = L"norsk"; if (auto i = n.find(L" ("); i != wstring::npos) n.resize(i); if (LCMapStringEx(x.c_str(), LCMAP_UPPERCASE | LCMAP_LINGUISTIC_CASING, n.c_str(), 1, u, 4, nullptr, nullptr, 0) > 0) n[0] = u[0]; v.push_back({x, n}); } std::sort(v.begin(), v.end(), [](auto &a, auto &b) { return inOrder(a.second, b.second) < 0; }); return v;
}
/* whoever of us has no window of the person in it begins anew: the bar, the wallpaper, the explorer; never the pictures and the player */
void speak(const wstring &code) { setLine(L"lang", code); if (shotMode()) return; aside([] { auto o = kin(L"Onyx.exe"), w = kin(L"onyx-wall.exe"); bool had = deskRuns(); if (wallRuns()) { run_(w, L"--quit", 6000); if (gone(wallRuns, 6000)) run_(w, L"--quiet", 0); } int e = endDesk(Plain, 12000); if (!e && had) run_(o, L"--quiet", 0); ui([e] { if (e) keep::set(L"desk.later", L"anew"); beginAnew(L"time"); }); }); }

/* ---- the wallpaper of Windows, when a picture is chosen in our settings ---- */
static Ref<IDesktopWallpaper> papers() { Ref<IDesktopWallpaper> d; CoCreateInstance(CLSID_DesktopWallpaper, nullptr, CLSCTX_ALL, __uuidof(IDesktopWallpaper), (void **)&d); return d; }
static wstring paperNow(IDesktopWallpaper *d) { LPWSTR p = nullptr; if (d) d->GetWallpaper(nullptr, &p); wstring s = p ? p : L""; CoTaskMemFree(p); return s; }
void wall(const wstring &p) { aside([p] { auto d = papers(); if (!d) return; auto old = paperNow(d); DESKTOP_WALLPAPER_POSITION fit = DWPOS_FILL; d->GetPosition(&fit); d->SetPosition(DWPOS_FILL); if (FAILED(d->SetWallpaper(nullptr, p.c_str()))) { d->SetPosition(fit); return; } ui([p, old, fit] { if (keep::get(L"wall.set").empty()) { keep::set(L"wall.was", old); keep::set(L"wall.fit", std::to_wstring((int)fit)); } keep::set(L"wall.set", p); SetTimer(host, 3, 700, nullptr); }); }); }
static void paperBack() { auto set = keep::get(L"wall.set"), was = keep::get(L"wall.was"); if (set.empty()) return; if (auto d = papers(); d && !_wcsicmp(paperNow(d).c_str(), set.c_str())) { if (there(was)) d->SetWallpaper(nullptr, was.c_str()); d->SetPosition((DESKTOP_WALLPAPER_POSITION)_wtoi(keep::get(L"wall.fit", L"4").c_str())); } keep::set(L"wall.set", L""); }

/* ---- everything as it was before us ---- */
/* False: our explorer copies files and the person does not want that broken off; then all stays as it is. Else first the others, waited for, on a worker; then what the bar itself has changed, on the drawing thread */
bool leaveKin(bool loud) {
  int e = endDesk(Plain, 12000); if (e == 1 && loud && MessageBoxW(nullptr, tr(L"Dar kopijuojami failai. Nutraukti kopijavimą?"), L"Onyx", MB_YESNO | MB_DEFBUTTON2 | MB_ICONQUESTION | MB_SETFOREGROUND | MB_TOPMOST) == IDYES && (e = endDesk(Now, 32000)) == 1) MessageBoxW(nullptr, tr(L"Onyx dar kopijuoja failus. Palaukite, kol baigs, ir bandykite iš naujo."), L"Onyx", MB_OK | MB_ICONINFORMATION | MB_SETFOREGROUND | MB_TOPMOST); if (e == 1) return false; /* nothing has been touched yet */
  startWith(false); auto w = kin(L"onyx-wall.exe"); if (!w.empty()) { run_(w, L"--off", 9000); if (wallRuns()) { Sleep(300); run_(w, L"--quit", 5000); gone(wallRuns, 6000); } } return true;
}
/* by what is found, not by what our notes say: they may be gone. True when nothing of ours is left. */
bool leaveOurs() {
  dress::leaving = true; dress::frames(false); dress::icons(false); dress::folders(false); bool ok = dress::clean(); { Color w, g, o; if (dress::windowsAccent(w) && theme::parse(keep::get(L"accent.given"), g) && theme::same(w, g) && theme::parse(keep::get(L"accent.was"), o) && !dress::accentBack()) dress::accent(o); keep::set(L"accent.given", L""); } sys::darkBack(); paperBack(); mail::forget();
  for (auto k : {L"part.bar", L"part.desk", L"part.wall", L"asked"}) keep::set(k, L"0"); return ok && (testing() || packaged() || lines().empty());
}
/* the last step, on a thread of its own: what lies in the part of the registry for all people needs consent, and is waited for */
bool leaveLast(bool loud) { bool lit = light::back() == light::Done; while (!lit && loud && MessageBoxW(nullptr, tr(L"Dalis Windows dalių liko išjungta: Windows neleido jų pakeisti."), L"Onyx", MB_RETRYCANCEL | MB_ICONINFORMATION | MB_SETFOREGROUND | MB_TOPMOST) == IDRETRY) lit = light::back() == light::Done; bool ok = dress::plainBack(); while (!ok && loud && MessageBoxW(nullptr, tr(L"Paprastų aplankų ikonos liko Onyx: Windows neleido jų pakeisti."), L"Onyx", MB_RETRYCANCEL | MB_ICONINFORMATION | MB_SETFOREGROUND | MB_TOPMOST) == IDRETRY) ok = dress::plainBack(); sys::saidAll(3000); return ok && lit; }
/* everyone who runs from the file of the bar or that of its guard beside it, but not we */
static vector<HANDLE> barAndGuard(HWND h) { vector<HANDLE> v; DWORD p = 0; GetWindowThreadProcessId(h, &p); auto exe = apps::processPath(p); v.push_back(OpenProcess(SYNCHRONIZE | PROCESS_QUERY_LIMITED_INFORMATION, FALSE, p)); HANDLE s = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0); if (s == INVALID_HANDLE_VALUE) return v; PROCESSENTRY32W e{sizeof e}; for (BOOL ok = Process32FirstW(s, &e); ok; ok = Process32NextW(s, &e)) if (e.th32ProcessID != GetCurrentProcessId() && e.th32ProcessID != p && !exe.empty() && ((!_wcsicmp(e.szExeFile, PathFindFileNameW(exe.c_str())) && !_wcsicmp(apps::processPath(e.th32ProcessID).c_str(), exe.c_str())) || (!_wcsicmp(e.szExeFile, L"onyx-guard.exe") && !_wcsicmp(apps::processPath(e.th32ProcessID).c_str(), (exe.substr(0, exe.rfind(L'\\') + 1) + L"onyx-guard.exe").c_str())))) if (HANDLE q = OpenProcess(SYNCHRONIZE, FALSE, e.th32ProcessID)) v.push_back(q); CloseHandle(s); return v; }
/* 0: they have ended and all went well; else what the bar said, or 1 when it is still here */
int askToEnd(HWND h, UINT what, int ms) { if (!h) return 0; auto v = barAndGuard(h); PostMessageW(h, what, 0, 0); double end = seconds() + ms / 1000.; bool ok = true; DWORD said = 0; for (size_t i = 0; i < v.size(); i++) { if (!v[i]) continue; bool e = WaitForSingleObject(v[i], (DWORD)max(0., (end - seconds()) * 1000)) == WAIT_OBJECT_0; if (e && !i) GetExitCodeProcess(v[i], &said); ok = e && ok; CloseHandle(v[i]); } return ok ? (int)said : 1; }
/* a test of giving back: a small registry and places of its own, so nothing of this person is touched */
bool testGrounded = false; /* the registry of a test stands in for the real one */
bool testGround() { if (!testing()) return false; HKEY u, m; if (RegCreateKeyExW(HKEY_CURRENT_USER, L"Software\\OnyxTest\\U", 0, nullptr, 0, KEY_ALL_ACCESS, nullptr, &u, nullptr) || RegCreateKeyExW(HKEY_CURRENT_USER, L"Software\\OnyxTest\\M", 0, nullptr, 0, KEY_ALL_ACCESS, nullptr, &m, nullptr)) return false; return testGrounded = !RegOverridePredefKey(HKEY_CURRENT_USER, u) && !RegOverridePredefKey(HKEY_LOCAL_MACHINE, m); }
