#include "ui.h"
#include "theme.h"
#include <cmath>
using namespace tune;
/* Over a window the bar is the same bar, only smaller, so that less of the page beneath it is covered. As soon as the hand comes to it, or something is to open over it, it has its full size again. */

/* ---- when ---- */
bool Bar::mayBeLittle() { return cut && !broad && !away && !shotMode() && keep::get(L"full") != L"join" && of(Lesser) < .995f; }
/* the hand, a thing that is dragged, what stands open over it, its own settings in front: each of them keeps it large */
static bool settingsAt(Bar *b) { auto q = settingsPane(); return q && q->hwnd && q->shown && GetForegroundWindow() == q->hwnd && barOf(q->hwnd) == b; }
static bool needed(Bar *b) {
  if (b->held || b->dragged || b->dragAt >= 0 || seconds() < b->stayUntil) return true; POINT p; if (GetCursorPos(&p) && PtInRect(&b->fitted, p)) return true;
  return upOver(b) || (panels::peekHas() && panels::get(L"peek")->on == b) || settingsAt(b);
}
/* a window has come over its place: a short wait is enough */
void Bar::soon() { if (!input) return; quietAt = seconds() - max(0.f, of(Linger) - 1.5f); SetTimer(input, 9, 90, nullptr); }
void Bar::grow(double stay) {
  stayUntil = max(stayUntil, seconds() + stay); triedUntil = quietAt = 0; coming = false; if (input) { KillTimer(input, 8); if (cut) SetTimer(input, 9, 90, nullptr); } if (!little) return; little = false; poke();
}
/* looked at while it stands large over a window */
void Bar::restLook() {
  double t = seconds(); if (away || !input) { KillTimer(input, 9); return; } if (t < triedUntil) return; if (triedUntil > 0) { triedUntil = 0; if (little && (needed(this) || !mayBeLittle())) { little = false; poke(); } }
  if (!mayBeLittle()) { if (little) { little = false; poke(); } KillTimer(input, 9); return; } if (little) { KillTimer(input, 9); return; }
  /* a hand that slips off for a moment does not make it move */ if (needed(this)) { quietAt = 0; return; } if (quietAt <= 0) quietAt = t; if (t - quietAt < of(Linger)) return; KillTimer(input, 9); quietAt = 0; little = true; poke();
}
/* the settings of the bar came to the front: what is changed in them is to be seen at its full size */
void Bar::lookAtFront() { if (little && triedUntil <= 0 && settingsAt(this)) grow(0); }
/* its small size is being chosen: it shows it for a moment */
void Bar::tryLess() { if (!input || broad || of(Lesser) > .995f) return; triedUntil = seconds() + 1.8; if (!little) { little = true; poke(); } SetTimer(input, 9, 120, nullptr); }

/* The hand has come to it. It grows when the hand slows down there, and stays small for one that only passes, or that is dragging something of another program. */
void Bar::handNear() { if (coming) return; coming = true; GetCursorPos(&cameAt); SetTimer(input, 8, 85, nullptr); }
void Bar::handStays() {
  KillTimer(input, 8); if (!coming) return; coming = false; if (!little || !inside) return; for (int k : {VK_LBUTTON, VK_RBUTTON, VK_MBUTTON}) if (GetAsyncKeyState(k) & 0x8000) return;
  POINT p; GetCursorPos(&p); float way = std::hypot((float)(p.x - cameAt.x), (float)(p.y - cameAt.y)) / s; cameAt = p; if (way > 14) { coming = true; SetTimer(input, 8, 45, nullptr); return; } grow(0);
}

