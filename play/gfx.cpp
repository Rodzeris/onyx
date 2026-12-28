#include "ox.h"
#include "obj/shader.h"
Gfx gfx;

bool Gfx::start() {
  D3D_FEATURE_LEVEL got; UINT flags = D3D11_CREATE_DEVICE_BGRA_SUPPORT | D3D11_CREATE_DEVICE_VIDEO_SUPPORT; bool weak = getenv("ONYX_WARP");
  if ((weak || (FAILED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_HARDWARE, nullptr, flags, nullptr, 0, D3D11_SDK_VERSION, &d3d, &got, &ctx)) && FAILED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_HARDWARE, nullptr, D3D11_CREATE_DEVICE_BGRA_SUPPORT, nullptr, 0, D3D11_SDK_VERSION, &d3d, &got, &ctx)))) && FAILED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_WARP, nullptr, D3D11_CREATE_DEVICE_BGRA_SUPPORT, nullptr, 0, D3D11_SDK_VERSION, &d3d, &got, &ctx))) return false; if (auto mt = ctx.as<ID3D11Multithread>()) mt->SetMultithreadProtected(TRUE);
  auto dx = d3d.as<IDXGIDevice1>(); Ref<IDXGIAdapter> ad; dx->GetAdapter(&ad); ad->GetParent(__uuidof(IDXGIFactory2), (void **)&dxgi);
  D2D1_FACTORY_OPTIONS o{}; if (FAILED(D2D1CreateFactory(D2D1_FACTORY_TYPE_MULTI_THREADED, __uuidof(ID2D1Factory1), &o, (void **)&d2f))) return false; gate = d2f.as<ID2D1Multithread>(); Ref<IDXGIDevice> dd = dx.as<IDXGIDevice>(); if (FAILED(d2f->CreateDevice(dd, &d2d))) return false; d2d->SetMaximumTextureMemory(48 << 20); d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &make);
  DWriteCreateFactory(DWRITE_FACTORY_TYPE_SHARED, __uuidof(IDWriteFactory), (IUnknown **)&write); if (FAILED(DCompositionCreateDevice(dd, __uuidof(IDCompositionDevice), (void **)&comp))) return false;
  CoCreateInstance(CLSID_WICImagingFactory, nullptr, CLSCTX_INPROC_SERVER, __uuidof(IWICImagingFactory), (void **)&wic);
  d3d->CreateVertexShader(glass_vs, sizeof glass_vs, nullptr, &vs); d3d->CreatePixelShader(glass_ps, sizeof glass_ps, nullptr, &ps); d3d->CreateVertexShader(glass_quad, sizeof glass_quad, nullptr, &quad); d3d->CreatePixelShader(glass_soften, sizeof glass_soften, nullptr, &soften); d3d->CreatePixelShader(glass_tone_map, sizeof glass_tone_map, nullptr, &tone); d3d->CreatePixelShader(glass_plain, sizeof glass_plain, nullptr, &plain); d3d->CreatePixelShader(glass_lamp, sizeof glass_lamp, nullptr, &lamp); D3D11_BUFFER_DESC b{(7 + 4 + 5) * 16, D3D11_USAGE_DEFAULT, D3D11_BIND_CONSTANT_BUFFER}; d3d->CreateBuffer(&b, nullptr, &cb); D3D11_SAMPLER_DESC sd{}; sd.Filter = D3D11_FILTER_MIN_MAG_LINEAR_MIP_POINT; sd.AddressU = sd.AddressV = sd.AddressW = D3D11_TEXTURE_ADDRESS_CLAMP; sd.MaxLOD = 1; d3d->CreateSamplerState(&sd, &lin);
  D3D11_BLEND_DESC bd{}; bd.RenderTarget[0].RenderTargetWriteMask = 15; d3d->CreateBlendState(&bd, &blend); D3D11_RASTERIZER_DESC rd{D3D11_FILL_SOLID, D3D11_CULL_NONE}; rd.DepthClipEnable = TRUE; d3d->CreateRasterizerState(&rd, &raster); return vs && ps;
}
/* One picture made out of others. The gate must be held. */
void Gfx::draw(ID3D11PixelShader *sh, ID3D11Texture2D *to, ID3D11ShaderResourceView **from, int n, const float *k, int kn, const D3D11_VIEWPORT *vp) {
  Ref<ID3D11RenderTargetView> v; if (FAILED(d3d->CreateRenderTargetView(to, nullptr, &v))) return; auto c = (ID3D11DeviceContext *)ctx; float q[64] = {}; memcpy(q, k, kn * 4); c->UpdateSubresource(cb, 0, nullptr, q, 0, 0); D3D11_TEXTURE2D_DESC td; to->GetDesc(&td); D3D11_VIEWPORT all{0, 0, (float)td.Width, (float)td.Height, 0, 1}; if (!vp) vp = &all; else { float z[4] = {0, 0, 0, 1}; c->ClearRenderTargetView(v, z); }
  c->RSSetViewports(1, vp); c->RSSetState(raster); c->OMSetRenderTargets(1, &v.p, nullptr); c->OMSetBlendState(blend, nullptr, ~0u); c->OMSetDepthStencilState(nullptr, 0); c->IASetInputLayout(nullptr); c->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLESTRIP);
  c->VSSetShader(sh == ps.p ? vs : quad, nullptr, 0); c->PSSetShader(sh, nullptr, 0); c->GSSetShader(nullptr, nullptr, 0); c->VSSetConstantBuffers(0, 1, &cb.p); c->PSSetConstantBuffers(0, 1, &cb.p); c->PSSetShaderResources(0, n, from); c->PSSetSamplers(0, 1, &lin.p); c->Draw(4, 0);
  ID3D11RenderTargetView *no = nullptr; c->OMSetRenderTargets(1, &no, nullptr); ID3D11ShaderResourceView *ns[2] = {}; c->PSSetShaderResources(0, 2, ns);
}
/* ---- what lies behind the island ---- */
void Backdrop::size(int W, int H) { if (live && w == W && h == H) return; no++; one = false; live = true; w = W; h = H; for (int i = 0; i < 3; i++) { v[i].drop(); D3D11_TEXTURE2D_DESC d{(UINT)w, (UINT)h, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_SHADER_RESOURCE | D3D11_BIND_RENDER_TARGET}; gfx.d3d->CreateTexture2D(&d, nullptr, &t[i]); if (t[i]) gfx.d3d->CreateShaderResourceView(t[i], nullptr, &v[i]); } }
void Backdrop::flat(Color c) { live = one = false; no++; w = h = 2; auto b = [](float q) { return (uint32_t)(clamp(q) * 255 + .5f); }; uint32_t p[4]; for (auto &q : p) q = 0xFF000000 | b(c.r) << 16 | b(c.g) << 8 | b(c.b); D3D11_TEXTURE2D_DESC d{2, 2, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_IMMUTABLE, D3D11_BIND_SHADER_RESOURCE}; D3D11_SUBRESOURCE_DATA s{p, 8, 0}; Ref<ID3D11Texture2D> x; gfx.d3d->CreateTexture2D(&d, &s, &x); Ref<ID3D11ShaderResourceView> r; if (x) gfx.d3d->CreateShaderResourceView(x, nullptr, &r); for (int i = 0; i < 3; i++) { t[i] = x; v[i] = r; } }
/* 0 is the picture, 1 becomes the soft one, 2 is used on the way */
void Backdrop::soften() { one = false; no++; float k1[4] = {1.f / w, 0, 0, 0}, k2[4] = {0, 1.f / h, 0, 0}; for (int i = 0; i < 2; i++) { gfx.draw(gfx.soften, t[2], &v[i ? 1 : 0].p, 1, k1, 4); gfx.draw(gfx.soften, t[1], &v[2].p, 1, k2, 4); } }

