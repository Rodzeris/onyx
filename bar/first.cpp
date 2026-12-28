#include "settings.h"
#include <shellapi.h>
/* The very first window: this screen in small as it is now, and what of Onyx is wanted beside it. What is switched on is seen in the picture at once; nothing in Windows is touched before the button is pressed. */
static Color white(float a) { return {1, 1, 1, a}; }
static float mixf(float a, float b, float t) { return a + (b - a) * t; }
static Box mixb(Box a, Box b, float t) { return {mixf(a.x, b.x, t), mixf(a.y, b.y, t), mixf(a.w, b.w, t), mixf(a.h, b.h, t)}; }

/* ---- our stone as the living wallpaper draws it (wall.hlsl, ps_onyx), only small: the stone is made once, then the light alone walks over it ---- */
struct Stone {
  int w = 0, h = 0; struct Dot { float x, y, wine, warm, band, body; }; vector<Dot> px;
  static float at(int x, int y) { static const vector<uint16_t> r = [] { vector<uint16_t> v(256 * 256 * 4); uint64_t q = 0x9E3779B97F4A7C15ull; for (auto &x : v) { q ^= q << 13; q ^= q >> 7; q ^= q << 17; x = (uint16_t)(q >> 24); } return v; }(); return r[((y & 255) * 256 + (x & 255)) * 4] / 65535.f; }
  static float noise(float x, float y) { float ix = std::floor(x), iy = std::floor(y), fx = x - ix, fy = y - iy; fx = fx * fx * fx * (fx * (fx * 6 - 15) + 10); fy = fy * fy * fy * (fy * (fy * 6 - 15) + 10); int a = (int)ix, b = (int)iy; return mixf(mixf(at(a, b), at(a + 1, b), fx), mixf(at(a, b + 1), at(a + 1, b + 1), fx), fy); }
  static float step_(float a, float b, float v) { v = clamp((v - a) / (b - a)); return v * v * (3 - 2 * v); }
  Stone(int W, int H) : w(W), h(H), px((size_t)W * H) {
    vector<float> f((size_t)(W + 1) * (H + 1)); vector<D2D1_POINT_2F> P(f.size()), Q(f.size()); float a = (float)W / H;
    for (int j = 0; j <= H; j++) for (int i = 0; i <= W; i++) { size_t n = (size_t)j * (W + 1) + i; float sx = ((i + .5f) / W - .5f) * a, sy = (j + .5f) / H - .5f, x0 = sx * .86f + 4.1f, y0 = sy * .86f + 9.2f, x = x0 * .88f - y0 * .47f, y = x0 * .47f + y0 * .88f; float qx = x + (noise(x * .8f, y * .8f) - .5f) * 1.5f, qy = y + (noise(x * .8f + 31, y * .8f + 31) - .5f) * 1.5f;
      float rx = qx + (noise(qx * 1.7f + 3, qy * 1.7f + 3) - .5f) * .46f + (noise(qx * 5.1f + 9, qy * 5.1f + 9) - .5f) * .035f, ry = qy + (noise(qx * 1.7f + 17, qy * 1.7f + 17) - .5f) * .46f + (noise(qx * 5.1f + 27, qy * 5.1f + 27) - .5f) * .035f; f[n] = ry * .95f + rx * .20f + .55f * noise(rx * .55f + 5, ry * .8f + 5); P[n] = {x, y}; Q[n] = {qx, qy}; }
    for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) { size_t n = (size_t)j * (W + 1) + i; float dx = f[n + 1] - f[n], dy = f[n + W + 1] - f[n], wd = std::fabs(dx) + std::fabs(dy), b = 0, F = f[n]; b += (noise(F * 5, 1.3f) - .5f) * clamp(1 - wd * 5); b += (noise(F * 13, 7.7f) - .5f) * .85f * clamp(1 - wd * 13); b += (noise(F * 37, 13.1f) - .5f) * .55f * clamp(1 - wd * 37); b += (noise(F * 96, 21.9f) - .5f) * .30f * clamp(1 - wd * 96);
      float slope = clamp(std::sqrt(dx * dx + dy * dy) * H * .55f), sx = ((i + .5f) / W - .5f) * a, sy = (j + .5f) / H - .5f, tone = step_(-.30f, .62f, b), fine = step_(.14f, .52f, b), where = step_(.30f, .70f, noise(Q[n].x * .7f + 50, Q[n].y * .7f + 50)), ux = (i + .5f) / W - .5f, v = 1.08f - 1.1f * (ux * ux + sy * sy);
      px[(size_t)j * W + i] = {sx + (noise(P[n].x * 1.3f + 40, P[n].y * 1.3f + 40) - .5f) * .30f + b * .030f, sy + (noise(P[n].x * 1.3f + 60, P[n].y * 1.3f + 60) - .5f) * .30f + b * .030f, std::pow(tone, 2.2f) * .80f, fine * fine * (.16f + .84f * where) * .62f, tone, (.6f + .4f * slope) * v}; }
  }
  Pixels lit(float t, Color ac) const {
    static const vector<uint8_t> bright = [] { vector<uint8_t> v(4097); for (int i = 0; i <= 4096; i++) { float c = i / 4096.f; c *= c; v[i] = (uint8_t)std::lround(255 * (c <= .0031308f ? c * 12.92f : 1.055f * std::pow(c, 1 / 2.4f) - .055f)); } return v; }(); auto lin = [](float c) { return c <= .04045f ? c / 12.92f : std::pow((c + .055f) / 1.055f, 2.4f); };
    Pixels p; p.w = w; p.h = h; p.px.resize((size_t)w * h * 4); float lx = .52f * std::sin(t * .055f + 3.9f), ly = -.10f + .20f * std::cos(t * .043f), wr = mixf(.20f, lin(ac.r) * .36f, .45f), wg = mixf(.13f, lin(ac.g) * .36f, .45f), wb = mixf(.17f, lin(ac.b) * .36f, .45f); auto to = p.px.data(); auto put = [&](float c) { return bright[(int)(std::sqrt(clamp(c)) * 4096)]; };
    for (auto &o : px) { float x = o.x - lx, y = o.y - ly, u = x * .86f + y * .51f, v = -x * .51f + y * .86f, e = u * u * 9 + v * v * 1.1f, lit_ = e > 14 ? 0 : std::exp(-e), wide = 1 / (1 + (x * x + y * y) * 3.6f), k = o.body + .25f * wide, A = o.wine * (.10f + .62f * wide), B = o.warm * (.06f + .95f * wide * wide + .3f * lit_), C = lit_ * (.006f + .060f * o.band); to[2] = put((.0048f + wr * A + .60f * B) * k + .80f * C); to[1] = put((.0044f + wg * A + .50f * B) * k + .80f * C); to[0] = put((.0060f + wb * A + .43f * B) * k + .92f * C); to[3] = 255; to += 4; }
    return p;
  }
};
static Pixels iconAt(SHSTOCKICONID i, int size) { SHSTOCKICONINFO s{sizeof s}; HICON h = nullptr; UINT no = 0; Pixels p; if (FAILED(SHGetStockIconInfo(i, SHGSI_ICONLOCATION, &s)) || PrivateExtractIconsW(s.szPath, s.iIcon, size, size, &h, &no, 1, 0) != 1 || !h) return p; ICONINFO ii{}; if (GetIconInfo(h, &ii)) { p = fromHandle(ii.hbmColor, true); DeleteObject(ii.hbmMask); for (size_t n = 0; n < p.px.size(); n += 4) for (int c = 0; c < 3; c++) p.px[n + c] = (uint8_t)(p.px[n + c] * p.px[n + 3] / 255); } DestroyIcon(h); return p; }
static bool pale(const wchar_t *what) { if (shotMode() && getenv("ONYX_PALE")) return true; DWORD v = 0, n = 4; RegGetValueW(HKEY_CURRENT_USER, L"Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", what, RRF_RT_REG_DWORD, nullptr, &v, &n); return v; }

