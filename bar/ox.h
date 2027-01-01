// Onyx: everything on the screen is drawn by hand, and only when something changes.
#pragma once
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#define INITGUID
#include <windows.h>
#include <windowsx.h>
#include <shellapi.h>
#include <shlobj.h>
#include <shobjidl.h>
#include <shlwapi.h>
#include <propkey.h>
#include <propvarutil.h>
#include <initguid.h>
#include <d3d11_1.h>
#include <dxgi1_3.h>
#include <d2d1_1.h>
#include <d2d1_1helper.h>
#include <dwrite_3.h>
#include <dcomp.h>
#include <wincodec.h>
#include <dwmapi.h>
#include <shellscalingapi.h>
#include <string>
#include <vector>
#include <map>
#include <deque>
#include <unordered_map>
#include <functional>
#include <memory>
#include <mutex>
#include <atomic>
#include <thread>
#include <algorithm>
#include <cmath>
#include <cstdio>
#include <cstdint>
#include "../lang/say.h"
#include "../lang/weak.h"
using std::wstring; using std::vector; using std::min; using std::max;

template <class T> struct Ref {
  T *p = nullptr; Ref() {} Ref(T *q) : p(q) { if (p) p->AddRef(); } Ref(const Ref &o) : p(o.p) { if (p) p->AddRef(); } Ref(Ref &&o) : p(o.p) { o.p = nullptr; } ~Ref() { drop(); }
  Ref &operator=(const Ref &o) { if (o.p) o.p->AddRef(); drop(); p = o.p; return *this; } Ref &operator=(Ref &&o) { if (p != o.p || !p) { drop(); p = o.p; o.p = nullptr; } return *this; }
  void drop() { if (p) { auto q = p; p = nullptr; q->Release(); } } T **operator&() { drop(); return &p; } T *operator->() const { return p; } operator T *() const { return p; } explicit operator bool() const { return p; }
  template <class U> Ref<U> as() const { Ref<U> u; if (p) p->QueryInterface(__uuidof(U), (void **)&u.p); return u; }
};

struct Color { float r = 0, g = 0, b = 0, a = 1; Color with(float k) const { return {r, g, b, k}; } Color fade(float k) const { return {r, g, b, a * k}; } };
inline Color hex(uint32_t c, float a = 1) { return {((c >> 16) & 255) / 255.f, ((c >> 8) & 255) / 255.f, (c & 255) / 255.f, a}; }
inline Color mix(Color a, Color b, float k) { return {a.r + (b.r - a.r) * k, a.g + (b.g - a.g) * k, a.b + (b.b - a.b) * k, a.a + (b.a - a.a) * k}; }
inline float clamp(float v, float a = 0, float b = 1) { return v < a ? a : v > b ? b : v; }
inline float mix(float a, float b, float k) { return a + (b - a) * k; }
inline float smooth(float v) { v = clamp(v); return v * v * (3 - 2 * v); }
struct Box { float x = 0, y = 0, w = 0, h = 0; bool has(float px, float py) const { return px >= x && py >= y && px < x + w && py < y + h; } float r() const { return x + w; } float b() const { return y + h; } float cx() const { return x + w / 2; } float cy() const { return y + h / 2; } Box in(float d) const { return {x + d, y + d, w - 2 * d, h - 2 * d}; } };

inline int motion_ = 0; /* 0 full, 1 calm: nothing swings, 2 none: everything is there at once */
/// A value that moves like a thing with weight: it can be sent elsewhere at any moment and never jumps.
struct Spring {
  float v = 0, to = 0, vel = 0; Spring(float a = 0) : v(a), to(a) {}
  void set(float a) { v = to = a; vel = 0; }
  bool still() const { float e = std::fabs(to) > 8 || std::fabs(v) > 8 ? .04f : .003f; return std::fabs(v - to) < e && std::fabs(vel) < e * 14; }
  bool step(float dt, float stiff = 380, float damp = .86f) { if (still()) { v = to; vel = 0; return false; } if (motion_ == 2) { v = to; vel = 0; return true; } if (motion_ == 1) damp = max(damp, 1.f); int n = max(1, (int)std::ceil(dt / .004f)); float h = dt / n, c = 2 * damp * std::sqrt(stiff); for (int i = 0; i < n; i++) { vel += (stiff * (to - v) - c * vel) * h; v += vel * h; } return true; }
};