static D2D1_BITMAP_PROPERTIES1 props(D2D1_BITMAP_OPTIONS o) { return D2D1::BitmapProperties1(o, D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM, D2D1_ALPHA_MODE_PREMULTIPLIED), 96, 96); }
Pic Gfx::upload(const Pixels &p) { Pic r; if (!p) return r; make->CreateBitmap({(UINT)p.w, (UINT)p.h}, p.px.data(), p.w * 4, props(D2D1_BITMAP_OPTIONS_NONE), &r.bmp); r.w = p.w; r.h = p.h; return r; }
Pic Gfx::blank(int w, int h) { Pic r; make->CreateBitmap({(UINT)w, (UINT)h}, nullptr, 0, props(D2D1_BITMAP_OPTIONS_NONE), &r.bmp); r.w = w; r.h = h; return r; }
void Gfx::put(Pic &p, const uint8_t *px, int stride) { if (p) p.bmp->CopyFromMemory(nullptr, px, stride); }

/* ---- the light behind everything ---- */
static const int FloorW = 640, FloorH = 400;
/* The cover, softened until nothing but its colours is left. */
Ref<ID3D11ShaderResourceView> lampOf(const Pixels &p, const Color *tones) {
  const int N = 48; vector<float> a(N * N * 3), b(N * N * 3); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float s[3] = {}; if (p) { int x0 = x * p.w / N, x1 = max(x0 + 1, (x + 1) * p.w / N), y0 = y * p.h / N, y1 = max(y0 + 1, (y + 1) * p.h / N), n = 0; for (int Y = y0; Y < y1 && Y < p.h; Y += max(1, (y1 - y0) / 6)) for (int X = x0; X < x1 && X < p.w; X += max(1, (x1 - x0) / 6)) { auto q = &p.px[((size_t)Y * p.w + X) * 4]; s[0] += q[2]; s[1] += q[1]; s[2] += q[0]; n++; } for (float &v : s) v /= 255.f * max(1, n); } else { float u = x / (N - 1.f), v = y / (N - 1.f); Color c = mix(mix(tones[0], tones[1], u), tones[2], v * .7f); s[0] = c.r * .5f; s[1] = c.g * .5f; s[2] = c.b * .5f; } memcpy(&a[(y * N + x) * 3], s, 12); }
  auto run = [&](vector<float> &from, vector<float> &to, int dx, int dy) { const int R = 6; for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) for (int c = 0; c < 3; c++) { float s = 0; for (int k = -R; k <= R; k++) { int X = std::clamp(x + k * dx, 0, N - 1), Y = std::clamp(y + k * dy, 0, N - 1); s += from[(Y * N + X) * 3 + c]; } to[(y * N + x) * 3 + c] = s / (2 * R + 1); } }; for (int i = 0; i < 2; i++) { run(a, b, 1, 0); run(b, a, 0, 1); }
  vector<uint16_t> t(N * N * 4); for (int i = 0; i < N * N; i++) { for (int c = 0; c < 3; c++) t[i * 4 + c] = (uint16_t)(clamp(a[i * 3 + c]) * 65535); t[i * 4 + 3] = 65535; } D3D11_TEXTURE2D_DESC d{N, N, 1, 1, DXGI_FORMAT_R16G16B16A16_UNORM, {1, 0}, D3D11_USAGE_IMMUTABLE, D3D11_BIND_SHADER_RESOURCE}; D3D11_SUBRESOURCE_DATA s{t.data(), N * 8, 0}; Ref<ID3D11Texture2D> x; Ref<ID3D11ShaderResourceView> v; if (SUCCEEDED(gfx.d3d->CreateTexture2D(&d, &s, &x))) gfx.d3d->CreateShaderResourceView(x, nullptr, &v); return v;
}
/* Drawn small and stretched by the compositor; nothing is done when nothing in it has changed. The island sees the same light through its glass. */
void Pane::lampNow() {
  if (!lampOn || pw < 1 || ph < 1 || !gfx.lamp) return; auto &l = lamp; float k[64] = {l.now ? l.k : 0, l.now || l.was ? l.amount : 0, l.ink.a, pw / (float)ph, l.ink.r, l.ink.g, l.ink.b, l.sound, l.base, l.high, 0, 0, l.c[0].r, l.c[0].g, l.c[0].b, 1}; memcpy(k + 16, l.slow, 32); memcpy(k + 28, l.spec, 64); k[44] = l.c[1].r; k[45] = l.c[1].g; k[46] = l.c[1].b; k[48] = l.c[2].r; k[49] = l.c[2].g; k[50] = l.c[2].b;
  void *pics[2] = {l.now.p, l.was.p}; if (!memcmp(k, lampWas, sizeof k) && !memcmp(pics, lampPics, sizeof pics)) return; memcpy(lampWas, k, sizeof k); memcpy(lampPics, pics, sizeof pics); ID3D11ShaderResourceView *sr[2] = {l.now ? l.now.p : l.was.p, l.was ? l.was.p : l.now.p};
  gfx.gate->Enter(); Ref<ID3D11Texture2D> t; if (offscreen) { if (!floorTex) { D3D11_TEXTURE2D_DESC td{(UINT)FloorW, (UINT)FloorH, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_RENDER_TARGET}; gfx.d3d->CreateTexture2D(&td, nullptr, &floorTex); } t = floorTex; } else if (floor_) floor_->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&t);
  if (t) { gfx.draw(gfx.lamp, t, sr, 2, k, 64); t.drop(); if (!offscreen) floor_->Present(0, 0); } if (glass.alpha > .003f) { std::lock_guard<std::mutex> g(gm); behind.size(256, 160); k[2] = 1; k[10] = .022f; k[11] = .07f; if (behind.t[1]) { gfx.draw(gfx.lamp, behind.t[1], sr, 2, k, 64); behind.one = true; behind.no++; } } gfx.gate->Leave();
}

