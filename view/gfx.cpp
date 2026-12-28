#include "ox.h"
#include "obj/shader.h"
Gfx gfx;
Ref<IWICImagingFactory> wic() { static std::once_flag o; static Ref<IWICImagingFactory> f; std::call_once(o, [] { CoCreateInstance(CLSID_WICImagingFactory, nullptr, CLSCTX_INPROC_SERVER, __uuidof(IWICImagingFactory), (void **)&f); }); return f; }

/// The card itself; workers need no more than this.
bool Gfx::device() {
  D3D_FEATURE_LEVEL got; UINT flags = D3D11_CREATE_DEVICE_BGRA_SUPPORT | D3D11_CREATE_DEVICE_VIDEO_SUPPORT; if (FAILED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_HARDWARE, nullptr, flags, nullptr, 0, D3D11_SDK_VERSION, &d3d, &got, &ctx)) && FAILED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_WARP, nullptr, D3D11_CREATE_DEVICE_BGRA_SUPPORT, nullptr, 0, D3D11_SDK_VERSION, &d3d, &got, &ctx))) return false; if (auto m = ctx.as<ID3D10Multithread>()) m->SetMultithreadProtected(TRUE); return true;
}
bool Gfx::rest() {
  auto dx = d3d.as<IDXGIDevice1>(); Ref<IDXGIAdapter> ad; dx->GetAdapter(&ad); ad->GetParent(__uuidof(IDXGIFactory2), (void **)&dxgi);
  D2D1_FACTORY_OPTIONS o{}; if (FAILED(D2D1CreateFactory(D2D1_FACTORY_TYPE_MULTI_THREADED, __uuidof(ID2D1Factory1), &o, (void **)&d2f))) return false; Ref<IDXGIDevice> dd = dx.as<IDXGIDevice>(); if (FAILED(d2f->CreateDevice(dd, &d2d))) return false; d2d->SetMaximumTextureMemory(24 << 20); d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &make);
  DWriteCreateFactory(DWRITE_FACTORY_TYPE_SHARED, __uuidof(IDWriteFactory), (IUnknown **)&write);
  d3d->CreateVertexShader(sh_vs, sizeof sh_vs, nullptr, &vs); d3d->CreateVertexShader(sh_vs_glass, sizeof sh_vs_glass, nullptr, &vsGlass);
#define PS(n, v) d3d->CreatePixelShader(sh_##n, sizeof sh_##n, nullptr, &v);
  PS(ps_across, across) PS(ps_down, down) PS(ps_exact, exact) PS(ps_spin, spin) PS(ps_small, small_) PS(ps_blur, blur) PS(ps_copy, copy) PS(ps_glass, glass) PS(ps_tone, tone) PS(ps_room, room) PS(ps_back, back)
#undef PS
  auto cb = [&](UINT n, Ref<ID3D11Buffer> &b) { D3D11_BUFFER_DESC k{n, D3D11_USAGE_DEFAULT, D3D11_BIND_CONSTANT_BUFFER}; d3d->CreateBuffer(&k, nullptr, &b); }; cb(128, cbPhoto); cb(80, cbGlass); cb(16, cbBlur); cb(48, cbRoom);
  D3D11_SAMPLER_DESC sd{}; sd.Filter = D3D11_FILTER_MIN_MAG_LINEAR_MIP_POINT; sd.AddressU = sd.AddressV = sd.AddressW = D3D11_TEXTURE_ADDRESS_CLAMP; sd.MaxLOD = 1; d3d->CreateSamplerState(&sd, &lin);
  D3D11_BLEND_DESC bd{}; bd.RenderTarget[0].RenderTargetWriteMask = 15; d3d->CreateBlendState(&bd, &plain); auto &r = bd.RenderTarget[0]; r.BlendEnable = TRUE; r.SrcBlend = r.SrcBlendAlpha = D3D11_BLEND_ONE; r.DestBlend = r.DestBlendAlpha = D3D11_BLEND_INV_SRC_ALPHA; r.BlendOp = r.BlendOpAlpha = D3D11_BLEND_OP_ADD; d3d->CreateBlendState(&bd, &over);
  D3D11_RASTERIZER_DESC rd{D3D11_FILL_SOLID, D3D11_CULL_NONE}; rd.DepthClipEnable = TRUE; rd.ScissorEnable = TRUE; d3d->CreateRasterizerState(&rd, &raster); return vs && down && glass && write;
}
static D2D1_BITMAP_PROPERTIES1 props(D2D1_BITMAP_OPTIONS o) { return D2D1::BitmapProperties1(o, D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM, D2D1_ALPHA_MODE_PREMULTIPLIED), 96, 96); }
Pic Gfx::upload(const Pixels &p) { Pic r; if (!p) return r; make->CreateBitmap({(UINT)p.w, (UINT)p.h}, p.px.data(), p.w * 4, props(D2D1_BITMAP_OPTIONS_NONE), &r.bmp); r.w = p.w; r.h = p.h; return r; }

