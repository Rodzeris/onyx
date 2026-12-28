#include "ui.h"
#include "theme.h"
/* One window seen big while the pointer rests on its small picture. The window itself is never touched: a sheet of our own lies under the bar, lets every click through, never takes the keyboard, and shows the live picture Windows keeps of that window, at the window's own place. */
void png(const Pixels &p, const wchar_t *path);
namespace stage {
struct Layer { HWND h; HTHUMBNAIL t; float a, to; RECT at; };
static HWND win = nullptr; static RECT all{}; static vector<Layer> pile; static float dim = 0, dimTo = 0; static bool moving = false, small_ = false; static HWND seen = nullptr, landing = nullptr; static double last = 0, landAt = 0, landed = 0, goneAt = -9; static int missed = 0;
static Ref<IDXGISwapChain1> black; static Ref<IDCompositionTarget> target; static Ref<IDCompositionVisual> root; static Ref<IDCompositionEffectGroup> veil;
static std::atomic<bool> lit{false}, blind{false}; static std::atomic<double> heart{0}; static HANDLE bell = nullptr; std::function<bool()> rests; vector<HWND> above; bool test = false; RECT testAt{};
int drawn = 0;

static bool near_(LONG a, LONG b) { return std::abs(a - b) <= 2; }
/* where the window is, or where it would come back to; the picture has no unseen borders, so the visible frame is what counts */
static bool where(HWND h, SIZE z, RECT &d) {
  if (z.cx < 8 || z.cy < 8) return false; RECT r; MONITORINFO m{sizeof m};
  if (IsIconic(h)) {
    if (z.cx < 200) return false; /* Windows has only the title of it left */ WINDOWPLACEMENT w{sizeof w}; if (!GetWindowPlacement(h, &w)) return false; r = w.rcNormalPosition; GetMonitorInfoW(MonitorFromRect(&r, MONITOR_DEFAULTTONEAREST), &m); if (!(GetWindowLongPtrW(h, GWL_EXSTYLE) & WS_EX_TOOLWINDOW)) OffsetRect(&r, m.rcWork.left - m.rcMonitor.left, m.rcWork.top - m.rcMonitor.top);
    if (w.flags & WPF_RESTORETOMAXIMIZED) { r = m.rcWork; LONG x = (r.left + r.right) / 2, y = (r.top + r.bottom) / 2; r = {x - z.cx / 2, y - z.cy / 2, x - z.cx / 2 + z.cx, y - z.cy / 2 + z.cy}; }
    else { LONG e = (r.right - r.left - z.cx) / 2; if (e >= 0 && e < 40) { r.left += e; r.right = r.left + z.cx; r.bottom = r.top + z.cy; } }
  } else {
    if (!GetWindowRect(h, &r)) return false; RECT f; if (!(near_(r.right - r.left, z.cx) && near_(r.bottom - r.top, z.cy)) && SUCCEEDED(DwmGetWindowAttribute(h, DWMWA_EXTENDED_FRAME_BOUNDS, &f, sizeof f)) && near_(f.right - f.left, z.cx)) r = f;
  }
  d = r; OffsetRect(&d, -all.left, -all.top); return d.right > d.left && d.bottom > d.top;
}
static bool put(Layer &l, bool place) {
  DWM_THUMBNAIL_PROPERTIES p{}; p.dwFlags = DWM_TNP_VISIBLE | DWM_TNP_OPACITY; p.fVisible = TRUE; float a = l.a * l.a * (3 - 2 * l.a); p.opacity = (BYTE)std::lround(255 * a);
  if (place) { SIZE z{}; RECT d; if (FAILED(DwmQueryThumbnailSourceSize(l.t, &z)) || !where(l.h, z, d)) return false; if (memcmp(&d, &l.at, sizeof d)) { l.at = d; p.dwFlags |= DWM_TNP_RECTDESTINATION; p.rcDestination = d; } }
  return SUCCEEDED(DwmUpdateThumbnailProperties(l.t, &p));
}
static void hide() { for (auto &l : pile) DwmUnregisterThumbnail(l.t); pile.clear(); dim = dimTo = 0; moving = false; seen = landing = nullptr; lit = false; if (bell) ResetEvent(bell); if (win) { KillTimer(win, 1); ShowWindow(win, SW_HIDE); } }
static void check();
static LRESULT CALLBACK proc(HWND h, UINT m, WPARAM w, LPARAM l) { switch (m) { case WM_TIMER: check(); return 0; case WM_NCHITTEST: return HTTRANSPARENT; case WM_MOUSEACTIVATE: return MA_NOACTIVATE; case WM_ERASEBKGND: return 1; case WM_DISPLAYCHANGE: hide(); return 0; } return DefWindowProcW(h, m, w, l); }
/* should this program ever stand still, a thread of its own makes the sheet invisible */
static void guard() { for (;;) { WaitForSingleObject(bell, INFINITE); Sleep(500); if (lit && seconds() - heart > 1.6) { blind = true; SetLayeredWindowAttributes(win, 0, 0, LWA_ALPHA); } } }
static bool make() {
  if (win) return true; WNDCLASSW c{}; c.lpfnWndProc = proc; c.hInstance = GetModuleHandleW(nullptr); c.lpszClassName = L"Onyx.Stage"; RegisterClassW(&c);
  win = CreateWindowExW(WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_NOREDIRECTIONBITMAP, L"Onyx.Stage", L"", WS_POPUP | WS_DISABLED, 0, 0, 1, 1, nullptr, nullptr, c.hInstance, nullptr); if (!win) return false; SetLayeredWindowAttributes(win, 0, 255, LWA_ALPHA);
  /* the soft dark over everything else: eight black points stretched by Windows, so no memory and no drawing */
  DXGI_SWAP_CHAIN_DESC1 q{}; q.Width = q.Height = 8; q.Format = DXGI_FORMAT_B8G8R8A8_UNORM; q.SampleDesc.Count = 1; q.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT; q.BufferCount = 2; q.Scaling = DXGI_SCALING_STRETCH; q.SwapEffect = DXGI_SWAP_EFFECT_FLIP_SEQUENTIAL; q.AlphaMode = DXGI_ALPHA_MODE_PREMULTIPLIED; auto dx = gfx.d3d.as<IDXGIDevice>(); if (FAILED(gfx.dxgi->CreateSwapChainForComposition(dx, &q, nullptr, &black))) return true;
  Ref<ID3D11Texture2D> t; Ref<ID3D11RenderTargetView> v; black->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&t); gfx.d3d->CreateRenderTargetView(t, nullptr, &v); float k[4] = {0, test ? 1.f : 0.f, 0, 1}; ((ID3D11DeviceContext *)gfx.ctx)->ClearRenderTargetView(v, k); black->Present(0, 0);
  gfx.comp->CreateTargetForHwnd(win, FALSE, &target); gfx.comp->CreateVisual(&root); gfx.comp->CreateEffectGroup(&veil); veil->SetOpacity(0.f); root->SetContent(black); root->SetEffect(veil); root->SetBitmapInterpolationMode(DCOMPOSITION_BITMAP_INTERPOLATION_MODE_NEAREST_NEIGHBOR); target->SetRoot(root); gfx.comp->Commit(); bell = CreateEventW(nullptr, TRUE, FALSE, nullptr); std::thread(guard).detach(); return true;
}
static void spread() {
  all = test ? testAt : RECT{GetSystemMetrics(SM_XVIRTUALSCREEN), GetSystemMetrics(SM_YVIRTUALSCREEN), GetSystemMetrics(SM_XVIRTUALSCREEN) + GetSystemMetrics(SM_CXVIRTUALSCREEN), GetSystemMetrics(SM_YVIRTUALSCREEN) + GetSystemMetrics(SM_CYVIRTUALSCREEN)};
  /* right under the lowest of ours: the bar and the small pictures stay above */
  HWND low = nullptr; for (HWND w = GetTopWindow(nullptr); w; w = GetWindow(w, GW_HWNDNEXT)) for (auto a : above) if (a == w && IsWindowVisible(w)) low = w;
  if (root) { root->SetTransform(D2D1::Matrix3x2F::Scale((all.right - all.left) / 8.f, (all.bottom - all.top) / 8.f)); gfx.comp->Commit(); } if (blind) { blind = false; SetLayeredWindowAttributes(win, 0, 255, LWA_ALPHA); } SetWindowPos(win, low ? low : HWND_TOPMOST, all.left, all.top, all.right - all.left, all.bottom - all.top, SWP_NOACTIVATE | SWP_NOOWNERZORDER | SWP_NOSENDCHANGING | SWP_SHOWWINDOW);
}
bool on() { return seen && !landing; } bool lately() { return seen || seconds() - goneAt < .5; } bool shown() { return lit; } bool busy() { return moving; }
void look(HWND h) {
  if (seen == h && !landing) return; if (!IsWindow(h) || !make()) { off(); return; } Layer l{h, nullptr, 0, 1, {}}; if (FAILED(DwmRegisterThumbnail(win, h, &l.t)) || !l.t) { off(); return; } spread(); if (!put(l, true)) { DwmUnregisterThumbnail(l.t); off(); return; }
  landing = nullptr; seen = h; missed = 0; pile.push_back(l); while (pile.size() > 4) { DwmUnregisterThumbnail(pile[0].t); pile.erase(pile.begin()); } dimTo = .52f; last = 0; moving = true; heart = seconds(); lit = true; SetEvent(bell); SetTimer(win, 1, 120, nullptr);
}
void off() { if (!lit) return; if (seen) goneAt = seconds(); seen = landing = nullptr; for (auto &l : pile) l.to = 0; dimTo = 0; last = 0; moving = true; }
void gone() { if (lit) { goneAt = seconds(); hide(); } }
/* chosen by a click: the picture stays until the real window stands there, then nothing is seen to change */
void land(HWND h) { if (seen != h) { off(); return; } landing = h; landAt = seconds(); landed = 0; small_ = IsIconic(h); SetTimer(win, 1, 16, nullptr); }
static void check() {
  double t = seconds(); heart = t; if (!lit) return; if (landing) { HWND f = GetForegroundWindow(); bool there = f && (f == landing || GetAncestor(f, GA_ROOTOWNER) == landing) && !IsIconic(landing); if (there && !landed) landed = t; if (!IsWindow(landing) || (landed && t - landed > (small_ ? .28 : .05)) || t - landAt > .9) { SetTimer(win, 1, 120, nullptr); off(); } return; }
  if (!seen) return; if (!IsWindow(seen) || !(IsWindowVisible(seen))) { off(); return; } missed = rests && !rests() ? missed + 1 : 0; if (missed > 1) { off(); return; } if (!pile.empty() && !put(pile.back(), true)) off();
}
void frame(double t) {
  float dt = last == 0 ? 1 / 60.f : (float)min(.05, t - last); last = t; heart = t; drawn++; if (motion_ == 2) dt = 1; bool more = false; auto step = [&](float &v, float to, float per) { if (v < to) v = min(to, v + dt / per); else if (v > to) v = max(to, v - dt / per); if (v != to) more = true; };
  /* the new one comes over the old one, and only then the old one goes: nothing shines through between them */
  for (size_t i = 0; i < pile.size(); i++) { auto &l = pile[i]; if (seen && i + 1 < pile.size()) l.to = pile.back().a > .7f ? 0 : l.to; step(l.a, l.to, .15f); if (l.to != 1 || i + 1 == pile.size()) put(l, false); } for (size_t i = 0; i < pile.size();) if (pile[i].to == 0 && pile[i].a <= 0) { DwmUnregisterThumbnail(pile[i].t); pile.erase(pile.begin() + i); } else i++;
  if (seen && pile.size() > 1) more = true; step(dim, dimTo, .30f); if (veil) { float d = dim / .52f; veil->SetOpacity(.52f * d * d * (3 - 2 * d)); gfx.comp->Commit(); } moving = more; if (!more && !seen && !landing) hide();
}
/* ---- a test with windows of its own, away from the screen ---- */
struct Seen { int active = 0, moved = 0; }; static std::map<HWND, Seen> told; static LRESULT CALLBACK plain(HWND h, UINT m, WPARAM w, LPARAM l) {
  if (m == WM_ACTIVATE || m == WM_NCACTIVATE || m == WM_SETFOCUS || m == WM_KILLFOCUS) told[h].active++; if (m == WM_WINDOWPOSCHANGING || m == WM_WINDOWPOSCHANGED || m == WM_SIZE || m == WM_SHOWWINDOW) told[h].moved++;
  if (m == WM_PAINT) { PAINTSTRUCT p; HDC d = BeginPaint(h, &p); RECT r; GetClientRect(h, &r); HBRUSH b = CreateSolidBrush((COLORREF)GetWindowLongPtrW(h, GWLP_USERDATA)); FillRect(d, &r, b); DeleteObject(b); EndPaint(h, &p); return 0; } return DefWindowProcW(h, m, w, l);
}
int walk(const wchar_t *out) {
  test = true; int ox = out ? -20000 : 0; testAt = {ox, 0, ox + 1200, 800}; HWND w[4] = {}; HANDLE ready = CreateEventW(nullptr, FALSE, FALSE, nullptr); HDESK desk = GetThreadDesktop(GetCurrentThreadId()); DWORD tid = 0; std::thread th([&] { SetThreadDesktop(desk); tid = GetCurrentThreadId(); WNDCLASSW c{}; c.lpfnWndProc = plain; c.hInstance = GetModuleHandleW(nullptr); c.lpszClassName = L"Onyx.Made"; RegisterClassW(&c); static const COLORREF col[4] = {RGB(220, 60, 60), RGB(60, 190, 90), RGB(70, 110, 230), RGB(230, 180, 50)};
    for (int i = 0; i < 4; i++) { w[i] = CreateWindowExW(out ? WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE : 0, L"Onyx.Made", L"Bandymas", WS_OVERLAPPEDWINDOW, ox + 60 + i * 120, 50 + i * 60, 560, 380, nullptr, nullptr, c.hInstance, nullptr); SetWindowLongPtrW(w[i], GWLP_USERDATA, (LONG_PTR)col[i]); ShowWindow(w[i], SW_SHOWNOACTIVATE); UpdateWindow(w[i]); } if (!out) { SetForegroundWindow(w[1]); SetActiveWindow(w[1]); ShowWindow(w[3], SW_SHOWMINNOACTIVE); } SetEvent(ready); MSG m; while (GetMessageW(&m, nullptr, 0, 0) > 0) DispatchMessageW(&m); for (auto h : w) if (IsWindow(h)) DestroyWindow(h); });
  WaitForSingleObject(ready, 5000); auto run = [&](double s) { double e = seconds() + s; int n = 0; while (seconds() < e) { MSG m; while (PeekMessageW(&m, nullptr, 0, 0, PM_REMOVE)) DispatchMessageW(&m); if (moving) { frame(seconds()); n++; } Sleep(4); } return n; }; run(.5); auto order = [&] { vector<HWND> v; for (HWND h = GetTopWindow(nullptr); h; h = GetWindow(h, GW_HWNDNEXT)) if (h != win && IsWindowVisible(h)) v.push_back(h); return v; };
  auto z = order(); HWND f = GetForegroundWindow(); told.clear(); int bad = 0; auto say = [&](const char *n, bool ok) { printf("%s: %s\n", n, ok ? "ok" : "BAD"); if (!ok) bad++; };
  look(w[0]); bool can = lit; printf("thumbnail %d\n", can); if (!can) { off(); PostThreadMessageW(tid, WM_QUIT, 0, 0); th.join(); return 50; } { SIZE q{}; RECT r, e{}; DwmQueryThumbnailSourceSize(pile.back().t, &q); GetWindowRect(w[0], &r); DwmGetWindowAttribute(w[0], DWMWA_EXTENDED_FRAME_BOUNDS, &e, sizeof e); printf("picture %ldx%ld window %ldx%ld frame %ldx%ld shown %ld,%ld %ldx%ld\n", q.cx, q.cy, r.right - r.left, r.bottom - r.top, e.right - e.left, e.bottom - e.top, pile.back().at.left, pile.back().at.top, pile.back().at.right - pile.back().at.left, pile.back().at.bottom - pile.back().at.top); }
  run(.6); if (out) { auto grab = [&](const wchar_t *n) { HDC s = GetDC(nullptr), m = CreateCompatibleDC(s); BITMAPINFO b{}; b.bmiHeader = {sizeof(BITMAPINFOHEADER), 1200, -800, 1, 32, BI_RGB}; void *px = nullptr; HBITMAP h = CreateDIBSection(s, &b, 0, &px, nullptr, 0); SelectObject(m, h); BOOL ok = PrintWindow(win, m, 2); GdiFlush(); Pixels p; p.w = 1200; p.h = 800; p.px.assign((uint8_t *)px, (uint8_t *)px + 1200 * 800 * 4); ::png(p, n); DeleteDC(m); DeleteObject(h); ReleaseDC(nullptr, s); printf("picture taken %d\n", ok); }; grab((wstring(out) + L"-1.png").c_str()); look(w[2]); run(.07); grab((wstring(out) + L"-2.png").c_str()); run(.5); grab((wstring(out) + L"-3.png").c_str()); }
  int idle = run(1); printf("frames at rest in 1 s: %d\n", idle); say("no drawing at rest", idle == 0); for (int i = 0; i < 10; i++) { look(w[i % 3]); run(.035); } run(.7); say("ten quick moves leave one picture", pile.size() == 1 && seen == w[0]); if (!out) { look(w[3]); printf("minimised window: %s\n", seen == w[3] ? "seen" : "no picture"); run(.4); say("still minimised", IsIconic(w[3])); }
  off(); run(.6); say("gone after leaving", !IsWindowVisible(win) && pile.empty()); say("order of windows the same", order() == z); say("same window in front", GetForegroundWindow() == f); int act = 0, mv = 0; for (auto &q : told) { act += q.second.active; mv += q.second.moved; } printf("messages to the windows: active %d, moved %d\n", act, mv); say("windows never touched", !act && !mv);
  look(w[1]); run(.3); PostMessageW(w[1], WM_CLOSE, 0, 0); run(.9); say("gone when its window closes", !IsWindowVisible(win) && pile.empty()); bool here = true; rests = [&] { return here; }; look(w[2]); run(.5); say("stays while the pointer rests", lit); here = false; run(.9); say("watchdog takes it away", !IsWindowVisible(win)); rests = {};
  look(w[2]); run(.2); SendMessageW(win, WM_DISPLAYCHANGE, 0, 0); say("gone when the screen changes", !IsWindowVisible(win)); look(w[2]); run(.3); Sleep(2600); BYTE a = 255; GetLayeredWindowAttributes(win, nullptr, &a, nullptr); say("invisible when the program stands still", a == 0); look(w[0]); run(.2); GetLayeredWindowAttributes(win, nullptr, &a, nullptr); say("seen again afterwards", a == 255); gone(); PostThreadMessageW(tid, WM_QUIT, 0, 0); th.join(); printf(bad ? "%d BAD\n" : "peek passed\n", bad); return bad;
}
}