struct First : Settings {
  struct Part { const wchar_t *name; bool on, can; }; Part parts[4]; int end = 0, have = 0; float asp = 1.6f; Looks was_; Color given; int tried = -1; double born = 0, opened_ = 0; std::shared_ptr<bool> here = std::make_shared<bool>(true); /* false once this window is gone: work that comes back later is let go */
  Pic file_[2]; vector<Pic> pins; std::shared_ptr<Stone> rock; Pic scene, sceneStill; bool walking = false, paleApps = false, paleBar = false; double walked = -9; COLORREF plain_ = 0;
  First() {
    w = 980; maxH = tall = 620; bool desk = !kin(L"Onyx.exe").empty(), film = !kin(L"onyx-wall.exe").empty(), old = keep::get(L"asked") == L"1"; auto was = [&](const wchar_t *k, bool d) { return old ? partOn(k) : d; };
    parts[0] = {tr(L"Juosta"), was(L"bar", true), true}; parts[1] = {tr(L"Darbalaukis"), desk && was(L"desk", true), desk || shotMode()}; parts[2] = {tr(L"Judantis fonas"), film && was(L"wall", true), film || shotMode()}; parts[3] = {tr(L"Paleisti kartu su Windows"), old && startsWith(), true}; if (shotMode()) for (int i = 0; i < 3; i++) parts[i].on = !getenv("ONYX_NONE");
    was_ = theme::now; theme::now.windows = true; dress::readAccent(); given = Ink::accent; theme::now = was_; dress::readAccent(); if (shotMode()) if (auto e = getenv("ONYX_READY")) wear(ready_(atoi(e)));
  }
  ~First() override { *here = false; }
  static Looks ready_(int i) { return lookOf(theme::ready[i]); }
  /* only this window wears it until the button is pressed */
  void wear(const Looks &l) { theme::now = l; dress::readAccent(); carve(); poke(); }
  void carve() { if (!shown) return; auto l = theme::now; auto a = Ink::accent; aside([this, h = here, l, a] { auto p = std::make_shared<Pixels>(theme::back(1040, 760, l, a)); ui([this, h, a, p] { if (*h && theme::same(a, Ink::accent)) { stone = gfx.upload(*p); laid = {}; poke(); } }); }); }