/* ---- window ---- */
static LRESULT CALLBACK proc(HWND h, UINT m, WPARAM w, LPARAM l) {
  auto p = (Pane *)GetWindowLongPtrW(h, GWLP_USERDATA); if (!p) return DefWindowProcW(h, m, w, l); bool done = false; auto r = p->message(m, w, l, done); if (done) return r;
  auto find = [&]() -> Pane::Hot * { for (int i = (int)p->hots.size() - 1; i >= 0; i--) if (p->hots[i].r.has(p->mx, p->my)) return &p->hots[i]; return nullptr; };
  auto at = [&] { p->mx = GET_X_LPARAM(l) / p->s; p->my = GET_Y_LPARAM(l) / p->s; };
  switch (m) {
  case WM_MOUSEMOVE: { float ox = p->mx, oy = p->my; at(); if (p->inside && ox == p->mx && oy == p->my) return 0; bool new_ = !p->inside; uint32_t was = p->over; if (!p->inside) { p->inside = true; TRACKMOUSEEVENT t{sizeof t, TME_LEAVE, h, 0}; if (!p->posted) TrackMouseEvent(&t); } auto o = find(); p->over = o ? o->id : 0; if (p->held) for (auto &q : p->hots) if (q.id == p->held && q.drag) { auto f = q.drag; f(p->mx, p->my, false); break; } p->moved(); /* a move that changes nothing draws nothing */ if (new_ || p->over != was || p->held || p->follows()) p->poke(); return 0; }
  case WM_MOUSELEAVE: p->inside = false; p->mx = p->my = -1e4; p->over = 0; p->left(); p->poke(); return 0;
  case WM_LBUTTONDBLCLK: { at(); if (auto o = find(); o && o->twice) { auto f = o->twice; p->held = 0; f(); p->poke(); return 0; } } [[fallthrough]];
  case WM_LBUTTONDOWN: { at(); SetCapture(h); auto o = find(); p->held = o ? o->id : 0; p->over = p->held; if (o && o->drag) { auto f = o->drag; f(p->mx, p->my, false); } p->poke(); return 0; }
  case WM_LBUTTONUP: { at(); auto was = p->held; p->held = 0; ReleaseCapture(); auto o = find(); for (auto &q : p->hots) if (q.id == was && q.drag) { auto f = q.drag; f(p->mx, p->my, true); break; } if (o && o->id == was && o->click) { auto f = o->click; f(); } p->poke(); return 0; }
  case WM_RBUTTONUP: { at(); auto o = find(); if (o && o->right) { auto f = o->right; f(); } return 0; }
  case WM_MOUSEWHEEL: { for (int i = (int)p->hots.size() - 1; i >= 0; i--) if (p->hots[i].wheel && p->hots[i].r.has(p->mx, p->my)) { auto f = p->hots[i].wheel; f(GET_WHEEL_DELTA_WPARAM(w) / 120.f); break; } p->poke(); return 0; }
  case WM_ERASEBKGND: return 1;
  case WM_PAINT: ValidateRect(h, nullptr); p->poke(); return 0;
  case WM_CAPTURECHANGED: if (p->held && (HWND)l != h) { p->held = 0; p->poke(); } return 0;
  case WM_SETCURSOR: if (LOWORD(l) == HTCLIENT) { SetCursor(p->blank ? nullptr : LoadCursorW(nullptr, (LPCWSTR)IDC_ARROW)); return 1; } break;
  }
  return DefWindowProcW(h, m, w, l);
}
Pane::~Pane() { if (hwnd) { SetWindowLongPtrW(hwnd, GWLP_USERDATA, 0); DestroyWindow(hwnd); } }
bool Pane::create(DWORD style, DWORD ex, const wchar_t *title) {
  WNDCLASSEXW c{sizeof c}; c.lpfnWndProc = proc; c.hInstance = GetModuleHandleW(nullptr); c.lpszClassName = L"Onyx.Play"; c.style = CS_DBLCLKS; c.hIcon = LoadIconW(c.hInstance, MAKEINTRESOURCEW(1)); RegisterClassExW(&c);
  hwnd = CreateWindowExW(ex | WS_EX_NOREDIRECTIONBITMAP, L"Onyx.Play", title, style, 0, 0, 10, 10, nullptr, nullptr, GetModuleHandleW(nullptr), nullptr); if (!hwnd) return false; SetWindowLongPtrW(hwnd, GWLP_USERDATA, (LONG_PTR)this); return true;
}
static Ref<IDXGISwapChain1> chainOf(int w, int h) { Ref<IDXGISwapChain1> r; DXGI_SWAP_CHAIN_DESC1 c{}; c.Width = w; c.Height = h; c.Format = DXGI_FORMAT_B8G8R8A8_UNORM; c.SampleDesc.Count = 1; c.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT; c.BufferCount = 2; c.Scaling = DXGI_SCALING_STRETCH; c.SwapEffect = DXGI_SWAP_EFFECT_FLIP_SEQUENTIAL; c.AlphaMode = DXGI_ALPHA_MODE_PREMULTIPLIED; auto dx = gfx.d3d.as<IDXGIDevice>(); if (FAILED(gfx.dxgi->CreateSwapChainForComposition(dx, &c, nullptr, &r))) note("no swap chain %dx%d", w, h); return r; }
/* The layers, from below: the ink of the window, the film, the glass of the island, everything drawn. */
void Pane::size(int w, int h, float scale) {
  s = scale; w = max(w, 8); h = max(h, 8); if (!d) { gfx.d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &d); d->SetTextAntialiasMode(D2D1_TEXT_ANTIALIAS_MODE_GRAYSCALE); d->CreateSolidColorBrush({1, 1, 1, 1}, &brush); }
  if (w == pw && h == ph && (chain || offscreen)) { dirty = true; return; } pw = w; ph = h; d->SetTarget(nullptr); back.drop(); dirty = true;
  if (offscreen) { D3D11_TEXTURE2D_DESC td{(UINT)w, (UINT)h, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_RENDER_TARGET}; tex.drop(); gfx.d3d->CreateTexture2D(&td, nullptr, &tex); return; }
  /* the surface is larger than the window, so that dragging an edge does not make a new one at every step */
  auto up = [](int v) { return (v + 511) / 256 * 256; }; bool fits = chain && w <= roomW && h <= roomH, waste = chain && !roomy && (int64_t)roomW * roomH > (int64_t)up(w) * up(h) * 14 / 10;
  if (!chain) { chain = chainOf(roomW = up(w), roomH = up(h)); floor_ = chainOf(FloorW, FloorH); if (!chain || !floor_) return; gfx.comp->CreateTargetForHwnd(hwnd, FALSE, &target); for (auto v : {&visual, &low, &high, &ground, &film, &behindFilm_}) gfx.comp->CreateVisual(v); ground->SetContent(floor_); ground->SetBitmapInterpolationMode(DCOMPOSITION_BITMAP_INTERPOLATION_MODE_LINEAR); film->SetBitmapInterpolationMode(DCOMPOSITION_BITMAP_INTERPOLATION_MODE_LINEAR); behindFilm_->SetBitmapInterpolationMode(DCOMPOSITION_BITMAP_INTERPOLATION_MODE_LINEAR); high->SetContent(chain); visual->AddVisual(ground, FALSE, nullptr); visual->AddVisual(behindFilm_, TRUE, ground); visual->AddVisual(film, TRUE, behindFilm_); visual->AddVisual(low, TRUE, film); visual->AddVisual(high, TRUE, low); highOn = true; target->SetRoot(visual); }
  else if (!fits || waste) { roomW = up(w); roomH = up(h); if (HRESULT hr = chain->ResizeBuffers(0, roomW, roomH, DXGI_FORMAT_UNKNOWN, 0); FAILED(hr)) note("resize: %08lx", hr); }
  ground->SetTransform(D2D1::Matrix3x2F::Scale(w / (float)FloorW, h / (float)FloorH)); due = true; if (!shown) { due = false; gfx.comp->Commit(); }
}
void Pane::floorColor(Color c) { if (!floor_) return; Ref<ID3D11Texture2D> t; if (FAILED(floor_->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&t))) return; Ref<ID3D11RenderTargetView> v; gfx.d3d->CreateRenderTargetView(t, nullptr, &v); float q[4] = {c.r * c.a, c.g * c.a, c.b * c.a, c.a}; gfx.ctx->ClearRenderTargetView(v, q); v.drop(); t.drop(); floor_->Present(0, 0); }
void Pane::filmGo() { if (!film) return; auto set = [&](IDCompositionVisual *v, IUnknown *c, int w, int h) { v->SetContent(filmOn ? c : nullptr); if (w > 0 && filmBox.right > filmBox.left) v->SetTransform(D2D1::Matrix3x2F((filmBox.right - filmBox.left) / (float)w, 0, 0, (filmBox.bottom - filmBox.top) / (float)h, (float)filmBox.left, (float)filmBox.top)); }; set(film, filmIs, filmW, filmH); set(behindFilm_, filmWas, wasW, wasH); }
void Pane::filmForget() { std::lock_guard<std::mutex> g(fm); if (!filmWas) return; filmWas.drop(); if (behindFilm_) { behindFilm_->SetContent(nullptr); gfx.comp->Commit(); } }
void Pane::filmShow(bool on) { std::lock_guard<std::mutex> g(fm); if (filmOn == on) return; filmOn = on; filmGo(); due = true; }
void Pane::filmNew(IUnknown *c, int w, int h) { std::lock_guard<std::mutex> g(fm); if (c) c->AddRef(); /* the old picture stays underneath until the new surface has surely been shown */ filmWas = filmIs; wasW = filmW; wasH = filmH; if (filmWas && std::fabs((double)wasW / wasH / ((double)w / h) - 1) > .03) filmWas.drop(); filmIs.drop(); filmIs.p = c; filmW = w; filmH = h; }
void Pane::filmAt(RECT r) { std::lock_guard<std::mutex> g(fm); filmBox = r; filmGo(); if (gfx.comp && film) gfx.comp->Commit(); }
/* The glass covers only the island and its shadow; between two frames of the interface the film itself renews it. */
void Pane::commitGlass() {
  auto &b = glass.box; bool on = glass.alpha > .003f && b.w > 4; float m = 34; RECT r{(LONG)std::floor((b.x - m) * s), (LONG)std::floor((b.y - m) * s), (LONG)std::ceil((b.r() + m) * s), (LONG)std::ceil((b.b() + m) * s)}; r.left = max(r.left, 0L); r.top = max(r.top, 0L); r.right = min(r.right, (LONG)pw); r.bottom = min(r.bottom, (LONG)ph); int w = max(1L, r.right - r.left), h = max(1L, r.bottom - r.top); bool place;
  { std::lock_guard<std::mutex> g(gm); shared = glass; place = memcmp(&r, &place_, sizeof r) != 0 || !on; if (on) { place_ = r;
    if (offscreen) { D3D11_TEXTURE2D_DESC td{(UINT)w, (UINT)h, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_RENDER_TARGET}; gtex.drop(); gfx.d3d->CreateTexture2D(&td, nullptr, &gtex); gw = w; gh = h; }
    else if (!under) { under = chainOf(w, h); gw = w; gh = h; low->SetContent(under); lowOn = true; } else if (w != gw || h != gh) { under->ResizeBuffers(0, w, h, DXGI_FORMAT_UNKNOWN, 0); gw = w; gh = h; } } }
  if (on) glassNow(); if (offscreen || !low) return; if (on != lowOn && under) { lowOn = on; low->SetContent(on ? (IUnknown *)under.p : nullptr); place = true; } if (place) { low->SetOffsetX((float)place_.left); low->SetOffsetY((float)place_.top); due = true; }
}
void Pane::glassNow() { gfx.gate->Enter(); { std::lock_guard<std::mutex> g(gm); if (shared.alpha > .003f) { if (offscreen) paintGlass(gtex); else if (under && freshGlass()) { Ref<ID3D11Texture2D> u; if (SUCCEEDED(under->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&u))) { paintGlass(u); u.drop(); under->Present(0, 0); } } } } gfx.gate->Leave(); }
/* everything the glass is made of */
void Pane::glassOf(float *k) {
  auto &g = shared; float ox = (float)place_.left, oy = (float)place_.top; float a[28] = {(float)gw, (float)gh, s, 0, g.box.x * s - ox, g.box.y * s - oy, g.box.w * s, g.box.h * s, g.round * s, g.dark, g.alpha, Ink::ground.r, g.tone.r, g.tone.g, g.tone.b, g.tone.a, g.x0 * s - ox, g.x1 * s - ox, g.energy, g.on, 0, 0, 0, Ink::ground.g, -ox, -oy, (float)pw, (float)ph}; memcpy(k, a, sizeof a); memcpy(k + 28, g.bands, 64); float m[20] = {g.tone2.r, g.tone2.g, g.tone2.b, Ink::ground.b, g.tone3.r, g.tone3.g, g.tone3.b, (Ink::light - .4f) * .055f, g.bass, g.phase, g.ox * s - ox, g.oy * s - oy}; memcpy(m + 12, g.age, 16); memcpy(m + 16, g.force, 16); memcpy(k + 44, m, 80);
}
bool Pane::freshGlass() { float k[64]; glassOf(k); if (glassNo == behind.no && !memcmp(k, glassWas, sizeof k)) return false; glassNo = behind.no; memcpy(glassWas, k, sizeof k); return true; }
void Pane::paintGlass(ID3D11Texture2D *t) {
  if (!t) return; Ref<ID3D11RenderTargetView> v; gfx.d3d->CreateRenderTargetView(t, nullptr, &v); float none[4] = {}; gfx.ctx->ClearRenderTargetView(v, none); if (!behind || shared.box.w <= 0) return; float k[64]; glassOf(k); ID3D11ShaderResourceView *sr[2] = {behind.v[1], behind.v[behind.one ? 1 : 0]}; gfx.draw(gfx.ps, t, sr, 2, k, 64);
}
static bool lost(HRESULT hr) { if (hr != DXGI_ERROR_DEVICE_REMOVED && hr != DXGI_ERROR_DEVICE_RESET && hr != D2DERR_RECREATE_TARGET) return false; note("device lost"); PostQuitMessage(7); return true; }
void Pane::frame(double t0) {
  dt = last == 0 || t0 - last > .1 ? 1 / 60.f : (float)(t0 - last); last = t0; t = (float)t0; if (still) dt = 5; dirty = false; wakeAt = 0; if (!d) return;
  glassAt = 0; layout(); glassLast = t0; tick(still ? 0 : dt); commitGlass(); Ref<ID3D11Texture2D> to = tex; if (!to && (!chain || FAILED(chain->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&to)))) return;
  { auto sf = to.as<IDXGISurface>(); auto p = props(D2D1_BITMAP_OPTIONS(D2D1_BITMAP_OPTIONS_TARGET | D2D1_BITMAP_OPTIONS_CANNOT_DRAW)); if (FAILED(d->CreateBitmapFromDxgiSurface(sf, &p, &back))) return; }
  d->SetTarget(back); d->BeginDraw(); d->Clear({0, 0, 0, 0}); now = D2D1::Matrix3x2F::Scale(s, s); stack.clear(); alpha = 1; d->SetTransform(now); hots.clear(); draw(); HRESULT hr = d->EndDraw(); d->SetTarget(nullptr);
  if (inside && !held) { uint32_t o = 0; for (int i = (int)hots.size() - 1; i >= 0; i--) if (hots[i].r.has(mx, my)) { o = hots[i].id; break; } if (o != over) { over = o; dirty = true; } }
  if (offscreen || lost(hr)) return; lost(chain->Present(0, 0)); back.drop(); if (due) { due = false; gfx.comp->Commit(); }
}
void Pane::shimmer(double t0) { glassAt = 0; float gone = (float)clamp((float)(t0 - glassLast), 0, .1f); glassLast = t0; t = (float)t0; tick(gone); { std::lock_guard<std::mutex> g(gm); shared = glass; } glassNow(); }
static Pixels readBack(ID3D11Texture2D *t) { Pixels p; if (!t) return p; D3D11_TEXTURE2D_DESC d; t->GetDesc(&d); d.Usage = D3D11_USAGE_STAGING; d.BindFlags = 0; d.MiscFlags = 0; d.CPUAccessFlags = D3D11_CPU_ACCESS_READ; Ref<ID3D11Texture2D> c; if (FAILED(gfx.d3d->CreateTexture2D(&d, nullptr, &c))) return p; gfx.gate->Enter(); gfx.ctx->CopyResource(c, t); D3D11_MAPPED_SUBRESOURCE m; if (SUCCEEDED(gfx.ctx->Map(c, 0, D3D11_MAP_READ, 0, &m))) { p.w = d.Width; p.h = d.Height; p.px.resize((size_t)p.w * p.h * 4); for (int y = 0; y < p.h; y++) memcpy(&p.px[(size_t)y * p.w * 4], (uint8_t *)m.pData + y * m.RowPitch, p.w * 4); gfx.ctx->Unmap(c, 0); } gfx.gate->Leave(); return p; }
Pixels Pane::shot() { return readBack(tex); } Pixels Pane::glassShot() { return glass.alpha > .003f ? readBack(gtex) : Pixels(); } Pixels pixelsOf(ID3D11Texture2D *t) { return readBack(t); }

