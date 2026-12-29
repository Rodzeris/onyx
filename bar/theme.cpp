#include "ui.h"
#include "theme.h"
namespace theme {
Looks now;
const uint32_t accents[11] = {0xF0716F, 0xF59A57, 0xF2BE42, 0xA5C94A, 0x3FD0A0, 0x4CC9E8, 0x6EA8FF, 0xA78BFA, 0xD98AE0, 0xF277A6, 0xC9CCD3}, grounds[5] = {0x141416, 0x181411, 0x10151C, 0x0F1512, 0x000000};
const Ready ready[] = {{tr(L"Grafitas"), 0xC9CCD3, 0x141416, 0, .4f, .4f, L"graphite"}, {tr(L"Ledas"), 0x74C6F2, 0x0F151C, .10f, .6f, .55f, L"glass"}, {tr(L"Miškas"), 0x74C493, 0x0F1512, .10f, .4f, .4f, L"graphite"}, {tr(L"Varis"), 0xE8A067, 0x181310, .08f, .4f, .45f, L"graphite"}, {tr(L"Vynas"), 0xEB7A8E, 0x180F12, .12f, .35f, .4f, L"graphite"}, {tr(L"Ametistas"), 0xB596F5, 0x14111B, .12f, .45f, .45f, L"graphite"}, {tr(L"Balta šviesa"), 0xF1EFEA, 0x19191B, 0, .5f, .9f, L"graphite"}, {tr(L"Naktis"), 0x6EA8FF, 0x000000, 0, .2f, 0, L"graphite"}};
const int readies = (int)std::size(ready);

/* ---- colours ---- */
Color lifted(Color c) { float l = c.r * .3f + c.g * .59f + c.b * .11f; if (l < .55f) c = mix(c, Color{1, 1, 1}, (.55f - l) / (1 - l)); c.a = 1; return c; }
Color shade(float k) { Color c = mix(now.ground, mix(now.ground, Ink::accent, .45f), now.tint); c = k >= 0 ? mix(c, Color{1, 1, 1}, k) : mix(c, Color{0, 0, 0}, -k); c.a = 1; return c; }
float dark(float base) { float g = now.see; return g <= .4f ? mix(max(base, .985f), base, g / .4f) : mix(base, min(base, .30f), (g - .4f) / .6f); }
Color hsv(float h, float s, float v) { h = (h - std::floor(h)) * 6; auto f = [&](float n) { float k = std::fmod(n + h, 6.f); return v - v * s * max(0.f, min(1.f, min(k, 4 - k))); }; return {f(5), f(3), f(1), 1}; }
void toHsv(Color c, float &h, float &s, float &v) { float mx = max(c.r, max(c.g, c.b)), mn = min(c.r, min(c.g, c.b)), d = mx - mn; v = mx; s = mx > 0 ? d / mx : 0; if (d < 1e-5f) return; h = (mx == c.r ? std::fmod((c.g - c.b) / d + 6, 6.f) : mx == c.g ? (c.b - c.r) / d + 2 : (c.r - c.g) / d + 4) / 6; }
Color turned(Color c, float by) { float h = 0, s, v; toHsv(c, h, s, v); return hsv(h + by, s, v); }
uint32_t code(Color c) { auto b = [](float x) { return (uint32_t)std::lround(clamp(x) * 255); }; return b(c.r) << 16 | b(c.g) << 8 | b(c.b); }
bool same(Color a, Color b) { return code(a) == code(b); }
wstring six(Color c) { wchar_t t[8]; swprintf(t, 8, L"%06X", code(c)); return t; }
bool parse(const wstring &t, Color &c) { if (t.size() != 6) return false; uint32_t n = 0; for (auto x : t) { int d = x >= L'0' && x <= L'9' ? x - L'0' : (x | 32) >= L'a' && (x | 32) <= L'f' ? (x | 32) - L'a' + 10 : -1; if (d < 0) return false; n = n * 16 + d; } c = hex(n); return true; }
Color folderTone() { Color c; return parse(now.folders, c) ? c : Ink::accent; }

/* ---- the file ---- */
static wstring file() { if (auto e = _wgetenv(L"ONYX_THEME"); e && shotMode()) return e; return home() + L"theme.txt"; } static wstring said; static bool pending = false, resting = false;
static wstring part(float v) { return std::to_wstring((int)std::lround(v * 100)); }
static wstring words() { return L"accent=" + (now.windows ? wstring(L"windows") : six(now.own)) + L"\nground=" + six(now.ground) + L"\ntint=" + part(now.tint) + L"\nstyle=" + now.style + L"\nglass=" + part(now.see) + L"\nlight=" + part(now.light) + L"\nfolders=" + now.folders + L"\nmotion=" + now.motion + L"\n"; }
static void settleMotion() { motion_ = now.motion == L"none" ? 2 : now.motion == L"calm" ? 1 : 0; }
void read() {
  Looks l; HANDLE f = CreateFileW(file().c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, nullptr, OPEN_EXISTING, 0, nullptr);
  if (f != INVALID_HANDLE_VALUE) { char b[2048]; DWORD n = 0; ReadFile(f, b, sizeof b, &n, nullptr); CloseHandle(f); int o = n > 2 && (uint8_t)b[0] == 0xEF ? 3 : 0; wstring t(b + o, b + n); for (size_t i = 0; i < t.size();) { auto j = t.find(L'\n', i); if (j == wstring::npos) j = t.size(); wstring s = t.substr(i, j - i); i = j + 1; while (!s.empty() && s.back() <= 32) s.pop_back(); auto e = s.find(L'='); if (e == wstring::npos) continue; wstring k = s.substr(0, e), v = s.substr(e + 1); Color c; auto p = [&] { return clamp((float)_wtof(v.c_str()) / 100); };
      if (k == L"accent") { l.windows = v == L"windows"; if (parse(v, c)) l.own = c; } else if (k == L"ground") { if (parse(v, c)) l.ground = c; } else if (k == L"tint") l.tint = p(); else if (k == L"glass") l.see = p(); else if (k == L"light") l.light = p(); else if (k == L"style") l.style = v == L"glass" ? v : L"graphite"; else if (k == L"folders") l.folders = v; else if (k == L"motion") l.motion = v; } }
  if (l.windows) l.own = now.own; now = l; settleMotion(); dress::readAccent(); said = words();
}
static bool walking = false; static void write() { auto t = words(); if (t == said || (shotMode() && !walking)) return; said = t; std::string b; for (auto c : t) b += (char)c; writeSafe(file(), b); }
/* another program may write it too: looked at only when something in our folder changes */
void watch() { std::thread([] { HANDLE h = FindFirstChangeNotificationW(home().c_str(), FALSE, FILE_NOTIFY_CHANGE_LAST_WRITE | FILE_NOTIFY_CHANGE_FILE_NAME); if (h == INVALID_HANDLE_VALUE) return; auto stamp = [] { WIN32_FILE_ATTRIBUTE_DATA a{}; GetFileAttributesExW((home() + L"theme.txt").c_str(), GetFileExInfoStandard, &a); return (uint64_t)a.ftLastWriteTime.dwHighDateTime << 32 | a.ftLastWriteTime.dwLowDateTime; }; uint64_t was = stamp(); while (WaitForSingleObject(h, INFINITE) == WAIT_OBJECT_0) { uint64_t t = stamp(); if (t != was) { was = t; Sleep(40); ui([] { if (pending || resting) return; auto old = said; read(); if (said != old) { for (auto p : panes) p->poke(); settingsGround(); } }); } if (!FindNextChangeNotification(h)) break; } }).detach(); }

/* ---- changing: everything here follows at once, the file ten times a second, Windows when the hand rests ---- */
void touched() { settleMotion(); dress::readAccent(); for (auto p : panes) p->poke(); settingsGround(); if (shotMode() || !host) return; if (!pending) { pending = true; SetTimer(host, 12, 100, nullptr); } resting = true; SetTimer(host, 13, 700, nullptr); }
void live() { KillTimer(host, 12); pending = false; write(); }
void accent(Color c) { if (now.windows) { Color w, g; if (dress::windowsAccent(w) && !(parse(keep::get(L"accent.given"), g) && same(w, g))) { keep::set(L"accent.was", six(w)); dress::accentKeep(); } } now.windows = false; now.own = c; touched(); }
/* the colour Windows had before ours goes back, unless another was chosen in Windows meanwhile */
void likeWindows() { if (now.windows) return; now.windows = true; Color w, g, o; if (!shotMode() && dress::windowsAccent(w) && parse(keep::get(L"accent.given"), g) && same(w, g) && parse(keep::get(L"accent.was"), o) && !dress::accentBack()) dress::accent(o); touched(); }
void rest() {
  KillTimer(host, 13); bool mine = resting; resting = false; if (mine) { write(); if (!now.windows) { Color g = mix(now.own, Color{0, 0, 0}, .22f), w; if (!dress::windowsAccent(w) || !same(w, g)) { dress::accent(g); keep::set(L"accent.given", six(g)); } } dress::newSigns(); } tune::load();
}
/* a test: every theme is written, read back and compared; the file is the one named for the test */
int walk() { if (!_wgetenv(L"ONYX_THEME") || !shotMode()) return 9; walking = true; int bad = 0; for (auto &r : ready) { now.ground = hex(r.ground); now.tint = r.tint; now.see = r.see; now.light = r.light; now.style = r.style; now.windows = false; now.own = hex(r.accent); write(); now = Looks(); read(); if (!is(r)) bad++; } now = Looks(); write(); now.tint = .5f; read(); auto t = words(); now = Looks(); return bad + (t != words() ? 100 : 0); }
void take(const Ready &r) { now.ground = hex(r.ground); now.tint = r.tint; now.see = r.see; now.light = r.light; now.style = r.style; accent(hex(r.accent)); }
bool is(const Ready &r) { return !now.windows && code(now.own) == r.accent && code(now.ground) == r.ground && std::fabs(now.tint - r.tint) < .006f && std::fabs(now.see - r.see) < .006f && std::fabs(now.light - r.light) < .006f && now.style == r.style; }
bool alike(const Looks &a, const Looks &b) { return a.windows == b.windows && (a.windows || same(a.own, b.own)) && same(a.ground, b.ground) && a.tint == b.tint && a.see == b.see && a.light == b.light && a.style == b.style && a.folders == b.folders && a.motion == b.motion; }
void apply(const Looks &l) { if (l.windows) likeWindows(); else accent(l.own); now = l; touched(); resting = true; rest(); }
void reset() { take(ready[0]); Looks l; now = l; touched(); }

/* ---- the ground of a window: plain and smooth, lit softly from above; the same drawing as in the explorer ---- */
Pixels back(int w, int h, const Looks &l, Color ac) {
  Pixels o; o.w = w; o.h = h; o.px.resize((size_t)w * h * 4); Color g = mix(l.ground, mix(l.ground, ac, .45f), l.tint), lit = mix(Color{1, 1, 1}, ac, l.tint * .8f); uint32_t r = 7;
  for (int y = 0; y < h; y++) { float v = y / (float)h; for (int x = 0; x < w; x++) { float u = x / (float)w, fall = 1.12f - .34f * v, side = 1 - .16f * std::pow(max(0.f, 1 - u / .3f), 2.f), dx = (u - .42f) / .95f, dy = v / .8f, k = max(0.f, 1 - std::sqrt(dx * dx + dy * dy)); k = k * k * (3 - 2 * k) * .2f * l.light;
      r = r * 1664525 + 1013904223; float q = (r >> 16) / 65536.f; auto put = [&](float a, float b) { a *= fall * side; return (uint8_t)clamp((a + (b - a) * k) * 255 + q, 0, 255); }; auto p = &o.px[((size_t)y * w + x) * 4]; p[0] = put(g.b, lit.b); p[1] = put(g.g, lit.g); p[2] = put(g.r, lit.r); p[3] = 255; } }
  return o;
}
}

