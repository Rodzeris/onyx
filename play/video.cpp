#include "deck.h"
/* The film: decoded by the graphics card, shown at its time, straight from the card to the window. */
namespace video {
struct Shape { int w = 0, h = 0; RECT cut{}; double aspect = 1; int turn = 0; DXGI_FORMAT fmt = DXGI_FORMAT_NV12; int stride = 0; DXGI_COLOR_SPACE_TYPE cs = DXGI_COLOR_SPACE_YCBCR_STUDIO_G22_LEFT_P709; int hdr = 0; double fps = 0; bool laced = false; GUID sub{}; int cw() const { return cut.right - cut.left; } int ch() const { return cut.bottom - cut.top; } int dw() const { int a = (int)std::lround(cw() * aspect); return turn & 1 ? ch() : a; } int dh() const { int a = (int)std::lround(cw() * aspect); return turn & 1 ? a : ch(); } };
std::atomic<bool> hard{false};
struct Frame { Ref<IMFSample> keep; Ref<ID3D11Texture2D> t; UINT sub = 0; double pts = 0, dur = 0; Shape sh; int ep = 0; explicit operator bool() const { return (bool)t; } };

/* ---- one opened file, pictures only ---- */
struct Source {
  Ref<IMFSourceReader> r; DWORD stream = 0; Shape sh; double len = 0; wstring trouble, codec; bool hard = false, there = false, known = false;
  static Shape shapeOf(IMFMediaType *t) {
    Shape s; UINT32 a = 0, b = 0; MFGetAttributeSize(t, MF_MT_FRAME_SIZE, &a, &b); s.w = a; s.h = b; s.cut = {0, 0, (LONG)a, (LONG)b}; MFVideoArea ar{}; if (SUCCEEDED(t->GetBlob(MF_MT_MINIMUM_DISPLAY_APERTURE, (UINT8 *)&ar, sizeof ar, nullptr)) && ar.Area.cx > 0 && ar.Area.cy > 0) s.cut = {ar.OffsetX.value, ar.OffsetY.value, min<LONG>(a, ar.OffsetX.value + ar.Area.cx), min<LONG>(b, ar.OffsetY.value + ar.Area.cy)};
    UINT32 n = 1, d = 1; if (SUCCEEDED(MFGetAttributeRatio(t, MF_MT_PIXEL_ASPECT_RATIO, &n, &d)) && n && d) s.aspect = (double)n / d; if (SUCCEEDED(MFGetAttributeRatio(t, MF_MT_FRAME_RATE, &n, &d)) && d) s.fps = (double)n / d; UINT32 v = 0; if (SUCCEEDED(t->GetUINT32(MF_MT_VIDEO_ROTATION, &v))) s.turn = (v / 90) & 3; if (SUCCEEDED(t->GetUINT32(MF_MT_DEFAULT_STRIDE, &v))) s.stride = (int)v;
    t->GetGUID(MF_MT_SUBTYPE, &s.sub); s.fmt = s.sub == MFVideoFormat_P010 ? DXGI_FORMAT_P010 : s.sub == MFVideoFormat_YUY2 ? DXGI_FORMAT_YUY2 : s.sub == MFVideoFormat_RGB32 || s.sub == MFVideoFormat_ARGB32 ? DXGI_FORMAT_B8G8R8X8_UNORM : DXGI_FORMAT_NV12;
    v = 0; t->GetUINT32(MF_MT_INTERLACE_MODE, &v); s.laced = v == MFVideoInterlace_MixedInterlaceOrProgressive || v == MFVideoInterlace_FieldInterleavedUpperFirst || v == MFVideoInterlace_FieldInterleavedLowerFirst;
    UINT32 mx = 0, rg = 0, tr = 0, pr = 0; t->GetUINT32(MF_MT_YUV_MATRIX, &mx); t->GetUINT32(MF_MT_VIDEO_NOMINAL_RANGE, &rg); t->GetUINT32(MF_MT_TRANSFER_FUNCTION, &tr); t->GetUINT32(MF_MT_VIDEO_PRIMARIES, &pr); bool full = rg == MFNominalRange_0_255; if (tr == 15) s.hdr = 1; if (tr == 16) s.hdr = 2; bool wide = mx == 4 || mx == 5 || s.hdr; if (!mx) mx = s.ch() >= 700 || s.cw() >= 1200 ? 1 : 2;
    s.cs = s.fmt == DXGI_FORMAT_B8G8R8X8_UNORM ? DXGI_COLOR_SPACE_RGB_FULL_G22_NONE_P709 : s.hdr ? DXGI_COLOR_SPACE_YCBCR_STUDIO_G2084_LEFT_P2020 : wide ? (full ? DXGI_COLOR_SPACE_YCBCR_FULL_G22_LEFT_P2020 : DXGI_COLOR_SPACE_YCBCR_STUDIO_G22_LEFT_P2020) : mx == 2 ? (full ? DXGI_COLOR_SPACE_YCBCR_FULL_G22_LEFT_P601 : DXGI_COLOR_SPACE_YCBCR_STUDIO_G22_LEFT_P601) : full ? DXGI_COLOR_SPACE_YCBCR_FULL_G22_LEFT_P709 : DXGI_COLOR_SPACE_YCBCR_STUDIO_G22_LEFT_P709; return s;
  }
  bool open(const wstring &p) {
    r.drop(); there = false; len = 0; trouble.clear(); codec.clear(); hard = known = false; HRESULT hr;
    for (int round = 0; round < 2; round++) { /* the card first; a decoder that knows nothing of it after that */
      auto src = openSource(p, hr); if (!src) { trouble = hr == MF_E_UNSUPPORTED_BYTESTREAM_TYPE ? L"format" : hr == HRESULT_FROM_WIN32(ERROR_FILE_NOT_FOUND) || hr == HRESULT_FROM_WIN32(ERROR_PATH_NOT_FOUND) ? L"gone" : L"open"; return false; }
      Ref<IMFAttributes> a; MFCreateAttributes(&a, 4); if (!round) { if (gfx.manager) a->SetUnknown(MF_SOURCE_READER_D3D_MANAGER, gfx.manager); a->SetUINT32(MF_READWRITE_ENABLE_HARDWARE_TRANSFORMS, TRUE); } else a->SetUINT32(MF_SOURCE_READER_ENABLE_VIDEO_PROCESSING, TRUE); if (FAILED(MFCreateSourceReaderFromMediaSource(src, a, &r))) { trouble = L"open"; return false; }
      r->SetStreamSelection((DWORD)MF_SOURCE_READER_ALL_STREAMS, FALSE); bool any = false; GUID su{}; Ref<IMFMediaType> nat; for (DWORD i = 0; i < 64; i++) { nat.drop(); if (r->GetNativeMediaType(i, 0, &nat) == MF_E_INVALIDSTREAMNUMBER) break; GUID m{}; if (nat) nat->GetMajorType(&m); if (m == MFMediaType_Video) { stream = i; any = true; nat->GetGUID(MF_MT_SUBTYPE, &su); break; } } if (!any) return false; codec = codecName(su); len = lengthOf(r); r->SetStreamSelection(stream, TRUE);
      Shape was = shapeOf(nat); UINT32 prof = 0; nat->GetUINT32(MF_MT_MPEG2_PROFILE, &prof); bool deep = was.hdr || (codec == L"HEVC" && prof == 2); for (auto f : {deep ? MFVideoFormat_P010 : MFVideoFormat_NV12, deep ? MFVideoFormat_NV12 : MFVideoFormat_P010, MFVideoFormat_YUY2, MFVideoFormat_RGB32}) { if (round && f != MFVideoFormat_RGB32 && f != MFVideoFormat_NV12) continue; Ref<IMFMediaType> t; MFCreateMediaType(&t); t->SetGUID(MF_MT_MAJOR_TYPE, MFMediaType_Video); t->SetGUID(MF_MT_SUBTYPE, f); if (SUCCEEDED(hr = r->SetCurrentMediaType(stream, nullptr, t))) { shape(was); trouble.clear(); if (getenv("ONYX_PTS")) { DWORD fl; LONGLONG ts = -1; Ref<IMFSample> s; r->ReadSample(stream, 0, nullptr, &fl, &ts, &s); note("film begins at %.4f", ts / 1e7); seek(0); } return there = true; } } trouble = L"codec";
    } return false;
  }
  void shape(const Shape &nat) { Ref<IMFMediaType> t; if (FAILED(r->GetCurrentMediaType(stream, &t))) return; auto n = shapeOf(t); if (!n.turn) n.turn = nat.turn; if (!n.hdr && nat.hdr && n.fmt == DXGI_FORMAT_P010) { n.hdr = nat.hdr; } if (n.hdr && n.fmt != DXGI_FORMAT_P010) n.cs = DXGI_COLOR_SPACE_YCBCR_STUDIO_G22_LEFT_P2020; if (!n.fps) n.fps = nat.fps; if (n.aspect == 1 && nat.aspect != 1) n.aspect = nat.aspect; sh = n; }
  void seek(double t) { PROPVARIANT v; PropVariantInit(&v); v.vt = VT_I8; v.hVal.QuadPart = (LONGLONG)(max(0., t) * 1e7); r->SetCurrentPosition(GUID{}, v); }
  int read(Frame &f) {
    DWORD fl = 0; LONGLONG ts = 0; Ref<IMFSample> s; HRESULT hr = r->ReadSample(stream, 0, nullptr, &fl, &ts, &s); if (FAILED(hr)) { if (hr != MF_E_INVALIDREQUEST) note("picture: %08lx", hr); return -1; } if (fl & MF_SOURCE_READERF_CURRENTMEDIATYPECHANGED) shape(sh); if (!s) return fl & (MF_SOURCE_READERF_ENDOFSTREAM | MF_SOURCE_READERF_ERROR) ? -1 : 0;
    LONGLONG d = 0; s->GetSampleDuration(&d); f = {}; f.pts = ts / 1e7; f.dur = d > 0 ? d / 1e7 : sh.fps > 0 ? 1 / sh.fps : .04; f.sh = sh; Ref<IMFMediaBuffer> b; DWORD nb = 0; s->GetBufferCount(&nb); if (nb == 1) s->GetBufferByIndex(0, &b); else s->ConvertToContiguousBuffer(&b); if (!b) return 0;
    if (auto dx = b.as<IMFDXGIBuffer>()) { if (FAILED(dx->GetResource(__uuidof(ID3D11Texture2D), (void **)&f.t))) return 0; dx->GetSubresourceIndex(&f.sub); f.keep = s; if (!known) known = hard = true; video::hard = true; D3D11_TEXTURE2D_DESC q; f.t->GetDesc(&q); f.sh.fmt = q.Format; f.sh.w = q.Width; f.sh.h = q.Height; return 1; }
    known = true; hard = false; video::hard = false; /* decoded by the processor: carry it over */ BYTE *p = nullptr; LONG pitch = 0; DWORD n = 0; auto b2 = b.as<IMF2DBuffer>(); if (b2 && SUCCEEDED(b2->Lock2D(&p, &pitch))) {} else { b2.drop(); if (FAILED(b->Lock(&p, nullptr, &n))) return 0; pitch = sh.stride ? sh.stride : sh.fmt == DXGI_FORMAT_NV12 ? sh.w : sh.fmt == DXGI_FORMAT_B8G8R8X8_UNORM ? sh.w * 4 : sh.w * 2; if (pitch < 0) p += (size_t)-pitch * (sh.h - 1); }
    int w = (sh.w + 1) & ~1, h = (sh.h + 1) & ~1; bool planes = sh.fmt == DXGI_FORMAT_NV12 || sh.fmt == DXGI_FORMAT_P010; vector<uint8_t> flat; const uint8_t *from = p; UINT step = (UINT)std::abs(pitch); if (pitch < 0) { int row = std::abs(pitch); flat.resize((size_t)row * h); for (int y = 0; y < sh.h; y++) memcpy(&flat[(size_t)y * row], p + (ptrdiff_t)y * pitch, row); from = flat.data(); } (void)planes;
    D3D11_TEXTURE2D_DESC td{(UINT)w, (UINT)h, 1, 1, sh.fmt, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_SHADER_RESOURCE | D3D11_BIND_RENDER_TARGET}; D3D11_SUBRESOURCE_DATA sd{from, step, 0}; hr = gfx.d3d->CreateTexture2D(&td, &sd, &f.t); if (FAILED(hr)) { td.BindFlags = 0; hr = gfx.d3d->CreateTexture2D(&td, &sd, &f.t); } if (b2) b2->Unlock2D(); else b->Unlock(); if (FAILED(hr)) { note("carry over: %08lx", hr); return 0; } f.sh.w = w; f.sh.h = h; return 1;
  }
};

/* ---- from the colours and size of the film to those of the window ---- */
struct Mill {
  Ref<ID3D11VideoDevice> dev; Ref<ID3D11VideoContext> vc; Ref<ID3D11VideoProcessorEnumerator> en; Ref<ID3D11VideoProcessor> vp; int iw = 0, ih = 0, ow = 0, oh = 0; Ref<ID3D11Texture2D> deep; Ref<ID3D11ShaderResourceView> deepV, deepC; int dw = 0, dh = 0;
  bool ready(const Frame &f, int w, int h) { if (!dev) { dev = gfx.d3d.as<ID3D11VideoDevice>(); vc = gfx.ctx.as<ID3D11VideoContext>(); } if (!dev || !vc) return false; if (vp && iw == f.sh.w && ih == f.sh.h && ow == w && oh == h) return true; en.drop(); vp.drop(); D3D11_VIDEO_PROCESSOR_CONTENT_DESC c{D3D11_VIDEO_FRAME_FORMAT_PROGRESSIVE, {30, 1}, (UINT)f.sh.w, (UINT)f.sh.h, {60, 1}, (UINT)w, (UINT)h, D3D11_VIDEO_USAGE_PLAYBACK_NORMAL}; if (FAILED(dev->CreateVideoProcessorEnumerator(&c, &en)) || FAILED(dev->CreateVideoProcessor(en, 0, &vp))) return false; iw = f.sh.w; ih = f.sh.h; ow = w; oh = h; return true; }
  bool blit(const Frame &f, ID3D11Texture2D *to, RECT at, int w, int h) {
    gfx.gate->Enter(); bool ok = run(f, to, at, w, h); gfx.gate->Leave(); return ok;
  }
  /* films for bright screens go through our own colours: the card's own path refuses them */
  bool bright(const Frame &f, ID3D11Texture2D *to, RECT at) {
    if (!deep || dw != f.sh.w || dh != f.sh.h) { deep.drop(); deepV.drop(); deepC.drop(); D3D11_TEXTURE2D_DESC d{(UINT)f.sh.w, (UINT)f.sh.h, 1, 1, DXGI_FORMAT_P010, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_SHADER_RESOURCE}; if (FAILED(gfx.d3d->CreateTexture2D(&d, nullptr, &deep))) return false; D3D11_SHADER_RESOURCE_VIEW_DESC v{DXGI_FORMAT_R16_UNORM, D3D11_SRV_DIMENSION_TEXTURE2D}; v.Texture2D.MipLevels = 1; gfx.d3d->CreateShaderResourceView(deep, &v, &deepV); v.Format = DXGI_FORMAT_R16G16_UNORM; gfx.d3d->CreateShaderResourceView(deep, &v, &deepC); dw = f.sh.w; dh = f.sh.h; } if (!deepV || !deepC) return false;
    gfx.ctx->CopySubresourceRegion(deep, 0, 0, 0, 0, f.t, f.sub, nullptr); auto &c = f.sh.cut; float k[12] = {f.sh.hdr == 2 ? 1.f : 0.f, 0, 0, 0, (float)c.left / dw, (float)c.top / dh, (float)f.sh.cw() / dw, (float)f.sh.ch() / dh, (float)f.sh.turn}; ID3D11ShaderResourceView *v[2] = {deepV, deepC}; D3D11_VIEWPORT vp{(float)at.left, (float)at.top, (float)(at.right - at.left), (float)(at.bottom - at.top), 0, 1}; gfx.draw(gfx.tone, to, v, 2, k, 12, &vp); return true;
  }
  /* the card has no part that works out films: done with our own few lines instead */
  bool own = getenv("ONYX_WARP"); Ref<ID3D11Texture2D> flat; Ref<ID3D11ShaderResourceView> flatY, flatC; int fw = 0, fh = 0; DXGI_FORMAT ff = DXGI_FORMAT_UNKNOWN;
  bool simple(const Frame &f, ID3D11Texture2D *to, RECT at) {
    auto k_ = f.sh.fmt; bool rgb = k_ == DXGI_FORMAT_B8G8R8X8_UNORM || k_ == DXGI_FORMAT_B8G8R8A8_UNORM; if (!rgb && k_ != DXGI_FORMAT_NV12 && k_ != DXGI_FORMAT_P010) return false;
    if (!flat || fw != f.sh.w || fh != f.sh.h || ff != k_) { flat.drop(); flatY.drop(); flatC.drop(); D3D11_TEXTURE2D_DESC d{(UINT)f.sh.w, (UINT)f.sh.h, 1, 1, k_, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_SHADER_RESOURCE}; HRESULT hr = gfx.d3d->CreateTexture2D(&d, nullptr, &flat); if (FAILED(hr)) { static int told = 0; if (told++ < 3) note("simple: %08lx %d", hr, (int)k_); return false; } D3D11_SHADER_RESOURCE_VIEW_DESC v{rgb ? k_ : k_ == DXGI_FORMAT_P010 ? DXGI_FORMAT_R16_UNORM : DXGI_FORMAT_R8_UNORM, D3D11_SRV_DIMENSION_TEXTURE2D}; v.Texture2D.MipLevels = 1; gfx.d3d->CreateShaderResourceView(flat, &v, &flatY); if (!rgb) { v.Format = k_ == DXGI_FORMAT_P010 ? DXGI_FORMAT_R16G16_UNORM : DXGI_FORMAT_R8G8_UNORM; gfx.d3d->CreateShaderResourceView(flat, &v, &flatC); } fw = f.sh.w; fh = f.sh.h; ff = k_; }
    if (!flatY || (!rgb && !flatC)) return false; gfx.ctx->CopySubresourceRegion(flat, 0, 0, 0, 0, f.t, f.sub, nullptr); auto c = f.sh.cs; bool wide = c == DXGI_COLOR_SPACE_YCBCR_FULL_G22_LEFT_P2020 || c == DXGI_COLOR_SPACE_YCBCR_STUDIO_G22_LEFT_P2020 || c == DXGI_COLOR_SPACE_YCBCR_STUDIO_G2084_LEFT_P2020, old = c == DXGI_COLOR_SPACE_YCBCR_FULL_G22_LEFT_P601 || c == DXGI_COLOR_SPACE_YCBCR_STUDIO_G22_LEFT_P601, full = c == DXGI_COLOR_SPACE_YCBCR_FULL_G22_LEFT_P2020 || c == DXGI_COLOR_SPACE_YCBCR_FULL_G22_LEFT_P601 || c == DXGI_COLOR_SPACE_YCBCR_FULL_G22_LEFT_P709;
    auto &q_ = f.sh.cut; float k[12] = {rgb ? 1.f : 0.f, wide ? .2627f : old ? .299f : .2126f, wide ? .0593f : old ? .114f : .0722f, full ? 1.f : 0.f, (float)q_.left / fw, (float)q_.top / fh, (float)f.sh.cw() / fw, (float)f.sh.ch() / fh, (float)f.sh.turn}; ID3D11ShaderResourceView *v[2] = {flatY, flatC}; D3D11_VIEWPORT vp{(float)at.left, (float)at.top, (float)(at.right - at.left), (float)(at.bottom - at.top), 0, 1}; gfx.draw(gfx.plain, to, v, rgb ? 1 : 2, k, 12, &vp); return true;
  }
  bool run(const Frame &f, ID3D11Texture2D *to, RECT at, int w, int h) {
    if (!f) return false; if (f.sh.hdr && f.sh.fmt == DXGI_FORMAT_P010) return bright(f, to, at); if (own || !ready(f, w, h)) return simple(f, to, at); ID3D11Texture2D *aim = to;
    D3D11_VIDEO_PROCESSOR_INPUT_VIEW_DESC id{0, D3D11_VPIV_DIMENSION_TEXTURE2D, {0, f.sub}}; D3D11_VIDEO_PROCESSOR_OUTPUT_VIEW_DESC od{D3D11_VPOV_DIMENSION_TEXTURE2D}; Ref<ID3D11VideoProcessorInputView> iv; Ref<ID3D11VideoProcessorOutputView> ov; HRESULT hr = dev->CreateVideoProcessorInputView(f.t, en, &id, &iv); if (FAILED(hr) || FAILED(hr = dev->CreateVideoProcessorOutputView(aim, en, &od, &ov))) { static int told = 0; if (told++ < 3) note("mill: %08lx %d", hr, (int)f.sh.fmt); return simple(f, to, at); }
    vc->VideoProcessorSetStreamAutoProcessingMode(vp, 0, FALSE); vc->VideoProcessorSetStreamFrameFormat(vp, 0, f.sh.laced ? D3D11_VIDEO_FRAME_FORMAT_INTERLACED_TOP_FIELD_FIRST : D3D11_VIDEO_FRAME_FORMAT_PROGRESSIVE); RECT src = f.sh.cut, all{0, 0, w, h}; vc->VideoProcessorSetStreamSourceRect(vp, 0, TRUE, &src); vc->VideoProcessorSetStreamDestRect(vp, 0, TRUE, &at); vc->VideoProcessorSetOutputTargetRect(vp, TRUE, &all); D3D11_VIDEO_COLOR bg{}; bg.RGBA.A = 1; vc->VideoProcessorSetOutputBackgroundColor(vp, FALSE, &bg); vc->VideoProcessorSetStreamRotation(vp, 0, f.sh.turn != 0, (D3D11_VIDEO_PROCESSOR_ROTATION)f.sh.turn);
    if (auto c1 = vc.as<ID3D11VideoContext1>()) { c1->VideoProcessorSetStreamColorSpace1(vp, 0, f.sh.cs); c1->VideoProcessorSetOutputColorSpace1(vp, DXGI_COLOR_SPACE_RGB_FULL_G22_NONE_P709); }
    D3D11_VIDEO_PROCESSOR_STREAM st{}; st.Enable = TRUE; st.pInputSurface = iv; hr = vc->VideoProcessorBlt(vp, ov, 0, 1, &st); if (FAILED(hr)) { static int told = 0; if (told++ < 3) note("blit: %08lx", hr); return simple(f, to, at); }
    return true;
  }
};
static RECT fitted(const Shape &s, int w, int h) { double a = (double)s.dw() / max(1, s.dh()); int nw = w, nh = (int)std::lround(w / a); if (nh > h) { nh = h; nw = (int)std::lround(h * a); } if (std::abs(nw - w) <= 2) nw = w; if (std::abs(nh - h) <= 2) nh = h; int x = (w - nw) / 2, y = (h - nh) / 2; return {x, y, x + nw, y + nh}; }

static std::mutex V; static std::condition_variable R; static HANDLE bell; static std::deque<Frame> q; static Frame shownF, near_; /* a picture close to the wanted place, while that one is still being worked out */ static double asked = 0; static Count tally;
static int epoch = 0; static wstring path; static double startAt = 0; static bool exact_ = true, eof = true, first = false, redraw = false, back_ = false; static int readyEp = -1, steps = 0, wantW = 64, wantH = 64; static bool has = false, renew = true; static Pane *pane = nullptr; static bool glassOn = false;
static std::atomic<bool> moving_{false}; static double bornAt = 0; static Ref<IDXGISwapChain1> chain; static int cw = 0, ch = 0; static Ref<ID3D11Texture2D> board; static Mill mill, small_, full_;

static std::atomic<bool> hidden_{false};
template <class A, class B> static B safely(A f, B bad) { try { return f(); } catch (...) { note("the film was not read"); return bad; } }
static void reader() {
  CoInitializeEx(nullptr, COINIT_MULTITHREADED); int mine = 0; Source src; wstring of; double skipTo = -1, aimed = -1; int tries = 0; bool kept = false, nearby = false; Frame hold_; double before = -1;
  for (;;) {
    std::unique_lock<std::mutex> l(V); R.wait(l, [&] { return epoch != mine || (has && !eof && q.size() < 4); });
    if (epoch != mine) {
      mine = epoch; auto p = path; double at = startAt; bool ex = exact_, bk = back_, rn = renew; renew = false; l.unlock(); hold_ = {}; before = -1; bool ok = false, news = false; if (p.empty()) { src.r.drop(); src.there = false; of.clear(); news = true; } else { if (p != of || rn) { ok = safely([&] { return src.open(p); }, false); if (!ok) { src.there = false; if (src.trouble.empty()) src.trouble = L"open"; } of = p; news = true; } else ok = src.there; if (ok && (at > 0 || !news)) { src.seek(bk ? max(0., at - .008) : at); } }
      aimed = ok && at > 0 ? at : -1; tries = 0; if (bk) { before = at; skipTo = -1; } else skipTo = at > 0 ? at : -1; kept = !ex; nearby = bk; l.lock(); if (epoch != mine) { if (news) { of.clear(); renew = true; } continue; } has = ok; eof = !ok; first = ok; if (!ok) readyEp = mine; int ep = mine; l.unlock();
      if (news && !p.empty()) { FilmInfo i; i.there = ok; i.len = src.len; i.codec = src.codec; i.trouble = src.trouble; i.w = src.sh.dw(); i.h = src.sh.dh(); i.fps = src.sh.fps; i.hdr = src.sh.hdr; ui([i, ep] { if (ep == deck::epoch || deck::film.codec.empty()) { deck::film = i; if (deck::changed) deck::changed(); } }); } if (!ok) audio::kick(); SetEvent(bell); continue;
    }
    l.unlock(); Frame f; int k = safely([&] { return src.read(f); }, -1); l.lock(); if (epoch != mine) continue; f.ep = mine;
    if (aimed >= 0 && k > 0) { /* some kinds of files land too late: begin farther back */ if (f.pts > aimed - (before >= 0 ? .0005 : -.2) && tries < 3 && aimed > 0) { double to = max(0., aimed - (tries == 0 ? 1.2 : tries == 1 ? 4 : 12)); tries++; if (to <= 0) tries = 3; src.seek(to); continue; } aimed = -1; }
    if (before >= 0) { /* one picture back: the last one before this place */ bool past = k < 0 || (k > 0 && f.pts >= before - .0005); if (!past) { if (k > 0) hold_ = f; continue; } if (hold_) q.push_back(hold_); if (k > 0) q.push_back(f); else eof = true; hold_ = {}; before = -1; SetEvent(bell); continue; }
    if (k < 0) { if (hold_) { q.push_back(hold_); hold_ = {}; } eof = true; if (first && q.empty()) { first = false; readyEp = mine; } SetEvent(bell); continue; } if (!k) continue;
    if (skipTo >= 0 && f.pts + f.dur <= skipTo + .0005) { if (kept) { kept = false; q.push_back(f); SetEvent(bell); } else { if (!nearby) { nearby = true; if ((skipTo - f.pts) / max(.01, f.dur) * f.sh.w * f.sh.h > 1e8) { /* it will take long enough to be seen */ near_ = f; SetEvent(bell); } } hold_ = f; } continue; } skipTo = -1; hold_ = {}; q.push_back(f); SetEvent(bell);
  }
}
static void behindGlass(const Frame &f, RECT at, int w, int h) { if (!pane) return; int sw = 480, sh = max(8, 480 * h / max(1, w)); if (sh > 480) { sw = max(8, 480 * w / h); sh = 480; } gfx.gate->Enter(); pane->behind.size(sw, sh); RECT r{at.left * sw / w, at.top * sh / h, at.right * sw / w, at.bottom * sh / h}; if (small_.run(f, pane->behind.t[0], r, sw, sh)) pane->behind.soften(); gfx.gate->Leave(); pane->glassNow(); }
/* the picture goes where it belongs in the window as it is now */
static RECT lastBox{}; static IUnknown *lastChain = nullptr; static void put(bool must = false) { std::lock_guard<std::mutex> g(V); if (!shownF || !pane || pane->offscreen) return; RECT r = fitted(shownF.sh, wantW, wantH); if (!must && !memcmp(&r, &lastBox, sizeof r) && lastChain == chain.p) return; lastBox = r; lastChain = chain.p; pane->filmAt(r); }
static void show(const Frame &f, int w, int h, bool glass) {
  auto at = fitted(f.sh, w, h);
  if (!pane || pane->offscreen) { if (!board || cw != w || ch != h) { board.drop(); D3D11_TEXTURE2D_DESC d{(UINT)w, (UINT)h, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_RENDER_TARGET | D3D11_BIND_SHADER_RESOURCE}; gfx.d3d->CreateTexture2D(&d, nullptr, &board); cw = w; ch = h; } mill.blit(f, board, at, w, h); if (glass) behindGlass(f, at, w, h); return; }
  /* The surface holds the picture alone and the compositor puts it into its place. A new size gets a new surface, which takes over with its first picture; while an edge is dragged the old one is stretched. */
  int tw = max(1L, at.right - at.left), th = max(1L, at.bottom - at.top); if (!chain || ((cw != tw || ch != th) && (!moving_ || tw > cw * 1.3 || tw < cw * .5))) { Ref<IDXGISwapChain1> fresh; DXGI_SWAP_CHAIN_DESC1 c{}; c.Width = tw; c.Height = th; c.Format = DXGI_FORMAT_B8G8R8A8_UNORM; c.SampleDesc.Count = 1; c.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT; c.BufferCount = 3; c.Scaling = DXGI_SCALING_STRETCH; c.SwapEffect = DXGI_SWAP_EFFECT_FLIP_DISCARD; c.AlphaMode = DXGI_ALPHA_MODE_IGNORE; auto dx = gfx.d3d.as<IDXGIDevice>(); if (FAILED(gfx.dxgi->CreateSwapChainForComposition(dx, &c, nullptr, &fresh))) return; Ref<ID3D11Texture2D> b; if (FAILED(fresh->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&b)) || !mill.blit(f, b, {0, 0, tw, th}, tw, th)) return; b.drop(); gfx.gate->Enter(); fresh->Present(0, 0); gfx.gate->Leave(); chain = fresh; cw = tw; ch = th; pane->filmNew(chain, cw, ch); bornAt = seconds(); }
  else { Ref<ID3D11Texture2D> b; if (FAILED(chain->GetBuffer(0, __uuidof(ID3D11Texture2D), (void **)&b)) || !mill.blit(f, b, {0, 0, cw, ch}, cw, ch)) return; b.drop(); gfx.gate->Enter(); chain->Present(0, 0); gfx.gate->Leave(); }
  put(); if (glass) behindGlass(f, at, w, h);
}
static void screen() {
  CoInitializeEx(nullptr, COINIT_MULTITHREADED); SetThreadPriority(GetCurrentThread(), THREAD_PRIORITY_ABOVE_NORMAL); auto beat = (DWORD(WINAPI *)(UINT, const HANDLE *, DWORD))(void *)GetProcAddress(GetModuleHandleW(L"dcomp.dll"), "DCompositionWaitForCompositorClock"); HANDLE clock = CreateWaitableTimerExW(nullptr, nullptr, CREATE_WAITABLE_TIMER_HIGH_RESOLUTION, TIMER_ALL_ACCESS); double tick = 1 / 60.;
  HMONITOR on = nullptr; double looked = -9; /* the beat of the screen the window is on */
  auto beatOf = [&] { looked = seconds(); auto h = pane && pane->hwnd ? MonitorFromWindow(pane->hwnd, MONITOR_DEFAULTTOPRIMARY) : MonitorFromPoint({0, 0}, MONITOR_DEFAULTTOPRIMARY); if (h == on) return; on = h; MONITORINFOEXW i; i.cbSize = sizeof i; DEVMODEW m{}; m.dmSize = sizeof m; if (GetMonitorInfoW(h, &i) && EnumDisplaySettingsW(i.szDevice, ENUM_CURRENT_SETTINGS, &m) && m.dmDisplayFrequency > 20) tick = 1. / m.dmDisplayFrequency; };
  for (;;) {
    if (seconds() - looked > 1) beatOf(); bool run = audio::running(); double T = audio::now() + (run ? tick * .5 : 0), nextAt = -1; Frame f; bool again = false, glass; int w, h; bool told = false; double stepped = -1; int ep;
    { std::lock_guard<std::mutex> g(V); w = wantW; h = wantH; glass = glassOn; ep = epoch; while (!q.empty() && q.front().ep != epoch) q.pop_front();
      if (first && !q.empty()) { f = q.front(); q.pop_front(); first = false; tally.shown++; if (readyEp != epoch) { readyEp = epoch; told = true; } if (!exact_ || back_) stepped = back_ ? f.pts : -1; back_ = false; }
      else if (near_ && near_.ep == epoch) { f = near_; if (getenv("ONYX_PTS")) note("near picture %.3f after %.0f ms", f.pts, (seconds() - asked) * 1000); }
      else if (steps > 0 && !q.empty()) { steps--; f = q.front(); q.pop_front(); stepped = f.pts; tally.shown++; }
      else if (run || !exact_) { while (!q.empty() && q.front().pts <= T) { if (f) tally.dropped++; f = q.front(); q.pop_front(); } if (f) { tally.shown++; double off = T - f.pts; if (run && off > .05) tally.late++; tally.worst = max(tally.worst, off); } }
      near_ = {}; if (redraw) { redraw = false; if (!f && shownF) { f = shownF; again = true; } } if (!q.empty()) nextAt = q.front().pts; if (f && !again) shownF = f; if (!has && q.empty() && !f) shownF = {}; }
    R.notify_all(); if (stepped >= 0) { audio::hold(stepped); ui([] { if (deck::changed) deck::changed(); }); } if (f && !hidden_) try { show(f, w, h, glass); } catch (...) { note("a picture was not shown"); } if (told) { audio::kick(); ui([ep] { if (ep == deck::epoch) { deck::film.hard = hard; if (deck::changed) deck::changed(); } }); }
    if (bornAt > 0 && seconds() - bornAt > .12) { bornAt = 0; pane->filmForget(); }
    if (!run) { bool more; { std::lock_guard<std::mutex> g(V); more = redraw || near_ || (first && !q.empty()) || (steps > 0 && !q.empty()) || (!exact_ && !q.empty() && q.front().pts <= T); } if (!more) WaitForSingleObject(bell, bornAt > 0 ? 125 : INFINITE); continue; }
    double wait_ = nextAt < 0 ? .1 : (nextAt - (audio::now() + tick * .5)) / max(.1, deck::rate()); if (wait_ > tick * 1.3) { LARGE_INTEGER due; due.QuadPart = -(LONGLONG)((wait_ - tick * .8) * 1e7); HANDLE hs[2] = {bell, clock}; SetWaitableTimer(clock, &due, 0, nullptr, nullptr, FALSE); if (WaitForMultipleObjects(2, hs, FALSE, 200) == WAIT_OBJECT_0) continue; } if (wait_ > 0) { if (beat && !pane->offscreen) beat(0, nullptr, 20); else Sleep(4); }
  }
}
void start(Pane *on) { pane = on; bell = CreateEventW(nullptr, FALSE, FALSE, nullptr); std::thread(reader).detach(); std::thread(screen).detach(); }
static void again(int ep, double at, bool ex) { if (ep <= epoch) return; epoch = ep; startAt = at; exact_ = ex; first = false; eof = true; back_ = false; steps = 0; q.clear(); near_ = {}; asked = seconds(); R.notify_all(); SetEvent(bell); }
void open(int ep, const wstring &p, double at) { std::lock_guard<std::mutex> g(V); path = p; has = false; renew = true; shownF = {}; tally = {}; again(ep, at, true); }
void close() { std::lock_guard<std::mutex> g(V); path.clear(); has = false; shownF = {}; again(deck::fresh(), 0, true); }
void seek(int ep, double at, bool ex) { std::lock_guard<std::mutex> g(V); if (path.empty()) return; again(ep, at, ex); }
int step(int dir) { std::lock_guard<std::mutex> g(V); if (!has) return epoch; exact_ = true; if (dir > 0) steps++; else { double at = shownF ? shownF.pts : startAt; if (at <= .001) return epoch; again(deck::fresh(), at, true); back_ = true; } SetEvent(bell); return epoch; }
void resize(int w, int h) { { std::lock_guard<std::mutex> g(V); if (w == wantW && h == wantH) return; wantW = max(8, w); wantH = max(8, h); redraw = true; } put(); SetEvent(bell); }
void moving(bool on) { if (moving_.exchange(on) == on || on) return; { std::lock_guard<std::mutex> g(V); redraw = true; } SetEvent(bell); }
void hide(bool on) { if (hidden_.exchange(on) == on || on) return; { std::lock_guard<std::mutex> g(V); redraw = true; } SetEvent(bell); }
void wake() { SetEvent(bell); } bool ready(int ep) { std::lock_guard<std::mutex> g(V); return readyEp == ep; } bool done(int ep) { std::lock_guard<std::mutex> g(V); return !has || (epoch == ep && eof && q.empty()); } bool showing() { std::lock_guard<std::mutex> g(V); return (bool)shownF; }
Count count(bool reset) { std::lock_guard<std::mutex> g(V); auto c = tally; if (reset) tally = {}; return c; }
void glass(Pane *, bool on) { std::lock_guard<std::mutex> g(V); if (glassOn == on) return; glassOn = on; if (on) { redraw = true; SetEvent(bell); } }
Pixels still_() { Frame f; { std::lock_guard<std::mutex> g(V); f = shownF; } if (!f) return {}; int w = f.sh.dw(), h = f.sh.dh(); Ref<ID3D11Texture2D> t; D3D11_TEXTURE2D_DESC d{(UINT)w, (UINT)h, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_RENDER_TARGET | D3D11_BIND_SHADER_RESOURCE}; if (FAILED(gfx.d3d->CreateTexture2D(&d, nullptr, &t)) || !full_.blit(f, t, {0, 0, w, h}, w, h)) return {}; auto p = pixelsOf(t); for (size_t i = 3; i < p.px.size(); i += 4) p.px[i] = 255; return p; }
Pixels canvas() { if (!board) return {}; auto p = pixelsOf(board); for (size_t i = 3; i < p.px.size(); i += 4) p.px[i] = 255; return p; }

