#include "ox.h"
#include "obj/shader.h"
Gfx gfx; vector<Pane *> panes;

bool Gfx::start(bool soft) {
  D3D_FEATURE_LEVEL got; UINT flags = D3D11_CREATE_DEVICE_BGRA_SUPPORT | D3D11_CREATE_DEVICE_SINGLETHREADED; flags &= ~D3D11_CREATE_DEVICE_SINGLETHREADED;
  if ((soft || FAILED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_HARDWARE, nullptr, flags, nullptr, 0, D3D11_SDK_VERSION, &d3d, &got, &ctx))) && FAILED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_WARP, nullptr, flags, nullptr, 0, D3D11_SDK_VERSION, &d3d, &got, &ctx))) return false;
  auto dx = d3d.as<IDXGIDevice1>(); dx->SetMaximumFrameLatency(2); Ref<IDXGIAdapter> ad; dx->GetAdapter(&ad); ad->GetParent(__uuidof(IDXGIFactory2), (void **)&dxgi);
  D2D1_FACTORY_OPTIONS o{}; if (FAILED(D2D1CreateFactory(D2D1_FACTORY_TYPE_MULTI_THREADED, __uuidof(ID2D1Factory1), &o, (void **)&d2f))) return false; Ref<IDXGIDevice> dd = dx.as<IDXGIDevice>(); if (FAILED(d2f->CreateDevice(dd, &d2d))) return false; d2d->SetMaximumTextureMemory(24 << 20); d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &make);
  DWriteCreateFactory(DWRITE_FACTORY_TYPE_SHARED, __uuidof(IDWriteFactory), (IUnknown **)&write); if (FAILED(DCompositionCreateDevice(dd, __uuidof(IDCompositionDevice), (void **)&comp))) return false;
  CoCreateInstance(CLSID_WICImagingFactory, nullptr, CLSCTX_INPROC_SERVER, __uuidof(IWICImagingFactory), (void **)&wic);
  d3d->CreateVertexShader(glass_vs, sizeof glass_vs, nullptr, &vs); d3d->CreatePixelShader(glass_ps, sizeof glass_ps, nullptr, &ps); d3d->CreatePixelShader(glass_calm, sizeof glass_calm, nullptr, &calm); D3D11_BUFFER_DESC b{(7 + 4 + 5 + 3) * 16, D3D11_USAGE_DEFAULT, D3D11_BIND_CONSTANT_BUFFER}; d3d->CreateBuffer(&b, nullptr, &cb); D3D11_SAMPLER_DESC sd{}; sd.Filter = D3D11_FILTER_MIN_MAG_LINEAR_MIP_POINT; sd.AddressU = sd.AddressV = sd.AddressW = D3D11_TEXTURE_ADDRESS_CLAMP; sd.MaxLOD = 1; d3d->CreateSamplerState(&sd, &lin);
  D3D11_BLEND_DESC bd{}; bd.RenderTarget[0].RenderTargetWriteMask = 15; d3d->CreateBlendState(&bd, &blend); D3D11_RASTERIZER_DESC rd{D3D11_FILL_SOLID, D3D11_CULL_NONE}; rd.DepthClipEnable = TRUE; d3d->CreateRasterizerState(&rd, &raster); return vs && ps;
}
static D2D1_BITMAP_PROPERTIES1 props(D2D1_BITMAP_OPTIONS o) { return D2D1::BitmapProperties1(o, D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM, D2D1_ALPHA_MODE_PREMULTIPLIED), 96, 96); }
Pic Gfx::upload(const Pixels &p) { Pic r; if (!p) return r; make->CreateBitmap({(UINT)p.w, (UINT)p.h}, p.px.data(), p.w * 4, props(D2D1_BITMAP_OPTIONS_NONE), &r.bmp); r.w = p.w; r.h = p.h; return r; }
Pic Gfx::blank(int w, int h) { Pic r; make->CreateBitmap({(UINT)w, (UINT)h}, nullptr, 0, props(D2D1_BITMAP_OPTIONS_NONE), &r.bmp); r.w = w; r.h = h; return r; }
void Gfx::put(Pic &p, const uint8_t *px, int stride) { if (p) p.bmp->CopyFromMemory(nullptr, px, stride); if (p.baked) { p.baked->n = 0; p.baked->bmp.drop(); } }

