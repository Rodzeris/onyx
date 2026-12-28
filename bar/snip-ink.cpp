#include "snip.h"
#include "winrt.h"
#include <d2d1effects.h>
#include <knownfolders.h>
/* What is drawn on a screenshot, and how it leaves: as a file, on the clipboard, as words. The same few lines draw the screen and the file, so what is seen is what is kept. */
namespace ink {
static D2D1_BITMAP_PROPERTIES1 props(D2D1_BITMAP_OPTIONS o, D2D1_ALPHA_MODE a) { return D2D1::BitmapProperties1(o, D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM, a), 96, 96); }
const Sheet *Still::of(LONG x, LONG y) const { POINT p{x, y}; for (auto &s : sheets) if (PtInRect(&s.at, p)) return &s; return nullptr; }
Ref<ID2D1Bitmap1> over(ID3D11Texture2D *t) { Ref<ID2D1Bitmap1> b; Ref<ID3D11Texture2D> q(t); auto s = q.as<IDXGISurface>(); if (!s) return b; auto p = props(D2D1_BITMAP_OPTIONS_TARGET, D2D1_ALPHA_MODE_IGNORE); if (FAILED(gfx.make->CreateBitmapFromDxgiSurface(s, &p, &b))) { p = props(D2D1_BITMAP_OPTIONS_NONE, D2D1_ALPHA_MODE_IGNORE); gfx.make->CreateBitmapFromDxgiSurface(s, &p, &b); } return b; }
Sheet blankSheet(RECT at, float s) { Sheet o; o.at = at; o.s = s; D3D11_TEXTURE2D_DESC d{(UINT)(at.right - at.left), (UINT)(at.bottom - at.top), 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_RENDER_TARGET | D3D11_BIND_SHADER_RESOURCE}; if (SUCCEEDED(gfx.d3d->CreateTexture2D(&d, nullptr, &o.tex))) o.bmp = over(o.tex); return o; }
bool sheetFrom(Sheet &s, const Pixels &p) { if (!s.tex || !p || p.w < s.at.right - s.at.left || p.h < s.at.bottom - s.at.top) return false; gfx.ctx->UpdateSubresource(s.tex, 0, nullptr, p.px.data(), p.w * 4, 0); return true; }

/* ---- what was drawn can be taken back ---- */
void Doc::keep() { back.push_back(inks); if (back.size() > 60) back.erase(back.begin()); ahead.clear(); }
bool Doc::undo() { if (back.empty()) return false; ahead.push_back(std::move(inks)); inks = std::move(back.back()); back.pop_back(); return true; }
bool Doc::redo() { if (ahead.empty()) return false; back.push_back(std::move(inks)); inks = std::move(ahead.back()); ahead.pop_back(); return true; }
int Doc::nextNumber() const { int n = 0; for (auto &k : inks) if (k.kind == Number) n = max(n, k.n); return n + 1; }

