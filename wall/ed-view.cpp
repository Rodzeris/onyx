#include "ed.h"
/* The living picture, the glass that lies over it, and the small pictures of what could lie on it. */
void Haze::make(ID3D11Texture2D *from) {
  D3D11_TEXTURE2D_DESC td; from->GetDesc(&td); int W = td.Width, H = td.Height, w1 = max(16, W / 8), h1 = max(9, H / 8), w2 = max(16, W / 16), h2 = max(9, H / 16); if (!a.make(w1, h1, DXGI_FORMAT_B8G8R8A8_UNORM) || !b.make(w2, h2, DXGI_FORMAT_B8G8R8A8_UNORM) || !c.make(w2, h2, DXGI_FORMAT_B8G8R8A8_UNORM)) return; Ref<ID3D11ShaderResourceView> src; if (FAILED(gfx.d3d->CreateShaderResourceView(from, nullptr, &src))) return;
  auto x = (ID3D11DeviceContext *)gfx.ctx; auto pass = [&](ID3D11ShaderResourceView *in, Tex &to, ID3D11PixelShader *ps, float dx, float dy) { float k[64] = {(float)to.w, (float)to.h, 1, 0, 0, 0, (float)to.w, (float)to.h, dx, dy}; x->UpdateSubresource(gfx.cb, 0, nullptr, k, 0, 0); D3D11_VIEWPORT vp{0, 0, (float)to.w, (float)to.h, 0, 1}; x->RSSetViewports(1, &vp); x->OMSetRenderTargets(1, &to.r.p, nullptr); x->PSSetShaderResources(0, 1, &in); x->PSSetShader(ps, nullptr, 0); x->Draw(4, 0); ID3D11RenderTargetView *no = nullptr; x->OMSetRenderTargets(1, &no, nullptr); ID3D11ShaderResourceView *z = nullptr; x->PSSetShaderResources(0, 1, &z); };
  x->RSSetState(gfx.raster); x->OMSetBlendState(gfx.blend, nullptr, ~0u); x->OMSetDepthStencilState(nullptr, 0); x->IASetInputLayout(nullptr); x->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLESTRIP); x->VSSetShader(gfx.vs, nullptr, 0); x->GSSetShader(nullptr, nullptr, 0); x->VSSetConstantBuffers(0, 1, &gfx.cb.p); x->PSSetConstantBuffers(0, 1, &gfx.cb.p); x->PSSetSamplers(0, 1, &gfx.lin.p);
  pass(src, a, gfx.small_, 2.f / W, 2.f / H); pass(a.v, b, gfx.small_, .5f / w1, .5f / h1); for (int i = 0; i < 2; i++) { pass(b.v, c, gfx.blur, (1.f + i) / w2, 0); pass(c.v, b, gfx.blur, 0, (1.f + i) / h2); } out.soft = b.v; out.bent = a.v; out.w = (float)W; out.h = (float)H;
}

/* ---- where it stands ---- */
Box Gallery::viewBox(float &round) {
  Box full{0, 0, BW, BH}, b; if (go >= 1) { b = full; round = corner; } else if (go <= 0) { b = to_; round = fromR; } else { float e = easeIO(go); b = mixBox(from_, full, e); round = mix(fromR, corner, e); }
  return {inL + b.x, inT + b.y, b.w, b.h};
}
void Gallery::viewSize(int &w, int &h) {
  float bw = BW * s, bh = BH * s; if (go <= 0) { bw = to_.w * s; bh = to_.h * s; } if (gfx.soft) { while (bh > 560) bw *= .7f, bh *= .7f; } else if (live.sort == Scene && bh > 1300 && !artScene(key_())) bw *= 2 / 3.f, bh *= 2 / 3.f; w = max(16, (int)std::lround(bw)); h = max(16, (int)std::lround(bh));
}
void Gallery::setView() {
  bool on = liveOn && view.filled && liveKey == key_(); if (go <= 0 && (hoverKey.empty() || liveKey != hoverKey || to_.w <= 0)) on = false; if (!on) { lay(view, false); return; }
  float r = 0; Box b = viewBox(r); float k = max(b.w / view.w, b.h / view.h); Box px{(b.cx() - view.w * k / 2) * s, (b.cy() - view.h * k / 2) * s, view.w * k * s, view.h * k * s}, see{b.x * s, b.y * s, b.w * s, b.h * s}; float rt = r, rb = r; if (go <= 0) { float t = (inT + wallAt.y) * s, u = (inT + wallAt.b()) * s; if (see.y < t) { see.h -= t - see.y; see.y = t; rt = 0; } if (see.b() > u) { see.h = u - see.y; rb = 0; } if (see.h < 4) { lay(view, false); return; } } lay(view, true, px, see, rt * s, rb * s);
}
wstring Gallery::key_() const { return go > 0 || where == Studio ? key : hoverKey; }

