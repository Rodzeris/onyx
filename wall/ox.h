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
#include <d3d11_4.h>
#include <dxgi1_3.h>
#include <d2d1_1.h>
#include <d2d1_1helper.h>
#include <dwrite_3.h>
#include <dcomp.h>
#include <wincodec.h>
#include <dwmapi.h>
#include <shellscalingapi.h>
#include <mfapi.h>
#include <mfidl.h>
#include <mfreadwrite.h>
#include <mfmediaengine.h>
#include <mferror.h>
#include <codecapi.h>
#include <strmif.h>
#include <condition_variable>
#include <set>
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

/// A value that moves like a thing with weight: it can be sent elsewhere at any moment and never jumps.
struct Spring {
  float v = 0, to = 0, vel = 0; Spring(float a = 0) : v(a), to(a) {}
  void set(float a) { v = to = a; vel = 0; }
  bool still() const { float e = std::fabs(to) > 8 || std::fabs(v) > 8 ? .04f : .003f; return std::fabs(v - to) < e && std::fabs(vel) < e * 14; }
  bool step(float dt, float stiff = 380, float damp = .86f) { if (still()) { v = to; vel = 0; return false; } int n = max(1, (int)std::ceil(dt / .004f)); float h = dt / n, c = 2 * damp * std::sqrt(stiff); for (int i = 0; i < n; i++) { vel += (stiff * (to - v) - c * vel) * h; v += vel * h; } return true; }
};

namespace Ink { const Color full = hex(0xF3F3F4), quiet = hex(0x9FA0A5), faint = hex(0x66676C), on = hex(0x161618), hover = {1, 1, 1, .085f}, press = {1, 1, 1, .14f}, line = {1, 1, 1, .07f}, danger = hex(0xFF6B7A); inline Color accent = hex(0xD89BE0), ground = hex(0x141416); inline float see = .4f; }

/// A picture on the graphics card.
struct Pic { Ref<ID2D1Bitmap1> bmp; int w = 0, h = 0; explicit operator bool() const { return (bool)bmp; } };
struct Pixels { int w = 0, h = 0; vector<uint8_t> px; explicit operator bool() const { return w > 0; } };  // BGRA, premultiplied

struct Gfx {
  Ref<ID3D11Device> d3d; Ref<ID3D11DeviceContext> ctx; Ref<IDXGIFactory2> dxgi; Ref<ID2D1Factory1> d2f; Ref<ID2D1Device> d2d; Ref<ID2D1DeviceContext> make; Ref<IDWriteFactory> write; Ref<IDCompositionDevice> comp; Ref<IWICImagingFactory> wic;
  Ref<ID3D11VertexShader> vs; Ref<ID3D11PixelShader> ps, small_, blur; Ref<ID3D11Buffer> cb; Ref<ID3D11SamplerState> lin; Ref<ID3D11BlendState> blend; Ref<ID3D11RasterizerState> raster;
  bool soft = false; bool start(); static bool card(); /* is there a real one */ bool rest(); void shaders(); Pic upload(const Pixels &p); Pic blank(int w, int h); void put(Pic &p, const uint8_t *px, int stride);
};
extern Gfx gfx;
/// Whoever draws holds this: the card remembers one drawing at a time.
extern std::recursive_mutex gate; using Hold = std::lock_guard<std::recursive_mutex>;

enum Weight { Normal = 400, Semi = 600, Bold = 700 };
enum class Font { Text, Title, Icon };
enum Align { Left, Center, Right };

/// What lies behind a pane, softened. Kept on the graphics card; the glass itself is computed anew for each frame.
struct Backdrop { Ref<ID3D11ShaderResourceView> soft, bent; float x = 0, y = 0, w = 1, h = 1; explicit operator bool() const { return (bool)soft; } void make(const Pixels &from, float s, float ox = 0, float oy = 0); };
struct Glass { Box box; float round = 18, dark = .72f, alpha = 1; Color tone{1, 1, 1, 0}; float x0 = 0, x1 = 0, energy = 0, on = 0; float bands[16] = {}; float light = 0; Color tone2{1, 1, 1, 0}, tone3{1, 1, 1, 0}; float bass = 0, phase = 0, ox = 0, oy = 0, age[4] = {9, 9, 9, 9}, force[4] = {}; float cut = 0; };

