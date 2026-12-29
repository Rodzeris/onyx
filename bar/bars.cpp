#include "ui.h"
#include "theme.h"
#include <dxgi1_4.h>
/* The displays, and a bar for each of them. Programs, music, hours and signs are there once, in their own parts; a bar holds only its display, its sizes and its own movement, and draws. bars[0] is always the one of the main display, and `bar` is that one. */
vector<Bar *> bars; static Bar *from_ = nullptr; static bool live = false, holds = false; /* live: windows are shown; holds: Windows' own taskbar is hidden, so a place can be kept free */

/* ---- the displays ---- */
static vector<Display> known;
static BOOL CALLBACK each(HMONITOR m, HDC, LPRECT, LPARAM l) {
  MONITORINFOEXW i{}; i.cbSize = sizeof i; if (!GetMonitorInfoW(m, &i)) return TRUE; Display q; q.m = m; q.r = i.rcMonitor; q.first = i.dwFlags & MONITORINFOF_PRIMARY; UINT x = 96, y = 96; GetDpiForMonitor(m, MDT_EFFECTIVE_DPI, &x, &y); q.s = x / 96.f; q.id = i.szDevice;
  DISPLAY_DEVICEW d{}; d.cb = sizeof d; if (EnumDisplayDevicesW(i.szDevice, 0, &d, EDD_GET_DEVICE_INTERFACE_NAME) && d.DeviceID[0]) q.id = d.DeviceID; ((vector<Display> *)l)->push_back(q); return TRUE;
}
/* for tests: made-up displays, "name x y w h percent" with a semicolon between them, the main one first; "@file" is read again each time */
wstring madeUp; static bool made(vector<Display> &v) {
  if (!shotMode() && !testing()) return false; wstring s = madeUp; if (s.empty()) if (auto e = _wgetenv(L"ONYX_SCREENS")) s = e; if (!s.empty() && s[0] == L'@') { FILE *f = _wfopen(s.c_str() + 1, L"r"); if (!f) return false; wchar_t b[1024] = {}; fgetws(b, 1024, f); fclose(f); s = b; }
  if (s.empty()) return false; HMONITOR m = MonitorFromPoint({0, 0}, MONITOR_DEFAULTTOPRIMARY); v.clear(); for (size_t i = 0; i < s.size();) { auto j = min(s.find(L';', i), s.size()); wchar_t n[32]; int x, y, w, h, p; if (swscanf(s.substr(i, j - i).c_str(), L"%31ls %d %d %d %d %d", n, &x, &y, &w, &h, &p) == 6) { Display q; q.id = n; q.m = m; q.r = {x, y, x + w, y + h}; q.s = p / 100.f; q.first = v.empty(); v.push_back(q); } i = j + 1; } return !v.empty();
}
static vector<Display> look() {
  vector<Display> v; if (made(v)) return v; EnumDisplayMonitors(nullptr, nullptr, each, (LPARAM)&v);
  if (auto e = shotMode() ? getenv("ONYX_SCREEN") : nullptr; e && !v.empty()) { int w = v[0].r.right - v[0].r.left, h = v[0].r.bottom - v[0].r.top, p = 100; sscanf(e, "%dx%dx%d", &w, &h, &p); v.resize(1); v[0].r = {0, 0, w, h}; v[0].s = p / 100.f; v[0].first = true; }
  std::stable_sort(v.begin(), v.end(), [](auto &a, auto &b) { return a.first != b.first ? a.first : a.r.left != b.r.left ? a.r.left < b.r.left : a.r.top < b.r.top; }); return v;
}
const vector<Display> &displays() { if (known.empty()) known = look(); return known; }
static bool same(const Display &a, const Display &b) { return a.id == b.id && EqualRect(&a.r, &b.r) && a.s == b.s; }
static int displayAt(const RECT &r) { auto &v = displays(); if (v.size() < 2) return 0; int best = 0; double most = -1e18; for (int i = 0; i < (int)v.size(); i++) { RECT x; double k; if (IntersectRect(&x, &r, &v[i].r)) k = (double)(x.right - x.left) * (x.bottom - x.top); else { double dx = max(0l, max(v[i].r.left - r.right, r.left - v[i].r.right)), dy = max(0l, max(v[i].r.top - r.bottom, r.top - v[i].r.bottom)); k = -(dx + dy) - 1; } if (k > most) { most = k; best = i; } } return best; }