/* ---- shapes ---- */
Color against(Color c) { float l = c.r * .3f + c.g * .59f + c.b * .11f; return l > .6f ? hex(0x161618) : hex(0xFFFFFF); }
float letters(const Mark &k) { return std::round(k.w * 5.2f + 3); }
static float disc(const Mark &k) { return std::round(k.w * 2.9f + 4); }
Ref<IDWriteTextLayout> layout(const Mark &k) {
  static Ref<IDWriteTextFormat> f; static float of = 0; float z = k.kind == Number ? disc(k) * 1.12f : letters(k); if (!f || of != z) { of = z; Ref<IDWriteFontCollection> c; UINT32 i; BOOL is = FALSE; gfx.write->GetSystemFontCollection(&c, FALSE); if (c) c->FindFamilyName(L"Segoe UI Variable Display", &i, &is); gfx.write->CreateTextFormat(is ? L"Segoe UI Variable Display" : L"Segoe UI", nullptr, DWRITE_FONT_WEIGHT_SEMI_BOLD, DWRITE_FONT_STYLE_NORMAL, DWRITE_FONT_STRETCH_NORMAL, z, say::locale().c_str(), &f); if (f) f->SetWordWrapping(DWRITE_WORD_WRAPPING_NO_WRAP); }
  auto t = k.kind == Number ? std::to_wstring(k.n) : k.text; Ref<IDWriteTextLayout> l; if (f) gfx.write->CreateTextLayout(t.c_str(), (UINT32)t.size(), f, 16000, 16000, &l); return l;
}
static float wide(const Mark &k) { return k.kind == Marker ? k.w * 5 : k.w; }
static Ref<ID2D1StrokeStyle> &roundEnds() { static Ref<ID2D1StrokeStyle> r; if (!r) gfx.d2f->CreateStrokeStyle(D2D1::StrokeStyleProperties(D2D1_CAP_STYLE_ROUND, D2D1_CAP_STYLE_ROUND, D2D1_CAP_STYLE_ROUND, D2D1_LINE_JOIN_ROUND), nullptr, 0, (ID2D1StrokeStyle **)&r.p); return r; }
/* the way of the pen goes softly through the middles between the points of the hand */
static Ref<ID2D1PathGeometry> way(const vector<Pt> &p) {
  Ref<ID2D1PathGeometry> g; gfx.d2f->CreatePathGeometry((ID2D1PathGeometry **)&g.p); Ref<ID2D1GeometrySink> k; g->Open(&k); k->BeginFigure(p[0], D2D1_FIGURE_BEGIN_HOLLOW); if (p.size() < 3) k->AddLine(p.size() > 1 ? p[1] : Pt{p[0].x + .1f, p[0].y}); else { for (size_t i = 1; i + 1 < p.size(); i++) { Pt m{(p[i].x + p[i + 1].x) / 2, (p[i].y + p[i + 1].y) / 2}; k->AddQuadraticBezier({p[i], i + 2 == p.size() ? p[i + 1] : m}); } } k->EndFigure(D2D1_FIGURE_END_OPEN); k->Close(); return g;
}
/* one body from the thin tail to the point */
static Ref<ID2D1PathGeometry> arrow(const Mark &k) {
  Pt a = k.p[0], b = k.p[1]; float dx = b.x - a.x, dy = b.y - a.y, len = std::hypot(dx, dy); if (len < .5f) { dx = 1; dy = 0; len = 1; } dx /= len; dy /= len; float w = k.w, head = min(w * 4.6f + 4, len * .62f), wing = head * .5f, neck = min(w * .62f, wing * .6f), tail = neck * .42f, in = head * .84f;
  auto at = [&](float along, float side) { return Pt{b.x - dx * along - dy * side, b.y - dy * along + dx * side}; }; Pt q[7] = {b, at(head, wing), at(in, neck), at(len, tail), at(len, -tail), at(in, -neck), at(head, -wing)};
  Ref<ID2D1PathGeometry> g; gfx.d2f->CreatePathGeometry((ID2D1PathGeometry **)&g.p); Ref<ID2D1GeometrySink> s; g->Open(&s); s->BeginFigure(q[0], D2D1_FIGURE_BEGIN_FILLED); s->AddLines(q + 1, 6); s->EndFigure(D2D1_FIGURE_END_CLOSED); s->Close(); return g;
}
static RECT boxOf(const Mark &k) { float x0 = min(k.p[0].x, k.p[1].x), x1 = max(k.p[0].x, k.p[1].x), y0 = min(k.p[0].y, k.p[1].y), y1 = max(k.p[0].y, k.p[1].y); return {(LONG)std::lround(x0), (LONG)std::lround(y0), (LONG)std::lround(x1), (LONG)std::lround(y1)}; }
RECT bounds(const Mark &k) {
  if (k.p.empty()) return {}; if (k.kind == Words) { auto l = layout(k); DWRITE_TEXT_METRICS m{}; if (l) l->GetMetrics(&m); float e = letters(k) * .2f + 4; return {(LONG)(k.p[0].x - e), (LONG)(k.p[0].y - e), (LONG)(k.p[0].x + max(4.f, m.widthIncludingTrailingWhitespace) + e + 2), (LONG)(k.p[0].y + m.height + e + 2)}; }
  if (k.kind == Number) { float r = disc(k) * 1.12f + 3; return {(LONG)(k.p[0].x - r), (LONG)(k.p[0].y - r), (LONG)(k.p[0].x + r + 1), (LONG)(k.p[0].y + r + 1)}; }
  float x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9; for (auto &q : k.p) { x0 = min(x0, q.x); x1 = max(x1, q.x); y0 = min(y0, q.y); y1 = max(y1, q.y); } float e = k.kind == Blur || k.kind == Grain ? 2 : k.kind == Arrow ? k.w * 2.6f + 6 : wide(k) / 2 + 3; return {(LONG)std::floor(x0 - e), (LONG)std::floor(y0 - e), (LONG)std::ceil(x1 + e), (LONG)std::ceil(y1 + e)};
}
bool hit(const Mark &k, float x, float y, float slack) {
  if (k.p.empty()) return false; RECT r = bounds(k); if (x < r.left - slack || x > r.right + slack || y < r.top - slack || y > r.bottom + slack) return false; BOOL in = FALSE; Pt q{x, y}; switch (k.kind) {
  case Arrow: arrow(k)->StrokeContainsPoint(q, slack * 2, nullptr, nullptr, &in); if (!in) arrow(k)->FillContainsPoint(q, nullptr, &in); return in;
  case Line: case Pen: case Marker: { auto g = way(k.p); g->StrokeContainsPoint(q, wide(k) + slack * 2, nullptr, nullptr, &in); return in; }
  case Frame: { float d = k.w / 2 + slack; RECT b = boxOf(k); return !(x > b.left + d && x < b.right - d && y > b.top + d && y < b.bottom - d); } default: return true; }
}
static Pic pieces(ID2D1DeviceContext *, const Doc &d, const RECT &b, float cell) { /* the means of small squares */
  int w = max(1, (int)std::ceil((b.right - b.left) / cell)), h = max(1, (int)std::ceil((b.bottom - b.top) / cell)); Pic p; auto pr = props(D2D1_BITMAP_OPTIONS_TARGET, D2D1_ALPHA_MODE_IGNORE); if (FAILED(gfx.make->CreateBitmap({(UINT)w, (UINT)h}, nullptr, 0, pr, &p.bmp))) return p; Ref<ID2D1DeviceContext> c; gfx.d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &c); c->SetTarget(p.bmp); c->BeginDraw(); c->Clear({0, 0, 0, 1}); c->SetTransform(D2D1::Matrix3x2F::Translation((float)-b.left, (float)-b.top) * D2D1::Matrix3x2F::Scale(1 / cell, 1 / cell));
  { /* where there is no screen, the edge of the nearest one goes on */ } for (auto &s : d.still->sheets) { D2D1_RECT_F t{(float)s.at.left, (float)s.at.top, (float)s.at.right, (float)s.at.bottom}; c->DrawBitmap(s.bmp, &t, 1, D2D1_INTERPOLATION_MODE_HIGH_QUALITY_CUBIC, nullptr, nullptr); } c->EndDraw(); c->SetTarget(nullptr); p.w = w; p.h = h; return p;
}
static void drawInk(ID2D1DeviceContext *c, Doc &d, Mark &k) {
  if (k.p.empty() || (k.kind != Words && k.kind != Number && k.kind != Pen && k.kind != Marker && k.p.size() < 2)) return; Ref<ID2D1SolidColorBrush> b; c->CreateSolidColorBrush({k.c.r, k.c.g, k.c.b, 1}, &b); switch (k.kind) {
  case Arrow: { auto g = arrow(k); c->FillGeometry(g, b); c->DrawGeometry(g, b, max(1.f, k.w * .34f), roundEnds()); break; }
  case Line: c->DrawLine(k.p[0], k.p[1], b, k.w, roundEnds()); break; case Pen: c->DrawGeometry(way(k.p), b, k.w, roundEnds()); break;
  /* on white paper a marker lets the black letters through, on a dark screen it lies thin over it */
  case Marker: { if (k.dark) b->SetOpacity(.36f); else { b->SetColor({mix(k.c.r, 1, .35f), mix(k.c.g, 1, .35f), mix(k.c.b, 1, .35f), 1}); c->SetPrimitiveBlend(D2D1_PRIMITIVE_BLEND_MIN); } c->DrawGeometry(way(k.p), b, k.w * 5, roundEnds()); c->SetPrimitiveBlend(D2D1_PRIMITIVE_BLEND_SOURCE_OVER); break; }
  case Frame: { RECT q = boxOf(k); float r = min(k.w * 1.6f, min(q.right - q.left, q.bottom - q.top) / 2.f), h = k.w / 2; c->DrawRoundedRectangle({{q.left + h, q.top + h, max(q.left + h + 1, q.right - h), max(q.top + h + 1, q.bottom - h)}, r, r}, b, k.w); break; }
  case Words: { auto l = layout(k); if (!l) break; Ref<ID2D1SolidColorBrush> e; auto n = against(k.c); c->CreateSolidColorBrush({n.r, n.g, n.b, .38f}, &e); float o = max(1.f, letters(k) / 26); for (int i = 0; i < 8; i++) c->DrawTextLayout({k.p[0].x + o * std::cos(i * .7854f), k.p[0].y + o * std::sin(i * .7854f)}, l, e); c->DrawTextLayout(k.p[0], l, b, D2D1_DRAW_TEXT_OPTIONS_ENABLE_COLOR_FONT); break; }
  case Number: { float r = disc(k); auto n = against(k.c); Ref<ID2D1SolidColorBrush> e; c->CreateSolidColorBrush({n.r, n.g, n.b, 1}, &e); c->FillEllipse({k.p[0], r, r}, b); e->SetOpacity(.9f); c->DrawEllipse({k.p[0], r, r}, e, max(1.f, r * .1f)); e->SetOpacity(1); if (auto l = layout(k)) { DWRITE_TEXT_METRICS m{}; l->GetMetrics(&m); c->DrawTextLayout({k.p[0].x - m.width / 2, k.p[0].y - m.height / 2}, l, e); } break; }
  case Grain: case Blur: { RECT q = boxOf(k); if (q.right - q.left < 2 || q.bottom - q.top < 2) break; float cell = k.kind == Grain ? std::round(max(k.w * 3.2f, 9 * d.s)) : std::round(max(k.w * 1.6f, 5 * d.s)); /* a little of what lies round it goes into the softening, so its edge is as even as its middle */ int e = k.kind == Blur ? (int)cell * 4 : 0; RECT from{q.left - e, q.top - e, q.right + e, q.bottom + e}; if (!k.cache || memcmp(&q, &k.cached, sizeof q)) { k.cache = pieces(c, d, from, cell); k.cached = q; } if (!k.cache) break; D2D1_RECT_F clip{(float)q.left, (float)q.top, (float)q.right, (float)q.bottom}; c->PushAxisAlignedClip(clip, D2D1_ANTIALIAS_MODE_ALIASED); D2D1_RECT_F to{(float)from.left, (float)from.top, from.left + k.cache.w * cell, from.top + k.cache.h * cell};
    if (k.kind == Grain) c->DrawBitmap(k.cache.bmp, &to, 1, D2D1_INTERPOLATION_MODE_NEAREST_NEIGHBOR, nullptr, nullptr);
    else { /* the small picture is softened and stretched: strong, even and cheap at any size */ Ref<ID2D1Effect> g; if (SUCCEEDED(c->CreateEffect(CLSID_D2D1GaussianBlur, &g))) { g->SetInput(0, k.cache.bmp); g->SetValue(D2D1_GAUSSIANBLUR_PROP_STANDARD_DEVIATION, 2.6f); g->SetValue(D2D1_GAUSSIANBLUR_PROP_BORDER_MODE, D2D1_BORDER_MODE_HARD); D2D1_MATRIX_3X2_F was; c->GetTransform(&was); c->SetTransform(D2D1::Matrix3x2F::Scale(cell, cell) * D2D1::Matrix3x2F::Translation(to.left, to.top) * was); c->DrawImage(g, D2D1_INTERPOLATION_MODE_LINEAR); c->SetTransform(was); } else c->DrawBitmap(k.cache.bmp, &to, 1, D2D1_INTERPOLATION_MODE_LINEAR, nullptr, nullptr); }
    c->PopAxisAlignedClip(); break; }
  default: break; }
}
/* first what hides, then what marks, then what is written: a marker over a hidden name never brings it back */
void paint(ID2D1DeviceContext *c, Doc &d, const RECT &r) {
  for (auto &s : d.still->sheets) { RECT q; if (!IntersectRect(&q, &s.at, &r)) continue; D2D1_RECT_F to{(float)q.left, (float)q.top, (float)q.right, (float)q.bottom}, from{to.left - s.at.left, to.top - s.at.top, to.right - s.at.left, to.bottom - s.at.top}; c->DrawBitmap(s.bmp, &to, 1, D2D1_INTERPOLATION_MODE_NEAREST_NEIGHBOR, &from, nullptr); }
  for (int turn = 0; turn < 3; turn++) for (auto &k : d.inks) { if ((k.kind == Blur || k.kind == Grain ? 0 : k.kind == Marker ? 1 : 2) != turn) continue; RECT q, b = bounds(k); if (IntersectRect(&q, &b, &r)) drawInk(c, d, k); }
}
static Pixels readBack(ID2D1Bitmap1 *t, int w, int h) { Pixels p; Ref<ID2D1Bitmap1> cpu; if (FAILED(gfx.make->CreateBitmap({(UINT)w, (UINT)h}, nullptr, 0, props(D2D1_BITMAP_OPTIONS(D2D1_BITMAP_OPTIONS_CPU_READ | D2D1_BITMAP_OPTIONS_CANNOT_DRAW), D2D1_ALPHA_MODE_IGNORE), &cpu)) || FAILED(cpu->CopyFromBitmap(nullptr, t, nullptr))) return p; D2D1_MAPPED_RECT m; if (FAILED(cpu->Map(D2D1_MAP_OPTIONS_READ, &m))) return p; p.w = w; p.h = h; p.px.resize((size_t)w * h * 4); for (int y = 0; y < h; y++) { auto q = (uint32_t *)&p.px[(size_t)y * w * 4]; auto f = (const uint32_t *)(m.bits + (size_t)y * m.pitch); for (int x = 0; x < w; x++) q[x] = f[x] | 0xFF000000u; } cpu->Unmap(); return p; }
Pixels cutOut(Doc &d, bool bare) {
  int w = d.cut.right - d.cut.left, h = d.cut.bottom - d.cut.top; Ref<ID2D1Bitmap1> t; if (w < 1 || h < 1 || !d.still || FAILED(gfx.make->CreateBitmap({(UINT)w, (UINT)h}, nullptr, 0, props(D2D1_BITMAP_OPTIONS_TARGET, D2D1_ALPHA_MODE_IGNORE), &t))) return {}; Ref<ID2D1DeviceContext> c; gfx.d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &c); c->SetTextAntialiasMode(D2D1_TEXT_ANTIALIAS_MODE_GRAYSCALE); c->SetTarget(t); c->BeginDraw(); c->Clear({0, 0, 0, 1}); c->SetTransform(D2D1::Matrix3x2F::Translation((float)-d.cut.left, (float)-d.cut.top)); if (bare) { auto was = std::move(d.inks); d.inks.clear(); paint(c, d, d.cut); d.inks = std::move(was); } else paint(c, d, d.cut); if (FAILED(c->EndDraw())) return {}; c->SetTarget(nullptr); auto p = readBack(t, w, h);
  if (p && !bare && d.round > 1) { /* the round corners of a window: what lies behind them is not a part of it */ float r = min(d.round, min(w, h) / 2.f); int n = (int)std::ceil(r); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float a = clamp(r + .5f - std::hypot(r - x - .5f, r - y - .5f)); if (a >= 1) continue; for (auto i : {(size_t)y * w + x, (size_t)y * w + w - 1 - x, (size_t)(h - 1 - y) * w + x, (size_t)(h - 1 - y) * w + w - 1 - x}) p.px[i * 4 + 3] = (uint8_t)std::lround(a * 255); } } return p;
}
/* the same picture with nothing round it, for a pinned one that lives on */
std::shared_ptr<Doc> tight(Doc &d) {
  auto o = std::make_shared<Doc>(); o->cut = d.cut; o->round = d.round; o->s = d.s; o->inks = d.inks; o->file = d.file; o->still = std::make_shared<Still>(); o->still->all = d.cut; auto s = blankSheet(d.cut, d.s); if (!s.bmp) return nullptr; Ref<ID2D1DeviceContext> c; gfx.d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &c); c->SetTarget(s.bmp); c->BeginDraw(); c->Clear({0, 0, 0, 1}); c->SetTransform(D2D1::Matrix3x2F::Translation((float)-d.cut.left, (float)-d.cut.top)); auto was = std::move(d.inks); d.inks.clear(); paint(c, d, d.cut); d.inks = std::move(was); c->EndDraw(); c->SetTarget(nullptr); o->still->sheets.push_back(s); return o;
}