namespace Ink { const Color full = hex(0xF3F3F4), quiet = hex(0x9FA0A5), faint = hex(0x66676C), on = hex(0x161618), hover = {1, 1, 1, .085f}, press = {1, 1, 1, .14f}, line = {1, 1, 1, .07f}, danger = hex(0xFF6B7A); inline Color accent = hex(0xD89BE0); }

/// A picture on the graphics card.
/* a picture that stands still is brought to its size and place once and then only laid down */ struct Baked { Ref<ID2D1Bitmap1> bmp; float of[6] = {-1}; int n = 0; };
struct Pic { Ref<ID2D1Bitmap1> bmp; int w = 0, h = 0; mutable std::shared_ptr<Baked> baked; explicit operator bool() const { return (bool)bmp; } };
struct Pixels { int w = 0, h = 0; vector<uint8_t> px; explicit operator bool() const { return w > 0; } };  // BGRA, premultiplied

struct Gfx {
  Ref<ID3D11Device> d3d; Ref<ID3D11DeviceContext> ctx; Ref<IDXGIFactory2> dxgi; Ref<ID2D1Factory1> d2f; Ref<ID2D1Device> d2d; Ref<ID2D1DeviceContext> make; Ref<IDWriteFactory> write; Ref<IDCompositionDevice> comp; Ref<IWICImagingFactory> wic;
  Ref<ID3D11VertexShader> vs; Ref<ID3D11PixelShader> ps, calm, keep, song; /* calm: a large window without song and hand; keep, song: the glass that stands still, and the song over it */ Ref<ID3D11Buffer> cb; Ref<ID3D11SamplerState> lin; Ref<ID3D11BlendState> blend; Ref<ID3D11RasterizerState> raster;
  bool start(bool soft = false); Pic upload(const Pixels &p); Pic blank(int w, int h); void put(Pic &p, const uint8_t *px, int stride);
};
extern Gfx gfx;

enum Weight { Normal = 400, Semi = 600, Bold = 700 };
enum class Font { Text, Title, Icon };
enum Align { Left, Center, Right };

/// What lies behind a pane, softened. Kept on the graphics card; the glass itself is computed anew for each frame.
struct Backdrop { Ref<ID3D11ShaderResourceView> soft, bent; float x = 0, y = 0, w = 1, h = 1; explicit operator bool() const { return (bool)soft; } void make(const Pixels &from, float s, float ox = 0, float oy = 0, float soft_ = 7); };
struct Glass { Box box; float round = 18, dark = .72f, alpha = 1; Color tone{1, 1, 1, 0}; float x0 = 0, x1 = 0, energy = 0, on = 0; float bands[16] = {}; Color tone2{1, 1, 1, 0}, tone3{1, 1, 1, 0}; float bass = 0, phase = 0, ox = 0, oy = 0, age[4] = {9, 9, 9, 9}, force[4] = {}; float cut = 0; Color ink = hex(0x141416); float backSat = 1.1f, sat = 1, reach = 4, thick = .8f, glow = 1, halo = 0, line = 1, black = 1, waves = 1, spread = 1, top = 0, blend = 0; /* 1: no edge and no colour of its own, it grows out of the wallpaper */ bool calm = false; /* the full-width bar: it stands on the edge of the screen; and without the wallpaper in it */ float flat = 0, solid = 0, bare = 1, from = 0, to = 0; /* where windows stand above it */ /* and nothing but the wallpaper above it */ };