/* ---- small pictures of other places, for the seek line ---- */
static std::mutex P; static std::condition_variable PC; static wstring pPath; static double pAt = -1; static std::function<void(double, Pixels)> pGot; static bool pLive = false, pGo = false;
static void peeker() {
  CoInitializeEx(nullptr, COINIT_MULTITHREADED); SetThreadPriority(GetCurrentThread(), THREAD_PRIORITY_BELOW_NORMAL); Source src; wstring of; Mill m; Ref<ID3D11Texture2D> t; int tw = 0, th = 0;
  for (;;) {
    std::unique_lock<std::mutex> l(P); if (!PC.wait_for(l, std::chrono::seconds(12), [] { return pGo; })) { src.r.drop(); of.clear(); t.drop(); pLive = false; return; } pGo = false; auto p = pPath; double at = pAt; auto got = pGot; l.unlock(); if (p.empty()) { src.r.drop(); of.clear(); continue; }
    try {
    if (p != of) { of = p; if (!src.open(p)) continue; } if (!src.there) continue; src.seek(at); Frame f, best; int k; for (int i = 0; i < 40 && (k = src.read(f)) >= 0; i++) { if (k > 0) { best = f; break; } } if (!best) continue;
    double a = (double)best.sh.dw() / max(1, best.sh.dh()); int w = a > 1.78 ? 400 : (int)(225 * a), h = a > 1.78 ? (int)(400 / a) : 225; w = max(16, w & ~1); h = max(16, h & ~1); if (!t || tw != w || th != h) { t.drop(); D3D11_TEXTURE2D_DESC d{(UINT)w, (UINT)h, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_RENDER_TARGET | D3D11_BIND_SHADER_RESOURCE}; gfx.d3d->CreateTexture2D(&d, nullptr, &t); tw = w; th = h; }
    if (!t || !m.blit(best, t, {0, 0, w, h}, w, h)) continue; auto px = pixelsOf(t); for (size_t i = 3; i < px.px.size(); i += 4) px.px[i] = 255; if (got) got(at, std::move(px));
    } catch (...) { src.r.drop(); src.there = false; }
  }
}
void preview(const wstring &p, double t, std::function<void(double, Pixels)> got) { std::lock_guard<std::mutex> g(P); pPath = p; pAt = t; pGot = got; pGo = true; if (!pLive) { pLive = true; std::thread(peeker).detach(); } PC.notify_all(); }
void previewStop() { std::lock_guard<std::mutex> g(P); if (!pLive) return; pPath.clear(); pGo = true; PC.notify_all(); }
}