/* ---- values that move ---- */
Spring &Pane::spring(uint32_t i, float to, float first) { auto f = springs.find(i); if (f == springs.end()) f = springs.emplace(i, Spring(std::isnan(first) ? to : first)).first; f->second.to = to; return f->second; }
float Pane::glide(uint32_t i, float to, float stiff, float damp, float first) { auto &p = spring(i, to, first); if (still) p.set(to); if (p.step(dt, stiff, damp)) dirty = true; return p.v; }
float Pane::touch(uint32_t i, Box r, std::function<void()> click, std::function<void()> right, std::function<void(float)> wheel, std::function<void(float, float, bool)> drag, std::function<void()> twice) {
  /* the place is where it is drawn, moved and scaled with everything around it */
  float k = 1 / s; Box q{(now._11 * r.x + now._31) * k, (now._22 * r.y + now._32) * k, r.w * now._11 * k, r.h * now._22 * k}; hots.push_back({i, q, click, right, wheel, drag, {}, twice}); return clamp(glide(i ^ 0x5bd1e995, over == i ? 1.f : 0.f, 900, 1));
}

/* ---- drawing ---- */
static D2D1_RECT_F rect(Box r) { return {r.x, r.y, r.x + r.w, r.y + r.h}; }
void Pane::fill(Box r, float round, Color c) { if (c.a * alpha <= .002f || r.w <= 0) return; brush->SetColor({c.r, c.g, c.b, c.a * alpha}); if (round > 0) d->FillRoundedRectangle({rect(r), round, round}, brush); else d->FillRectangle(rect(r), brush); }
void Pane::line(Box r, float round, Color c, float w) { if (c.a * alpha <= .002f) return; brush->SetColor({c.r, c.g, c.b, c.a * alpha}); d->DrawRoundedRectangle({rect(r.in(w / 2)), max(0.f, round - w / 2), max(0.f, round - w / 2)}, brush, w); }
void Pane::circle(float x, float y, float r, Color c) { brush->SetColor({c.r, c.g, c.b, c.a * alpha}); d->FillEllipse({{x, y}, r, r}, brush); }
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
void Pane::push(D2D1_MATRIX_3X2_F m) { stack.push_back(now); now = m * now; d->SetTransform(now); }
void Pane::pop() { now = stack.back(); stack.pop_back(); d->SetTransform(now); }
void Pane::clip(Box r) { d->PushAxisAlignedClip(rect(r), D2D1_ANTIALIAS_MODE_PER_PRIMITIVE); } void Pane::unclip() { d->PopAxisAlignedClip(); }

struct Words { Ref<IDWriteTextLayout> l; float w, h, base; double used; };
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
IDWriteTextLayout *Pane::layoutOf(const wstring &t, float size, int weight, float width, Font f) { return wordsOf(t, size, weight, width, f).l; }