Pane::Hot *Pane::find() { for (int i = (int)hots.size() - 1; i >= 0; i--) if (hots[i].r.has(mx, my)) return &hots[i]; return nullptr; }
void Pane::beginDraw(ID3D11Texture2D *to) {
  if (!d) { gfx.d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &d); d->SetTextAntialiasMode(D2D1_TEXT_ANTIALIAS_MODE_GRAYSCALE); d->CreateSolidColorBrush({1, 1, 1, 1}, &brush); }
  Ref<IDXGISurface> sf; to->QueryInterface(__uuidof(IDXGISurface), (void **)&sf); auto p = props(D2D1_BITMAP_OPTIONS(D2D1_BITMAP_OPTIONS_TARGET | D2D1_BITMAP_OPTIONS_CANNOT_DRAW)); d->CreateBitmapFromDxgiSurface(sf, &p, &back);
  d->SetTarget(back); d->BeginDraw(); now = D2D1::Matrix3x2F::Scale(s, s); stack.clear(); alpha = 1; d->SetTransform(now); hots.clear();
}
HRESULT Pane::endDraw() { HRESULT hr = d->EndDraw(); d->SetTarget(nullptr); back.drop(); if (inside && !held) { auto o = find(); uint32_t i = o ? o->id : 0; if (i != over) { over = i; dirty = true; } } return hr; }

/* ---- values that move ---- */
Spring &Pane::spring(uint32_t i, float to, float first) { auto f = springs.find(i); if (f == springs.end()) f = springs.emplace(i, Spring(std::isnan(first) ? to : first)).first; f->second.to = to; return f->second; }
float Pane::glide(uint32_t i, float to, float stiff, float damp, float first) { auto &p = spring(i, to, first); if (still) p.set(to); if (p.step(dt, stiff, damp)) dirty = true; return p.v; }
float Pane::touch(uint32_t i, Box r, std::function<void()> click, std::function<void()> right, std::function<void(float)> wheel, std::function<void(float, float, bool)> drag, std::function<void(bool)> hold) {
  /* the place is where it is drawn, moved and scaled with everything around it */
  float k = 1 / s; Box q{(now._11 * r.x + now._31) * k, (now._22 * r.y + now._32) * k, r.w * now._11 * k, r.h * now._22 * k}; hots.push_back({i, q, click, right, wheel, drag, hold}); return clamp(glide(i ^ 0x5bd1e995, over == i ? 1.f : 0.f, 900, 1));
}

