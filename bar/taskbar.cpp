#include "ui.h"
#include <shellapi.h>
#include <atomic>
#include <map>
#include <mutex>
/* The taskbar of Windows is hidden, never harmed. What it was like is kept three times: in memory, in a note, and with a second small process that waits and puts it back should this one end in any way. */
namespace taskbar {
static bool hidden = false; static vector<HWND> in; /* whose place is kept */ static HWINEVENTHOOK watch = nullptr; static DWORD watched = 0; static int was_ = -1;
/* a test on a desktop of its own names the program whose window stands for the taskbar */
static const wchar_t *owner() { static const wchar_t *o = testing() && _wgetenv(L"ONYX_STAND") ? _wgetenv(L"ONYX_STAND") : L"explorer.exe"; return o; } static bool stand() { return wcscmp(owner(), L"explorer.exe"); }
static HWND real_() { HWND h = nullptr; while ((h = FindWindowExW(nullptr, h, L"Shell_TrayWnd", nullptr))) { DWORD p; GetWindowThreadProcessId(h, &p); auto e = apps::processPath(p); if (!_wcsicmp(PathFindFileNameW(e.c_str()), owner())) return h; } return nullptr; }
/* the taskbars on the other displays: they belong to the same program, and come and go with the displays */ static bool more(HWND h, DWORD pid) { wchar_t n[40] = L""; DWORD p = 0; return GetClassNameW(h, n, 40) && !wcscmp(n, L"Shell_SecondaryTrayWnd") && GetWindowThreadProcessId(h, &p) && p == pid; }
static vector<HWND> others(HWND main_) { vector<HWND> v; DWORD pid = 0; GetWindowThreadProcessId(main_, &pid); HWND h = nullptr; while ((h = FindWindowExW(nullptr, h, L"Shell_SecondaryTrayWnd", nullptr))) if (more(h, pid)) v.push_back(h); return v; }
static int state(HWND h) { if (stand()) return (int)(INT_PTR)GetPropW(h, L"state"); APPBARDATA a{sizeof a, h}; return (int)SHAppBarMessage(ABM_GETSTATE, &a); }
static void state(HWND h, int v) { if (stand()) { SetPropW(h, L"state", (HANDLE)(INT_PTR)v); return; } APPBARDATA a{sizeof a, h}; a.lParam = v; SHAppBarMessage(ABM_SETSTATE, &a); }

/* ---- the note: what it was like, and whose note it is ---- */
struct Note { bool ok = false; int was = ABS_ALWAYSONTOP; DWORD of = 0; };
static wstring paper() { return home() + L"taskbar.was"; }
static Note read() { Note n; if (FILE *f = _wfopen(paper().c_str(), L"r")) { n.ok = fscanf(f, "%d %lu", &n.was, &n.of) > 0 && n.was >= 0 && n.was < 4; fclose(f); if (!n.ok) n = {true, ABS_ALWAYSONTOP, 0}; } return n; }
/* The guard is a file of its own beside the bar, the same program under another name: whoever ends "onyx-bar.exe" by its name, or takes that file away, leaves the guard, and it gives everything back. */
static wstring beside(const wchar_t *n) { auto s = self(); return s.substr(0, s.rfind(L'\\') + 1) + n; }
wstring guardFile() { auto g = beside(L"onyx-guard.exe"); return exists(g) ? g : self(); }
/* if the power goes while it is hidden, Windows itself puts it back at the next sign-in */
static void once(bool on) { if (packaged() || dry(L"once", on ? L"on" : L"off")) return; const wchar_t *k = L"Software\\Microsoft\\Windows\\CurrentVersion\\RunOnce", *n = L"Onyx taskbar"; if (!on) { RegDeleteKeyValueW(HKEY_CURRENT_USER, k, n); return; } wstring v = L"\"" + guardFile() + L"\" --taskbar-back"; RegSetKeyValueW(HKEY_CURRENT_USER, k, n, REG_SZ, v.c_str(), (DWORD)(v.size() + 1) * 2); }

static void CALLBACK shownAgain(HWINEVENTHOOK, DWORD, HWND h, LONG o, LONG, DWORD, DWORD) { if (hidden && o == OBJID_WINDOW && (h == real_() || more(h, watched))) ShowWindowAsync(h, SW_HIDE); }
bool isHidden() { return hidden; }
/* -1: not known yet, there is no taskbar at the moment */
int before() { if (was_ >= 0) return was_; auto n = read(); if (n.ok) return was_ = n.was; HWND h = real_(); return h ? was_ = state(h) : -1; }
void hide(bool guarded) {
  HWND h = real_(); if (!h) return; before();
  if (!hidden) { if (!writeSafe(paper(), std::to_string(was_) + " " + std::to_string(GetCurrentProcessId()), true) && !guarded) { note("no way back can be kept, the taskbar stays"); return; } once(true); state(h, ABS_AUTOHIDE | ABS_ALWAYSONTOP); }
  DWORD pid = 0; GetWindowThreadProcessId(h, &pid); if (!watch || watched != pid) { /* a new Explorer has a new taskbar */ if (watch) { UnhookWinEvent(watch); state(h, ABS_AUTOHIDE | ABS_ALWAYSONTOP); } watch = SetWinEventHook(EVENT_OBJECT_SHOW, EVENT_OBJECT_SHOW, nullptr, shownAgain, pid, 0, WINEVENT_OUTOFCONTEXT); watched = pid; }
  hidden = true; ShowWindowAsync(h, SW_HIDE); for (auto o : others(h)) ShowWindowAsync(o, SW_HIDE);
}
/* true when all of them are seen again */
static bool show(int was) { HWND h = real_(); if (!h) return false; if (was >= 0) state(h, was); auto all = others(h); all.insert(all.begin(), h); auto seen = [&] { for (auto w : all) if (IsWindow(w) && !IsWindowVisible(w)) return false; return true; }; for (int i = 0; i < 40; i++) { if (seen()) return true; if (i % 10 == 0) for (auto w : all) if (!IsWindowVisible(w)) ShowWindowAsync(w, SW_SHOWNOACTIVATE); Sleep(20); } return IsWindowVisible(h); }
void giveBack() { if (!hidden) return; hidden = false; if (watch) UnhookWinEvent(watch); watch = nullptr; if (show(was_)) { DeleteFileW(paper().c_str()); once(false); } /* else the note stays, and the guard goes on trying */ }

static const UINT kCall = WM_APP + 9;
/* The place of a bar is asked for, and then looked at: while Windows is busy with its own taskbar, or has begun anew, the asking comes to nothing without a word. */
struct Kept { RECT q{}; int height = 0, tries = 0, was = 0; /* what it had before: has it been given back? */ }; static std::map<HWND, Kept> kept; static UINT_PTR looks = 0;
/* Our own window stands before the taskbar of Windows (tray.cpp), and what is asked from within the same program comes to nothing. Asked by another process for the same window it is given at once: so we start ourselves for a moment, only to ask. */
struct Want { RECT r{}; int height = 0; bool anew = false; int nr = 0; }; static std::map<HWND, Want> wants; static std::mutex wantsM, one_; static std::map<HWND, bool> outside; /* whose place was asked for that way */
/* one after the other, and each asks for what is wanted by then: a slider moves faster than Windows answers */
static void send(HWND h, RECT r, int height, bool anew, bool wait) {
  int nr; { std::lock_guard<std::mutex> g(wantsM); auto &w = wants[h]; nr = w.nr + 1; w = {r, height, anew || w.anew, nr}; } auto go = [h, wait, nr] {
    std::lock_guard<std::mutex> g(one_); Want w; { std::lock_guard<std::mutex> q(wantsM); auto i = wants.find(h); if (i == wants.end() || i->second.nr != nr) return; /* a newer one comes */ w = i->second; i->second.anew = false; if (wait) wants.erase(i); }
    wchar_t t[220]; swprintf(t, 220, L"\" --edge %llu %ld %ld %ld %ld %d %d", (unsigned long long)(uintptr_t)h, w.r.left, w.r.top, w.r.right, w.r.bottom, w.height, (int)w.anew); wstring c = L"\"" + self() + t; STARTUPINFOW s{sizeof s}; PROCESS_INFORMATION p{}; if (!CreateProcessW(nullptr, c.data(), nullptr, nullptr, FALSE, 0, nullptr, nullptr, &s, &p)) { note("taskbar: nobody could ask for the place, %lu", GetLastError()); return; } WaitForSingleObject(p.hProcess, wait ? 1500 : 4000); CloseHandle(p.hThread); CloseHandle(p.hProcess); }; if (wait) go(); else apart(go);
}
/* --edge <window> <the screen> <height> <anew>: that process. No height gives the place back. */
int edge(HWND h, RECT r, int height, bool anew) { APPBARDATA a{sizeof a, h, kCall, ABE_BOTTOM}; if (anew || height <= 0) SHAppBarMessage(ABM_REMOVE, &a); if (height <= 0 || !IsWindow(h)) return 0; a = {sizeof a, h, kCall, ABE_BOTTOM}; SHAppBarMessage(ABM_NEW, &a); /* no when it is known already */ a.rc = r; a.rc.top = a.rc.bottom - height; return SHAppBarMessage(ABM_SETPOS, &a) ? 0 : 1; }
static void askFor(HWND h, const Kept &k, bool anew) { if (!testing() && !stand() && (k.height > 0 || outside.count(h))) { if (k.height > 0) outside[h] = true; send(h, k.q, k.height, anew, false); return; } APPBARDATA a{sizeof a, h, kCall, ABE_BOTTOM}; bool known = std::find(in.begin(), in.end(), h) != in.end(); if (anew) { SHAppBarMessage(ABM_REMOVE, &a); known = false; } if (!known) { a = {sizeof a, h, kCall, ABE_BOTTOM}; bool ok = SHAppBarMessage(ABM_NEW, &a); if (std::find(in.begin(), in.end(), h) == in.end()) in.push_back(h); if (!ok) note("taskbar: no place given yet"); } a = {sizeof a, h, kCall, ABE_BOTTOM}; a.rc = k.q; a.rc.top = a.rc.bottom - k.height; SHAppBarMessage(ABM_SETPOS, &a); }
static bool stands(const Kept &k) { MONITORINFO i{sizeof i}; HMONITOR m = MonitorFromRect(&k.q, MONITOR_DEFAULTTONULL); if (!m || !GetMonitorInfoW(m, &i) || !EqualRect(&i.rcMonitor, &k.q)) return true; /* the displays are changing */ return k.height ? i.rcWork.bottom <= k.q.bottom - k.height + 2 : !k.was || i.rcWork.bottom != k.q.bottom - k.was; }
static void CALLBACK lookAgain(HWND, UINT, UINT_PTR t, DWORD) { KillTimer(nullptr, t); if (t == looks) looks = 0; bool more = false; for (auto &k : kept) if (!stands(k.second)) { if (k.second.tries >= 8) continue; k.second.tries++; askFor(k.first, k.second, true); more = true; } else k.second.tries = 0; if (more) { looks = SetTimer(nullptr, 0, 700, lookAgain); note("taskbar: the place of the bar is asked for again"); } }
void reserve(HWND h, const RECT &q, int height) { auto &k = kept[h]; if (height != k.height) k.was = k.height; k.q = q; k.height = height; k.tries = 0; askFor(h, k, false); if (looks) KillTimer(nullptr, looks); looks = SetTimer(nullptr, 0, 350, lookAgain); }
void release(HWND h) { kept.erase(h); if (outside.erase(h)) send(h, {}, 0, false, true); APPBARDATA a{sizeof a, h}; SHAppBarMessage(ABM_REMOVE, &a); in.erase(std::remove(in.begin(), in.end(), h), in.end()); }
/* a bar that ended without a word leaves its place taken until Explorer counts again: a window that comes and goes makes it count */
static void recount() { if (stand()) return; HWND w = CreateWindowExW(WS_EX_TOOLWINDOW, L"Static", L"", WS_POPUP, 0, 0, 0, 0, nullptr, nullptr, GetModuleHandleW(nullptr), nullptr); if (!w) return; APPBARDATA a{sizeof a, w, kCall, ABE_BOTTOM}; SHAppBarMessage(ABM_NEW, &a); for (auto &q : displays()) { a.rc = q.r; a.rc.top = a.rc.bottom; SHAppBarMessage(ABM_SETPOS, &a); } SHAppBarMessage(ABM_REMOVE, &a); DestroyWindow(w); }

/* Our explorer draws the desktop itself and hides the icons of Windows; if it is gone for a while, they come back. Only when it was here: other programs hide them too. */
static bool deskSeen = false; static bool deskLives() { HANDLE m = OpenMutexW(SYNCHRONIZE, FALSE, L"Onyx.One"); if (m) CloseHandle(m); return m; }
static HWND deskIcons() { HWND v = FindWindowExW(FindWindowW(L"Progman", nullptr), nullptr, L"SHELLDLL_DefView", nullptr); for (HWND w = nullptr; !v && (w = FindWindowExW(nullptr, w, L"WorkerW", nullptr));) v = FindWindowExW(w, nullptr, L"SHELLDLL_DefView", nullptr); return v ? FindWindowExW(v, nullptr, L"SysListView32", nullptr) : nullptr; }
static bool deskBare(HWND l) { if (GetWindowLongW(l, GWL_STYLE) & WS_VISIBLE) return false; DWORD h = 0, n = 4; RegGetValueW(HKEY_CURRENT_USER, L"Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", L"HideIcons", RRF_RT_REG_DWORD, nullptr, &h, &n); return h != 1; }
static void deskGuard() { static int gone = 0; if (deskLives()) { gone = 0; deskSeen = true; return; } if (!deskSeen || ++gone < 3) return; HWND l = deskIcons(); if (!l) return; deskSeen = false; if (deskBare(l)) ShowWindowAsync(l, SW_SHOWNA); }
/* the bar has ended: was our explorer ended with it, so that nobody is left to bring the icons back? */
static void deskLast() { if (stand()) return; for (int i = 0; deskSeen; i++) { if (deskLives()) return; HWND l = deskIcons(); if (!l || !deskBare(l)) return; if (i == 3) { ShowWindowAsync(l, SW_SHOWNA); return; } Sleep(600); } }
/* the guard: waits for the end of one bar and puts back only what that one has hidden. pid 0: asked by hand, whoever hid it. */
static int back(DWORD pid, int was);
int rescue(DWORD pid, int was) {
  if (pid) { deskGuard(); if (HANDLE p = OpenProcess(SYNCHRONIZE, FALSE, pid)) { while (WaitForSingleObject(p, 3000) == WAIT_TIMEOUT) deskGuard(); CloseHandle(p); } Sleep(150); }
  int r = back(pid, was); if (pid) deskLast(); return r;
}
/* At sign-in, when the bar had no time to give the taskbar back. The bar gives it back or hides it anew itself, if it comes; when it does not within a minute, or its file is gone, we do. */
int signIn() { if (startsWith() && !packaged() && exists(beside(L"onyx-bar.exe"))) for (int i = testing() ? 232 : 0; i < 240 && !oneLives(); i++) Sleep(250); return oneLives() ? 0 : rescue(0, -1); }
static int back(DWORD pid, int was) {
  auto n = read(); if (n.ok ? pid && n.of && n.of != pid : oneLives()) return 0; /* another bar is here and has a guard of its own */
  for (int i = 0; i < (pid ? 80 : 20) && !real_(); i++) Sleep(250); HWND h = real_(); if (!h) return 1; if (n.ok) was = n.was; else if (IsWindowVisible(h) && (was < 0 || !((state(h) ^ was) & ABS_AUTOHIDE))) { once(false); for (auto o : others(h)) if (!IsWindowVisible(o)) ShowWindowAsync(o, SW_SHOWNOACTIVATE); return 0; }
  if (pid) { auto q = read(); if (q.ok && q.of && q.of != pid) return 0; } if (testing()) note("guard: gives back %d", was); recount(); if (!show(was)) return 1; DeleteFileW(paper().c_str()); once(false); return 0;
}
}
