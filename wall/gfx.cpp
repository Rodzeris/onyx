#include "../lang/say.h"
#include "ox.h"
#include "../lang/weak.h"
#include "obj/glass.h"
Gfx gfx; vector<Pane *> panes;

bool Gfx::card() { Ref<ID3D11Device> d; return SUCCEEDED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_HARDWARE, nullptr, D3D11_CREATE_DEVICE_BGRA_SUPPORT, nullptr, 0, D3D11_SDK_VERSION, &d, nullptr, nullptr)); }
/* The gallery is wanted at once. The driver wakes up on a thread of its own while the window and the list are made; the factories and the letters of the three faces on another; and since the first large picture sent to the screen costs the driver most, an empty one goes ahead. */
static struct Ahead { std::thread card, rest; bool ok = false; Ref<ID2D1Factory1> d2f; Ref<IDWriteFactory> write; ~Ahead() { for (auto t : {&card, &rest}) if (t->joinable()) t->detach(); } } ahead;
static void wakeRest() {
  D2D1_FACTORY_OPTIONS o{}; D2D1CreateFactory(D2D1_FACTORY_TYPE_MULTI_THREADED, __uuidof(ID2D1Factory1), &o, (void **)&ahead.d2f); if (FAILED(DWriteCreateFactory(DWRITE_FACTORY_TYPE_SHARED, __uuidof(IDWriteFactory), (IUnknown **)&ahead.write))) return;
  for (auto n : {L"Segoe UI Variable Text", L"Segoe UI Variable Display", L"Segoe Fluent Icons"}) { Ref<IDWriteTextFormat> f; Ref<IDWriteTextLayout> l; if (FAILED(ahead.write->CreateTextFormat(n, nullptr, DWRITE_FONT_WEIGHT_SEMI_BOLD, DWRITE_FONT_STYLE_NORMAL, DWRITE_FONT_STRETCH_NORMAL, 13, L"lt", &f))) continue; ahead.write->CreateTextLayout(L"Aa\u0161 1", 5, f, 400, 100, &l); DWRITE_TEXT_METRICS m; if (l) l->GetMetrics(&m); }
}
static void wakeScreen() { std::thread([d = gfx.d3d, x = gfx.dxgi] { DXGI_SWAP_CHAIN_DESC1 c{}; c.Width = 2560; c.Height = 1792; c.Format = DXGI_FORMAT_B8G8R8A8_UNORM; c.SampleDesc.Count = 1; c.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT; c.BufferCount = 2; c.Scaling = DXGI_SCALING_STRETCH; c.SwapEffect = DXGI_SWAP_EFFECT_FLIP_SEQUENTIAL; c.AlphaMode = DXGI_ALPHA_MODE_PREMULTIPLIED; Ref<IDXGISwapChain1> r; if (SUCCEEDED(x->CreateSwapChainForComposition(d.as<IDXGIDevice>(), &c, nullptr, &r))) r->Present(0, 0); }).detach(); }
void Gfx::shaders() { d3d->CreateVertexShader(sh_glass_vs, sizeof sh_glass_vs, nullptr, &vs); d3d->CreatePixelShader(sh_glass_ps, sizeof sh_glass_ps, nullptr, &ps); d3d->CreatePixelShader(sh_small_ps, sizeof sh_small_ps, nullptr, &small_); d3d->CreatePixelShader(sh_blur_ps, sizeof sh_blur_ps, nullptr, &blur); }
static bool wakeCard(Gfx &g) {
  D3D_FEATURE_LEVEL got; UINT flags = D3D11_CREATE_DEVICE_BGRA_SUPPORT | D3D11_CREATE_DEVICE_VIDEO_SUPPORT; if (auto e = _wgetenv(L"ONYX_SOFT")) g.soft = e[0] == L'1';
  if (g.soft || FAILED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_HARDWARE, nullptr, flags, nullptr, 0, D3D11_SDK_VERSION, &g.d3d, &got, &g.ctx))) { g.soft = true; UINT less = flags & ~D3D11_CREATE_DEVICE_VIDEO_SUPPORT; if (FAILED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_WARP, nullptr, less, nullptr, 0, D3D11_SDK_VERSION, &g.d3d, &got, &g.ctx))) return false; }
  if (g.soft) note("the processor draws"); { D3D11_FEATURE_DATA_D3D11_OPTIONS2 o{}; if (SUCCEEDED(g.d3d->CheckFeatureSupport(D3D11_FEATURE_D3D11_OPTIONS2, &o, sizeof o))) weak::shares() = o.UnifiedMemoryArchitecture; }
  if (auto m = g.ctx.as<ID3D10Multithread>()) m->SetMultithreadProtected(TRUE); auto dx = g.d3d.as<IDXGIDevice1>(); dx->SetMaximumFrameLatency(1); Ref<IDXGIAdapter> ad; dx->GetAdapter(&ad); ad->GetParent(__uuidof(IDXGIFactory2), (void **)&g.dxgi); return true;
}
bool Gfx::start() {
  bool quick = wcsstr(GetCommandLineW(), L"--pick"); if (quick) { ahead.rest = std::thread(wakeRest); ahead.card = std::thread([this] { ahead.ok = wakeCard(*this); if (ahead.ok) { shaders(); if (!soft) wakeScreen(); } }); } else if (!wakeCard(*this)) return false;
  CoCreateInstance(CLSID_WICImagingFactory, nullptr, CLSCTX_INPROC_SERVER, __uuidof(IWICImagingFactory), (void **)&wic); return true;
}
/* only when there are controls to draw */
bool Gfx::rest() {
  if (ahead.card.joinable()) { ahead.card.join(); if (!ahead.ok) return false; } if (ahead.rest.joinable()) ahead.rest.join(); Hold g(gate); auto dx = d3d.as<IDXGIDevice1>(); d2f = ahead.d2f; write = ahead.write; ahead.d2f.drop(); ahead.write.drop(); D2D1_FACTORY_OPTIONS o{}; if (!d2f && FAILED(D2D1CreateFactory(D2D1_FACTORY_TYPE_MULTI_THREADED, __uuidof(ID2D1Factory1), &o, (void **)&d2f))) return false; Ref<IDXGIDevice> dd = dx.as<IDXGIDevice>(); if (FAILED(d2f->CreateDevice(dd, &d2d))) return false; d2d->SetMaximumTextureMemory(24 << 20); d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &make);
  if (!write) DWriteCreateFactory(DWRITE_FACTORY_TYPE_SHARED, __uuidof(IDWriteFactory), (IUnknown **)&write); if (FAILED(DCompositionCreateDevice(dd, __uuidof(IDCompositionDevice), (void **)&comp))) return false;
  if (!ps) shaders(); D3D11_BUFFER_DESC b{(7 + 4 + 5) * 16, D3D11_USAGE_DEFAULT, D3D11_BIND_CONSTANT_BUFFER}; d3d->CreateBuffer(&b, nullptr, &cb); D3D11_SAMPLER_DESC sd{}; sd.Filter = D3D11_FILTER_MIN_MAG_LINEAR_MIP_POINT; sd.AddressU = sd.AddressV = sd.AddressW = D3D11_TEXTURE_ADDRESS_CLAMP; sd.MaxLOD = 1; d3d->CreateSamplerState(&sd, &lin);
  D3D11_BLEND_DESC bd{}; bd.RenderTarget[0].RenderTargetWriteMask = 15; d3d->CreateBlendState(&bd, &blend); D3D11_RASTERIZER_DESC rd{D3D11_FILL_SOLID, D3D11_CULL_NONE}; rd.DepthClipEnable = TRUE; d3d->CreateRasterizerState(&rd, &raster); return vs && ps;
}
static D2D1_BITMAP_PROPERTIES1 props(D2D1_BITMAP_OPTIONS o) { return D2D1::BitmapProperties1(o, D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM, D2D1_ALPHA_MODE_PREMULTIPLIED), 96, 96); }
Pic Gfx::upload(const Pixels &p) { Pic r; if (!p) return r; make->CreateBitmap({(UINT)p.w, (UINT)p.h}, p.px.data(), p.w * 4, props(D2D1_BITMAP_OPTIONS_NONE), &r.bmp); r.w = p.w; r.h = p.h; return r; }
Pic Gfx::blank(int w, int h) { Pic r; make->CreateBitmap({(UINT)w, (UINT)h}, nullptr, 0, props(D2D1_BITMAP_OPTIONS_NONE), &r.bmp); r.w = w; r.h = h; return r; }
void Gfx::put(Pic &p, const uint8_t *px, int stride) { if (p) p.bmp->CopyFromMemory(nullptr, px, stride); }