/* ---- drawing ---- */
static D2D1_RECT_F rect(Box r) { return {r.x, r.y, r.x + r.w, r.y + r.h}; }
void Pane::fill(Box r, float round, Color c) { if (c.a * alpha <= .002f || r.w <= 0) return; brush->SetColor({c.r, c.g, c.b, c.a * alpha}); if (round > 0) d->FillRoundedRectangle({rect(r), round, round}, brush); else d->FillRectangle(rect(r), brush); }
void Pane::line(Box r, float round, Color c, float w) { if (c.a * alpha <= .002f) return; brush->SetColor({c.r, c.g, c.b, c.a * alpha}); d->DrawRoundedRectangle({rect(r.in(w / 2)), max(0.f, round - w / 2), max(0.f, round - w / 2)}, brush, w); }
void Pane::ramp(Box r, float round, Color a, Color m, Color b) { D2D1_GRADIENT_STOP g[3] = {{0, {a.r, a.g, a.b, a.a * alpha}}, {.5f, {m.r, m.g, m.b, m.a * alpha}}, {1, {b.r, b.g, b.b, b.a * alpha}}}; Ref<ID2D1GradientStopCollection> c; Ref<ID2D1LinearGradientBrush> l; ((ID2D1RenderTarget *)d.p)->CreateGradientStopCollection(g, 3, D2D1_GAMMA_2_2, D2D1_EXTEND_MODE_CLAMP, &c); if (c) d->CreateLinearGradientBrush(D2D1::LinearGradientBrushProperties({r.x, 0}, {r.r(), 0}), c, &l); if (l) d->FillRoundedRectangle({rect(r), round, round}, l); }
void Pane::circle(float x, float y, float r, Color c) { brush->SetColor({c.r, c.g, c.b, c.a * alpha}); d->FillEllipse({{x, y}, r, r}, brush); }
void Pane::stroke(std::initializer_list<D2D1_POINT_2F> p, Color c, float w) { static Ref<ID2D1StrokeStyle> round; if (!round) gfx.d2f->CreateStrokeStyle(D2D1::StrokeStyleProperties(D2D1_CAP_STYLE_ROUND, D2D1_CAP_STYLE_ROUND, D2D1_CAP_STYLE_ROUND, D2D1_LINE_JOIN_ROUND), nullptr, 0, (ID2D1StrokeStyle **)&round.p); if (p.size() < 2) return; Ref<ID2D1PathGeometry> g; gfx.d2f->CreatePathGeometry((ID2D1PathGeometry **)&g.p); Ref<ID2D1GeometrySink> k; g->Open(&k); k->BeginFigure(*p.begin(), D2D1_FIGURE_BEGIN_HOLLOW); k->AddLines(p.begin() + 1, (UINT)p.size() - 1); k->EndFigure(D2D1_FIGURE_END_OPEN); k->Close(); brush->SetColor({c.r, c.g, c.b, c.a * alpha}); d->DrawGeometry(g, brush, w, round); }
void Pane::poly(const vector<D2D1_POINT_2F> &p, Color c) { if (p.size() < 2) return; Ref<ID2D1PathGeometry> g; gfx.d2f->CreatePathGeometry((ID2D1PathGeometry **)&g.p); Ref<ID2D1GeometrySink> k; g->Open(&k); k->BeginFigure(p[0], D2D1_FIGURE_BEGIN_FILLED); k->AddLines(p.data() + 1, (UINT)p.size() - 1); k->EndFigure(D2D1_FIGURE_END_CLOSED); k->Close(); brush->SetColor({c.r, c.g, c.b, c.a * alpha}); d->FillGeometry(g, brush); }
void Pane::pic(const Pic &p, Box r, float round, float a, bool cover) {
  if (!p || a * alpha <= .002f || r.w <= 0) return; float k = cover ? max(r.w / p.w, r.h / p.h) : min(r.w / p.w, r.h / p.h), w = p.w * k, h = p.h * k; Box q{r.x + (r.w - w) / 2, r.y + (r.h - h) / 2, w, h};
  if (round <= 0) { if (cover) d->PushAxisAlignedClip(rect(r), D2D1_ANTIALIAS_MODE_PER_PRIMITIVE); auto to = rect(q); d->DrawBitmap(p.bmp, &to, a * alpha, D2D1_INTERPOLATION_MODE_HIGH_QUALITY_CUBIC, nullptr, nullptr); if (cover) d->PopAxisAlignedClip(); return; }
  Ref<ID2D1BitmapBrush1> b; D2D1_BITMAP_BRUSH_PROPERTIES1 bp{D2D1_EXTEND_MODE_CLAMP, D2D1_EXTEND_MODE_CLAMP, k * s < .5f ? D2D1_INTERPOLATION_MODE_HIGH_QUALITY_CUBIC : D2D1_INTERPOLATION_MODE_CUBIC}; D2D1_BRUSH_PROPERTIES pp{a * alpha, D2D1::Matrix3x2F(k, 0, 0, k, q.x, q.y)}; d->CreateBitmapBrush(p.bmp, &bp, &pp, &b); d->FillRoundedRectangle({rect(r), round, round}, b);
}
void Pane::push(D2D1_MATRIX_3X2_F m) { stack.push_back(now); now = m * now; d->SetTransform(now); }
void Pane::pop() { now = stack.back(); stack.pop_back(); d->SetTransform(now); }
void Pane::clip(Box r) { d->PushAxisAlignedClip(rect(r), D2D1_ANTIALIAS_MODE_PER_PRIMITIVE); } void Pane::unclip() { d->PopAxisAlignedClip(); }