/* ---- the picture ---- */
void Gallery::openLive(const wstring &k, const Look &l, int w, int h) { Hold g(gate); if (liveOn && liveKey == k && !live.broken) { live.set(l); live.size(w, h); return; } bool m = live.mute; live.open(k, l, w, h); live.mute = m; liveKey = k; liveOn = true; view.filled = false; came.set(0); liveAt = drawn = 0; }
void Gallery::closeLive() { Hold g(gate); if (!liveOn) return; live.close(); liveOn = false; liveKey.clear(); view.filled = false; lay(view, false); commit(); }
/* the last picture stays where it was */
void Gallery::freeze() {
  if (!liveOn || !live.ready || !view.filled || came.v < .5f || to_.w <= 0) return; auto t = pics.find(fileOf(liveKey)); if (t == pics.end() || liveKey != fileOf(liveKey)) return; Hold g(gate); Tex x; int w = (int)std::lround(to_.w * s), h = (int)std::lround(to_.h * s); if (w < 8 || !x.make(w, h, DXGI_FORMAT_B8G8R8A8_UNORM)) return; live.size(w, h); live.draw(x.t); auto sf = x.t.as<IDXGISurface>(); D2D1_BITMAP_PROPERTIES1 p = D2D1::BitmapProperties1(D2D1_BITMAP_OPTIONS_NONE, D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM, D2D1_ALPHA_MODE_IGNORE), 96, 96); Pic q; if (FAILED(gfx.make->CreateBitmapFromDxgiSurface(sf, &p, &q.bmp))) return; q.w = w; q.h = h; t->second.pic = q; t->second.asked = true;
}
void Gallery::paint() {
  Hold g(gate); int w, h; if (sizing || busyGo()) w = view.w, h = view.h; else viewSize(w, h); if (w < 16 || !live.ready) return; live.size(w, h); if (!plane(view, w, h, true)) return; auto t = face(view); if (!t) return; live.draw(t); bool first = !view.filled; if (go > 0 && (sideA > 0 || stripA > 0)) { haze.make(t); platesNew = true; } send(view); if (first) { if (shotMode()) came.set(1); came.to = 1; setView(); poke(); } drawn = seconds(); if (platesNew) plates(); commit();
}
/* moves it on when its time has come. Nothing is drawn while nothing moves */
void Gallery::pace() {
  if (!liveOn || (!shown && !shotMode()) || closing) return; double t = seconds(), dt = liveAt ? min(t - liveAt, .1) : .04, least = live.sort == Film ? 1 / 62. : 1 / 31.; if (dt < least) return;
  /* another window has the word: it waits */ if (HWND f = GetForegroundWindow(); hwnd && f && f != hwnd && f != GetShellWindow() && !shotMode() && view.filled && !live.fresh && !whole) { liveAt = t; resting = true; return; } resting = false;
  float r; Box b = viewBox(r); if (inside && !painting) live.pointer((mx - b.cx()) / (b.w / 2), (my - b.cy()) / (b.h / 2)); { /* the weather is seen here only while its tool is open: whoever paints wants the bare picture */ static double lookedAt = -9; if (t - lookedAt > 1) { lookedAt = t; mood::look(); } bool m = go >= 1 && tool == ToTime && !painting && mood::wish().on; if (m != live.moody) { Hold g(gate); live.moody = m; live.anew(); } } bool due = live.step(dt); liveAt = t; if (live.broken) { poke(); return; } if (gfx.soft && live.sort == Film && view.filled && t - drawn < .12) due = false; if (live.ready && !gfx.soft && ((live.moving() && t - drawn > .030) || live.swaying())) due = true; if (live.hears()) listen(true);
  if (lateClock && live.measured() && go >= 1) { auto q = look.layer(lateClock); lateClock = 0; if (q && q->kind == LayClock && q->area == Everywhere && live.stand(*q)) change(id("add") + q->id); } if (live.ready && (!view.filled || live.fresh)) due = true; if (live.ready && due && free(view)) paint(); else if (due) live.fresh = true;
}

/* ---- the glass over it ---- */
static constexpr float M_ = 46;
void Gallery::onePlate(Plane &q, Box b, float a, float round) {
  if (a <= .003f || go <= 0 || !haze.out || b.w < 8) { lay(q, false); return; } int w = (int)std::ceil((b.w + 2 * M_) * s), h = (int)std::ceil((b.h + 2 * M_) * s); if (&q == &side) w = (int)std::ceil((sideFull + 2 * M_) * s), h = max(h, (int)std::ceil((BH - 138 + 2 * M_) * s)); /* a sheet that is large enough already is kept: a panel that grows needs no new memory in the middle of it */ auto up = [](int v) { return (v + 127) & ~127; }; w = max(q.w, up(w)); h = max(q.h, up(h)); if (!plane(q, w, h, false)) return; if (!free(q)) { platesNew = platesWait = true; return; }
  float ox = std::round((inL + b.x - M_ + (&q == &side ? b.w - sideFull : 0)) * s), oy = std::round((inT + b.y - M_) * s); Glass gl; gl.box = {inL + b.x - ox / s, inT + b.y - oy / s, b.w, b.h}; gl.round = round; gl.dark = Ink::see <= .4f ? mix(.96f, .80f, Ink::see / .4f) : mix(.80f, .50f, (Ink::see - .4f) / .6f); gl.alpha = a;
  Backdrop bd = haze.out; bd.x = view.at.x - ox; bd.y = view.at.y - oy; bd.w = view.at.w; bd.h = view.at.h; q.at = {ox, oy, (float)w, (float)h}; Pane::plate(q, gl, bd); send(q); lay(q, true, {ox, oy, (float)w, (float)h}, {ox, oy, (float)w, (float)h});
}
void Gallery::plates() { platesNew = false; platesWait = false; Hold g(gate); onePlate(side, sideAt, sideA, 20); onePlate(strip_, stripAt, stripA, 20); }