/// A surface of its own in the window: the living picture, or a pane of glass over it. It changes without anything else being drawn again.
struct Plane { Ref<IDXGISwapChain1> chain; Ref<IDCompositionVisual> frame, face; Ref<IDCompositionRectangleClip> cut; Ref<ID3D11Texture2D> tex; HANDLE turn = nullptr; bool can = false, on = false, solid = false, filled = false; int w = 0, h = 0; Box at, seen; float round = 0, low = 0; };
/// One window. draw() is called when something in it has changed, and says itself what can be touched.
struct Pane {
  struct Hot { uint32_t id; Box r; std::function<void()> click, right; std::function<void(float)> wheel; std::function<void(float, float, bool)> drag; std::function<void()> middle, twice; };
  HWND hwnd = nullptr; float s = 1; int pw = 0, ph = 0; Ref<IDXGISwapChain1> chain, under; Ref<IDCompositionTarget> target; Ref<IDCompositionVisual> visual, low, high; Ref<ID3D11Texture2D> tex; Glass glass; Backdrop behind; HWND input = nullptr; int ix = 0, iy = 0; Ref<ID2D1DeviceContext> d; Ref<ID2D1Bitmap1> back; Ref<ID2D1SolidColorBrush> brush; HANDLE turnHigh = nullptr, turnLow = nullptr; bool canHigh = false, canLow = false; float seen[64] = {};
  double wakeAt = 0, glassAt = 0, glassLast = 0; bool selfDirty = false; bool dirty = true, shown = false, inside = false; float mx = -1e4, my = -1e4, dt = 0, t = 0; double last = 0; uint32_t over = 0, held = 0; vector<Hot> hots; std::unordered_map<uint32_t, Spring> springs; Box damage; bool offscreen = false; bool still = false;
  bool top = true, flowing = false; virtual ~Pane(); virtual void layout() {} virtual void draw() = 0; bool drawGlass(ID3D11Texture2D *t, bool always = true); /* only the light in the glass has moved */ virtual void tick(float) {} void shimmer(double now); virtual void left() {} virtual void moved() {} /* does anything in it move with the hand, also between two places that can be touched? */ virtual bool follows() { return false; } virtual LRESULT message(UINT, WPARAM, LPARAM, bool &) { return 0; }
  bool create(DWORD style, DWORD ex, const wchar_t *title); void place(int x, int y, int w, int h, float scale); void frame(double now); void poke() { dirty = true; } void show(bool on);
  /* the surfaces have room to spare, so that a new size costs nothing; settle() draws the new size and shows it in the same moment as the edge of the window moves */
  int cw = 0, ch = 0, roomW = 0, roomH = 0; /* never smaller than this */ bool lowNew = false, moved_ = false, busy = false; vector<Plane *> planes; void size(int w, int h, bool trim = false); void settle(int w, int h); bool compose(double now); void send(); void commit(); void appear(bool on); float there() const; void arrived(); double cameAt = -9; float cameFrom = 0; bool cameOn = false, settled = true, highNew = false; void first(); virtual const wchar_t *cursor() { return (const wchar_t *)IDC_ARROW; } virtual int nap() { return dirty ? 6 : 12; } void twice(std::function<void()> f) { if (!hots.empty()) hots.back().twice = std::move(f); }
  /* order: the glass of the window, the sheets as they were added, what is drawn */ bool plane(Plane &q, int w, int h, bool solid); bool free(Plane &q); Ref<ID3D11Texture2D> face(Plane &q); void send(Plane &q); void lay(Plane &q, bool on, Box px = {}, Box seen = {}, float round = 0, float low = -1 /* the lower corners, when they differ */); /* glass on a sheet: g in the units of the sheet, from = where the picture behind lies, in its pixels */ void plate(Plane &q, const Glass &g, const Backdrop &b);
  Pixels shot();
  /* drawing, in units of 1/96 inch */
  float W() const { return pw / s; } float H() const { return ph / s; }
  Spring &spring(uint32_t id, float to, float first = NAN); float glide(uint32_t id, float to, float stiff = 380, float damp = .86f, float first = NAN);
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

/* ---- threads ---- */
void ui(std::function<void()> f);     // on the thread that draws
void aside(std::function<void()> f);  // on a worker that may ask Windows for icons
double seconds();
void note(const char *f, ...);
wstring home();  // where Onyx keeps its things

/* ---- glass ---- */
Pixels behind(int x, int y, int w, int h);
Pixels fromHandle(HBITMAP h, bool owned); Pixels shellImage(const wstring &path, int size, bool iconOnly); Pixels decode(IStream *s, int most); Pixels trimmed(const Pixels &p, float &fill); void palette(const Pixels &p, Color out[3]);