/* ---- window ---- */
static LRESULT CALLBACK proc(HWND h, UINT m, WPARAM w, LPARAM l) {
  auto p = (Pane *)GetWindowLongPtrW(h, GWLP_USERDATA); if (!p) return DefWindowProcW(h, m, w, l); bool done = false; auto r = p->message(m, w, l, done); if (done) return r;
  auto find = [&]() -> Pane::Hot * { for (int i = (int)p->hots.size() - 1; i >= 0; i--) if (p->hots[i].r.has(p->mx, p->my)) return &p->hots[i]; return nullptr; };
  auto at = [&] { int dx = h == p->input ? p->ix : 0, dy = h == p->input ? p->iy : 0; p->mx = (GET_X_LPARAM(l) + dx) / p->s; p->my = (GET_Y_LPARAM(l) + dy) / p->s; };
  switch (m) {
  case WM_MOUSEMOVE: { at(); bool new_ = !p->inside; uint32_t was = p->over; if (!p->inside) { p->inside = true; TRACKMOUSEEVENT t{sizeof t, TME_LEAVE, h, 0}; TrackMouseEvent(&t); } auto o = find(); p->over = o ? o->id : 0; if (p->held) for (auto &q : p->hots) if (q.id == p->held && q.drag) { auto f = q.drag; f(p->mx, p->my, false); break; } p->moved(); if (new_ || p->over != was || p->held || p->follows()) p->poke(); return 0; }
  case WM_MOUSELEAVE: p->inside = false; p->mx = p->my = -1e4; p->over = 0; p->left(); p->poke(); return 0;
  case WM_LBUTTONDOWN: case WM_LBUTTONDBLCLK: { at(); SetCapture(h); auto o = find(); if (m == WM_LBUTTONDBLCLK && o && o->twice) { auto f = o->twice; p->held = 0; ReleaseCapture(); f(); p->poke(); return 0; } p->held = o ? o->id : 0; p->over = p->held; if (o && o->drag) { auto f = o->drag; f(p->mx, p->my, false); } p->poke(); return 0; }
  case WM_LBUTTONUP: { at(); auto was = p->held; p->held = 0; ReleaseCapture(); auto o = find(); for (auto &q : p->hots) if (q.id == was && q.drag) { auto f = q.drag; f(p->mx, p->my, true); break; } if (o && o->id == was && o->click) { auto f = o->click; f(); } p->poke(); return 0; }
  case WM_RBUTTONUP: { at(); auto o = find(); if (o && o->right) { auto f = o->right; f(); } p->poke(); return 0; }
  case WM_MBUTTONUP: { at(); auto o = find(); if (o && o->middle) { auto f = o->middle; f(); } return 0; }
  case WM_MOUSEWHEEL: { if (h == p->hwnd) { POINT q{GET_X_LPARAM(l), GET_Y_LPARAM(l)}; ScreenToClient(h, &q); p->mx = q.x / p->s; p->my = q.y / p->s; } for (int i = (int)p->hots.size() - 1; i >= 0; i--) if (p->hots[i].wheel && p->hots[i].r.has(p->mx, p->my)) { auto f = p->hots[i].wheel; f(GET_WHEEL_DELTA_WPARAM(w) / 120.f); break; } p->poke(); return 0; }
  case WM_ERASEBKGND: return 1;
  case WM_PAINT: ValidateRect(h, nullptr); p->poke(); return 0;
  case WM_SETCURSOR: if (LOWORD(l) == HTCLIENT) { SetCursor(LoadCursorW(nullptr, p->cursor())); return 1; } break;
  }
  return DefWindowProcW(h, m, w, l);
}
Pane::~Pane() { panes.erase(std::remove(panes.begin(), panes.end(), this), panes.end()); for (HWND h : {input, hwnd}) if (h) { SetWindowLongPtrW(h, GWLP_USERDATA, 0); DestroyWindow(h); } }
bool Pane::create(DWORD style, DWORD ex, const wchar_t *title) {
  static bool once = false; if (!once) { once = true; WNDCLASSEXW c{sizeof c}; c.lpfnWndProc = proc; c.hInstance = GetModuleHandleW(nullptr); c.lpszClassName = L"Onyx.Pane"; c.style = CS_DBLCLKS; RegisterClassExW(&c); }
  hwnd = CreateWindowExW(ex | WS_EX_NOREDIRECTIONBITMAP, L"Onyx.Pane", title, style, 0, 0, 10, 10, nullptr, nullptr, GetModuleHandleW(nullptr), nullptr); if (!hwnd) return false; SetWindowLongPtrW(hwnd, GWLP_USERDATA, (LONG_PTR)this); panes.push_back(this); return true;
}
void Pane::place(int x, int y, int w, int h, float scale) {
  s = scale; if (hwnd) SetWindowPos(hwnd, top ? HWND_TOPMOST : nullptr, x, y, w, h, SWP_NOACTIVATE | SWP_NOOWNERZORDER | SWP_NOSENDCHANGING | (top ? 0 : SWP_NOZORDER)); size(w, h, true);
}
static HANDLE turnOf(Ref<IDXGISwapChain1> &q) { auto t = q.as<IDXGISwapChain2>(); t->SetMaximumFrameLatency(1); return t->GetFrameLatencyWaitableObject(); }
static Ref<IDXGISwapChain1> chainFor(int w, int h, bool solid) { DXGI_SWAP_CHAIN_DESC1 c{}; c.Width = w; c.Height = h; c.Format = DXGI_FORMAT_B8G8R8A8_UNORM; c.SampleDesc.Count = 1; c.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT | DXGI_USAGE_SHADER_INPUT; c.BufferCount = 2; c.Scaling = DXGI_SCALING_STRETCH; c.SwapEffect = DXGI_SWAP_EFFECT_FLIP_SEQUENTIAL; c.AlphaMode = solid ? DXGI_ALPHA_MODE_IGNORE : DXGI_ALPHA_MODE_PREMULTIPLIED; c.Flags = DXGI_SWAP_CHAIN_FLAG_FRAME_LATENCY_WAITABLE_OBJECT; auto dx = gfx.d3d.as<IDXGIDevice>(); Ref<IDXGISwapChain1> r; if (FAILED(gfx.dxgi->CreateSwapChainForComposition(dx, &c, nullptr, &r))) note("no swap chain"); return r; }
void Pane::size(int w, int h, bool trim) {
  Hold one(gate); if (!d) { gfx.d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &d); d->SetTextAntialiasMode(D2D1_TEXT_ANTIALIAS_MODE_GRAYSCALE); d->CreateSolidColorBrush({1, 1, 1, 1}, &brush); }
  if (w != pw || h != ph) seen[0] = -1; pw = w; ph = h; dirty = true;
  if (offscreen) { if (tex && cw == w && ch == h) return; cw = w; ch = h; tex.drop(); D3D11_TEXTURE2D_DESC td{(UINT)w, (UINT)h, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_RENDER_TARGET}; gfx.d3d->CreateTexture2D(&td, nullptr, &tex); return; }
  auto up = [](int v) { return (v + 255) & ~255; }; int uw = max(roomW, up(w)), uh = max(roomH, up(h)); if (chain && w <= cw && h <= ch && !(trim && (cw != uw || ch != uh))) return; int nw = trim ? uw : max(cw, uw), nh = trim ? uh : max(ch, uh); d->SetTarget(nullptr); back.drop(); seen[0] = -1;
  if (!chain) {
    chain = chainFor(nw, nh, false); under = chainFor(nw, nh, false); if (!chain || !under) { chain.drop(); under.drop(); return; } turnHigh = turnOf(chain); turnLow = turnOf(under);
    gfx.comp->CreateTargetForHwnd(hwnd, TRUE, &target); gfx.comp->CreateVisual(&visual); gfx.comp->CreateVisual(&low); gfx.comp->CreateVisual(&high); low->SetContent(under); high->SetContent(chain); visual->AddVisual(low, FALSE, nullptr); visual->AddVisual(high, TRUE, low); target->SetRoot(visual); gfx.comp->Commit();
  } else { gfx.ctx->ClearState(); gfx.ctx->Flush(); under->ResizeBuffers(0, nw, nh, DXGI_FORMAT_UNKNOWN, DXGI_SWAP_CHAIN_FLAG_FRAME_LATENCY_WAITABLE_OBJECT); chain->ResizeBuffers(0, nw, nh, DXGI_FORMAT_UNKNOWN, DXGI_SWAP_CHAIN_FLAG_FRAME_LATENCY_WAITABLE_OBJECT); } cw = nw; ch = nh;
}
/* ---- surfaces of their own ---- */
bool Pane::plane(Plane &q, int w, int h, bool solid) {
  if (w < 1 || h < 1) return false; Hold one(gate); q.solid = solid; if (offscreen) { if (std::find(planes.begin(), planes.end(), &q) == planes.end()) planes.push_back(&q); if (q.tex && q.w == w && q.h == h) return true; q.tex.drop(); q.w = w; q.h = h; D3D11_TEXTURE2D_DESC td{(UINT)w, (UINT)h, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_RENDER_TARGET | D3D11_BIND_SHADER_RESOURCE}; return SUCCEEDED(gfx.d3d->CreateTexture2D(&td, nullptr, &q.tex)); }
  if (q.chain) { if (q.w == w && q.h == h) return true; gfx.ctx->ClearState(); gfx.ctx->Flush(); if (FAILED(q.chain->ResizeBuffers(0, w, h, DXGI_FORMAT_UNKNOWN, DXGI_SWAP_CHAIN_FLAG_FRAME_LATENCY_WAITABLE_OBJECT))) return false; q.w = w; q.h = h; q.filled = false; return true; }
  if (!visual) return false; q.chain = chainFor(w, h, solid); if (!q.chain) return false; q.turn = turnOf(q.chain); q.w = w; q.h = h; gfx.comp->CreateVisual(&q.frame); gfx.comp->CreateVisual(&q.face); gfx.comp->CreateRectangleClip(&q.cut); q.face->SetContent(q.chain); q.face->SetBitmapInterpolationMode(DCOMPOSITION_BITMAP_INTERPOLATION_MODE_LINEAR); q.frame->SetBorderMode(DCOMPOSITION_BORDER_MODE_SOFT); q.frame->AddVisual(q.face, FALSE, nullptr); planes.push_back(&q); return true;
}
bool Pane::free(Plane &q) { if (offscreen) return true; if (!q.can) q.can = !q.turn || WaitForSingleObject(q.turn, 0) == WAIT_OBJECT_0; return q.can; }
Ref<ID3D11Texture2D> Pane::face(Plane &q) { if (offscreen) return q.tex; Ref<ID3D11Texture2D> t; if (q.chain) q.chain->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&t); return t; }
void Pane::send(Plane &q) { q.filled = true; if (offscreen || !q.chain) return; HRESULT hr = q.chain->Present(0, 0); q.can = false; if (hr == DXGI_ERROR_DEVICE_REMOVED || hr == DXGI_ERROR_DEVICE_RESET) { note("the gallery lost the card: %08lx", gfx.d3d->GetDeviceRemovedReason()); PostQuitMessage(7); } }
/* px: where the whole sheet lies in the window, seen: what of it may be seen */
void Pane::lay(Plane &q, bool on, Box px, Box see, float round, float low_) {
  if (low_ < 0) low_ = round;
  auto same = [](Box a, Box b) { return a.x == b.x && a.y == b.y && a.w == b.w && a.h == b.h; }; if (on == q.on && (!on || (same(px, q.at) && same(see, q.seen) && round == q.round && low_ == q.low))) return; if (offscreen) { q.on = on; q.at = px; q.seen = see; q.round = round; q.low = low_; return; } if (!q.frame) return;
  if (on) { q.face->SetTransform(D2D1::Matrix3x2F(px.w / q.w, 0, 0, px.h / q.h, px.x, px.y)); q.cut->SetLeft(see.x); q.cut->SetTop(see.y); q.cut->SetRight(see.r()); q.cut->SetBottom(see.b()); q.cut->SetTopLeftRadiusX(round); q.cut->SetTopLeftRadiusY(round); q.cut->SetTopRightRadiusX(round); q.cut->SetTopRightRadiusY(round); q.cut->SetBottomLeftRadiusX(low_); q.cut->SetBottomLeftRadiusY(low_); q.cut->SetBottomRightRadiusX(low_); q.cut->SetBottomRightRadiusY(low_); q.frame->SetClip(q.cut); }
  if (on != q.on) { if (!on) visual->RemoveVisual(q.frame); else { /* above the glass, over the planes that came before */ IDCompositionVisual *after = low; for (auto o : planes) { if (o == &q) break; if (o->on) after = o->frame; } visual->AddVisual(q.frame, TRUE, after); } } q.on = on; q.at = px; q.seen = see; q.round = round; q.low = low_; moved_ = true;
}
/* It comes and goes in the compositor itself: nothing is drawn anew for it, so it stays even while the computer is busy. */
float Pane::there() const { double T = cameOn ? .2 : .13, u = std::clamp((seconds() - cameAt) / T, 0., 1.); float e = (float)(1 - (1 - u) * (1 - u) * (1 - u)); return cameFrom + ((cameOn ? 1.f : 0.f) - cameFrom) * e; }
void Pane::appear(bool on) {
  if (!visual || offscreen) return; float a = there(), b = on ? 1.f : 0.f; cameFrom = a; cameOn = on; cameAt = seconds(); double T = on ? .2 : .13; settled = false;
  auto way = [&](float p, float q) { Ref<IDCompositionAnimation> w; gfx.comp->CreateAnimation(&w); float d_ = q - p; w->AddCubic(0, p, (float)(3 * d_ / T), (float)(-3 * d_ / (T * T)), (float)(d_ / (T * T * T))); w->End(T, q); return w; };
  Ref<IDCompositionEffectGroup> g; Ref<IDCompositionScaleTransform> k; Ref<IDCompositionTranslateTransform> m; Ref<IDCompositionTransform> all; gfx.comp->CreateEffectGroup(&g); gfx.comp->CreateScaleTransform(&k); gfx.comp->CreateTranslateTransform(&m); if (!g || !k || !m) return; auto o = way(a, b), z = way(.965f + .035f * a, .965f + .035f * b), y = way((1 - a) * 10 * s, (1 - b) * 10 * s);
  g->SetOpacity(o); k->SetCenterX(pw / 2.f); k->SetCenterY(ph / 2.f); k->SetScaleX(z); k->SetScaleY(z); m->SetOffsetX(0.f); m->SetOffsetY(y); IDCompositionTransform *two[2] = {k, m}; gfx.comp->CreateTransformGroup(two, 2, &all); visual->SetEffect(g); if (all) visual->SetTransform(all); gfx.comp->Commit();
}
/* the plate of glass is on the screen at once; what stands on it is drawn right after and comes up while the plate still does */
void Pane::first() {
  Hold one(gate); dirty = true; if (offscreen || !under) return; dt = 1 / 60.f; layout(); Ref<ID3D11Texture2D> u; if (FAILED(under->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&u))) return; drawGlass(u); under->Present(0, 0); canLow = lowNew = false; Ref<IDCompositionEffectGroup> g; gfx.comp->CreateEffectGroup(&g); if (g) { g->SetOpacity(0.f); high->SetEffect(g); highNew = true; }
}
/* once it stands, nothing lies between it and the screen any more */
void Pane::arrived() { if (settled || !cameOn || seconds() - cameAt < .26 || !visual) return; settled = true; visual->SetEffect(nullptr); if (!highNew) high->SetEffect(nullptr); visual->SetTransform(D2D1::Matrix3x2F::Identity()); gfx.comp->Commit(); }
void Pane::commit() { if (moved_ && !offscreen) gfx.comp->Commit(); moved_ = false; }
void Pane::show(bool on) { if (on == shown) return; shown = on; if (hwnd) { if (on) { first(); appear(true); } ShowWindow(hwnd, on ? SW_SHOWNOACTIVATE : SW_HIDE); if (!on) { over = held = 0; inside = false; mx = my = -1e4; } } }
void Pane::frame(double t0) { Hold one(gate);
  /* the card is still busy with the last one: come again a little later, never wait for it */
  if (!offscreen && chain) { if (!canHigh) canHigh = !turnHigh || WaitForSingleObject(turnHigh, 0) == WAIT_OBJECT_0; if (!canHigh) { dirty = true; return; } }
  if (compose(t0)) send();
}
bool Pane::compose(double t0) {
  /* a slow computer drops pictures, never time; only after a rest does it begin with a small step */ dt = last == 0 ? 1 / 60.f : t0 - last <= .1 ? (float)(t0 - last) : busy ? min(.2f, (float)(t0 - last)) : 1 / 60.f; last = t0; t = (float)t0; if (still) dt = 5; dirty = false; wakeAt = 0; if (!d) return false;
  glassAt = 0; layout(); glassLast = t0; Ref<ID3D11Texture2D> to = tex; if (!to && (!chain || FAILED(chain->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&to)))) return false;
  if (offscreen) drawGlass(to); else { Ref<ID3D11Texture2D> u; if (FAILED(under->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&u))) return false; if (!canLow) canLow = !turnLow || WaitForSingleObject(turnLow, 0) == WAIT_OBJECT_0; if (!canLow) dirty = true; else if (drawGlass(u, false)) lowNew = true; }
  { auto sf = to.as<IDXGISurface>(); auto p = props(D2D1_BITMAP_OPTIONS(D2D1_BITMAP_OPTIONS_TARGET | D2D1_BITMAP_OPTIONS_CANNOT_DRAW)); if (FAILED(d->CreateBitmapFromDxgiSurface(sf, &p, &back))) return false; }
  d->SetTarget(back); d->BeginDraw(); if (!offscreen) d->Clear({0, 0, 0, 0}); now = D2D1::Matrix3x2F::Scale(s, s); stack.clear(); alpha = 1; d->SetTransform(now); hots.clear();
  if (offscreen) for (auto q : planes) if (q->on && q->tex) { d->SetTransform(D2D1::Matrix3x2F::Identity()); Ref<ID2D1Bitmap1> b; auto sf = q->tex.as<IDXGISurface>(); D2D1_BITMAP_PROPERTIES1 p = D2D1::BitmapProperties1(D2D1_BITMAP_OPTIONS_NONE, D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM, q->solid ? D2D1_ALPHA_MODE_IGNORE : D2D1_ALPHA_MODE_PREMULTIPLIED), 96, 96); if (SUCCEEDED(d->CreateBitmapFromDxgiSurface(sf, &p, &b))) { Ref<ID2D1BitmapBrush1> br; D2D1_BITMAP_BRUSH_PROPERTIES1 bp{D2D1_EXTEND_MODE_CLAMP, D2D1_EXTEND_MODE_CLAMP, D2D1_INTERPOLATION_MODE_LINEAR}; D2D1_BRUSH_PROPERTIES pp{1, D2D1::Matrix3x2F(q->at.w / q->w, 0, 0, q->at.h / q->h, q->at.x, q->at.y)}; d->CreateBitmapBrush(b, &bp, &pp, &br); auto &e = q->seen; d->FillRoundedRectangle({{e.x, e.y, e.r(), e.b()}, q->round, q->round}, br); } d->SetTransform(now); }
  draw(); D2D1_TAG g1 = 0, g2 = 0; HRESULT hr = d->EndDraw(&g1, &g2); d->SetTarget(nullptr); if (FAILED(hr) && hr != D2DERR_RECREATE_TARGET) { static int told = 0; if (told++ < 20) note("a picture of the window was cut short: %08lx at %d", hr, (int)g1); dirty = true; }
  if (inside && !held) { uint32_t o = 0; for (int i = (int)hots.size() - 1; i >= 0; i--) if (hots[i].r.has(mx, my)) { o = hots[i].id; break; } if (o != over) { over = o; dirty = true; } }
  busy = dirty; if (hr == D2DERR_RECREATE_TARGET && !offscreen) { note("the gallery lost the card: %08lx", gfx.d3d->GetDeviceRemovedReason()); PostQuitMessage(7); return false; } return !offscreen;
}
void Pane::send() { if (lowNew) { under->Present(0, 0); canLow = false; lowNew = false; } HRESULT hr = chain->Present(0, 0); canHigh = false; if (highNew) { highNew = false; Ref<IDCompositionEffectGroup> g; Ref<IDCompositionAnimation> w; gfx.comp->CreateEffectGroup(&g); gfx.comp->CreateAnimation(&w); if (g && w) { const double T = .12; w->AddCubic(0, 0, (float)(1 / T), 0, 0); w->End(T, 1); g->SetOpacity(w); high->SetEffect(g); cameAt = max(cameAt, seconds() - .12); } else high->SetEffect(nullptr); moved_ = true; } commit(); if (hr == DXGI_ERROR_DEVICE_REMOVED || hr == DXGI_ERROR_DEVICE_RESET) { note("the gallery lost the card: %08lx", gfx.d3d->GetDeviceRemovedReason()); PostQuitMessage(7); } back.drop(); }
/* called while the edge is under way: everything is drawn first, then the screen is waited for, then the new picture and the new edge arrive together */
void Pane::settle(int w, int h) {
  Hold one(gate); size(w, h); if (offscreen || !chain) return; if (!canHigh) canHigh = !turnHigh || WaitForSingleObject(turnHigh, 40) == WAIT_OBJECT_0; if (!canLow) canLow = !turnLow || WaitForSingleObject(turnLow, 20) == WAIT_OBJECT_0; if (!compose(seconds())) return;
  Ref<ID3D11Query> q; D3D11_QUERY_DESC e{D3D11_QUERY_EVENT, 0}; if (SUCCEEDED(gfx.d3d->CreateQuery(&e, &q))) { gfx.ctx->End(q); gfx.ctx->Flush(); BOOL ok = FALSE; for (double by = seconds() + .04; gfx.ctx->GetData(q, &ok, sizeof ok, 0) == S_FALSE && seconds() < by;) Sleep(0); } DwmFlush(); send();
}
void Pane::shimmer(double t0) { Hold one(gate);
  glassAt = 0; float gone = (float)clamp((float)(t0 - glassLast), 0, .1f); glassLast = t0; tick(gone); if (!under) return; Ref<ID3D11Texture2D> u; if (FAILED(under->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&u))) return; drawGlass(u); u.drop(); auto &b = glass.box; float m = (34 + 34 * glass.cut) * s; RECT r{(LONG)max(0.f, b.x * s - m), (LONG)max(0.f, b.y * s - m), (LONG)min((float)pw, b.r() * s + m), (LONG)min((float)ph, b.b() * s + m)}; DXGI_PRESENT_PARAMETERS p{1, &r}; if (r.right <= r.left || r.bottom <= r.top || FAILED(under->Present1(0, 0, &p))) under->Present(0, 0);
}
Pixels Pane::shot() { Pixels p; if (!back) return p; Ref<ID2D1Bitmap1> cpu; gfx.make->CreateBitmap({(UINT)pw, (UINT)ph}, nullptr, 0, props(D2D1_BITMAP_OPTIONS(D2D1_BITMAP_OPTIONS_CPU_READ | D2D1_BITMAP_OPTIONS_CANNOT_DRAW)), &cpu); cpu->CopyFromBitmap(nullptr, back, nullptr); D2D1_MAPPED_RECT m; if (FAILED(cpu->Map(D2D1_MAP_OPTIONS_READ, &m))) return p; p.w = pw; p.h = ph; p.px.resize(pw * ph * 4); for (int y = 0; y < ph; y++) memcpy(&p.px[y * pw * 4], m.bits + y * m.pitch, pw * 4); cpu->Unmap(); return p; }