/* ---- which bar ---- */
const Display &displayOf(HWND h) { RECT r; auto &v = displays(); if (v.empty() || v.size() < 2 || !h || !GetWindowRect(h, &r)) return bar->scr; return v[displayAt(r)]; }
Bar *barIn(const RECT &r) { auto &v = displays(); if (v.empty()) return bar; auto &q = v[displayAt(r)]; for (auto b : bars) if (EqualRect(&b->scr.r, &q.r)) return b; return nullptr; }
Bar *barOf(HWND h) { if (bars.size() < 2 && displays().size() < 2) return bar; RECT r; return h && GetWindowRect(h, &r) ? barIn(r) : nullptr; }
Bar *barOn(HMONITOR m) { for (auto b : bars) if (b->scr.m == m) return b; return nullptr; }
Bar *called() { return from_ ? from_ : bar; } void callFrom(Bar *b) { from_ = b; }
bool isBar(Bar *b) { return std::find(bars.begin(), bars.end(), b) != bars.end(); }
/* a key was pressed: the display of the window in front, as Windows does it; with nothing in front, the one with the pointer. Null when there is no bar on it. */
Bar *keyBar() {
  if (displays().size() < 2) return bar; HWND f = GetForegroundWindow(); wchar_t n[64] = L""; if (f) GetClassNameW(f, n, 64); RECT r; if (f && wcscmp(n, L"Progman") && wcscmp(n, L"WorkerW") && wcscmp(n, L"Shell_TrayWnd") && wcscmp(n, L"Shell_SecondaryTrayWnd") && IsWindowVisible(f) && !IsIconic(f) && GetWindowRect(f, &r) && r.right > r.left && r.bottom > r.top) { int all = 0; for (auto &q : displays()) { RECT x; all += IntersectRect(&x, &r, &q.r) && EqualRect(&x, &q.r); } if (all < 2) return barIn(r); /* one that lies over several displays is a desktop */ }
  POINT p{}; GetCursorPos(&p); return barIn({p.x, p.y, p.x + 1, p.y + 1});
}
void callFromKeys() { from_ = keyBar(); }
/* the display with the pointer */ bool nearHand(Bar *b) { if (bars.size() < 2) return true; static Bar *is = nullptr; static double when = -1; if (double t = seconds(); t - when > .2) { when = t; POINT p{}; GetCursorPos(&p); is = barIn({p.x, p.y, p.x + 1, p.y + 1}); } return b == is; }
void pokeBars() { for (auto b : bars) b->poke(); }

/* ---- one for every display, and none too many ---- */
/* The usual: full-size windows reach the edge of the screen, and the bar lies small over them until the hand comes (slim.cpp). join: they end above the bar, as they do with Windows' own. Either way the bar itself flows into the edge of the screen and darkens there. */
/* At full width it is as with Windows' own in any case: windows end above it. */
int reserveH(Bar *b) { if (tune::broad) return (int)std::lround(b->height * b->s) - max(1, (int)std::lround(b->s)); /* a hair less than the bar is high: browsers leave a grey line at the lower edge of a full window, and it goes under the bar */ return keep::get(L"full") == L"join" ? (int)std::ceil((b->height + b->gap - 3) * b->s) : 0; }
void reserveAgain() { if (holds) for (auto b : bars) taskbar::reserve(b->input, b->scr.r, reserveH(b)); SetTimer(host, 7, 300, nullptr); }
static void stand(Bar *b) { b->takeMusic(); if (holds) taskbar::reserve(b->input, b->scr.r, reserveH(b)); b->show(true); ShowWindow(b->input, SW_SHOWNOACTIVATE); deeds::open(b, b->input, false); }
static void drop(Bar *b) { if (from_ == b) from_ = nullptr; leaveBar(b); deeds::shut(b->input); if (holds) taskbar::release(b->input); delete b; }
void barsLive(bool holds_) { holds = holds_; live = true; for (auto b : bars) stand(b); }
void barsEnd() { for (auto b : bars) { ShowWindow(b->hwnd, SW_HIDE); ShowWindow(b->input, SW_HIDE); taskbar::release(b->input); } }
void barsFollow(bool anew) {
  auto v = look(); if (v.empty()) { if (!bars.empty()) return; /* no display at this moment: all stays until there is one */ Display q; q.r = {0, 0, 1280, 720}; q.first = true; v.push_back(q); } known = v; if (keep::get(L"screens") == L"main") v.resize(1);
  /* each keeps its own display while that is there; whoever has lost its own takes a new one, and what is left over goes */
  vector<Bar *> now(v.size()), old = bars; if (!old.empty()) { now[0] = old[0]; old.erase(old.begin()); } for (size_t i = 1; i < v.size(); i++) for (auto b = old.begin(); b != old.end(); ++b) if ((*b)->scr.id == v[i].id) { now[i] = *b; old.erase(b); break; }
  for (auto &b : now) if (!b && !old.empty()) { b = old.back(); old.pop_back(); } vector<Bar *> fresh; wallHold(v.size() > 1);
  for (size_t i = 0; i < v.size(); i++) { auto &b = now[i]; if (!b) { b = new Bar; if ((b->still = shotMode())) b->cut = getenv("ONYX_CUT") != nullptr; b->scr = v[i]; b->begin(); fresh.push_back(b); } else { bool moved = !same(b->scr, v[i]); b->scr = v[i]; if (!moved && !anew) continue; if (moved) leaveBar(b); b->settle(); if (moved && live && holds) taskbar::reserve(b->input, v[i].r, reserveH(b)); } }
  wallHold(false); bars = now; bar = bars[0]; if (live) for (auto b : fresh) stand(b); for (auto b : old) drop(b); if (!old.empty()) { gfx.comp->Commit(); gfx.ctx->Flush(); gfx.d3d.as<IDXGIDevice3>()->Trim(); }
  if (live && (!fresh.empty() || !old.empty())) { if (testing()) { DXGI_QUERY_VIDEO_MEMORY_INFO m{}; Ref<IDXGIAdapter> a; gfx.d3d.as<IDXGIDevice>()->GetAdapter(&a); if (auto a3 = a.as<IDXGIAdapter3>()) a3->QueryVideoMemoryInfo(0, DXGI_MEMORY_SEGMENT_GROUP_LOCAL, &m); note("bars: %d on %d displays, card %.1f MB", (int)bars.size(), (int)known.size(), m.CurrentUsage / 1048576.); } pokeBars(); SetTimer(host, 7, 60, nullptr); }
}