/* ---- its shape ---- */
/* on a coarse display the small words would no longer be read, so there it shrinks less; its height is always whole points of the screen */
float Bar::less() const { float z = of(Lesser); if (s < 1.5f && z < 1) z += (1 - z) * .3f * min(1.f, (1.5f - s) / .5f); return std::round(height * z * s) / (height * s); }
float Bar::reach() const { return little ? height * less() + LowGap : height + gap; }
Bar::At Bar::small_() const { float z = less(), bottom = slab.y + height + gap; return {std::round((W() - slabW * z) / 2 * s) / s, std::round((bottom - LowGap - height * z) * s) / s, z}; }
Bar::At Bar::at() const { auto a = small_(); return {mix(slab.x, a.x, slim), mix(slab.y, a.y, slim), mix(1.f, a.z, slim)}; }
/* The way from one size to the other takes its time and is over then: it sets off softly, comes to rest softly and lies still. Turned round on its way it keeps its pace and swings back. */
bool Bar::shape(float dt_) {
  if (broad) { little = false; slim = slimTo = slimPace = 0; slimAt = 1; return false; } /* it has one size */
  if (auto e = shotMode() ? getenv("ONYX_SLIM") : nullptr) { slim = clamp((float)atof(e)); little = slim > .5f; return slim > 0 && slim < 1; } float to = little ? 1.f : 0.f; if (still || motion_ == 2) { slim = slimTo = to; slimAt = 1; slimPace = 0; return false; }
  if (to != slimTo) { slimFrom = slim; slimTo = to; slimAt = 0; slimLong = (little ? .62f : .44f) * max(.7f, std::fabs(to - slim)); slimPush = slimPace * slimLong; } if (slimAt >= 1) return false; /* a late picture slows it a little, it never jumps */ float step = min(dt_, .0215f), was = slim; slimAt = min(1.f, slimAt + step / slimLong); float u = slimAt, r = 1 - u, e = u * u * u * (10 - 15 * u + 6 * u * u) + (little ? 1.5f : 4.f) * u * u * r * r * r; slim = slimAt >= 1 ? to : clamp(mix(slimFrom, to, e) + slimPush * u * r * r * r * (1 + 3 * u)); slimPace = slimAt >= 1 || step <= 0 ? 0 : (slim - was) / step;
  if (counting) { static int n = 0; static double from = 0, worst = 0; if (!n++) { from = seconds(); worst = 0; } else worst = max(worst, (double)dt_); if (slimAt >= 1) { note("%s: %d pictures in %.0f ms, worst %.1f ms", little ? "small" : "large", n, (seconds() - from) * 1000, worst * 1000); n = 0; } } return true;
}
/* the invisible window that takes the pointer is exactly as large as the glass is to be; beside the small one the page is free */
void Bar::fit() {
  if (!input) return; RECT r; GetWindowRect(hwnd, &r); auto a = little ? small_() : At{slab.x, slab.y, 1}; RECT n{r.left + (int)(a.x * s), r.top + (int)(a.y * s), r.left + (int)((a.x + slabW * a.z) * s), r.top + (int)((slab.b() + gap) * s)}; if (broad) /* up to the edge and into the corners */ n = {r.left, min(r.bottom - 1, r.top + (LONG)std::lround(slab.y * s)), r.right, r.bottom};
  ix = n.left - r.left; iy = n.top - r.top; if (memcmp(&n, &fitted, sizeof n)) { fitted = n; SetWindowPos(input, HWND_TOPMOST, n.left, n.top, n.right - n.left, n.bottom - n.top, SWP_NOACTIVATE); }
}

/* ---- its look ---- */
/* the bar at one of its two sizes as one picture: on the way between them nothing in it is drawn anew */
void Bar::take(Shot &q, At a) {
  static Ref<ID2D1DeviceContext> other; if (!other) { gfx.d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &other); if (!other) return; other->SetTextAntialiasMode(D2D1_TEXT_ANTIALIAS_MODE_GRAYSCALE); }
  gfx.make->CreateBitmap({(UINT)pw, (UINT)ph}, nullptr, 0, D2D1::BitmapProperties1(D2D1_BITMAP_OPTIONS_TARGET, D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM, D2D1_ALPHA_MODE_PREMULTIPLIED), 96, 96), &q.bmp); if (!q.bmp) return;
  auto was = d; hots.clear(); d = other; d->SetTarget(q.bmp); d->BeginDraw(); d->Clear({0, 0, 0, 0}); d->SetTransform(now); whole(a); if (FAILED(d->EndDraw())) q.bmp.drop(); d->SetTarget(nullptr); d = was; q.hots.swap(hots); hots.clear(); q.at = a;
}
void Bar::draw() {
  if (away && spring(id("away"), 0).v > height) { spring(id("away"), height + gap + 30); return; } spring(id("away"), away ? height + gap + 30 : 0.f); { /* while sizes and colours move, and once when they have come to rest, every part is drawn anew */ if (dirty || fluid) fresh++; fluid = dirty; }
  if (!sliding) { for (auto &q : shots) q.bmp.drop(); whole(at()); if (slim <= 0) nameTip(); return; }
  for (int i : {(int)!little, (int)little}) if (!shots[i].bmp) take(shots[i], i ? small_() : At{slab.x, slab.y, 1}); /* the one it goes to is drawn last: what is kept of its parts serves on */ auto a = at(); D2D1_RECT_F to{a.x, a.y, a.x + slabW * a.z, a.y + height * a.z};
  auto put = [&](Shot &q, float seen) { if (!q.bmp || seen < .004f) return; D2D1_RECT_F from{q.at.x * s, q.at.y * s, (q.at.x + slabW * q.at.z) * s, (q.at.y + height * q.at.z) * s}; d->DrawBitmap(q.bmp, &to, seen, D2D1_INTERPOLATION_MODE_LINEAR, &from, nullptr); };
  /* one turns into the other: their parts add up to one whole, so nothing pales and nothing grows bold on the way */ float f = smooth(slim); if (offscreen) { put(shots[0], 1 - smooth(slim * 2 - 1)); put(shots[1], smooth(slim * 2)); } else { d->SetPrimitiveBlend(D2D1_PRIMITIVE_BLEND_ADD); put(shots[0], 1 - f); put(shots[1], f); d->SetPrimitiveBlend(D2D1_PRIMITIVE_BLEND_SOURCE_OVER); } hots = shots[little].hots; dirty = true;
}