struct GlassPlace { int w, h; float s, t, mx, my; };
static bool glassInto(ID3D11Texture2D *t, const Glass &g, const Backdrop &b, GlassPlace p, float *seen) {
  Ref<ID3D11RenderTargetView> v; gfx.d3d->CreateRenderTargetView(t, nullptr, &v); auto c = (ID3D11DeviceContext *)gfx.ctx; float none[4] = {}; if (!v) return false; if (!b || g.alpha <= .002f || g.box.w <= 0) { c->ClearRenderTargetView(v, none); if (seen) seen[0] = -1; return true; } float s = p.s;
  float k[64] = {(float)p.w, (float)p.h, s, p.t, g.box.x * s, g.box.y * s, g.box.w * s, g.box.h * s, g.round * s, g.dark, g.alpha, g.cut, g.tone.r, g.tone.g, g.tone.b, g.tone.a, g.x0 * s, g.x1 * s, g.energy, g.on, 0, 0, 0, Ink::ground.b, b.x, b.y, b.w, b.h}; memcpy(k + 28, g.bands, 64); float m[20] = {g.tone2.r, g.tone2.g, g.tone2.b, Ink::ground.r, g.tone3.r, g.tone3.g, g.tone3.b, Ink::ground.g, g.bass, g.phase, g.ox * s, g.oy * s}; memcpy(m + 12, g.age, 16); memcpy(m + 16, g.force, 16); memcpy(k + 44, m, 80); /* the same as last time: it stays as it is */ if (seen) { float w = k[3]; k[3] = 0; bool same = !memcmp(k, seen, sizeof k); memcpy(seen, k, sizeof k); k[3] = w; if (same) return false; } c->ClearRenderTargetView(v, none);
  c->UpdateSubresource(gfx.cb, 0, nullptr, k, 0, 0); D3D11_VIEWPORT vp{0, 0, (float)p.w, (float)p.h, 0, 1}; c->RSSetViewports(1, &vp); c->RSSetState(gfx.raster); c->OMSetRenderTargets(1, &v.p, nullptr); c->OMSetBlendState(gfx.blend, nullptr, ~0u); c->OMSetDepthStencilState(nullptr, 0); c->IASetInputLayout(nullptr); c->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLESTRIP);
  c->VSSetShader(gfx.vs, nullptr, 0); c->PSSetShader(gfx.ps, nullptr, 0); c->GSSetShader(nullptr, nullptr, 0); c->VSSetConstantBuffers(0, 1, &gfx.cb.p); c->PSSetConstantBuffers(0, 1, &gfx.cb.p); ID3D11ShaderResourceView *sr[2] = {b.soft, b.bent}; c->PSSetShaderResources(0, 2, sr); c->PSSetSamplers(0, 1, &gfx.lin.p); c->Draw(4, 0);
  ID3D11RenderTargetView *no = nullptr; c->OMSetRenderTargets(1, &no, nullptr); ID3D11ShaderResourceView *ns[2] = {}; c->PSSetShaderResources(0, 2, ns); return true;
}
bool Pane::drawGlass(ID3D11Texture2D *t, bool always) { return glassInto(t, glass, behind, {pw, ph, s, this->t, mx, my}, always ? nullptr : seen); }
void Pane::plate(Plane &q, const Glass &g, const Backdrop &b) { Hold one(gate); auto t = face(q); if (t) glassInto(t, g, b, {q.w, q.h, s, 0, mx - q.at.x / s, my - q.at.y / s}, nullptr); }