/* ---- both together ---- */
namespace deck {
FilmInfo film; SoundInfo sound; wstring path; int epoch = 0; static std::atomic<int> last_{0}; int fresh() { return ++last_; } std::function<void()> changed, ended; std::function<void(const wstring &)> moved; static bool want = false, over_ = false, stepped = false; static double rate_ = 1; static std::function<void()> endedBy;
void start(Pane *on) { MFStartup(MF_VERSION, MFSTARTUP_LITE); Ref<IMFDXGIDeviceManager> m; UINT tok = 0; if (SUCCEEDED(MFCreateDXGIDeviceManager(&tok, &m)) && SUCCEEDED(m->ResetDevice(gfx.d3d, tok))) gfx.manager = m.as<IUnknown>(); video::start(on); audio::start(); }
void open(const wstring &p, double at, bool play_) { epoch = fresh(); path = p; film = {}; sound = {}; want = play_; over_ = stepped = false; bool f = !isMusic(p); if (f) video::open(epoch, p, at); else video::close(); audio::open(epoch, p, at, play_, f); }
void close() { epoch = fresh(); path.clear(); film = {}; sound = {}; want = false; video::close(); audio::open(epoch, L"", 0, false, false); }
bool playing() { return want && !over_; } bool over() { return over_; } void finished() { over_ = true; want = false; if (ended) ended(); } double length() { return max(film.len, sound.len); }
double at() { double t = audio::now(), l = length(); return l > 0 ? std::clamp(t, 0., l) : max(0., t); }
void seek(double t, bool ex) { if (path.empty()) return; double l = length(); if (l > 0) t = min(t, max(0., l - .05)); t = max(0., t); epoch = fresh(); over_ = stepped = false; if (film.there || !isMusic(path)) video::seek(epoch, t, ex); audio::seek(epoch, t); }
void play(bool on) { if (path.empty()) return; if (on && over_) { want = true; seek(0); } else if (on && stepped) { want = true; seek(audio::now()); } want = on; over_ = false; audio::play(on); video::wake(); }
void rate(double r) { rate_ = r; audio::rate(r); video::wake(); } double rate() { return rate_; } void voice(int i) { sound.voice = i; epoch = fresh(); double t = at(); if (film.there) video::seek(epoch, t, true); audio::voice(epoch, i, t); } void next(const wstring &p) { audio::next(p); }
void step(int dir) { if (!film.there) return; if (want) { want = false; audio::play(false); } over_ = false; stepped = true; epoch = max(epoch, video::step(dir)); }
bool busy() { return !video::ready(epoch); }
}