/* The glass of a pane as far as the song does not touch it, kept on the card where the song is; all else of it stands on the screen already. owed: so many pictures have to be whole ones before both of the surfaces that take turns hold it */
struct Kept { Ref<ID3D11Texture2D> t[3]; Ref<ID3D11RenderTargetView> v[3]; Ref<ID3D11ShaderResourceView> r[3]; RECT at{}; int w = 0, h = 0, owed = 2; bool made = false; float is[34] = {}, sung[44] = {}; void *soft = nullptr; void anew() { owed = 2; made = false; } };

/// Something that lives: a shader paints it into a small picture of its own, which lies between the glass and the words. So the words are drawn only when they change, and the living part as often as it asks for.
struct Living { virtual ~Living() {} /* ofx, ofy: where its tile begins in the picture. It says how long it is content with what it has painted: 0, until something changes */ virtual double paint(ID3D11RenderTargetView *to, int w, int h, float ofx, float ofy, float s, double t, bool still) = 0; /* what it shows is no longer true */ virtual bool stale() { return false; } /* its colours are the numbers of the screen already, not light */ virtual bool plain() { return false; } /* its window has come up again */ virtual void anew() {} /* the part of its last picture that is new; empty: all of it */ RECT only{}; /* how round its tile is */ float corner = 20; };