  /* ---- the window ---- */
  float scaleOn(HMONITOR mo, RECT &a) {
    MONITORINFO m{sizeof m}; GetMonitorInfoW(mo, &m); UINT dx = 96, dy = 96; GetDpiForMonitor(mo, MDT_EFFECTIVE_DPI, &dx, &dy); a = m.rcWork; float k = dx / 96.f, W = (float)(m.rcMonitor.right - m.rcMonitor.left), H = (float)(m.rcMonitor.bottom - m.rcMonitor.top); if (shotMode()) { W = (float)bar->screenW; H = (float)bar->screenH; k = bar->s; if (auto e = getenv("ONYX_FIRST")) sscanf(e, "%fx%f@%f", &W, &H, &k); a = {0, 0, (LONG)W, (LONG)(H - 48 * k)}; }
    asp = clamp(W / max(1.f, H), 1.2f, 2.4f); return min(k, min((a.bottom - a.top - 16) / maxH, (a.right - a.left - 16) / w));
  }
  struct Seen { Pixels file[2]; vector<Pixels> pins; };
  static std::shared_ptr<Seen> look_() {
    auto o = std::make_shared<Seen>(); o->file[0] = iconAt(SIID_FOLDER, 96); o->file[1] = extImage(L".txt"); auto add = [&](const wstring &p_) { float z; if (p_.empty()) return; if (auto p = shellImage(p_, 64, true)) o->pins.push_back(trimmed(p, z)); };
    if (FILE *f = _wfopen((home() + L"pins.txt").c_str(), L"r, ccs=UTF-8")) { /* it has been here before: what was in our bar */ wchar_t b[2048]; while (o->pins.size() < 7 && fgetws(b, 2048, f)) { wstring s_ = b; vector<wstring> v; for (size_t i = 0; i <= s_.size();) { auto j = min(s_.find(L'|', i), s_.size()); v.push_back(s_.substr(i, j - i)); i = j + 1; } if (v.size() > 3) add(!v[2].empty() ? v[2] : !v[1].empty() ? v[1] : L"shell:AppsFolder\\" + v[0]); } fclose(f); } if (!o->pins.empty()) return o;
    wchar_t dir[MAX_PATH]; ExpandEnvironmentStringsW(L"%APPDATA%\\Microsoft\\Internet Explorer\\Quick Launch\\User Pinned\\TaskBar\\", dir, MAX_PATH); WIN32_FIND_DATAW f; HANDLE h = FindFirstFileW((wstring(dir) + L"*.lnk").c_str(), &f); if (h != INVALID_HANDLE_VALUE) { do add(dir + wstring(f.cFileName)); while (o->pins.size() < 7 && FindNextFileW(h, &f)); FindClose(h); } if (o->pins.size() < 3) add(grown(L"%SystemRoot%\\explorer.exe")); return o;
  }
  void took(const Seen &o) { for (int i = 0; i < 2; i++) if (o.file[i]) file_[i] = gfx.upload(o.file[i]); for (auto &p : o.pins) pins.push_back(gfx.upload(p)); }
  void begin() {
    RECT a; float k = scaleOn(MonitorFromPoint({0, 0}, MONITOR_DEFAULTTOPRIMARY), a); int PW = (int)std::lround(w * k), PH = (int)std::lround(maxH * k), rh = (int)(640 / asp); sx = a.left + (a.right - a.left - PW) / 2; sy = a.top + (a.bottom - a.top - PH) / 2; open_.set(1); born = seconds(); paleApps = pale(L"AppsUseLightTheme"); paleBar = pale(L"SystemUsesLightTheme"); plain_ = GetSysColor(COLOR_BACKGROUND);
    if (shotMode()) { offscreen = true; place(sx, sy, PW, PH, k); if (auto p = pc::wall(1600)) paper = gfx.upload(p); took(*look_()); rock = std::make_shared<Stone>(640, rh); scene = sceneStill = gfx.upload(rock->lit(30, Ink::accent)); stone = gfx.upload(theme::back(1040, 760, theme::now, Ink::accent)); show(true); return; }
    stone = gfx.upload(theme::back(260, 163, theme::now, Ink::accent)); auto fetch_ = [h = here](auto f, auto g) { /* a thread each, as quick as any: this is what is looked at first */ apart([h, f, g] { auto v = f(); ui([h, v, g] { if (*h) g(v); }); }); };
    fetch_([] { return std::make_shared<Pixels>(pc::wall(1600)); }, [this](std::shared_ptr<Pixels> p) { if (*p) paper = gfx.upload(*p); have++; poke(); }); fetch_([] { return look_(); }, [this](std::shared_ptr<Seen> o) { took(*o); have++; poke(); }); fetch_([rh] { return std::make_shared<Stone>(640, rh); }, [this](std::shared_ptr<Stone> r) { rock = r; poke(); });
    create(WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX, WS_EX_APPWINDOW, L"Onyx"); if (!hwnd) return; int on = 1, round = 2; DwmSetWindowAttribute(hwnd, 20, &on, 4); DwmSetWindowAttribute(hwnd, 33, &round, 4); COLORREF rim = 0x38332F; DwmSetWindowAttribute(hwnd, 34, &rim, 4); MARGINS m{0, 0, 1, 0}; DwmExtendFrameIntoClientArea(hwnd, &m);
    place(sx, sy, PW, PH, k); SetWindowPos(hwnd, nullptr, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED); for (double e = seconds() + .45; have < 2 && seconds() < e;) { Sleep(5); drain(); } /* the picture is whole when it is first seen, if that takes no time */
    shown = true; born = opened_ = seconds(); frame(born); finished(.15); ShowWindow(hwnd, SW_SHOW); SetForegroundWindow(hwnd); SetFocus(hwnd); born = opened_ = seconds(); carve(); poke();
  }
  void leave(int e) { if (end) return; end = e; if (hwnd) ShowWindow(hwnd, SW_HIDE); shown = false; }
  void closeAsked() override { leave(-1); } void typed(wchar_t) override {}
  bool stands() override { auto g = theme::now.style; theme::now.style = L"graphite"; bool r = Settings::stands(); theme::now.style = g; return r; } /* this window has its own ground in every theme */
  void layout() override { still = shotMode(); body = {0, 0, w, maxH}; glass.alpha = 0; glass.box = {}; }
  LRESULT message(UINT m, WPARAM a, LPARAM b, bool &done) override {
    auto end_ = [&](LRESULT r) { done = true; return r; };
    switch (m) {
    case WM_NCCALCSIZE: case WM_NCACTIVATE: case WM_NCPAINT: case WM_ENTERSIZEMOVE: case WM_TIMER: return Settings::message(m, a, b, done);
    case WM_EXITSIZEMOVE: sizing = false; KillTimer(hwnd, 77); poke(); return end_(0); case WM_ACTIVATE: if (LOWORD(a) == WA_INACTIVE) held = 0; poke(); return end_(0); case WM_CLOSE: leave(-1); return end_(0); case WM_CHAR: return end_(0); case WM_LBUTTONDOWN: keyed = false; poke(); return 0;
    case WM_WINDOWPOSCHANGED: { auto p = (WINDOWPOS *)b; if (!IsIconic(hwnd) && !(p->flags & SWP_NOMOVE)) { sx = p->x; sy = p->y; } poke(); return end_(0); }
    case WM_DPICHANGED: { auto r = (RECT *)b; RECT a_; float k = scaleOn(MonitorFromRect(r, MONITOR_DEFAULTTONEAREST), a_); int PW = (int)std::lround(w * k), PH = (int)std::lround(maxH * k); s = k; SetWindowPos(hwnd, nullptr, r->left, r->top, PW, PH, SWP_NOZORDER | SWP_NOACTIVATE); fit(PW, PH); poke(); return end_(0); }
    case WM_NCHITTEST: { POINT p{GET_X_LPARAM(b), GET_Y_LPARAM(b)}; ScreenToClient(hwnd, &p); float x = p.x / s, y_ = p.y / s; if (y_ < 72) for (auto i = hots.rbegin(); i != hots.rend(); ++i) if (i->r.has(x, y_)) return end_(i->click ? HTCLIENT : HTCAPTION); return end_(y_ < 72 ? HTCAPTION : HTCLIENT); }
    case WM_KEYDOWN: poke(); if (a == VK_ESCAPE) leave(-1); else if (a == VK_RETURN) leave(1); else keys(a); return end_(0);
    } return 0;
  }

