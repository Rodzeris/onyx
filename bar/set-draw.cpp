#include "settings.h"
#include <d2d1_2.h>
#pragma clang diagnostic ignored "-Wmicrosoft-exception-spec"
/* Only what has changed is drawn. The window is first written down as a list of strokes. The list is laid over a net of squares, and each square gets a number made of everything that touches it. Squares whose number is not the one in the buffer are drawn again, and only they are handed to Windows: a hand that moves over a row costs that row and nothing else. */
namespace {
typedef uint64_t Num; constexpr int Cell = 64; constexpr Num Unknown = ~0ull;
Num stir(Num a, const void *p, size_t n) { auto b = (const uint8_t *)p; for (; n; ) { Num v = 0; size_t k = n < 8 ? n : 8; memcpy(&v, b, k); a = (a ^ v) * 0x9E3779B97F4A7C15ull; a ^= a >> 29; b += k; n -= k; } return a; }
template <class T> Num stir(Num a, const T &v) { return stir(a, &v, sizeof v); }

/* the form of a path as a number, and the place it takes: an open line has no inside, and Windows gives no bounds for it */
struct Outline : ID2D1GeometrySink {
  Num n = 1; D2D1_RECT_F r{1e6f, 1e6f, -1e6f, -1e6f}; D2D1_POINT_2F last{}; void to(D2D1_POINT_2F p, float x = 0, float y = 0) { last = p; r = {min(r.left, p.x - x), min(r.top, p.y - y), max(r.right, p.x + x), max(r.bottom, p.y + y)}; }
  STDMETHODIMP QueryInterface(REFIID, void **o) override { *o = this; return S_OK; } STDMETHODIMP_(ULONG) AddRef() override { return 1; } STDMETHODIMP_(ULONG) Release() override { return 1; }
  STDMETHODIMP_(void) SetFillMode(D2D1_FILL_MODE m) override { n = stir(n, (int)m); } STDMETHODIMP_(void) SetSegmentFlags(D2D1_PATH_SEGMENT f) override { n = stir(n, (int)f); }
  STDMETHODIMP_(void) BeginFigure(D2D1_POINT_2F p, D2D1_FIGURE_BEGIN b) override { n = stir(stir(n, p), (int)b); to(p); } STDMETHODIMP_(void) EndFigure(D2D1_FIGURE_END e) override { n = stir(n, (int)e); } STDMETHODIMP Close() override { return S_OK; }
  STDMETHODIMP_(void) AddLines(const D2D1_POINT_2F *p, UINT32 c) override { n = stir(n, p, c * sizeof *p); for (UINT32 i = 0; i < c; i++) to(p[i]); } STDMETHODIMP_(void) AddBeziers(const D2D1_BEZIER_SEGMENT *p, UINT32 c) override { n = stir(n, p, c * sizeof *p); for (UINT32 i = 0; i < c; i++) { to(p[i].point1); to(p[i].point2); to(p[i].point3); } } STDMETHODIMP_(void) AddQuadraticBeziers(const D2D1_QUADRATIC_BEZIER_SEGMENT *p, UINT32 c) override { n = stir(n, p, c * sizeof *p); for (UINT32 i = 0; i < c; i++) { to(p[i].point1); to(p[i].point2); } }
  STDMETHODIMP_(void) AddLine(D2D1_POINT_2F p) override { AddLines(&p, 1); } STDMETHODIMP_(void) AddBezier(const D2D1_BEZIER_SEGMENT *p) override { AddBeziers(p, 1); } STDMETHODIMP_(void) AddQuadraticBezier(const D2D1_QUADRATIC_BEZIER_SEGMENT *p) override { AddQuadraticBeziers(p, 1); } STDMETHODIMP_(void) AddArc(const D2D1_ARC_SEGMENT *p) override { n = stir(n, *p); auto from = last; to(from, p->size.width * 2, p->size.height * 2); to(p->point); }
};
D2D1_RECT_F cut(D2D1_RECT_F a, D2D1_RECT_F b) { return {max(a.left, b.left), max(a.top, b.top), min(a.right, b.right), min(a.bottom, b.bottom)}; }
bool meet(const D2D1_RECT_F &a, const D2D1_RECT_F &b) { return a.left < b.right && b.left < a.right && a.top < b.bottom && b.top < a.bottom; }
D2D1_RECT_F moved_(D2D1_RECT_F r, const D2D1_MATRIX_3X2_F &m) {
  auto in = [](float v) { return clamp(v, -1e6f, 1e6f); }; r = {in(r.left), in(r.top), in(r.right), in(r.bottom)}; float x[4], y[4]; for (int i = 0; i < 4; i++) { float a = i & 1 ? r.right : r.left, b = i & 2 ? r.bottom : r.top; x[i] = a * m._11 + b * m._21 + m._31; y[i] = a * m._12 + b * m._22 + m._32; }
  return {min(min(x[0], x[1]), min(x[2], x[3])), min(min(y[0], y[1]), min(y[2], y[3])), max(max(x[0], x[1]), max(x[2], x[3])), max(max(y[0], y[1]), max(y[2], y[3]))};
}

/* The list is told twice: first to be laid over the net (to = null), then to be drawn, once for each piece that has changed. */
struct Strokes : ID2D1CommandSink1 {
  struct Hold { D2D1_RECT_F r; Num n; bool in; }; int gw = 0, gh = 0; vector<Num> net; vector<Ref<IUnknown>> keep; vector<D2D1_RECT_F> all; vector<Hold> in; bool odd = false; D2D1_MATRIX_3X2_F m = D2D1::Matrix3x2F::Identity(); int edge = 0, blend = 0, words = 0; float shift = 0; /* the list of the picture before, as it would lie had it been moved so far */ bool page = false; ID2D1DeviceContext *to = nullptr; D2D1_RECT_F part{}; size_t at = 0;
  STDMETHODIMP QueryInterface(REFIID i, void **o) override { if (i == __uuidof(IUnknown) || i == __uuidof(ID2D1CommandSink) || i == __uuidof(ID2D1CommandSink1)) { *o = this; return S_OK; } *o = nullptr; return E_NOINTERFACE; } STDMETHODIMP_(ULONG) AddRef() override { return 1; } STDMETHODIMP_(ULONG) Release() override { return 1; }
  /* what is pointed at is held as long as its number is in a net, so that no other can come to lie at the same place */
  Num held(IUnknown *p) { if (p && !shift) { Ref<IUnknown> r; p->QueryInterface(__uuidof(IUnknown), (void **)&r); keep.push_back(r); } return (Num)(uintptr_t)p; }
  Num stops(ID2D1GradientStopCollection *c) { UINT32 k = min<UINT32>(c->GetGradientStopCount(), 16); D2D1_GRADIENT_STOP s[16]; c->GetGradientStops(s, k); return stir(k, s, k * sizeof *s); }
  Num of(ID2D1Brush *b) {
    if (!b) return 0; if (Ref<ID2D1SolidColorBrush> c; SUCCEEDED(b->QueryInterface(__uuidof(ID2D1SolidColorBrush), (void **)&c))) { auto v = c->GetColor(); return stir(stir(3, v), b->GetOpacity()); } D2D1_MATRIX_3X2_F t; b->GetTransform(&t); Num n = stir(stir(5, t), b->GetOpacity());
    if (Ref<ID2D1LinearGradientBrush> g; SUCCEEDED(b->QueryInterface(__uuidof(ID2D1LinearGradientBrush), (void **)&g))) { Ref<ID2D1GradientStopCollection> c; g->GetGradientStopCollection(&c); return stir(stir(stir(n, g->GetStartPoint()), g->GetEndPoint()), stops(c)); }
    if (Ref<ID2D1BitmapBrush1> g; SUCCEEDED(b->QueryInterface(__uuidof(ID2D1BitmapBrush1), (void **)&g))) { Ref<ID2D1Bitmap> p; g->GetBitmap(&p); return stir(stir(n, held(p)), (int)g->GetInterpolationMode1()); } return stir(n, held(b));
  }
  static int q(float v) { return (int)std::lround(clamp(v, -1e6f, 1e6f) * 64); }
  /* where it is on the screen, to a 64th of a point: the same thing drawn from another starting point is still the same */
  Num place(D2D1_RECT_F r) const { r = moved_(r, m); int v[8] = {q(r.left), q(r.top), q(r.right), q(r.bottom), q(m._11 * 64), q(m._12 * 64), q(m._21 * 64), q(m._22 * 64)}; return stir(2, v); }
  Num of(ID2D1Geometry *g, D2D1_RECT_F &r) {
    if (Ref<ID2D1RoundedRectangleGeometry> q; SUCCEEDED(g->QueryInterface(__uuidof(ID2D1RoundedRectangleGeometry), (void **)&q))) { D2D1_ROUNDED_RECT v; q->GetRoundedRect(&v); r = v.rect; float c[2] = {v.radiusX, v.radiusY}; return stir(7, c); } if (Ref<ID2D1EllipseGeometry> q; SUCCEEDED(g->QueryInterface(__uuidof(ID2D1EllipseGeometry), (void **)&q))) { D2D1_ELLIPSE v; q->GetEllipse(&v); r = {v.point.x - v.radiusX, v.point.y - v.radiusY, v.point.x + v.radiusX, v.point.y + v.radiusY}; return 9; }
    if (Ref<ID2D1PathGeometry> q; SUCCEEDED(g->QueryInterface(__uuidof(ID2D1PathGeometry), (void **)&q))) { Outline o; if (SUCCEEDED(q->Stream(&o))) { r = o.r; return stir(11, o.n); } } r = {-1e6f, -1e6f, 1e6f, 1e6f}; return stir(13, held(g));
  }
  D2D1_RECT_F bound() const { return in.empty() ? D2D1_RECT_F{0, 0, (float)gw * Cell, (float)gh * Cell} : in.back().r; } Num under() const { return in.empty() ? 1 : in.back().n; }
  void mark(D2D1_RECT_F r, float grow, Num n) {
    if (r.left > r.right) std::swap(r.left, r.right); if (r.top > r.bottom) std::swap(r.top, r.bottom); n = stir(n, place(r)); r = moved_({r.left - grow, r.top - grow, r.right + grow, r.bottom + grow}, m); r = cut({r.left - 1.5f, r.top - 1.5f, r.right + 1.5f, r.bottom + 1.5f}, bound()); all.push_back(r); if (!(r.left < r.right && r.top < r.bottom)) return; int how[3] = {edge, blend, words}; n = stir(stir(n, how), under());
    int x0 = max(0, (int)r.left / Cell), x1 = min(gw - 1, (int)r.right / Cell), y0 = max(0, (int)r.top / Cell), y1 = min(gh - 1, (int)r.bottom / Cell); for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { auto &c = net[y * gw + x]; c = (c ^ n) * 0xD6E8FEB86659FD93ull; c ^= c >> 32; }
  }
  bool hit() { return at < all.size() && meet(all[at++], part); }
  STDMETHODIMP BeginDraw() override { return S_OK; } STDMETHODIMP EndDraw() override { return S_OK; } STDMETHODIMP SetTags(D2D1_TAG a, D2D1_TAG) override { if (a == 7) page = true; /* the next clip is the frame of the page: it stays where it is while the page moves under it */ return S_OK; } STDMETHODIMP SetUnitMode(D2D1_UNIT_MODE u) override { if (to) to->SetUnitMode(u); return S_OK; }
  STDMETHODIMP SetAntialiasMode(D2D1_ANTIALIAS_MODE a) override { edge = a; if (to) to->SetAntialiasMode(a); return S_OK; } STDMETHODIMP SetTextAntialiasMode(D2D1_TEXT_ANTIALIAS_MODE a) override { words = a; if (to) to->SetTextAntialiasMode(a); return S_OK; } STDMETHODIMP SetTextRenderingParams(IDWriteRenderingParams *p) override { if (to) to->SetTextRenderingParams(p); return S_OK; }
  STDMETHODIMP SetTransform(const D2D1_MATRIX_3X2_F *t) override { m = *t; m._32 += shift; if (to) to->SetTransform(t); return S_OK; } STDMETHODIMP SetPrimitiveBlend(D2D1_PRIMITIVE_BLEND b) override { blend = b; if (to) to->SetPrimitiveBlend(b); return S_OK; } STDMETHODIMP SetPrimitiveBlend1(D2D1_PRIMITIVE_BLEND b) override { return SetPrimitiveBlend(b); }
  STDMETHODIMP DrawGlyphRun(D2D1_POINT_2F p, const DWRITE_GLYPH_RUN *g, const DWRITE_GLYPH_RUN_DESCRIPTION *w, ID2D1Brush *b, DWRITE_MEASURING_MODE how) override {
    if (to) { if (hit()) to->DrawGlyphRun(p, g, w, b, how); return S_OK; } float e = g->fontEmSize, wide = 0; Num n = stir(stir(stir(17, place({p.x, p.y, p.x, p.y})), e), of(b)); n = stir(n, held(g->fontFace)); n = stir(n, g->glyphIndices, g->glyphCount * sizeof(UINT16)); if (g->glyphAdvances) { n = stir(n, g->glyphAdvances, g->glyphCount * sizeof(float)); for (UINT32 i = 0; i < g->glyphCount; i++) wide += g->glyphAdvances[i]; } else wide = e * 2 * g->glyphCount; if (g->glyphOffsets) n = stir(n, g->glyphOffsets, g->glyphCount * sizeof *g->glyphOffsets);
    int k[3] = {(int)g->bidiLevel, g->isSideways, (int)how}; n = stir(n, k); bool back = g->bidiLevel & 1; mark({p.x - e * .6f - (back ? wide : 0), p.y - e * 1.4f, p.x + e * .6f + (back ? 0 : wide), p.y + e * .7f}, 0, n); return S_OK;
  }
  STDMETHODIMP DrawLine(D2D1_POINT_2F a, D2D1_POINT_2F c, ID2D1Brush *b, float w, ID2D1StrokeStyle *s) override { if (to) { if (hit()) to->DrawLine(a, c, b, w, s); } else mark({min(a.x, c.x), min(a.y, c.y), max(a.x, c.x), max(a.y, c.y)}, w, stir(stir(stir(stir(19, (a.x < c.x) == (a.y < c.y)), w), of(b)), held(s))); return S_OK; }
  STDMETHODIMP DrawGeometry(ID2D1Geometry *g, ID2D1Brush *b, float w, ID2D1StrokeStyle *s) override { if (to) { if (hit()) to->DrawGeometry(g, b, w, s); } else { D2D1_RECT_F r{}; Num n = of(g, r); mark(r, w * 2, stir(stir(stir(stir(23, n), w), of(b)), held(s))); } return S_OK; }
  STDMETHODIMP DrawRectangle(const D2D1_RECT_F *r, ID2D1Brush *b, float w, ID2D1StrokeStyle *s) override { if (to) { if (hit()) to->DrawRectangle(r, b, w, s); } else mark(*r, w, stir(stir(stir(29, w), of(b)), held(s))); return S_OK; }
  STDMETHODIMP DrawBitmap(ID2D1Bitmap *p, const D2D1_RECT_F *r, float a, D2D1_INTERPOLATION_MODE i, const D2D1_RECT_F *f, const D2D1_MATRIX_4X4_F *x) override { if (to) { if (hit()) to->DrawBitmap(p, r, a, i, f, x); return S_OK; } if (x) odd = true; auto z = p->GetSize(); D2D1_RECT_F q = r ? *r : D2D1_RECT_F{0, 0, z.width, z.height}, v = f ? *f : D2D1_RECT_F{}; mark(q, 0, stir(stir(stir(stir(31, held(p)), a), (int)i), v)); return S_OK; }
  STDMETHODIMP FillGeometry(ID2D1Geometry *g, ID2D1Brush *b, ID2D1Brush *o) override { if (to) { if (hit()) to->FillGeometry(g, b, o); } else { D2D1_RECT_F r{}; Num n = of(g, r); mark(r, 0, stir(stir(stir(37, n), of(b)), of(o))); } return S_OK; }
  STDMETHODIMP FillRectangle(const D2D1_RECT_F *r, ID2D1Brush *b) override { if (to) { if (hit()) to->FillRectangle(r, b); } else mark(*r, 0, stir(41, of(b))); return S_OK; }
  STDMETHODIMP PushAxisAlignedClip(const D2D1_RECT_F *r, D2D1_ANTIALIAS_MODE a) override { if (to) to->PushAxisAlignedClip(r, a); else { in.push_back({cut(moved_(*r, m), bound()), page ? under() : stir(stir(under(), place(*r)), (int)a), true}); page = false; } return S_OK; }
  STDMETHODIMP PopAxisAlignedClip() override { if (to) to->PopAxisAlignedClip(); else if (!in.empty()) in.pop_back(); return S_OK; }
  STDMETHODIMP PushLayer(const D2D1_LAYER_PARAMETERS1 *p, ID2D1Layer *l) override {
    if (to) { bool k = hit(); in.push_back({{}, 0, k}); if (k) to->PushLayer(p, l); return S_OK; } auto r = cut(moved_(p->contentBounds, m), bound()); Num n = stir(stir(stir(under(), place(p->contentBounds)), p->opacity), of(p->opacityBrush)); int how[2] = {(int)p->maskAntialiasMode, (int)p->layerOptions}; n = stir(n, how); if (p->geometricMask) { D2D1_RECT_F q{}; n = stir(stir(n, of(p->geometricMask, q)), p->maskTransform); n = stir(n, place(q)); q = moved_(q, D2D1::Matrix3x2F::ReinterpretBaseType(&p->maskTransform)->operator*(*D2D1::Matrix3x2F::ReinterpretBaseType(&m))); r = cut(r, {q.left - 1.5f, q.top - 1.5f, q.right + 1.5f, q.bottom + 1.5f}); }
    all.push_back(r); in.push_back({r, n, true}); return S_OK;
  }
  STDMETHODIMP PopLayer() override { if (in.empty()) return S_OK; if (to && in.back().in) to->PopLayer(); in.pop_back(); return S_OK; }
  /* nothing in the window is drawn with these; should it be one day, everything is drawn anew */
  STDMETHODIMP Clear(const D2D1_COLOR_F *) override { odd = true; return S_OK; } STDMETHODIMP DrawImage(ID2D1Image *, const D2D1_POINT_2F *, const D2D1_RECT_F *, D2D1_INTERPOLATION_MODE, D2D1_COMPOSITE_MODE) override { odd = true; return S_OK; } STDMETHODIMP DrawGdiMetafile(ID2D1GdiMetafile *, const D2D1_POINT_2F *) override { odd = true; return S_OK; } STDMETHODIMP FillMesh(ID2D1Mesh *, ID2D1Brush *) override { odd = true; return S_OK; } STDMETHODIMP FillOpacityMask(ID2D1Bitmap *, ID2D1Brush *, const D2D1_RECT_F *, const D2D1_RECT_F *) override { odd = true; return S_OK; }
};

/* the squares that differ, as a few pieces */
vector<RECT> pieces(const vector<Num> &a, const vector<Num> &b, int gw, int gh, int pw, int ph) {
  vector<RECT> v; vector<size_t> open; for (int y = 0; y < gh; y++) { vector<size_t> next; for (int x = 0; x < gw; x++) { if (a[y * gw + x] == b[y * gw + x]) continue; int x0 = x; while (x < gw && a[y * gw + x] != b[y * gw + x]) x++; bool on = false; for (auto i : open) if (v[i].left == x0 && v[i].right == x) { v[i].bottom = y + 1; next.push_back(i); on = true; } if (!on) { v.push_back({x0, y, x, y + 1}); next.push_back(v.size() - 1); } } open = next; }
  auto both = [](const RECT &a, const RECT &b) { return RECT{min(a.left, b.left), min(a.top, b.top), max(a.right, b.right), max(a.bottom, b.bottom)}; }; auto size = [](const RECT &r) { return (r.right - r.left) * (r.bottom - r.top); };
  if (v.size() > 48) { RECT r = v[0]; for (auto &x : v) r = both(r, x); v = {r}; } while (v.size() > 1) { long best = LONG_MAX; size_t i0 = 0, j0 = 0; for (size_t i = 0; i < v.size(); i++) for (size_t j = i + 1; j < v.size(); j++) { long more = size(both(v[i], v[j])) - size(v[i]) - size(v[j]); if (more < best) { best = more; i0 = i; j0 = j; } } if (best > 0 && v.size() <= 5) break; v[i0] = both(v[i0], v[j0]); v.erase(v.begin() + j0); }
  for (auto &r : v) r = {r.left * Cell, r.top * Cell, min<LONG>(pw, r.right * Cell), min<LONG>(ph, r.bottom * Cell)}; return v;
}
}