struct Words { Ref<IDWriteTextLayout> l; float w, h, base; double used; };
/* Windows 10 has neither the new signs nor the new letters */
static const wchar_t *face(Font f) {
  static const wchar_t *k[3] = {}; int i = f == Font::Text ? 0 : f == Font::Title ? 1 : 2; auto &o = k[i]; if (o) return o; static const wchar_t *want[3] = {L"Segoe UI Variable Text", L"Segoe UI Variable Display", L"Segoe Fluent Icons"}, *else_[3] = {L"Segoe UI", L"Segoe UI", L"Segoe MDL2 Assets"}; Ref<IDWriteFontCollection> c; UINT32 n; BOOL has = TRUE; if (SUCCEEDED(gfx.write->GetSystemFontCollection(&c, FALSE))) c->FindFamilyName(want[i], &n, &has); return o = has ? want[i] : else_[i];
}
static Words &wordsOf(const wstring &s, float size, int weight, float width, Font f) {
  static std::unordered_map<wstring, Words> kept; wchar_t head[48]; swprintf(head, 48, L"%d|%.1f|%d|%.0f|", (int)f, size, weight, width); wstring key = head + s; auto i = kept.find(key); if (i != kept.end()) { i->second.used = seconds(); return i->second; }
  if (kept.size() > 260) { double cut = seconds() - 4; for (auto j = kept.begin(); j != kept.end();) j = j->second.used < cut ? kept.erase(j) : std::next(j); }
  static std::map<std::tuple<int, float, int>, Ref<IDWriteTextFormat>> formats; auto &fm = formats[{(int)f, size, weight}];
  if (!fm) { gfx.write->CreateTextFormat(face(f), nullptr, (DWRITE_FONT_WEIGHT)weight, DWRITE_FONT_STYLE_NORMAL, DWRITE_FONT_STRETCH_NORMAL, size, say::locale().c_str(), &fm); fm->SetWordWrapping(DWRITE_WORD_WRAPPING_NO_WRAP); Ref<IDWriteInlineObject> dots; gfx.write->CreateEllipsisTrimmingSign(fm, &dots); DWRITE_TRIMMING t{DWRITE_TRIMMING_GRANULARITY_CHARACTER, 0, 0}; fm->SetTrimming(&t, dots); }
  Words w{}; gfx.write->CreateTextLayout(s.c_str(), (UINT32)s.size(), fm, width > 0 ? width : 4000, 200, &w.l); DWRITE_TEXT_METRICS m{}; w.l->GetMetrics(&m); DWRITE_LINE_METRICS lm{}; UINT32 n = 0; w.l->GetLineMetrics(&lm, 1, &n); w.w = m.widthIncludingTrailingWhitespace; w.h = m.height; w.base = lm.baseline; w.used = seconds(); return kept[key] = w;
}
float Pane::measure(const wstring &t, float size, int weight, Font f) { return t.empty() ? 0 : wordsOf(t, size, weight, 0, f).w; }
/// y is the middle of the line.
float Pane::text(const wstring &t, float x, float y, float size, Color c, int weight, float width, Align a, Font f) {
  if (t.empty()) return 0; auto &w = wordsOf(t, size, weight, width, f); float tw = width > 0 ? min(w.w, width) : w.w; if (a == Center) x -= tw / 2; else if (a == Right) x -= tw; if (c.a * alpha <= .002f) return tw; brush->SetColor({c.r, c.g, c.b, c.a * alpha});
  float ty = y - w.h / 2; if (now._11 == s && now._22 == s) { ty = std::round((ty + w.base) * s + now._32) / s - w.base - now._32 / s; } d->DrawTextLayout({x, ty}, w.l, brush, D2D1_DRAW_TEXT_OPTIONS_CLIP); return tw;
}
void Pane::icon(wchar_t g, float cx, float cy, float size, Color c) { if (g == 0xE782) { /* four panes */ float h_ = size * .44f; for (int i = 0; i < 4; i++) fill({cx - h_ - .8f + (i & 1) * (h_ + 1.6f), cy - h_ - .8f + (i >> 1) * (h_ + 1.6f), h_, h_}, 1.4f, c); return; } text(wstring(1, g), cx, cy, size, c, Normal, 0, Center, Font::Icon); }
