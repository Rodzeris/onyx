#include "ed.h"
#include "../lang/say.h"
#ifndef HTMAXBUTTON
#define HTMAXBUTTON 9
#endif
/* The frame: taken by its top, pulled at every edge and corner, stuck to the sides of the screen, as large as the screen, and there again as it was left. */
static bool arranged(HWND h) { static auto f = (BOOL(WINAPI *)(HWND))GetProcAddress(GetModuleHandleW(L"user32.dll"), "IsWindowArranged"); return f && f(h); }
static RECT workOf(const RECT &r, RECT *whole = nullptr) { MONITORINFO i{sizeof i}; GetMonitorInfoW(MonitorFromRect(&r, MONITOR_DEFAULTTONEAREST), &i); if (whole) *whole = i.rcMonitor; return i.rcWork; }
bool Frame::build() {
  if (!create(WS_POPUP | WS_CAPTION | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_SYSMENU, WS_EX_APPWINDOW, tr(L"Fonas"))) return false; int off = 1 /* no frame of theirs */, square = 1; COLORREF none = 0xFFFFFFFE; DwmSetWindowAttribute(hwnd, DWMWA_NCRENDERING_POLICY, &off, sizeof off); DwmSetWindowAttribute(hwnd, (DWMWINDOWATTRIBUTE)33, &square, sizeof square); DwmSetWindowAttribute(hwnd, (DWMWINDOWATTRIBUTE)34, &none, sizeof none);
  if (HICON ic = LoadIconW(GetModuleHandleW(nullptr), MAKEINTRESOURCEW(1))) { SendMessageW(hwnd, WM_SETICON, ICON_BIG, (LPARAM)ic); SendMessageW(hwnd, WM_SETICON, ICON_SMALL, (LPARAM)ic); } SetWindowPos(hwnd, nullptr, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED); return true;
}
/* Free, the body has a rim of air for its shadow. Stuck to an edge or as large as the screen it fills the window to the last point; what Windows lets hang over the edge is left out. */
void Frame::placed(int w, int h, const RECT &r) {
  sx = r.left; sy = r.top; if (whole) { inL = inT = inR = inB = -2; corner = 0; } else if (big || stuck) { RECT a = workOf(r); float d = (float)max(0L, max(a.left - r.left, max(r.right - a.right, r.bottom - a.bottom))); if (d > 40 * s) d = 0; float o = big ? 2 : 0; inL = inR = inB = d / s - o; inT = max(0L, a.top - r.top) / s - o; corner = 0; } else { inL = inT = inR = inB = Pad; corner = 24; }
  BW = w / s - inL - inR; BH = h / s - inT - inB; follow(); resized();
}
RECT Frame::remembered(const Screen &q, float k) {
  RECT a = workOf(q.r); int W = a.right - a.left, H = a.bottom - a.top; float p = Pad; int w = (int)std::ceil((min(1240.f, W / k - 40) + 2 * p) * k), h = (int)std::ceil((min(820.f, H / k - 40) + 2 * p) * k); RECT r{a.left + (W - w) / 2, a.top + (H - h) / 2, 0, 0}; r.right = r.left + w; r.bottom = r.top + h; big = false;
  int v[5]; if (swscanf(keep::get(L"gallery.place").c_str(), L"%d %d %d %d %d", v, v + 1, v + 2, v + 3, v + 4) == 5 && v[2] > 0 && v[3] > 0) { RECT m{v[0], v[1], v[0] + v[2], v[1] + v[3]}; big = v[4] == 1; HMONITOR on = MonitorFromRect(&m, MONITOR_DEFAULTTONULL); if (on) { a = workOf(m); int P = (int)(p * k), lw = (int)((LeastW + 2 * p) * k), lh = (int)((LeastH + 2 * p) * k); w = std::clamp<int>(v[2], min<int>(lw, a.right - a.left + 2 * P), a.right - a.left + 2 * P); h = std::clamp<int>(v[3], min<int>(lh, a.bottom - a.top + 2 * P), a.bottom - a.top + 2 * P); r.left = std::clamp<int>(v[0], a.left - P, a.right + P - w); r.top = std::clamp<int>(v[1], a.top - P, a.bottom + P - h); r.right = r.left + w; r.bottom = r.top + h; } }
  return r;
}
void Frame::remember() { if (!hwnd || whole || shotMode()) return; WINDOWPLACEMENT p{sizeof p}; if (!GetWindowPlacement(hwnd, &p)) return; auto r = p.rcNormalPosition; /* that one is counted from the free part of the screen */ RECT full, a = workOf(r, &full); OffsetRect(&r, a.left - full.left, a.top - full.top); if (r.right - r.left < 200) return; keep::set(L"gallery.place", std::to_wstring(r.left) + L" " + std::to_wstring(r.top) + L" " + std::to_wstring(r.right - r.left) + L" " + std::to_wstring(r.bottom - r.top) + (IsZoomed(hwnd) ? L" 1" : L" 0")); }
void Frame::toggleBig() { if (whole) return; ShowWindow(hwnd, IsZoomed(hwnd) ? SW_RESTORE : SW_MAXIMIZE); }
/* the wallpaper alone, over everything, for as long as wanted */
void Frame::goWhole(bool on) {
  if (on == whole || !hwnd) return; if (on) { GetWindowRect(hwnd, &before); beforeBig = IsZoomed(hwnd); RECT m; workOf(before, &m); whole = true; SetWindowPos(hwnd, HWND_TOPMOST, m.left, m.top, m.right - m.left, m.bottom - m.top, SWP_NOOWNERZORDER); } else { whole = false; big = beforeBig; SetWindowPos(hwnd, HWND_NOTOPMOST, before.left, before.top, before.right - before.left, before.bottom - before.top, SWP_NOOWNERZORDER); } poke();
}
D2D1_MATRIX_3X2_F Frame::stand() { return D2D1::Matrix3x2F::Translation(inL, inT); }
Glass Frame::bodyGlass() { Glass g; g.box = {inL, inT, BW, BH}; g.round = corner; g.dark = Ink::see <= .4f ? mix(.985f, .80f, Ink::see / .4f) : mix(.80f, .30f, (Ink::see - .4f) / .6f); g.alpha = 1; return g; }
void Frame::layout() { still = shotMode(); glass = bodyGlass(); }
LRESULT Frame::message(UINT m, WPARAM a, LPARAM b, bool &done) {
  auto yes = [&](LRESULT r) { done = true; return r; };
  switch (m) {
  case WM_CLOSE: shut(); return yes(0);
  case WM_NCCALCSIZE: if (a) { auto &r = ((NCCALCSIZE_PARAMS *)b)->rgrc[0]; int w = r.right - r.left, h = r.bottom - r.top; if (!(GetWindowLongW(hwnd, GWL_STYLE) & WS_MINIMIZE) && w > 200 && h > 150) { if (!whole) { big = IsZoomed(hwnd); stuck = !big && !sizing && arranged(hwnd); } if (shown && (w != pw || h != ph)) { if (pulling) sizing = true; placed(w, h, r); settle(w, h); } } } return yes(0);
  case WM_NCACTIVATE: done = true; poke(); return DefWindowProcW(hwnd, m, a, -1);
  case WM_NCPAINT: return yes(0);
  case WM_GETMINMAXINFO: { auto i = (MINMAXINFO *)b; HMONITOR mo = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST); MONITORINFO mi{sizeof mi}; GetMonitorInfoW(mo, &mi); int W = mi.rcWork.right - mi.rcWork.left, H = mi.rcWork.bottom - mi.rcWork.top; float p = big || stuck ? 0 : 2 * Pad; if (whole) { i->ptMinTrackSize = {100, 100}; i->ptMaxTrackSize = {32000, 32000}; return yes(0); } i->ptMinTrackSize = {(LONG)min((LeastW + p) * s, (float)W), (LONG)min((LeastH + p) * s, (float)H)}; i->ptMaxTrackSize = {(LONG)(W * 3), (LONG)(H * 3)}; return yes(0); }
  case WM_ENTERSIZEMOVE: pulling = true; SetTimer(hwnd, 77, 12, nullptr); return yes(0);
  case WM_SIZING: sizing = true; stuck = false; return 0;
  case WM_EXITSIZEMOVE: { pulling = sizing = false; KillTimer(hwnd, 77); RECT r; GetWindowRect(hwnd, &r); bool st = arranged(hwnd); if (st != stuck) { stuck = st; placed(r.right - r.left, r.bottom - r.top, r); } size(pw, ph, true); poke(); remember(); return yes(0); }
  case WM_TIMER: if (a == 77) { alive(); if (dirty) frame(seconds()); return yes(0); } break;
  case WM_WINDOWPOSCHANGED: { auto p = (WINDOWPOS *)b; if (!IsWindowVisible(hwnd) || IsIconic(hwnd)) return 0; RECT r; GetWindowRect(hwnd, &r); bool z = IsZoomed(hwnd), st = !z && !sizing && arranged(hwnd); if (!whole && (z != big || st != stuck)) { big = z; stuck = st; seen[0] = -1; } if (!(p->flags & SWP_NOSIZE) || !(p->flags & SWP_NOMOVE)) { placed(r.right - r.left, r.bottom - r.top, r); if (pw != r.right - r.left || ph != r.bottom - r.top) settle(r.right - r.left, r.bottom - r.top); poke(); if (!pulling) { if (!(p->flags & SWP_NOSIZE)) size(pw, ph, true); remember(); } } return 0; }
  case WM_DPICHANGED: { if (whole || setting) return yes(0); auto r = (RECT *)b; s = max(.75f, LOWORD(a) / 96.f); seen[0] = -1; SetWindowPos(hwnd, nullptr, r->left, r->top, r->right - r->left, r->bottom - r->top, SWP_NOZORDER | SWP_NOACTIVATE); poke(); return yes(0); }
  case WM_NCHITTEST: {
    if (whole) return yes(HTCLIENT); POINT p{GET_X_LPARAM(b), GET_Y_LPARAM(b)}; ScreenToClient(hwnd, &p); float x = p.x / s, y = p.y / s, L = inL, T = inT, R = inL + BW, B = inT + BH; if (!big) { const float out = 9, in = stuck ? 5 : 3, far_ = 22; if (x < L - out || y < T - out || x > R + out || y > B + out) return yes(HTTRANSPARENT); bool l = x < L + in, r = x > R - in, t = y < T + in, u = y > B - in, le = x < L + far_, ri = x > R - far_, to = y < T + far_, bo = y > B - far_; if (l || r || t || u) return yes((t || l) && to && le ? HTTOPLEFT : (t || r) && to && ri ? HTTOPRIGHT : (u || l) && bo && le ? HTBOTTOMLEFT : (u || r) && bo && ri ? HTBOTTOMRIGHT : l ? HTLEFT : r ? HTRIGHT : t ? HTTOP : HTBOTTOM); }
    uint32_t o = 0; for (int i = (int)hots.size() - 1; i >= 0; i--) if (hots[i].r.has(x, y)) { o = hots[i].id; break; } if (o == id("max")) return yes(HTMAXBUTTON); if (!o && grip(x - inL, y - inT)) return yes(HTCAPTION); return yes(HTCLIENT); }
  /* the button that makes the window large belongs to Windows, so that it can offer its places there */
  case WM_NCMOUSEMOVE: { bool on = a == HTMAXBUTTON; if (on) { TRACKMOUSEEVENT t{sizeof t, TME_LEAVE | TME_NONCLIENT, hwnd, 0}; TrackMouseEvent(&t); POINT p{GET_X_LPARAM(b), GET_Y_LPARAM(b)}; ScreenToClient(hwnd, &p); mx = p.x / s; my = p.y / s; inside = true; over = id("max"); maxOver = true; poke(); return yes(0); } if (maxOver) { maxOver = false; over = 0; poke(); } break; }
  case WM_NCMOUSELEAVE: if (maxOver) { maxOver = maxHeld = false; over = 0; inside = false; mx = my = -1e4; poke(); } break;
  case WM_NCLBUTTONDOWN: if (a == HTMAXBUTTON) { maxHeld = true; return yes(0); } break;
  case WM_NCLBUTTONUP: if (a == HTMAXBUTTON) { if (maxHeld) { maxHeld = false; toggleBig(); } return yes(0); } break;
  case WM_NCLBUTTONDBLCLK: if (a == HTMAXBUTTON) return yes(0); break;
  }
  return said(m, a, b, done);
}
/* the picture Windows keeps for the first screen, read when nobody waits for it */
void Frame::backdrop() {
  int SW = origin.r.right - origin.r.left, SH = origin.r.bottom - origin.r.top; auto set_ = [this, SW, SH](const Pixels &p) { behind.make(p, s / 4); seen[0] = -1; behind.w = (float)SW; behind.h = (float)SH; follow(); poke(); }; if (!behind) { Pixels p; p.w = 64; p.h = 36; p.px.assign(64 * 36 * 4, 24); set_(p); } follow();
  auto file = std::make_shared<wstring>(); auto read = [SW, SH, file, id = origin.id] { Ref<IDesktopWallpaper> d; CoCreateInstance(CLSID_DesktopWallpaper, nullptr, CLSCTX_ALL, __uuidof(IDesktopWallpaper), (void **)&d); LPWSTR q = nullptr; if (d) d->GetWallpaper(id.c_str(), &q); wstring f = q ? q : L""; CoTaskMemFree(q); *file = f; Pixels src = f.empty() ? Pixels() : decodeFile(f, SW / 4, SH / 4, true), p; if (!src) return p; p.w = SW / 4; p.h = SH / 4; p.px.resize((size_t)p.w * p.h * 4); int ox = (src.w - p.w) / 2, oy = (src.h - p.h) / 2; for (int j = 0; j < p.h; j++) for (int i = 0; i < p.w; i++) memcpy(&p.px[((size_t)j * p.w + i) * 4], &src.px[((size_t)std::clamp(j + oy, 0, src.h - 1) * src.w + std::clamp(i + ox, 0, src.w - 1)) * 4], 4); return p; };
  if (shotMode()) { auto p = read(); paper = *file; if (p) set_(p); } else aside([this, read, set_, file] { auto p = std::make_shared<Pixels>(read()); ui([this, p, set_, file] { paper = *file; if (*p) set_(*p); poke(); }); });
}