  /* ---- this screen, small ---- */
  /* a window of the explorer that is here now */
  void theirs(Box q, float k, float a) {
    float al = alpha; alpha *= a; Color base = paleApps ? hex(0xFFFFFF) : hex(0x191919), top_ = paleApps ? hex(0xEEF1F6) : hex(0x202020), fieldC = paleApps ? white(1) : white(.06f); auto ink = [&](float v) { return paleApps ? Color{0, 0, 0, v} : white(v); }; for (int i = 3; i > 0; i--) fill({q.x - i * 4 * k, q.y - i * 3 * k + 4 * k, q.w + i * 8 * k, q.h + i * 8 * k}, 8 * k + i * 4 * k, {0, 0, 0, .10f});
    rounded(q, 8 * k, [&] { fill(q, 0, base); fill({q.x, q.y, q.w, 96 * k}, 0, top_); fill({q.x + 8 * k, q.y + 8 * k, 230 * k, 40 * k}, 7 * k, base); fill({q.x + 150 * k, q.y + 56 * k, q.w - 420 * k, 30 * k}, 5 * k, fieldC); fill({q.r() - 250 * k, q.y + 56 * k, 236 * k, 30 * k}, 5 * k, fieldC); fill({q.x + 206 * k, q.y + 96 * k, max(.6f, k), q.h - 96 * k}, 0, ink(.08f)); });
    line(q, 8 * k, ink(.16f), max(.7f, k)); fill({q.x + 50 * k, q.y + 24 * k, 90 * k, 8 * k}, 4 * k, ink(.55f)); for (int i = 0; i < 3; i++) { circle(q.x + (30 + i * 38) * k, q.y + 71 * k, 5 * k, ink(.28f)); fill({q.r() - (122 - i * 46) * k, q.y + 23 * k, 11 * k, max(1.f, 2 * k)}, 0, ink(.5f)); } for (int i = 0; i < 9; i++) { float yy = q.y + (122 + i * 44) * k; if (file_[0]) pic(file_[0], {q.x + 20 * k, yy, 20 * k, 20 * k}, 0, 1, false); fill({q.x + 52 * k, yy + 6 * k, (72 + i * 37 % 40) * k, 8 * k}, 4 * k, ink(.24f)); }
    for (int i = 0; i < 18; i++) { float x = q.x + (246 + (i % 6) * 122) * k, yy = q.y + (122 + (i / 6) * 150) * k; if (x + 84 * k > q.r()) continue; auto &p = file_[i > 8 && file_[1] ? 1 : 0]; if (p) pic(p, {x, yy - 6 * k, 84 * k, 84 * k}, 0, 1, false); fill({x + 10 * k, yy + 86 * k, 64 * k, 8 * k}, 4 * k, ink(.32f)); }
    alpha = al;
  }
  /* something that lies on the desktop: as Windows shows it, then as we do */
  void file(int i, float cx, float cy, float z, float on, const Looks &T, Color ac) {
    float a = clamp(1 - on * 1.6f), b = clamp(on * 1.6f - .6f), al = alpha; if (a > .01f) { auto &p = file_[i > 1 && file_[1] ? 1 : 0]; float q = z * (1 - .25f * clamp(on)); if (p) pic(p, {cx - q / 2, cy - q / 2, q, q}, 0, a, false); }
    if (b > .01f) { alpha = al * b; float q = z * (.72f + .28f * on); Color own; bool mine = theme::parse(T.folders, own); static const uint32_t kc[2] = {0x5AA0F2, 0xF0894A}; if (i < 2) { Color c = T.folders == L"kind" ? hex(kc[i]) : mine ? own : ac; Box f{cx - q * .46f, cy - q * .34f, q * .92f, q * .70f}; fill({f.x, f.y, q * .44f, q * .24f}, q * .07f, mix(c, Color{0, 0, 0}, .30f)); fill({f.x, f.y + q * .10f, f.w, f.h - q * .10f}, q * .10f, c); } else { Box f{cx - q * .32f, cy - q * .42f, q * .64f, q * .84f}; fill(f, q * .08f, hex(0xE9EAEE)); for (int n = 0; n < 3; n++) fill({f.x + q * .11f, f.y + q * (.20f + n * .17f), q * (n == 2 ? .24f : .42f), q * .055f}, q * .027f, {0, 0, 0, .28f}); } alpha = al; }
    fill({cx - z * .44f, cy + z * .62f, z * .88f, z * .12f}, z * .06f, white(.80f));
  }
  /* the strip of Windows leaves the edge, gathers itself and is our bar */
  void strip_(Box i, float k, float v, const Looks &T, Color ac) {
    using namespace tune; int n = pins.empty() ? 5 : (int)pins.size(); float u = clamp(v), W1 = (64 + n * (of(tune::Icon) + of(Space)) + 190) * k, H1 = of(Height) * k, g1 = max(1.5f, of(Gap) * k), H0 = 48 * k; Box a{i.x, i.b() - H0, i.w, H0}, b{i.cx() - W1 / 2, i.b() - g1 - H1, W1, H1}, q = mixb(a, b, v); float r = min(of(Round) * k * u, q.h / 2);
    if (u > .02f) for (int j = 3; j > 0; j--) fill(q.in(-j * 1.4f), r + j * 1.4f, {0, 0, 0, .07f * u}); Color c0 = (paleBar ? hex(0xEEF1F6) : hex(0x1B1B1D)).with(.94f), c1 = mix(T.ground, mix(T.ground, ac, .45f), T.tint).with(T.style == L"glass" ? .72f : .95f), ink = mix(paleBar ? hex(0x2A2A2C) : hex(0xFFFFFF), hex(0xFFFFFF), u), c = mix(c0, c1, u); c.a = mixf(c0.a, c1.a, u); fill(q, r, c); if (u > .02f) line(q, r, white(.16f * u), max(.6f, k));
    float cy = q.cy(), s0 = 46 * k, x0 = i.cx() - s0 * (n + 1) / 2 + s0 / 2, s1 = (of(tune::Icon) + of(Space)) * k, x1 = b.x + 31 * k, z = mixf(26 * k, of(tune::Icon) * k, u); { float cx = mixf(x0, x1, v), e = 8.6f * k, al = alpha; if (u < .98f) { alpha = al * clamp(1 - u * 1.8f); for (int j = 0; j < 4; j++) fill({cx + (j % 2 ? .7f * k : -e - .1f * k), cy + (j / 2 ? .7f * k : -e - .1f * k), e - .6f * k, e - .6f * k}, .8f * k, hex(0x2F9BEA)); } if (u > .4f) { alpha = al * clamp(u * 1.8f - .8f); vector<D2D1_POINT_2F> h; for (int j = 0; j < 6; j++) h.push_back({cx + 12 * k * std::cos(.5236f + j * 1.0472f), cy + 12 * k * std::sin(.5236f + j * 1.0472f)}); poly(h, ac); } alpha = al; }
    for (int j = 0; j < n; j++) { float cx = mixf(x0 + s0 * (j + 1), b.x + 73 * k + s1 * (j + .5f), v); if (j < (int)pins.size()) pic(pins[j], {cx - z / 2, cy - z / 2, z, z}, 0, 1, false); else fill({cx - z / 2, cy - z / 2, z, z}, z * .26f, ink.with(.30f)); }
    float R1 = q.r() - mixf(16, 20, u) * k; fill({R1 - 52 * k, cy - 9 * k, 52 * k, 6 * k}, 3 * k, ink.with(.80f)); fill({R1 - 38 * k, cy + 4 * k, 38 * k, 5 * k}, 2.5f * k, ink.with(.42f)); for (int j = 0; j < 2; j++) circle(R1 - (78 + j * 26) * k, cy, 5.5f * k, ink.with(.55f));
  }
  void wake(double at) { wakeAt = wakeAt > 0 ? min(wakeAt, at) : at; }
  void hero(Box b) {
    if (have < 2 && !shotMode() && seconds() - opened_ < 2.5) { born = seconds(); wake(born + .05); } /* nothing changes before the screen is there as it is */ double t_ = seconds() - born; auto on_ = [&](int i, double from) { return parts[i].on && (shotMode() || t_ > from) ? 1.f : 0.f; }; if (!shotMode()) for (double e : {.35, .60, .85}) if (t_ < e) { wake(born + e); break; } /* first the screen as it is, then one part after another */
    Looks T = tried >= 0 ? ready_(tried) : theme::now; Color A = tried >= 0 ? theme::lifted(T.own) : Ink::accent, ac{glide(id("ar"), A.r, 260, 1), glide(id("ag"), A.g, 260, 1), glide(id("ab"), A.b, 260, 1)}; T.ground = {glide(id("gr"), T.ground.r, 260, 1), glide(id("gg"), T.ground.g, 260, 1), glide(id("gb"), T.ground.b, 260, 1)}; T.tint = glide(id("gt"), T.tint, 260, 1); T.light = glide(id("gl"), T.light, 260, 1);
    float bar_ = glide(id("hb"), on_(0, .35), 150, .92f), desk = on_(1, .60), film = glide(id("hw"), scene ? on_(2, .85) : 0.f, 60, 1); fill(b, 10, hex(0x050506)); line(b, 10, white(.20f), 1); Box i = b.in(5); float k = i.w / 1280;
    if (parts[2].on && rock && !shotMode() && !walking && (motion_ != 2 || !scene)) { walking = true; double n = seconds(), due = max(n, walked + .07); walked = due; aside([this, h = here, r = rock, ac, due, n, at = (float)(26 + (due - opened_) * 3)] { if (due > n) Sleep((DWORD)((due - n) * 1000)); auto p = std::make_shared<Pixels>(r->lit(at, ac)); ui([this, h, p] { if (!*h) return; scene = gfx.upload(*p); if (!sceneStill) sceneStill = scene; walking = false; poke(); }); }); }
    rounded(i, 6, [&] {
      if (film < .995f) { fill(i, 0, {GetRValue(plain_) / 255.f, GetGValue(plain_) / 255.f, GetBValue(plain_) / 255.f}); if (paper) pic(paper, i, 0, 1, true); } if (film > .004f && scene) pic(scene, i, 0, clamp(film), true);
      for (int n = 0; n < 4; n++) file(n, i.x + 66 * k, i.y + (62 + n * 118) * k, 62 * k, glide(id("hf", n), desk, 230.f - n * 34, .82f), T, ac);
      float d_ = glide(id("hd"), desk, 170, .9f), u = clamp(d_), kk = k * .74f, ww = 1000 * kk, wh = 620 * kk; Box q{i.x + 262 * k, i.y + (i.h - 60 * k - wh) * .5f, ww, wh}; auto at = [&](float z, Do f) { push(D2D1::Matrix3x2F::Scale(z, z, {q.cx(), q.cy()})); f(); pop(); }; float al = alpha;
      if (u < .66f) at(1 - .05f * u, [&] { theirs(q, kk, clamp(1 - u * 1.5f)); }); if (u > .2f) { alpha = al * clamp(u * 1.5f - .3f); at(.95f + .05f * d_, [&] { windowIn(this, q, kk, T, ac, false); }); alpha = al; }
      strip_(i, k, bar_, T, ac);
    });
  }