/* ---- window ---- */
void awake_();
static LRESULT CALLBACK proc(HWND h, UINT m, WPARAM w, LPARAM l) {
  auto p = (Pane *)GetWindowLongPtrW(h, GWLP_USERDATA); if (!p) return DefWindowProcW(h, m, w, l); bool done = false; auto r = p->message(m, w, l, done); if (done) return r;
  auto find = [&]() -> Pane::Hot * { for (int i = (int)p->hots.size() - 1; i >= 0; i--) if (p->hots[i].r.has(p->mx, p->my)) return &p->hots[i]; return nullptr; };
  auto at = [&] { int dx = h == p->input ? p->ix : 0, dy = h == p->input ? p->iy : 0; p->mx = (GET_X_LPARAM(l) + dx) / p->s; p->my = (GET_Y_LPARAM(l) + dy) / p->s; };
  switch (m) {
  case WM_MOUSEMOVE: { at(); awake_(); bool new_ = !p->inside; uint32_t was = p->over; if (!p->inside) { p->inside = true; TRACKMOUSEEVENT t{sizeof t, TME_LEAVE, h, 0}; TrackMouseEvent(&t); } auto o = find(); p->over = o ? o->id : 0; if (p->held) for (auto &q : p->hots) if (q.id == p->held && q.drag) { auto f = q.drag; f(p->mx, p->my, false); break; } p->moved(); if (new_ || p->over != was || p->held || p->follows()) p->dirty = true; return 0; }
  case WM_MOUSELEAVE: p->inside = false; p->mx = p->my = -1e4; p->over = 0; p->left(); p->poke(); return 0;
  case WM_LBUTTONDOWN: case WM_LBUTTONDBLCLK: { at(); p->twice = m == WM_LBUTTONDBLCLK; SetCapture(h); auto o = find(); p->held = o ? o->id : 0; p->over = p->held; if (o && o->drag) { auto f = o->drag; f(p->mx, p->my, false); } p->poke(); return 0; }
  case WM_LBUTTONUP: { at(); auto was = p->held; p->held = 0; ReleaseCapture(); auto o = find(); for (auto &q : p->hots) if (q.id == was && q.drag) { auto f = q.drag; f(p->mx, p->my, true); break; } p->twice = false; if (o && o->id == was && o->click) { auto f = o->click; f(); } p->poke(); return 0; }
  case WM_RBUTTONUP: { at(); auto o = find(); if (o && o->right) { auto f = o->right; f(); } return 0; }
  case WM_MBUTTONUP: { at(); auto o = find(); if (o && o->middle) { auto f = o->middle; f(); } return 0; }
  case WM_MOUSEWHEEL: { for (int i = (int)p->hots.size() - 1; i >= 0; i--) if (p->hots[i].wheel && p->hots[i].r.has(p->mx, p->my)) { auto f = p->hots[i].wheel; f(GET_WHEEL_DELTA_WPARAM(w) / 120.f); break; } p->poke(); return 0; }
  case WM_CLOSE: p->closeAsked(); return 0; /* never taken from under us */
  case WM_ERASEBKGND: return 1;
  case WM_PAINT: ValidateRect(h, nullptr); p->poke(); return 0;
  case WM_SETCURSOR: if (LOWORD(l) == HTCLIENT) { SetCursor(LoadCursorW(nullptr, (LPCWSTR)IDC_ARROW)); return 1; } break;
  }
  return DefWindowProcW(h, m, w, l);
}
Pane::~Pane() { panes.erase(std::remove(panes.begin(), panes.end(), this), panes.end()); for (HWND h : {input, hwnd}) if (h) { SetWindowLongPtrW(h, GWLP_USERDATA, 0); DestroyWindow(h); } }
bool Pane::create(DWORD style, DWORD ex, const wchar_t *title) {
  static bool once = false; if (!once) { once = true; WNDCLASSEXW c{sizeof c}; c.lpfnWndProc = proc; c.hInstance = GetModuleHandleW(nullptr); c.lpszClassName = L"Onyx.Pane"; c.style = CS_DBLCLKS; RegisterClassExW(&c); }
  hwnd = CreateWindowExW(ex | WS_EX_NOREDIRECTIONBITMAP, L"Onyx.Pane", title, style, 0, 0, 10, 10, nullptr, nullptr, GetModuleHandleW(nullptr), nullptr); if (!hwnd) return false; SetWindowLongPtrW(hwnd, GWLP_USERDATA, (LONG_PTR)this); panes.push_back(this); return true;
}
void Pane::place(int x, int y, int w, int h, float scale) {
  s = scale; if (hwnd) SetWindowPos(hwnd, top ? HWND_TOPMOST : nullptr, x, y, w, h, SWP_NOACTIVATE | SWP_NOOWNERZORDER | SWP_NOSENDCHANGING | (top ? 0 : SWP_NOZORDER)); if (!d) { gfx.d2d->CreateDeviceContext(D2D1_DEVICE_CONTEXT_OPTIONS_NONE, &d); d->SetTextAntialiasMode(D2D1_TEXT_ANTIALIAS_MODE_GRAYSCALE); d->CreateSolidColorBrush({1, 1, 1, 1}, &brush); }
  if (w == pw && h == ph && (chain || offscreen)) { dirty = true; return; } pw = w; ph = h; d->SetTarget(nullptr); back.drop(); backOf.drop(); glassView.drop(); glassOf.drop(); dirty = true;
  if (offscreen) { D3D11_TEXTURE2D_DESC td{(UINT)w, (UINT)h, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_RENDER_TARGET}; gfx.d3d->CreateTexture2D(&td, nullptr, &tex); return; }
  if (!chain) {
    DXGI_SWAP_CHAIN_DESC1 c{}; c.Width = w; c.Height = h; c.Format = DXGI_FORMAT_B8G8R8A8_UNORM; c.SampleDesc.Count = 1; c.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT; c.BufferCount = 2; c.Scaling = DXGI_SCALING_STRETCH; c.SwapEffect = DXGI_SWAP_EFFECT_FLIP_SEQUENTIAL; c.AlphaMode = DXGI_ALPHA_MODE_PREMULTIPLIED; auto dx = gfx.d3d.as<IDXGIDevice>(); if (FAILED(gfx.dxgi->CreateSwapChainForComposition(dx, &c, nullptr, &chain))) { note("no swap chain"); return; }
    c.BufferCount = 2; if (FAILED(gfx.dxgi->CreateSwapChainForComposition(dx, &c, nullptr, &under))) { note("no swap chain"); return; }
    bool first = !target; if (first) { gfx.comp->CreateTargetForHwnd(hwnd, TRUE, &target); gfx.comp->CreateVisual(&visual); gfx.comp->CreateVisual(&low); gfx.comp->CreateVisual(&high); } low->SetContent(under); high->SetContent(chain); if (first) { visual->AddVisual(low, FALSE, nullptr); visual->AddVisual(high, TRUE, low); target->SetRoot(visual); } gfx.comp->Commit();
  } else { under->ResizeBuffers(0, w, h, DXGI_FORMAT_UNKNOWN, 0); chain->ResizeBuffers(0, w, h, DXGI_FORMAT_UNKNOWN, 0); }
}
void Pane::show(bool on) { if (on == shown) return; shown = on; if (hwnd) { if (on) { dirty = true; frame(seconds()); } ShowWindow(hwnd, on ? SW_SHOWNOACTIVATE : SW_HIDE); if (!on) { over = held = 0; inside = false; mx = my = -1e4; hiddenAt = seconds(); } } }
void Pane::lighten() { if (offscreen || !chain || shown) return; if (d) d->SetTarget(nullptr); back.drop(); backOf.drop(); glassView.drop(); glassOf.drop(); if (low) low->SetContent(nullptr); if (high) high->SetContent(nullptr); gfx.comp->Commit(); under.drop(); chain.drop(); pw = ph = 0; }
void Pane::frame(double t0) {
  if (wakeAt > 0 && wakeAt <= t0) fresh++; dt = last == 0 || t0 - last > .1 ? 1 / 60.f : (float)(t0 - last); last = t0; t = (float)t0; if (still) dt = 5; dirty = false; wakeAt = 0; if (!d) return;
  glassAt = 0; layout(); glassLast = t0; Ref<ID3D11Texture2D> to = tex; if (!to && (!chain || FAILED(chain->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&to)))) return;
  if (offscreen) drawGlass(to); else if (!stands()) { Ref<ID3D11Texture2D> u; if (FAILED(under->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&u))) return; drawGlass(u); u.drop(); under->Present(0, 0); }
  if (!offscreen && paints(to)) return; if (!back || backOf.p != to.p || offscreen) { back.drop(); auto sf = to.as<IDXGISurface>(); auto p = props(D2D1_BITMAP_OPTIONS(D2D1_BITMAP_OPTIONS_TARGET | D2D1_BITMAP_OPTIONS_CANNOT_DRAW)); if (FAILED(d->CreateBitmapFromDxgiSurface(sf, &p, &back))) return; backOf = to; }
  d->SetTarget(back); d->BeginDraw(); if (!offscreen) d->Clear({0, 0, 0, 0}); now = D2D1::Matrix3x2F::Scale(s, s); stack.clear(); alpha = 1; d->SetTransform(now); hots.clear(); draw(); HRESULT hr = d->EndDraw(); d->SetTarget(nullptr);
  if (inside && !held) { uint32_t o = 0; for (int i = (int)hots.size() - 1; i >= 0; i--) if (hots[i].r.has(mx, my)) { o = hots[i].id; break; } if (o != over) { over = o; dirty = true; } }
  if (offscreen) return; if (hr == D2DERR_RECREATE_TARGET) { note("device lost"); PostQuitMessage(7); return; } hr = chain->Present(0, 0); if (hr == DXGI_ERROR_DEVICE_REMOVED || hr == DXGI_ERROR_DEVICE_RESET) { note("device removed"); PostQuitMessage(7); }
}
void Pane::shimmer(double t0) {
  glassAt = 0; float gone = (float)clamp((float)(t0 - glassLast), 0, .1f); glassLast = t0; tick(gone); if (!under || (!flowing && !worth())) return; Ref<ID3D11Texture2D> u; if (FAILED(under->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&u))) return; auto &b = glass.box; float m = (34 + 34 * glass.cut) * s; RECT r{(LONG)max(0.f, b.x * s - m), (LONG)max(0.f, b.y * s - m), (LONG)min((float)pw, b.r() * s + m), (LONG)min((float)ph, b.b() * s + m)}; drawGlass(u, &r); u.drop(); DXGI_PRESENT_PARAMETERS p{1, &r}; if (r.right <= r.left || r.bottom <= r.top || FAILED(under->Present1(0, 0, &p))) under->Present(0, 0);
}
Pixels Pane::shot() { Pixels p; if (!back) return p; Ref<ID2D1Bitmap1> cpu; gfx.make->CreateBitmap({(UINT)pw, (UINT)ph}, nullptr, 0, props(D2D1_BITMAP_OPTIONS(D2D1_BITMAP_OPTIONS_CPU_READ | D2D1_BITMAP_OPTIONS_CANNOT_DRAW)), &cpu); cpu->CopyFromBitmap(nullptr, back, nullptr); D2D1_MAPPED_RECT m; if (FAILED(cpu->Map(D2D1_MAP_OPTIONS_READ, &m))) return p; p.w = pw; p.h = ph; p.px.resize(pw * ph * 4); for (int y = 0; y < ph; y++) memcpy(&p.px[y * pw * 4], m.bits + y * m.pitch, pw * 4); cpu->Unmap(); return p; }