void Settings::forget() { wasList.drop(); for (auto &n : net_) n.clear(); for (auto &k : kept_) k.clear(); }
bool Settings::paints(ID3D11Texture2D *to) {
  if (turning) { forget(); return false; } /* the page that is left is drawn aside, into a picture of its own */
  int gw = (pw + Cell - 1) / Cell, gh = (ph + Cell - 1) / Cell; for (auto &n : net_) if ((int)n.size() != gw * gh || netW != gw) n.assign(gw * gh, Unknown); netW = gw; Ref<ID2D1CommandList> list_; if (FAILED(d->CreateCommandList(&list_))) { forget(); return false; }
  if (!back || backOf.p != to) { back.drop(); Ref<IDXGISurface> sf; to->QueryInterface(__uuidof(IDXGISurface), (void **)&sf); auto p = D2D1::BitmapProperties1(D2D1_BITMAP_OPTIONS(D2D1_BITMAP_OPTIONS_TARGET | D2D1_BITMAP_OPTIONS_CANNOT_DRAW), D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM, D2D1_ALPHA_MODE_PREMULTIPLIED), 96, 96); if (FAILED(d->CreateBitmapFromDxgiSurface(sf, &p, &back))) return true; backOf = to; }
  d->SetTarget(list_); d->BeginDraw(); now = D2D1::Matrix3x2F::Scale(s, s); stack.clear(); alpha = 1; d->SetTransform(now); hots.clear(); draw(); HRESULT hr = d->EndDraw(); d->SetTarget(nullptr);
  if (inside && !held) { uint32_t o = 0; for (int i = (int)hots.size() - 1; i >= 0; i--) if (hots[i].r.has(mx, my)) { o = hots[i].id; break; } if (o != over) { over = o; dirty = true; } }
  auto gone = [](HRESULT h) { if (h != D2DERR_RECREATE_TARGET && h != DXGI_ERROR_DEVICE_REMOVED && h != DXGI_ERROR_DEVICE_RESET) return false; note("device lost"); PostQuitMessage(7); return true; }; if (gone(hr)) return true; if (SUCCEEDED(hr)) hr = list_->Close();
  Strokes k; k.gw = gw; k.gh = gh; k.net.assign(gw * gh, 1); if (FAILED(hr) || FAILED(list_->Stream(&k)) || k.odd) { static bool said = false; if (!said) { said = true; note("settings: drawn as a whole, %08lx", (unsigned long)hr); } forget(); if (FAILED(hr)) return true; d->SetTarget(back); d->BeginDraw(); d->SetTransform(D2D1::Matrix3x2F::Identity()); d->Clear({0, 0, 0, 0}); d->DrawImage(list_); hr = d->EndDraw(); d->SetTarget(nullptr); if (!gone(hr)) gone(chain->Present(0, 0)); return true; }
  auto &mine = net_[turn_], &front = net_[turn_ ^ 1]; auto show_ = pieces(k.net, front, gw, gh, pw, ph); if (show_.empty()) return true; /* nothing an eye could see */
  /* the page was moved: what is there already is pushed along by the card, and only what comes in is drawn */
  auto base = mine; if (int dy = wasAt - pageAt; dy && wasList && front[0] != Unknown) {
    RECT a{(LONG)std::ceil(view.x * s), (LONG)std::ceil(pageTop * s), pw, ph}, v{a.left, max(a.top, a.top + dy), a.right, min(a.bottom, a.bottom + dy)}; Ref<ID3D11Texture2D> from; Strokes o; o.gw = gw; o.gh = gh; o.net.assign(gw * gh, 1); o.shift = (float)dy; o.m._32 = (float)dy;
    if (v.bottom - v.top > (a.bottom - a.top) / 4 && SUCCEEDED(chain->GetBuffer(1, __uuidof(ID3D11Texture2D), (void **)&from)) && SUCCEEDED(wasList->Stream(&o)) && !o.odd) {
      D3D11_BOX b{(UINT)v.left, (UINT)(v.top - dy), 0, (UINT)v.right, (UINT)(v.bottom - dy), 1}; ((ID3D11DeviceContext *)gfx.ctx)->CopySubresourceRegion(to, 0, v.left, v.top, 0, from, 0, &b);
      for (int y = 0; y < gh; y++) for (int x = 0; x < gw; x++) { int l = x * Cell, t = y * Cell, r = min(pw, l + Cell), u = min(ph, t + Cell), i = y * gw + x; if (r <= a.left || u <= a.top) continue; base[i] = l >= v.left && t >= v.top && r <= v.right && u <= v.bottom ? o.net[i] : ~k.net[i]; } } }
  d->SetTarget(back); d->BeginDraw(); k.to = d; for (auto &r : pieces(k.net, base, gw, gh, pw, ph)) { k.part = {(float)r.left, (float)r.top, (float)r.right, (float)r.bottom}; k.at = 0; k.in.clear(); d->SetTransform(D2D1::Matrix3x2F::Identity()); d->PushAxisAlignedClip(k.part, D2D1_ANTIALIAS_MODE_ALIASED); d->Clear({0, 0, 0, 0}); list_->Stream(&k); d->SetTransform(D2D1::Matrix3x2F::Identity()); d->PopAxisAlignedClip(); }
  d->SetAntialiasMode(D2D1_ANTIALIAS_MODE_PER_PRIMITIVE); d->SetPrimitiveBlend(D2D1_PRIMITIVE_BLEND_SOURCE_OVER); d->SetTextAntialiasMode(D2D1_TEXT_ANTIALIAS_MODE_GRAYSCALE); hr = d->EndDraw(); d->SetTarget(nullptr); if (gone(hr)) return true; if (FAILED(hr)) { forget(); return true; }
  bool all = false; for (auto n : front) if (n == Unknown) { all = true; break; } DXGI_PRESENT_PARAMETERS p{(UINT)show_.size(), show_.data()}; hr = all ? chain->Present(0, 0) : chain->Present1(0, 0, &p); if (gone(hr)) return true; if (FAILED(hr)) { forget(); return true; }
  mine = std::move(k.net); kept_[turn_] = std::move(k.keep); turn_ ^= 1; wasList = list_; wasAt = pageAt; return true;
}