/* ---- values that move ---- */
Spring &Pane::spring(uint32_t i, float to, float first) { auto f = springs.find(i); if (f == springs.end()) f = springs.emplace(i, Spring(std::isnan(first) ? to : first)).first; f->second.to = to; return f->second; }
float Pane::glide(uint32_t i, float to, float stiff, float damp, float first) { auto &p = spring(i, to, first); if (still) p.set(to); if (p.step(dt, stiff, damp)) dirty = true; return p.v; }
float Pane::touch(uint32_t i, Box r, std::function<void()> click, std::function<void()> right, std::function<void(float)> wheel, std::function<void(float, float, bool)> drag, std::function<void()> middle) {
  /* the place is where it is drawn, moved and scaled with everything around it */
  float k = 1 / s; Box q{(now._11 * r.x + now._31) * k, (now._22 * r.y + now._32) * k, r.w * now._11 * k, r.h * now._22 * k}; hots.push_back({i, q, click, right, wheel, drag, middle}); return clamp(glide(i ^ 0x5bd1e995, over == i ? 1.f : 0.f, 900, 1));
}

/* ---- drawing ---- */
static D2D1_RECT_F rect(Box r) { return {r.x, r.y, r.x + r.w, r.y + r.h}; }
void Pane::fill(Box r, float round, Color c) { if (c.a * alpha <= .002f || r.w <= 0) return; brush->SetColor({c.r, c.g, c.b, c.a * alpha}); if (round > 0) d->FillRoundedRectangle({rect(r), round, round}, brush); else d->FillRectangle(rect(r), brush); }
void Pane::line(Box r, float round, Color c, float w) { if (c.a * alpha <= .002f) return; brush->SetColor({c.r, c.g, c.b, c.a * alpha}); d->DrawRoundedRectangle({rect(r.in(w / 2)), max(0.f, round - w / 2), max(0.f, round - w / 2)}, brush, w); }
void Pane::circle(float x, float y, float r, Color c) { brush->SetColor({c.r, c.g, c.b, c.a * alpha}); d->FillEllipse({{x, y}, r, r}, brush); }
void Pane::poly(std::initializer_list<D2D1_POINT_2F> p, Color c) { poly(vector<D2D1_POINT_2F>(p), c); }
void Pane::poly(const vector<D2D1_POINT_2F> &p, Color c) { if (p.size() < 2) return; Ref<ID2D1PathGeometry> g; gfx.d2f->CreatePathGeometry((ID2D1PathGeometry **)&g.p); Ref<ID2D1GeometrySink> k; g->Open(&k); k->BeginFigure(p[0], D2D1_FIGURE_BEGIN_FILLED); k->AddLines(p.data() + 1, (UINT)p.size() - 1); k->EndFigure(D2D1_FIGURE_END_CLOSED); k->Close(); brush->SetColor({c.r, c.g, c.b, c.a * alpha}); d->FillGeometry(g, brush); }
void Pane::fade(Box r, Color a, Color b, bool down) { D2D1_GRADIENT_STOP q[2] = {{0, {a.r, a.g, a.b, a.a * alpha}}, {1, {b.r, b.g, b.b, b.a * alpha}}}; Ref<ID2D1GradientStopCollection> c; ((ID2D1RenderTarget *)d.p)->CreateGradientStopCollection(q, 2, D2D1_GAMMA_2_2, D2D1_EXTEND_MODE_CLAMP, &c); Ref<ID2D1LinearGradientBrush> g; d->CreateLinearGradientBrush({{r.x, r.y}, {down ? r.x : r.r(), down ? r.b() : r.y}}, c, &g); d->FillRectangle(rect(r), g); }
void Pane::ring(float cx, float cy, float r, float from, float part, float w, Color c) {
  part = clamp(part); if (part <= .001f) return; brush->SetColor({c.r, c.g, c.b, c.a * alpha}); static Ref<ID2D1StrokeStyle> round; if (!round) gfx.d2f->CreateStrokeStyle(D2D1::StrokeStyleProperties(D2D1_CAP_STYLE_ROUND, D2D1_CAP_STYLE_ROUND), nullptr, 0, (ID2D1StrokeStyle **)&round.p); if (part >= .999f) { d->DrawEllipse({{cx, cy}, r, r}, brush, w); return; }
  float a = (from - .25f) * 6.2831853f, b = a + part * 6.2831853f; Ref<ID2D1PathGeometry> g; gfx.d2f->CreatePathGeometry((ID2D1PathGeometry **)&g.p); Ref<ID2D1GeometrySink> k; g->Open(&k); k->BeginFigure({cx + r * std::cos(a), cy + r * std::sin(a)}, D2D1_FIGURE_BEGIN_HOLLOW); D2D1_ARC_SEGMENT seg{{cx + r * std::cos(b), cy + r * std::sin(b)}, {r, r}, 0, D2D1_SWEEP_DIRECTION_CLOCKWISE, part > .5f ? D2D1_ARC_SIZE_LARGE : D2D1_ARC_SIZE_SMALL}; k->AddArc(seg); k->EndFigure(D2D1_FIGURE_END_OPEN); k->Close(); d->DrawGeometry(g, brush, w, round);
}
void Pane::pic(const Pic &p, Box r, float round, float a, bool cover) {
  if (!p || a * alpha <= .002f || r.w <= 0) return; float k = cover ? max(r.w / p.w, r.h / p.h) : min(r.w / p.w, r.h / p.h), w = p.w * k, h = p.h * k; Box q{r.x + (r.w - w) / 2, r.y + (r.h - h) / 2, w, h};
  if (round <= 0) { if (cover) d->PushAxisAlignedClip(rect(r), D2D1_ANTIALIAS_MODE_PER_PRIMITIVE); auto to = rect(q); d->DrawBitmap(p.bmp, &to, a * alpha, D2D1_INTERPOLATION_MODE_HIGH_QUALITY_CUBIC, nullptr, nullptr); if (cover) d->PopAxisAlignedClip(); return; }
  Ref<ID2D1BitmapBrush1> b; D2D1_BITMAP_BRUSH_PROPERTIES1 bp{D2D1_EXTEND_MODE_CLAMP, D2D1_EXTEND_MODE_CLAMP, k * s < .5f ? D2D1_INTERPOLATION_MODE_HIGH_QUALITY_CUBIC : D2D1_INTERPOLATION_MODE_CUBIC}; D2D1_BRUSH_PROPERTIES pp{a * alpha, D2D1::Matrix3x2F(k, 0, 0, k, q.x, q.y)}; d->CreateBitmapBrush(p.bmp, &bp, &pp, &b); d->FillRoundedRectangle({rect(r), round, round}, b);
}
void Pane::part(const Pic &p, Box to, Box from, float a) { if (!p || to.w <= 0) return; auto t = rect(to), f = rect(from); d->DrawBitmap(p.bmp, &t, a * alpha, D2D1_INTERPOLATION_MODE_LINEAR, &f, nullptr); }
void Pane::push(D2D1_MATRIX_3X2_F m) { stack.push_back(now); now = m * now; d->SetTransform(now); }
void Pane::pop() { now = stack.back(); stack.pop_back(); d->SetTransform(now); }
void Pane::clip(Box r) { d->PushAxisAlignedClip(rect(r), D2D1_ANTIALIAS_MODE_PER_PRIMITIVE); } void Pane::unclip() { d->PopAxisAlignedClip(); }