void Pane::drawGlass(ID3D11Texture2D *t, const RECT *only) {
  if (!glassView || glassOf.p != t) { glassView.drop(); glassOf = t; gfx.d3d->CreateRenderTargetView(t, nullptr, &glassView); if (!glassView) return; } auto &v = glassView; static Ref<ID3D11RasterizerState> part; if (!part) { D3D11_RASTERIZER_DESC rd{D3D11_FILL_SOLID, D3D11_CULL_NONE}; rd.DepthClipEnable = rd.ScissorEnable = TRUE; gfx.d3d->CreateRasterizerState(&rd, &part); } auto c = (ID3D11DeviceContext *)gfx.ctx; float none[4] = {}; c->ClearRenderTargetView(v, none); if (!behind || glass.alpha <= .002f || glass.box.w <= 0) return; auto &g = glass;
  float k[76] = {(float)pw, (float)ph, s, this->t, g.box.x * s, g.box.y * s, g.box.w * s, g.box.h * s, g.round * s, g.dark, g.alpha, g.cut, g.tone.r, g.tone.g, g.tone.b, g.tone.a, g.x0 * s, g.x1 * s, g.energy, g.on, 0, 0, 0, 0, behind.x, behind.y, behind.w, behind.h}; memcpy(k + 28, g.bands, 64); float m[20] = {g.tone2.r, g.tone2.g, g.tone2.b, 0, g.tone3.r, g.tone3.g, g.tone3.b, 0, g.bass, g.phase, g.ox * s, g.oy * s}; memcpy(m + 12, g.age, 16); memcpy(m + 16, g.force, 16); memcpy(k + 44, m, 80); float o_[12] = {g.ink.r, g.ink.g, g.ink.b, g.backSat, g.sat, g.reach, g.thick, g.glow, g.halo, g.line, g.black, g.waves}; memcpy(k + 64, o_, 48); k[47] = g.spread; k[51] = g.top;
  c->UpdateSubresource(gfx.cb, 0, nullptr, k, 0, 0); D3D11_VIEWPORT vp{0, 0, (float)pw, (float)ph, 0, 1}; c->RSSetViewports(1, &vp); c->RSSetState(only ? part : gfx.raster); if (only) c->RSSetScissorRects(1, only); c->OMSetRenderTargets(1, &v.p, nullptr); c->OMSetBlendState(gfx.blend, nullptr, ~0u); c->OMSetDepthStencilState(nullptr, 0); c->IASetInputLayout(nullptr); c->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLESTRIP);
  c->VSSetShader(gfx.vs, nullptr, 0); c->PSSetShader(g.calm && gfx.calm ? gfx.calm : gfx.ps, nullptr, 0); c->GSSetShader(nullptr, nullptr, 0); c->VSSetConstantBuffers(0, 1, &gfx.cb.p); c->PSSetConstantBuffers(0, 1, &gfx.cb.p); ID3D11ShaderResourceView *sr[2] = {behind.soft, behind.bent}; c->PSSetShaderResources(0, 2, sr); c->PSSetSamplers(0, 1, &gfx.lin.p); c->Draw(4, 0);
  ID3D11RenderTargetView *no = nullptr; c->OMSetRenderTargets(1, &no, nullptr); ID3D11ShaderResourceView *ns[2] = {}; c->PSSetShaderResources(0, 2, ns);
}