  /* ---- everything in it ---- */
  void ringOn(Box b, float r) { line(b, r, Ink::accent.with(.8f), 1.5f); }
  void draw() override {
    alpha = 1; stops.clear(); live.clear(); lanes.clear(); rail = false; Ref<ID2D1RoundedRectangleGeometry> g; if (shotMode()) { gfx.d2f->CreateRoundedRectangleGeometry(D2D1_ROUNDED_RECT{{0, 0, w, maxH}, 9, 9}, &g); d->PushLayer(D2D1::LayerParameters1({0, 0, w, maxH}, g), nullptr); }
    touch(id("panel"), {0, 0, w, maxH}); if (offscreen) pic(stone, {0, 0, w, maxH}, 0, 1, true); content(w); if (shotMode()) { d->PopLayer(); line({0, 0, w, maxH}, 9, white(.10f)); } laneWas = lane();
  }
  float content(float) override {
    view = {0, 0, w, maxH}; scroll_ = 0; most = 0; L0 = 40; R0 = w - 40; page = 0; tabNow = -1; grp = L"first"; text(L"Onyx", L0, 44, 28, Ink::full, Semi, 0, Left, Font::Title);
    auto disc = [&](uint32_t k, float cx, wchar_t g, Do f, bool red) { float h = touch(k, {cx - 22, 0, 44, 56}, f); circle(cx, 28, 17, red ? mix(white(0), hex(0xE5484D), h).with(h * .95f) : white(.09f * h)); icon(g, cx, 28, 10, Ink::full.with(.75f + .25f * h)); }; disc(id("smin"), w - 76, 0xE921, [this] { ShowWindow(hwnd, SW_MINIMIZE); }, false); disc(id("sx"), w - 32, 0xE8BB, [this] { leave(-1); }, true);
    const float left = 596, top_ = 84; float hh = min(left / asp, 374.f), hw = hh * asp; Box h{L0 + (left - hw) / 2, top_ + (374 - hh) / 2, hw, hh};
    /* the parts */
    L = 684; R = R0; ax = R - 24; y = top_ - 6; for (int i = 0; i < 4; i++) { if (!parts[i].can) continue; if (row(parts[i].name, L"", 52)) { Do press = [this, i] { parts[i].on = !parts[i].on; poke(); }; turn(rk ^ 0x70, R - 42, ry + rh / 2, parts[i].on, press); on(press); } }
    /* the colour: as Windows has it, or one of ours */
    y += 24; text(tr(L"Spalva"), L, y + 11, 15, Ink::full, Semi, R - L, Left, Font::Title); y += 34; { auto &T = theme::now; int at = T.windows ? 0 : -1; for (int i = 0; i < 11; i++) if (!T.windows && theme::code(T.own) == theme::accents[i]) at = i + 1; float gap = (R - L - 24) / 5, y0 = y; uint32_t k = id("fcol"); auto put = [this](int i) { Looks l = theme::now; l.windows = i == 0; if (i) l.own = hex(theme::accents[i - 1]); wear(l); };
      for (int i = 0; i < 12; i++) { Color z = i ? hex(theme::accents[i - 1]) : given; float x = L + 12 + (i % 6) * gap, cy = y0 + 16 + (i / 6) * 40, a = touch(id("fc", i), {x - gap / 2, cy - 20, gap, 40}, [put, i] { put(i); }), r = 11.5f + 1.2f * a; circle(x, cy, r, z); ring(x, cy, r, 0, 1, 1, white(.18f)); if (!i) for (int j = 0; j < 4; j++) fill({x + (j % 2 ? .6f : -4.2f), cy + (j / 2 ? .6f : -4.2f), 3.6f, 3.6f}, .6f, {0, 0, 0, .55f}); float o = glide(id("fo", i), i == at ? 1.f : 0.f, 420, .9f); if (o > .02f) ring(x, cy, r + 4.4f * clamp(o), 0, 1, 1.8f, (keyed && focusOn == k ? Ink::accent : white(.85f)).fade(clamp(o))); }
      stops.push_back({k, y0, 72, L, R - L, {}, [put, at](int d_) { put(at < 0 ? d_ > 0 ? 0 : 11 : (at + d_ + 12) % 12); }}); if (keyed && focusOn == k && at < 0) ringOn({L - 10, y0 - 8, R - L + 20, 88}, 14); y = y0 + 80; }
    /* the themes, as small true pictures */
    static const int six[6] = {0, 1, 2, 3, 5, 6}; int at = -1; float g = 15, cw = (left - g * 5) / 6, ch = std::round(cw * .62f), y0 = 484; uint32_t k = id("fready"); tried = -1;
    for (int n = 0; n < 6; n++) { int i = six[n]; auto l = ready_(i); Color ac = theme::lifted(l.own); Box q{L0 + n * (cw + g), y0, cw, ch}; bool on_ = theme::is(theme::ready[i]); if (on_) at = n; uint32_t kk = id("fr", i); float a = touch(kk, {q.x - 4, q.y - 4, q.w + 8, ch + 34}, [this, i] { wear(ready_(i)); }); if (over == kk && inside && !held && !on_) tried = i;
      rounded(q, 8, [&] { if (parts[2].on && sceneStill) pic(sceneStill, q, 0, 1, true); else if (paper) pic(paper, q, 0, 1, true); else fill(q, 0, mix(l.ground, Color{1, 1, 1}, .12f)); float z = cw / 700; windowIn(this, {q.x + cw * .15f, q.y + ch * .20f, 1000 * z, 640 * z}, z * 1.6f, l, ac, false); }); line(q, 8, white(.10f), 1); line(q.in(-3), 11, on_ ? keyed && focusOn == k ? Ink::accent : ac : white(.45f * a), 2); text(theme::ready[i].name, q.x, q.b() + 18, 12.5f, Ink::full.with(on_ ? 1 : .70f + .30f * a), on_ ? Semi : Normal, cw + 8); }
    stops.push_back({k, y0, ch, L0, left, {}, [this, at](int d_) { wear(ready_(six[at < 0 ? d_ > 0 ? 0 : 5 : (at + d_ + 6) % 6])); }}); if (keyed && focusOn == k && at < 0) ringOn({L0 - 10, y0 - 10, left + 20, ch + 42}, 14);
    /* the one button */
    uint32_t kb = id("fgo"); Box b{L, y0 + ch + 28 - 46, R - L, 46}; float a = touch(kb, b, [this] { leave(1); }), p = glide(kb ^ 5, pressed(kb) ? 1.f : 0.f, 900, .8f); fill(b.in(p * 1.4f), 23, mix(Ink::accent, Color{1, 1, 1}, .14f * a)); if (keyed && focusOn == kb) ringOn(b.in(-4), 27); text(tr(L"Pradėti"), b.cx(), b.cy(), 15, Ink::on, Semi, b.w - 30, Center); stops.push_back({kb, b.y, b.h, b.x, b.w, [this] { leave(1); }, {}});
    hero(h); return maxH;
  }
};
Panel *firstPane() { auto f = new First; f->begin(); return f; }
/* true when the person has chosen; the program goes on with the bar only when it was among the choices */
bool firstPage(bool &wantsBar) {
  auto f = new First; f->begin(); bool quit = !f->hwnd;
  while (!quit && !f->end) { MSG m; while (PeekMessageW(&m, nullptr, 0, 0, PM_REMOVE)) { if (m.message == WM_QUIT) { quit = true; break; } TranslateMessage(&m); DispatchMessageW(&m); } drain(); if (quit || f->end) break; double t = seconds(); bool low = IsIconic(f->hwnd); if (!low && (f->dirty || (f->wakeAt > 0 && f->wakeAt <= t))) { f->frame(t); DwmFlush(); } else { double left = !low && f->wakeAt > 0 ? (f->wakeAt - t) * 1000 : 200; MsgWaitForMultipleObjectsEx(0, nullptr, (DWORD)std::clamp(left, 1., 200.), QS_ALLINPUT, MWMO_INPUTAVAILABLE); } }
  bool yes = !quit && f->end > 0; wantsBar = f->parts[0].on; bool a[4]; for (int i = 0; i < 4; i++) a[i] = f->parts[i].on && f->parts[i].can; Looks chosen = theme::now, was = f->was_; delete f; theme::now = was; dress::readAccent(); if (!yes) return false;
  if (!theme::alike(chosen, was)) theme::apply(chosen); choseParts(a[0], a[1], a[2], a[3]); return true;
}