/* ---- files ---- */
vector<uint8_t> png(const Pixels &p, float dpi, bool quick) {
  vector<uint8_t> o; if (!p) return o; Ref<IWICImagingFactory> f; Ref<IStream> s; Ref<IWICBitmapEncoder> e; Ref<IWICBitmapFrameEncode> fr; Ref<IPropertyBag2> bag; if (FAILED(CoCreateInstance(CLSID_WICImagingFactory, nullptr, CLSCTX_INPROC_SERVER, __uuidof(IWICImagingFactory), (void **)&f)) || FAILED(CreateStreamOnHGlobal(nullptr, TRUE, &s)) || FAILED(f->CreateEncoder(GUID_ContainerFormatPng, nullptr, &e)) || FAILED(e->Initialize(s, WICBitmapEncoderNoCache)) || FAILED(e->CreateNewFrame(&fr, &bag))) return o;
  if (quick && bag) { PROPBAG2 n{}; wchar_t name[] = L"FilterOption"; n.pstrName = name; VARIANT v; VariantInit(&v); v.vt = VT_UI1; v.bVal = WICPngFilterSub; bag->Write(1, &n, &v); } if (FAILED(fr->Initialize(bag))) return o;
  bool clear = false; for (size_t i : {(size_t)3, ((size_t)p.w - 1) * 4 + 3}) clear |= p.px[i] < 255; fr->SetSize(p.w, p.h); fr->SetResolution(dpi, dpi); GUID g = clear ? GUID_WICPixelFormat32bppBGRA : GUID_WICPixelFormat24bppBGR; fr->SetPixelFormat(&g); HRESULT h = S_OK;
  if (g == GUID_WICPixelFormat32bppBGRA) h = fr->WritePixels(p.h, p.w * 4, (UINT)p.px.size(), (BYTE *)p.px.data()); else { int st = (p.w * 3 + 3) & ~3, most = 64; vector<uint8_t> r((size_t)st * most); for (int y = 0; y < p.h && SUCCEEDED(h); y += most) { int n = min(most, p.h - y); for (int j = 0; j < n; j++) { auto a = &p.px[(size_t)(y + j) * p.w * 4]; auto b = &r[(size_t)j * st]; for (int x = 0; x < p.w; x++) { b[x * 3] = a[x * 4]; b[x * 3 + 1] = a[x * 4 + 1]; b[x * 3 + 2] = a[x * 4 + 2]; } } h = fr->WritePixels(n, st, st * n, r.data()); } }
  if (FAILED(h) || FAILED(fr->Commit()) || FAILED(e->Commit())) return o; HGLOBAL m = nullptr; STATSTG st{}; s->Stat(&st, STATFLAG_NONAME); if (FAILED(GetHGlobalFromStream(s, &m))) return o; if (auto q = (uint8_t *)GlobalLock(m)) { o.assign(q, q + (size_t)st.cbSize.QuadPart); GlobalUnlock(m); } return o;
}
/* lasting: in the folder of screenshots; else in the drawer for things that are only dragged somewhere */
wstring newFile(bool lasting) {
  wstring d; if (lasting && !testing()) { wchar_t *p = nullptr; if (SUCCEEDED(SHGetKnownFolderPath(FOLDERID_Screenshots, KF_FLAG_CREATE, nullptr, &p)) && p) d = p; CoTaskMemFree(p); if (d.empty()) { if (SUCCEEDED(SHGetKnownFolderPath(FOLDERID_Pictures, KF_FLAG_CREATE, nullptr, &p)) && p) d = p; CoTaskMemFree(p); } } if (d.empty()) { d = lasting ? home() + L"Screenshots" : grown(L"%TEMP%\\Onyx"); CreateDirectoryW(d.c_str(), nullptr); }
  SYSTEMTIME t; GetLocalTime(&t); wchar_t n[40]; swprintf(n, 40, L"%04d-%02d-%02d %02d%02d%02d", t.wYear, t.wMonth, t.wDay, t.wHour, t.wMinute, t.wSecond); wstring b = d + L"\\" + trf(L"Ekrano nuotrauka {0}", n), f = b + L".png"; for (int i = 2; exists(f) && i < 100; i++) f = b + L" (" + std::to_wstring(i) + L").png"; return f;
}
bool save(const wstring &path, const vector<uint8_t> &b) { HANDLE f = CreateFileW(path.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_NEW, FILE_ATTRIBUTE_NORMAL, nullptr); if (f == INVALID_HANDLE_VALUE) return false; DWORD n = 0; bool ok = WriteFile(f, b.data(), (DWORD)b.size(), &n, nullptr) && n == b.size(); CloseHandle(f); if (!ok) DeleteFileW(path.c_str()); return ok; }