/* ---- the dials ---- */
namespace tune {
#define PCT L" %"
const Dial dials[] = {
  {L"light.bright", tr(L"Šviesos ryškumas"), 0xE706, 1, 0, 2.2f, PCT, 100}, {L"light.sat", tr(L"Šviesos spalvingumas"), 0xE790, 1, 0, 2, PCT, 100}, {L"light.reach", tr(L"Šviesos dydis"), 0xE740, 4, 1, 28, PCT, 25}, {L"light.thick", tr(L"Linijos storis"), 0xEDA8, .8f, .4f, 4, PCT, 125}, {L"light.glow", tr(L"Švytėjimas juostoje"), 0xE793, 1, 0, 5, PCT, 100}, {L"light.halo", tr(L"Švytėjimas už juostos"), 0xE781, 0, 0, 1, PCT, 100}, {L"light.spread", tr(L"Plotis nuo vidurio"), 0xE8AB, 1, .3f, 5, PCT, 100},
  {L"light.speed", tr(L"Greitis"), 0xEC4A, 1, .25f, 3, PCT, 100}, {L"light.sense", tr(L"Jautrumas garsui"), 0xE720, 1, .2f, 3, PCT, 100}, {L"light.waves", tr(L"Ritmo bangos"), 0xE9D9, 1, 0, 3, PCT, 100}, {L"light.tint", tr(L"Spalva stikle"), 0xE771, .30f, 0, 1, PCT, 100}, {L"light.rest", tr(L"Šviesa sustabdžius"), 0xE769, .55f, 0, 1, PCT, 100},
  {L"bar.height", tr(L"Aukštis"), 0xE74A, 56, 46, 84, L"", 1}, {L"bar.round", tr(L"Kampų apvalumas"), 0xE7FB, 20, 0, 42, L"", 1}, {L"bar.gap", tr(L"Tarpas nuo krašto"), 0xE75B, 8, 0, 24, L"", 1}, {L"bar.tall", tr(L"Aukštis"), 0xE74A, 50, 44, 68, L"", 1}, {L"bar.lesser", tr(L"Dydis virš langų"), 0xE73F, .54f, .45f, 1, PCT, 100}, {L"bar.linger", tr(L"Sumažėjimo delsa"), 0xE916, 5, .2f, 15, L" s", 1}, {L"bar.icon", tr(L"Ikonų dydis"), 0xE71D, 25.5f, 18, 46, L"", 1}, {L"bar.space", tr(L"Tarpai tarp ikonų"), 0xE745, 19.5f, 8, 44, L"", 1}, {L"bar.swell", tr(L"Didėjimas po žymekliu"), 0xE8A3, .20f, 0, .6f, PCT, 100},
  {L"bar.wide", tr(L"Grotuvo plotis"), 0xE799, 168, 70, 420, L"", 1}, {L"bar.cover", tr(L"Viršelio dydis"), 0xE8B9, 40, 24, 68, L"", 1}, {L"bar.slide", tr(L"Ilgo pavadinimo greitis"), 0xE8AB, 34, 0, 120, L"", 1}, {L"bar.delay", tr(L"Peržiūros delsa"), 0xE916, .42f, .1f, 1.5f, L" s", 1},
  {L"glass.blend", tr(L"Susiliejimas su fonu"), 0xEB42, .85f, 0, 1, PCT, 100}, {L"glass.dark", tr(L"Tamsumas"), 0xE708, .70f, .15f, .98f, PCT, 100}, {L"glass.blur", tr(L"Suliejimas"), 0xEB42, 7, 0, 20, L"", 1}, {L"glass.colour", tr(L"Fono spalvingumas"), 0xE790, 1.45f, 0, 2.9f, PCT, 100 / 1.45f}, {L"glass.edge", tr(L"Krašto linija"), 0xE737, 1, 0, 3, PCT, 100}, {L"glass.black", tr(L"Perėjimas į juodą"), 0xF08C, 1, 0, 1, PCT, 100}};
static_assert(std::size(dials) == Count);
float v[Count]; int from = 0; Color own = hex(0x6EA8FF); bool lit = true, split = true, peeks = true, big = true, broad = true, leftly = false, around = true, solid = false; static bool dirty_[Count] = {}, any = false, read = false, dyed = false;
void flags() { auto l = keep::get(L"light", L"1"); lit = l != L"0"; if (l == L"2" && keep::get(dials[Bright].key).empty()) v[Bright] = 1.45f; auto f = keep::get(L"light.from"); from = f == L"accent" ? 1 : f == L"own" ? 2 : f == L"slow" ? 3 : 0; theme::parse(keep::get(L"light.own"), own); split = keep::on(L"light.split", true); peeks = keep::on(L"peek", true); big = keep::on(L"peek.big", true); broad = keep::get(L"bar.shape") != L"float"; { auto a = keep::get(L"bar.apps"); leftly = a == L"left"; around = !leftly && a != L"middle"; } solid = keep::get(L"bar.body") == L"solid"; }
/* read once; later called when the hand rests: what was changed is written down */
static void every(void (Bar::*f)()) { for (auto b : bars) (b->*f)(); }
void load() {
  if (!read) { read = true; for (int i = 0; i < Count; i++) { auto t = keep::get(dials[i].key); v[i] = t.empty() ? dials[i].def : clamp((float)_wtof(t.c_str()), dials[i].lo, dials[i].hi); } flags(); if (auto e = getenv("ONYX_DIALS"); e && shotMode()) { std::string s = e; for (int i = 0; i < Count; i++) { if (s == "min") v[i] = dials[i].lo; if (s == "max") v[i] = dials[i].hi; } for (size_t i = 0; i < s.size();) { auto j = s.find(',', i); if (j == s.npos) j = s.size(); auto p = s.substr(i, j - i); i = j + 1; auto q = p.find('='); if (q == p.npos) continue; wstring k(p.begin(), p.begin() + q); for (int n = 0; n < Count; n++) if (k == dials[n].key) v[n] = clamp((float)atof(p.c_str() + q + 1), dials[n].lo, dials[n].hi); if (k == L"from") from = atoi(p.c_str() + q + 1); } } return; }
  if (dyed) { dyed = false; keep::set(L"light.own", theme::six(own)); keep::set(L"light.from", L"own"); } if (!any) return; any = false; bool size = dirty_[Height] || dirty_[Gap] || dirty_[Tall], soft = dirty_[Blur]; for (int i = 0; i < Count; i++) if (dirty_[i]) { dirty_[i] = false; wchar_t t[24]; swprintf(t, 24, L"%.4g", v[i]); keep::set(dials[i].key, std::fabs(v[i] - dials[i].def) < 1e-4f && i != Bright ? L"" : t); } if (bar && (size || soft)) { wallHold(bars.size() > 1); every(&Bar::settle); wallHold(false); } if (size) reserveAgain();
}
/* the place on the track: the usual value stands in the middle, with as much room down as up. The longer side begins as gently as the shorter one and hurries towards its end. */
static float bow(float t, float a) { return a * t + (1 - a) * t * t; }
static float unbow(float y, float a) { return a > .999f ? y : (std::sqrt(a * a + 4 * (1 - a) * y) - a) / (2 * (1 - a)); }
static bool even(const Dial &D) { return D.def <= D.lo || D.def >= D.hi; }
float place(K k, float x) { auto &D = dials[k]; if (even(D)) return (x - D.lo) / (D.hi - D.lo); float dn = D.def - D.lo, up = D.hi - D.def; return x < D.def ? .5f - .5f * unbow((D.def - x) / dn, min(1.f, up / dn)) : .5f + .5f * unbow((x - D.def) / up, min(1.f, dn / up)); }
float value(K k, float at) { auto &D = dials[k]; if (even(D)) return D.lo + at * (D.hi - D.lo); float dn = D.def - D.lo, up = D.hi - D.def, t = std::fabs(at - .5f) * 2; return at < .5f ? D.def - dn * bow(t, min(1.f, up / dn)) : D.def + up * bow(t, min(1.f, dn / up)); }
static void after() { pokeBars(); if (!shotMode()) SetTimer(host, 13, 700, nullptr); }
void set(K k, float x) { auto &D = dials[k]; x = clamp(x, D.lo, D.hi); if (x == v[k]) return; v[k] = x; dirty_[k] = any = true; if (k == Height || k == Gap || k == Tall) every(&Bar::resize); if (k == Lesser) every(&Bar::tryLess); if (k <= Rest) every(&Bar::pretend); after(); }
void back(K a, K b) { for (int i = a; i <= b; i++) set((K)i, dials[i].def); }
wstring say(K k) { auto &D = dials[k]; float x = v[k] * D.scale; return !wcscmp(D.unit, L" s") ? trf(L"{0} s", ::say::number(x, 2)) : *D.unit ? percent(x / 100) : ::say::number(x, 0); }
bool shows(const wchar_t *w, bool d) { return keep::on(wstring(L"show.") + w, d); } void show(const wchar_t *w, bool on) { keep::set(wstring(L"show.") + w, on ? L"1" : L"0"); pokeBars(); }
void source(int f) { static const wchar_t *n[] = {L"cover", L"accent", L"own", L"slow"}; from = f; keep::set(L"light.from", n[f]); every(&Bar::pretend); pokeBars(); }
/* The other shape stands there with its next picture: its window keeps its size and its place, and what lies behind it is known already. Room for it is asked for, or given back, after that. */
void shape(bool b) { if (b == broad) return; broad = b; keep::set(L"bar.shape", b ? L"wide" : L"float"); every(&Bar::reshape); if (!dry(L"reserve")) reserveAgain(); }
void side(int l) { leftly = l == 1; around = l == 2; keep::set(L"bar.apps", l == 2 ? L"song" : l ? L"left" : L"middle"); pokeBars(); } void body(bool s_) { solid = s_; keep::set(L"bar.body", s_ ? L"solid" : L""); pokeBars(); }
void ownColour(Color c) { own = c; from = 2; dyed = true; every(&Bar::pretend); after(); }
}