/// One window. draw() is called when something in it has changed, and says itself what can be touched.
struct Pane {
  struct Life { uint32_t id = 0; std::shared_ptr<Living> it; Ref<IDXGISwapChain1> chain; Ref<ID3D11Texture2D> tex; Ref<ID3D11RenderTargetView> view; Ref<IDCompositionVisual> visual; Ref<IDCompositionEffectGroup> veil; int w = 0, h = 0, z = 0, was = -1; float m = 1 /* so much nearer it is looked at than the rest of the window */, X = 0, Y = 0, W = 0, H = 0, k = 1, a = 1, ofx = 0, ofy = 0, at[4] = {-1e9f}, q = 1; /* a very large one is painted with fewer points */ double next = 0; bool here = false; int spared = 0; }; vector<std::unique_ptr<Life>> lives; float closer = 1; Ref<IDCompositionVisual> mid; Ref<IDCompositionRectangleClip> cutter; double liveAt = 0; vector<D2D1_RECT_F> clips; float clipRound = 0; /* the corners of the first of them */ float lifeClip[8] = {}, lifeCut[8] = {-1};
  Living *alive(uint32_t id, const std::function<std::shared_ptr<Living>()> &make); void living(uint32_t id, Box r, float round); void breathe(double t, bool all = false); void nudge(); /* something that lives has news, but no word of the window is another one */ void layLives(double t); /* could anybody see it now? */ virtual bool watched() { return true; }
  struct Hot { uint32_t id; Box r; std::function<void()> click, right; std::function<void(float)> wheel; std::function<void(float, float, bool)> drag; std::function<void()> middle; };
  HWND hwnd = nullptr; float s = 1; int pw = 0, ph = 0; Ref<IDXGISwapChain1> chain, under; Ref<IDCompositionTarget> target; Ref<IDCompositionVisual> visual, low, high; Ref<ID3D11Texture2D> tex; Glass glass; Backdrop behind; HWND input = nullptr; int ix = 0, iy = 0; Ref<ID2D1DeviceContext> d; Ref<ID2D1Bitmap1> back; Ref<ID2D1SolidColorBrush> brush;
  double wakeAt = 0, glassAt = 0, glassLast = 0; bool selfDirty = false; bool dirty = true, twice = false, shown = false, inside = false; float mx = -1e4, my = -1e4, dt = 0, t = 0; double last = 0; uint32_t over = 0, held = 0; vector<Hot> hots; std::unordered_map<uint32_t, Spring> springs; Box damage; Ref<ID3D11Texture2D> glassOf, backOf; Ref<ID3D11RenderTargetView> glassView; /* kept from picture to picture */ bool offscreen = false; bool still = false;
  bool top = true, flowing = false; virtual ~Pane(); virtual void layout() {} virtual void draw() = 0; void drawGlass(ID3D11Texture2D *t, const RECT *only = nullptr, int half = 0); Kept kept; /* on the screen: only what is another one is drawn; false: nothing is */ bool glassNow(ID3D11Texture2D *t, RECT &r); RECT glassPart() const; void showGlass(); /* true: what is under the window stands still; the window draws it itself, only when it has changed */ virtual bool stands() { return false; } /* true: it has drawn and shown its content itself */ virtual bool paints(ID3D11Texture2D *) { return false; } /* does anything in it move with the hand, also between two places that can be touched? */ virtual bool follows() { return false; } /* it is drawn at another size, but stands still: its words lie on whole points of the screen */ virtual bool steadyText() { return false; } /* only the light in the glass has moved */ virtual void tick(float) {} /* has the light moved so far that an eye could see it? */ double hiddenAt = 0; float lightly = 0; /* after so many seconds out of sight its pictures are given back; only for those that are placed anew each time they are shown */ void lighten(); virtual bool worth() { return true; } void shimmer(double now); virtual void left() {} virtual void moved() {} virtual void closeAsked() {} /* another program, or Alt+F4, asks it to close */ virtual LRESULT message(UINT, WPARAM, LPARAM, bool &) { return 0; }
  bool create(DWORD style, DWORD ex, const wchar_t *title); void place(int x, int y, int w, int h, float scale); void frame(double now); void poke() { dirty = true; fresh++; } uint32_t fresh = 0; /* counts what is new in the world; the hand that moves is not */ void show(bool on);
  Pixels shot();
  /* drawing, in units of 1/96 inch */
  float W() const { return pw / s; } float H() const { return ph / s; }
  Spring &spring(uint32_t id, float to, float first = NAN); float glide(uint32_t id, float to, float stiff = 380, float damp = .86f, float first = NAN); /* the answer to a hand: there at once, gone softly, never past its place */ float feel(uint32_t id, float to, float in = .022f, float out = .085f);
  /// 0..1: how much the pointer is over it. Registers the place as something to touch.
  float touch(uint32_t id, Box r, std::function<void()> click = {}, std::function<void()> right = {}, std::function<void(float)> wheel = {}, std::function<void(float, float, bool)> drag = {}, std::function<void()> middle = {});
  bool pressed(uint32_t id) const { return held == id && over == id; }
  void fill(Box r, float round, Color c); void line(Box r, float round, Color c, float w = 1); void ring(float cx, float cy, float r, float from, float part, float w, Color c); void circle(float cx, float cy, float r, Color c); void poly(std::initializer_list<D2D1_POINT_2F> p, Color c); void poly(const vector<D2D1_POINT_2F> &p, Color c); void fade(Box r, Color a, Color b, bool down = true);
  void pic(const Pic &p, Box r, float round = 0, float alpha = 1, bool cover = true); void part(const Pic &p, Box to, Box from, float alpha = 1);
  float text(const wstring &s, float x, float y, float size, Color c, int weight = Normal, float width = 0, Align a = Left, Font f = Font::Text); float measure(const wstring &s, float size, int weight = Normal, Font f = Font::Text);
  void icon(wchar_t g, float cx, float cy, float size, Color c); void push(D2D1_MATRIX_3X2_F m); void pop(); void clip(Box r); void unclip();
  vector<D2D1_MATRIX_3X2_F> stack; D2D1_MATRIX_3X2_F now = D2D1::Matrix3x2F::Identity(); float alpha = 1;
};
extern vector<Pane *> panes;

constexpr uint32_t id(const char *s, uint32_t n = 0) { uint32_t h = 2166136261u ^ (n * 2654435761u); while (*s) h = (h ^ (uint8_t)*s++) * 16777619u; return h; }
inline uint32_t id(const char *s, const wstring &w) { uint32_t h = id(s); for (auto c : w) h = (h ^ c) * 16777619u; return h; }