/* ---- the clipboard ---- */
bool giveOut(const vector<std::pair<UINT, vector<uint8_t>>> &all) {
  if (dry(L"clipboard", std::to_wstring(all.size()) + L" kinds")) return true; /* a test never touches the clipboard of the person */
  HWND h = CreateWindowExW(0, L"STATIC", L"", 0, 0, 0, 0, 0, HWND_MESSAGE, nullptr, GetModuleHandleW(nullptr), nullptr); bool open = false; for (int i = 0; i < 40 && !(open = OpenClipboard(h)); i++) Sleep(15); /* another program reads it just now */ if (!open) { note("the clipboard is held by another program"); if (h) DestroyWindow(h); return false; }
  EmptyClipboard(); bool ok = true; for (auto &x : all) { HGLOBAL m = GlobalAlloc(GMEM_MOVEABLE, max<size_t>(1, x.second.size())); if (!m) { ok = false; continue; } if (auto p = GlobalLock(m)) { memcpy(p, x.second.data(), x.second.size()); GlobalUnlock(m); } if (!SetClipboardData(x.first, m)) { GlobalFree(m); ok = false; } } CloseClipboard(); if (h) DestroyWindow(h); return ok;
}
void copyPicture(const Pixels &p, const vector<uint8_t> &file) {
  if (!p) return; int st = (p.w * 3 + 3) & ~3; vector<uint8_t> d(40 + (size_t)st * p.h); BITMAPINFOHEADER b{40, p.w, p.h, 1, 24, BI_RGB, (DWORD)(st * p.h)}; memcpy(d.data(), &b, 40); /* where the corners are clear, white paper lies behind them */
  for (int y = 0; y < p.h; y++) { auto a = &p.px[(size_t)(p.h - 1 - y) * p.w * 4]; auto o = &d[40 + (size_t)y * st]; for (int x = 0; x < p.w; x++) { int k = a[x * 4 + 3]; for (int c = 0; c < 3; c++) o[x * 3 + c] = k == 255 ? a[x * 4 + c] : (uint8_t)((a[x * 4 + c] * k + 255 * (255 - k)) / 255); } }
  vector<std::pair<UINT, vector<uint8_t>>> v; if (!file.empty()) v.push_back({RegisterClipboardFormatW(L"PNG"), file}); v.push_back({CF_DIB, std::move(d)}); giveOut(v);
}
void copyText(const wstring &t) { vector<uint8_t> b((t.size() + 1) * 2); memcpy(b.data(), t.c_str(), b.size()); giveOut({{CF_UNICODETEXT, b}}); }