/* ---- values that move ---- */
Spring &Pane::spring(uint32_t i, float to, float first) { auto f = springs.find(i); if (f == springs.end()) f = springs.emplace(i, Spring(std::isnan(first) ? to : first)).first; f->second.to = to; return f->second; }
float Pane::glide(uint32_t i, float to, float stiff, float damp, float first) { auto &p = spring(i, to, first); if (still) p.set(to); if (p.step(dt, stiff, damp)) dirty = true; return p.v; }
float Pane::feel(uint32_t i, float to, float in, float out) { auto f = springs.find(i); if (f == springs.end()) f = springs.emplace(i, Spring(still ? to : 0)).first; auto &p = f->second; p.to = to; p.vel = 0; if (still || motion_ == 2 || std::fabs(p.v - to) < .004f) p.v = to; else { p.v += (to - p.v) * (1 - std::exp(-dt / (to > p.v ? in : out))); dirty = true; } return p.v; }
float Pane::touch(uint32_t i, Box r, std::function<void()> click, std::function<void()> right, std::function<void(float)> wheel, std::function<void(float, float, bool)> drag, std::function<void()> middle) {
  /* the place is where it is drawn, moved and scaled with everything around it */
  float k = 1 / s; Box q{(now._11 * r.x + now._31) * k, (now._22 * r.y + now._32) * k, r.w * now._11 * k, r.h * now._22 * k}; hots.push_back({i, q, click, right, wheel, drag, middle}); return feel(i ^ 0x5bd1e995, over == i ? 1.f : 0.f);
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
static void lay(ID2D1DeviceContext *d, const Pic &p, Box r, float round, float a, bool cover, float s) {
  float k = cover ? max(r.w / p.w, r.h / p.h) : min(r.w / p.w, r.h / p.h), w = p.w * k, h = p.h * k; Box q{r.x + (r.w - w) / 2, r.y + (r.h - h) / 2, w, h};
  if (round <= 0) { if (cover) d->PushAxisAlignedClip(rect(r), D2D1_ANTIALIAS_MODE_PER_PRIMITIVE); auto to = rect(q); d->DrawBitmap(p.bmp, &to, a, D2D1_INTERPOLATION_MODE_HIGH_QUALITY_CUBIC, nullptr, nullptr); if (cover) d->PopAxisAlignedClip(); return; }
  Ref<ID2D1BitmapBrush1> b; D2D1_BITMAP_BRUSH_PROPERTIES1 bp{D2D1_EXTEND_MODE_CLAMP, D2D1_EXTEND_MODE_CLAMP, k * s < .5f ? D2D1_INTERPOLATION_MODE_HIGH_QUALITY_CUBIC : D2D1_INTERPOLATION_MODE_CUBIC}; D2D1_BRUSH_PROPERTIES pp{a, D2D1::Matrix3x2F(k, 0, 0, k, q.x, q.y)}; d->CreateBitmapBrush(p.bmp, &bp, &pp, &b); d->FillRoundedRectangle({rect(r), round, round}, b);
}
void Pane::pic(const Pic &p, Box r, float round, float a, bool cover) {
  if (!p || a * alpha <= .002f || r.w <= 0) return; float X = r.x * now._11 + now._31, Y = r.y * now._22 + now._32, W_ = r.w * now._11, H_ = r.h * now._22;
  if (now._12 == 0 && now._21 == 0 && W_ > 1 && H_ > 1 && W_ * H_ < 500000) {
    float x0 = std::floor(X + .004f), y0 = std::floor(Y + .004f), of[6] = {X - x0, Y - y0, W_, H_, round * now._11, cover ? 1.f : 0.f}; if (!p.baked) p.baked = std::make_shared<Baked>(); auto &b = *p.baked; bool same = true; for (int i = 0; i < 6; i++) if (std::fabs(of[i] - b.of[i]) > .012f) same = false; if (!same) { memcpy(b.of, of, sizeof of); b.n = 0; b.bmp.drop(); } if (b.n < 3) b.n++;
    if (b.n == 3 && !b.bmp) { UINT w = (UINT)std::ceil(of[0] + W_) + 1, h = (UINT)std::ceil(of[1] + H_) + 1; gfx.make->CreateBitmap({w, h}, nullptr, 0, props(D2D1_BITMAP_OPTIONS_TARGET), &b.bmp); if (b.bmp) { gfx.make->SetTarget(b.bmp); gfx.make->BeginDraw(); gfx.make->Clear({0, 0, 0, 0}); gfx.make->SetTransform(D2D1::Matrix3x2F(now._11, 0, 0, now._22, of[0] - r.x * now._11, of[1] - r.y * now._22)); lay(gfx.make, p, r, round, 1, cover, s); if (FAILED(gfx.make->EndDraw())) b.bmp.drop(); gfx.make->SetTarget(nullptr); } }
    if (b.bmp) { auto z = b.bmp->GetSize(); D2D1_RECT_F to{x0, y0, x0 + z.width, y0 + z.height}; d->SetTransform(D2D1::Matrix3x2F::Identity()); d->DrawBitmap(b.bmp, &to, a * alpha, D2D1_INTERPOLATION_MODE_NEAREST_NEIGHBOR, nullptr, nullptr); d->SetTransform(now); return; }
  }
  lay(d, p, r, round, a * alpha, cover, s);
}
void Pane::part(const Pic &p, Box to, Box from, float a) { if (!p || to.w <= 0) return; auto t = rect(to), f = rect(from); d->DrawBitmap(p.bmp, &t, a * alpha, D2D1_INTERPOLATION_MODE_LINEAR, &f, nullptr); }
void Pane::push(D2D1_MATRIX_3X2_F m) { stack.push_back(now); now = m * now; d->SetTransform(now); }
void Pane::pop() { now = stack.back(); stack.pop_back(); d->SetTransform(now); }
void Pane::clip(Box r) { d->PushAxisAlignedClip(rect(r), D2D1_ANTIALIAS_MODE_PER_PRIMITIVE); } void Pane::unclip() { d->PopAxisAlignedClip(); }

/* Windows 10 has neither of the two new ones */
static const wchar_t *face(const wchar_t *want, const wchar_t *old) { Ref<IDWriteFontCollection> c; UINT32 i; BOOL is = FALSE; return SUCCEEDED(gfx.write->GetSystemFontCollection(&c, FALSE)) && SUCCEEDED(c->FindFamilyName(want, &i, &is)) && !is ? old : want; }
struct Words { Ref<IDWriteTextLayout> l; float w, h, base; double used; };
static Words &wordsOf(const wstring &s, float size, int weight, float width, Font f) {
  static std::unordered_map<wstring, Words> kept; wchar_t head[48]; swprintf(head, 48, L"%d|%.1f|%d|%.0f|", (int)f, size, weight, width); wstring key = head + s; auto i = kept.find(key); if (i != kept.end()) { i->second.used = seconds(); return i->second; }
  if (kept.size() > 260) { double cut = seconds() - 4; for (auto j = kept.begin(); j != kept.end();) j = j->second.used < cut ? kept.erase(j) : std::next(j); }
  static std::map<std::tuple<int, float, int>, Ref<IDWriteTextFormat>> formats; auto &fm = formats[{(int)f, size, weight}];
  if (!fm) { gfx.write->CreateTextFormat(f == Font::Icon ? face(L"Segoe Fluent Icons", L"Segoe MDL2 Assets") : f == Font::Title ? face(L"Segoe UI Variable Display", L"Segoe UI") : face(L"Segoe UI Variable Text", L"Segoe UI"), nullptr, (DWRITE_FONT_WEIGHT)weight, DWRITE_FONT_STYLE_NORMAL, DWRITE_FONT_STRETCH_NORMAL, size, say::locale().c_str(), &fm); fm->SetWordWrapping(DWRITE_WORD_WRAPPING_NO_WRAP); Ref<IDWriteInlineObject> dots; gfx.write->CreateEllipsisTrimmingSign(fm, &dots); DWRITE_TRIMMING t{DWRITE_TRIMMING_GRANULARITY_CHARACTER, 0, 0}; fm->SetTrimming(&t, dots); }
  Words w{}; gfx.write->CreateTextLayout(s.c_str(), (UINT32)s.size(), fm, width > 0 ? width : 4000, 200, &w.l); DWRITE_TEXT_METRICS m{}; w.l->GetMetrics(&m); DWRITE_LINE_METRICS lm{}; UINT32 n = 0; w.l->GetLineMetrics(&lm, 1, &n); w.w = m.widthIncludingTrailingWhitespace; w.h = m.height; w.base = lm.baseline; w.used = seconds(); return kept[key] = w;
}
float Pane::measure(const wstring &t, float size, int weight, Font f) { return t.empty() ? 0 : wordsOf(t, size, weight, 0, f).w; }
/// y is the middle of the line.
float Pane::text(const wstring &t, float x, float y, float size, Color c, int weight, float width, Align a, Font f) {
  if (t.empty()) return 0; auto &w = wordsOf(t, size, weight, width, f); float tw = width > 0 ? min(w.w, width) : w.w; if (a == Center) x -= tw / 2; else if (a == Right) x -= tw; if (c.a * alpha <= .002f) return tw; brush->SetColor({c.r, c.g, c.b, c.a * alpha});
  float ty = y - w.h / 2; if ((now._11 == s && now._22 == s) || steadyText()) { ty = (std::round((ty + w.base) * now._22 + now._32) - now._32) / now._22 - w.base; } d->DrawTextLayout({x, ty}, w.l, brush, D2D1_DRAW_TEXT_OPTIONS_CLIP); return tw;
}
void Pane::icon(wchar_t g, float cx, float cy, float size, Color c) { if (g == 0xE782) { /* four panes */ float h_ = size * .44f; for (int i = 0; i < 4; i++) fill({cx - h_ - .8f + (i & 1) * (h_ + 1.6f), cy - h_ - .8f + (i >> 1) * (h_ + 1.6f), h_, h_}, 1.4f, c); return; } text(wstring(1, g), cx, cy, size, c, Normal, 0, Center, Font::Icon); }