/* one sign less at the end: an emoji is several of them */
inline void backOne(wstring &s) { if (s.empty()) return; auto n = CharPrevW(s.c_str(), s.c_str() + s.size()) - s.c_str(); if (n > 0 && IS_LOW_SURROGATE(s[n]) && IS_HIGH_SURROGATE(s[n - 1])) n--; while (n > 1 && (s[n] == 0xFE0F || s[n] == 0x200D || s[n - 1] == 0x200D || (s[n] == 0xD83C && (size_t)n + 1 < s.size() && s[n + 1] >= 0xDFFB && s[n + 1] <= 0xDFFF))) { n--; if (n > 0 && IS_LOW_SURROGATE(s[n]) && IS_HIGH_SURROGATE(s[n - 1])) n--; } if (n > 0 && IS_LOW_SURROGATE(s[n]) && IS_HIGH_SURROGATE(s[n - 1])) n--; s.resize(n); }

/* ---- threads ---- */
void ui(std::function<void()> f);     // on the thread that draws
void launchIt(const wstring &what, const wstring &with = L""); /* opens it, never on the thread that draws */ void apart(std::function<void()> f);  // on a thread of its own: starting programs, giving back; never waits for the others
void aside(std::function<void()> f);  // on a worker that may ask Windows for icons
double seconds(); HANDLE bellAt(double t); /* rings more exactly than a message can wait */ int spare(); /* how much is to be spared now: 0 nothing, 1 on the battery: fewer pictures, 2 what lives stands still */
void note(const char *f, ...);
bool writeSafe(const wstring &p, const std::string &b, bool sure = false); /* a new file first, checked, then in place of the old one */ std::string utf8(const wstring &s); bool exists(const wstring &p); bool testing(); bool dry(const wchar_t *what, const wstring &more = L"");
bool theOne(int ms); bool oneLives(); /* one bar for each person who is signed in */
wstring home();  // where Onyx keeps its things
/* ---- the other programs of ours (kin.cpp) ---- */
wstring grown(const wchar_t *s); wstring self(); wstring kin(const wstring &what); bool packaged(); void setLine(const wstring &k, const wstring &v); wstring spoken(); vector<std::pair<wstring, wstring>> tongues(); void speak(const wstring &code); void beginAnew(const wchar_t *page); bool partOn(const wchar_t *k); void wakeKin(); void kinAgain(); int sinceSignIn(); void choseParts(bool bar, bool desk, bool wall, bool boot); bool byWindows(); void wall(const wstring &p); bool leaveKin(bool loud); bool deskBusy(); void deskLater(); bool leaveOurs(); bool leaveLast(bool loud); bool testGround(); void leaveAll(bool loud = true); int askToEnd(HWND h, UINT what, int ms);
/* ---- said the way of this language and region (words.cpp) ---- */
wstring headed(wstring s); wstring dateText(const SYSTEMTIME &t, bool year); wstring todayText(const SYSTEMTIME &t); wstring shortDay(const SYSTEMTIME &t); wstring monthText(int y, int m); wstring weekday(int monday0); int firstWeekday(); bool livesIn(const wchar_t *land); wstring timeText(const SYSTEMTIME &t, bool sec = false, bool mark = true); wstring timeMark(const SYSTEMTIME &t);
wstring wordOf(const wstring &lang, const wchar_t *lt); wstring percent(float v); wstring sizeText(uint64_t b); wstring agoText(double when); wstring leftText(int minutes); wstring fold(const wstring &s); int inOrder(const wstring &a, const wstring &b); wstring wordIn(const wstring &lang, const wchar_t *lt);

/* ---- glass ---- */
Pixels behind(int x, int y, int w, int h);
Pixels fromHandle(HBITMAP h, bool owned); Pixels shellImage(const wstring &path, int size, bool iconOnly); Pixels decode(IStream *s, int most); Pixels trimmed(const Pixels &p, float &fill); void palette(const Pixels &p, Color out[3]);