/* ---- the same wallpaper in small, with something else on it ---- */
Sheet demoSheet();
void Gallery::minisDrop() { Hold g(gate); minis.clear(); miniKey.clear(); }
void Gallery::mini(uint32_t i, const Look &l, Box b, float round) {
  if (miniKey != key) { minisDrop(); miniKey = key; } auto &m = minis[i]; m.seen = seconds(); int w = (int)std::lround(b.w * s), h = (int)std::lround(b.h * s); if (!m.st) { m.st = std::make_unique<Stage>(); m.st->mute = true; m.st->detail = gfx.soft ? .4f : .6f; m.look = l; } else if (!(m.look == l)) { m.look = l; m.again = true; m.at = -9; } if (m.tex.w != w || m.tex.h != h) { m.pic = Pic(); m.tex = Tex(); m.tex.w = w; m.tex.h = h; m.at = -9; }
  fill(b, round, {1, 1, 1, .05f}); bool own_ = m.pic && m.ready; float in = own_ ? glide(i ^ 0x77, 1, 260, 1, 0) : 0; if (!own_) springs.erase(i ^ 0x77); /* until it is drawn: the picture as the library shows it */ if (in < .99f) if (auto &q = thumb(key)) face_(q, b, round, 1); if (in > 0) face_(m.pic, b, round, in);
}
/* a few of them move on each time, the longest waiting first */
void Gallery::minisStep() {
  if (minis.empty() || !liveOn || !live.ready || (live.sort == Film && !live.film.a0)) return; double t = seconds(); for (auto i = minis.begin(); i != minis.end();) i = t - i->second.seen > 1.5 ? minis.erase(i) : std::next(i); vector<Mini *> v; /* all of them in one go: the window is drawn anew once for all */ double every = gfx.soft ? .5 : tool == 1 ? 1 / 12. : .25 /* where it is the colour that counts */; for (auto &[k, m] : minis) if (t - m.seen < .3 && t - m.at > (m.ready ? every : 0) && (!m.ready || m.again || live.sort != Photo || m.st->moving())) v.push_back(&m); if (v.empty()) return; std::sort(v.begin(), v.end(), [](Mini *a, Mini *b) { return a->at < b->at; }); static double last_ = 0; bool fast = false; for (auto m : v) fast |= !m->ready || m->again; if (t - last_ < (fast ? .015 : every * .98)) return; last_ = t; int n = shotMode() ? 99 : gfx.soft ? 1 : fast ? 4 : 24; bool any = false; Hold g(gate);
  for (auto m : v) { if (n-- <= 0) break; int w = m->tex.w, h = m->tex.h; if (w < 8) continue; if (!m->tex.t) { m->tex.w = m->tex.h = 0; if (!m->tex.make(w, h, DXGI_FORMAT_B8G8R8A8_UNORM)) continue; auto sf = m->tex.t.as<IDXGISurface>(); D2D1_BITMAP_PROPERTIES1 p = D2D1::BitmapProperties1(D2D1_BITMAP_OPTIONS_NONE, D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM, D2D1_ALPHA_MODE_IGNORE), 96, 96); gfx.make->CreateBitmapFromDxgiSurface(sf, &p, &m->pic.bmp); m->pic.w = w; m->pic.h = h; }
    if (!m->begun || m->again || live.sort != Photo || live.photo.v.p != m->st->photo.v.p) { if (!m->begun) m->st->w = w, m->st->h = h; else m->st->size(w, h); m->st->borrow(live); if (!m->begun || m->again) { for (auto &l : m->look.layers) if (l.sheet == L"demo") m->st->give(L"demo", demoSheet()); m->st->set(m->look); } if (!m->begun) m->st->t = live.t; m->begun = true; m->again = false; } else m->st->size(w, h); m->st->step(m->at > 0 ? min(t - m->at, .2) : .05, true); if (!m->st->ready) { m->at = t; continue; } m->st->draw(m->tex.t); m->ready = true; m->at = t; any = true; } if (any) poke();
}