struct Words { Ref<IDWriteTextLayout> l; float w, h, base; double used; };
static Words &wordsOf(const wstring &s, float size, int weight, float width, Font f) {
  static std::unordered_map<wstring, Words> kept; wchar_t head[48]; swprintf(head, 48, L"%d|%.1f|%d|%.0f|", (int)f, size, weight, width); wstring key = head + s; auto i = kept.find(key); if (i != kept.end()) { i->second.used = seconds(); return i->second; }
  if (kept.size() > 260) { double cut = seconds() - 4; for (auto j = kept.begin(); j != kept.end();) j = j->second.used < cut ? kept.erase(j) : std::next(j); }
  static std::map<std::tuple<int, float, int>, Ref<IDWriteTextFormat>> formats; auto &fm = formats[{(int)f, size, weight}];
  if (!fm) { gfx.write->CreateTextFormat(f == Font::Icon ? L"Segoe Fluent Icons" : f == Font::Title ? L"Segoe UI Variable Display" : L"Segoe UI Variable Text", nullptr, (DWRITE_FONT_WEIGHT)weight, DWRITE_FONT_STYLE_NORMAL, DWRITE_FONT_STRETCH_NORMAL, size, say::locale().c_str(), &fm); fm->SetWordWrapping(DWRITE_WORD_WRAPPING_NO_WRAP); Ref<IDWriteInlineObject> dots; gfx.write->CreateEllipsisTrimmingSign(fm, &dots); DWRITE_TRIMMING t{DWRITE_TRIMMING_GRANULARITY_CHARACTER, 0, 0}; fm->SetTrimming(&t, dots); }
  Words w{}; gfx.write->CreateTextLayout(s.c_str(), (UINT32)s.size(), fm, width > 0 ? width : 4000, 200, &w.l); DWRITE_TEXT_METRICS m{}; w.l->GetMetrics(&m); DWRITE_LINE_METRICS lm{}; UINT32 n = 0; w.l->GetLineMetrics(&lm, 1, &n); w.w = m.widthIncludingTrailingWhitespace; w.h = m.height; w.base = lm.baseline; w.used = seconds(); return kept[key] = w;
}
float Pane::measure(const wstring &t, float size, int weight, Font f) { return t.empty() ? 0 : wordsOf(t, size, weight, 0, f).w; }
/// y is the middle of the line.
float Pane::text(const wstring &t, float x, float y, float size, Color c, int weight, float width, Align a, Font f) {
  if (t.empty()) return 0; auto &w = wordsOf(t, size, weight, width, f); float tw = width > 0 ? min(w.w, width) : w.w; if (a == Center) x -= tw / 2; else if (a == Right) x -= tw; if (c.a * alpha <= .002f) return tw; brush->SetColor({c.r, c.g, c.b, c.a * alpha});
  float ty = y - w.h / 2; if (now._11 == s && now._22 == s) { ty = std::round((ty + w.base) * s + now._32) / s - w.base - now._32 / s; } d->DrawTextLayout({x, ty}, w.l, brush, D2D1_DRAW_TEXT_OPTIONS_CLIP); return tw;
}
void Pane::icon(wchar_t g, float cx, float cy, float size, Color c) { if (g == 0xE782) { /* four panes */ float h_ = size * .44f; for (int i = 0; i < 4; i++) fill({cx - h_ - .8f + (i & 1) * (h_ + 1.6f), cy - h_ - .8f + (i >> 1) * (h_ + 1.6f), h_, h_}, 1.4f, c); return; } text(wstring(1, g), cx, cy, size, c, Normal, 0, Center, Font::Icon); }