/* ---- the words in a picture, read by Windows itself on this computer; only where it has the reader for one of the person's languages ---- */
static const GUID iidReader = {0x5bffa85a, 0x3384, 0x3540, {0x99, 0x40, 0x69, 0x91, 0x20, 0xd4, 0x28, 0xa8}}, iidSoft = {0xdf0385db, 0x672f, 0x4a9d, {0x80, 0x6e, 0xc2, 0x44, 0x2f, 0x34, 0x3e, 0x86}}, iidBuffer = {0x71af914d, 0xc10f, 0x484b, {0xbc, 0x50, 0x14, 0xbc, 0x62, 0x3b, 0x3a, 0x27}}, iidBytes = {0x905a0fef, 0xbc53, 0x11df, {0x8c, 0x49, 0x00, 0x1e, 0x4f, 0xc6, 0x86, 0xda}};
static Ref<IUnknown> reader(UINT32 *most = nullptr) { RoInitialize(RO_INIT_MULTITHREADED); Ref<IUnknown> f, e; if (FAILED(factory(L"Windows.Media.Ocr.OcrEngine", iidReader, (void **)&f))) return e; if (most) call(f, 6, most); if (FAILED(call(f, 10, &e))) e.drop(); return e; }
bool canRead() { return (bool)reader(); }
vector<Word> readWords(const Pixels &p) {
  vector<Word> v; UINT32 most = 0; auto e = reader(&most); if (!e || !p || (most && ((UINT32)p.w > most || (UINT32)p.h > most))) return v; Ref<IUnknown> bf, sf, buf, soft, op, res, lines; if (FAILED(factory(L"Windows.Storage.Streams.Buffer", iidBuffer, (void **)&bf)) || FAILED(call(bf, 6, (UINT32)p.px.size(), &buf))) return v; call(buf, 8, (UINT32)p.px.size()); Ref<IUnknown> by; BYTE *to = nullptr; if (FAILED(buf->QueryInterface(iidBytes, (void **)&by)) || FAILED(call(by, 3, &to)) || !to) return v; memcpy(to, p.px.data(), p.px.size());
  if (FAILED(factory(L"Windows.Graphics.Imaging.SoftwareBitmap", iidSoft, (void **)&sf)) || FAILED(call(sf, 9, buf.p, 87 /* Bgra8 */, (INT32)p.w, (INT32)p.h, &soft)) || !soft) return v; if (FAILED(call(e, 6, soft.p, &op)) || !wait(op, (void **)&res, 15000) || !res || FAILED(call(res, 6, &lines)) || !lines) return v;
  UINT32 n = 0; call(lines, 7, &n); for (UINT32 i = 0; i < n; i++) { Ref<IUnknown> l, ws; if (FAILED(call(lines, 6, i, &l)) || !l || FAILED(call(l, 6, &ws)) || !ws) continue; UINT32 m = 0; call(ws, 7, &m); for (UINT32 j = 0; j < m; j++) { Ref<IUnknown> w; if (FAILED(call(ws, 6, j, &w)) || !w) continue; struct { float x, y, w, h; } r{}; call(w, 6, &r); Word q; q.t = ask(w, 7); q.line = (int)i; q.r = {(LONG)r.x, (LONG)r.y, (LONG)std::ceil(r.x + r.w), (LONG)std::ceil(r.y + r.h)}; if (!q.t.empty()) v.push_back(q); } } return v;
}
}
