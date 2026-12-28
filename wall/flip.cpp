#include "layer.h"
/* A gif: many small pictures laid over each other in turn. One is held ready ahead, read aside; nothing is kept that will not be shown next. */
struct Flip {
  Ref<IWICBitmapDecoder> dec; int n = 0, w = 0, h = 0, at = -1 /* what lies on the canvas */; vector<double> lasts; vector<uint8_t> canvas, before; RECT gone{}; int how = 0; std::mutex m; Pixels ready; int readyAt = -1; bool busy = false, bad = false;
  Tex face[2]; int side = 0, shown = 0; double left = 0;
};
static int number_(IWICMetadataQueryReader *q, const wchar_t *name) { PROPVARIANT v; PropVariantInit(&v); int r = 0; if (q && SUCCEEDED(q->GetMetadataByName(name, &v))) r = v.vt == VT_UI2 ? v.uiVal : v.vt == VT_UI1 ? v.bVal : 0; PropVariantClear(&v); return r; }
/* the next picture laid over what is there */
static bool lay_(Flip &f) {
  int i = f.at + 1; if (i >= f.n) i = 0; if (i == 0) std::fill(f.canvas.begin(), f.canvas.end(), 0), f.how = 0; size_t row = (size_t)f.w * 4;
  if (f.how == 2) for (LONG y = f.gone.top; y < f.gone.bottom; y++) memset(&f.canvas[y * row + f.gone.left * 4], 0, (f.gone.right - f.gone.left) * 4); else if (f.how == 3 && f.before.size() == f.canvas.size()) f.canvas = f.before;
  Ref<IWICBitmapFrameDecode> fr; if (FAILED(f.dec->GetFrame(i, &fr))) return false; Ref<IWICMetadataQueryReader> q; fr->GetMetadataQueryReader(&q); int x = number_(q, L"/imgdesc/Left"), y = number_(q, L"/imgdesc/Top"); f.how = number_(q, L"/grctlext/Disposal"); UINT a = 0, b = 0; fr->GetSize(&a, &b); if (!a || !b || a > 16384 || b > 16384) return false;
  Ref<IWICFormatConverter> c; gfx.wic->CreateFormatConverter(&c); if (FAILED(c->Initialize(fr, GUID_WICPixelFormat32bppBGRA, WICBitmapDitherTypeNone, nullptr, 0, WICBitmapPaletteTypeCustom))) return false; vector<uint8_t> px((size_t)a * b * 4); if (FAILED(c->CopyPixels(nullptr, a * 4, (UINT)px.size(), px.data()))) return false;
  if (f.how == 3) f.before = f.canvas; f.gone = {min(x, f.w), min(y, f.h), min(x + (int)a, f.w), min(y + (int)b, f.h)};
  for (LONG v = f.gone.top; v < f.gone.bottom; v++) for (LONG u = f.gone.left; u < f.gone.right; u++) { auto s = &px[((size_t)(v - y) * a + (u - x)) * 4]; if (s[3] > 127) memcpy(&f.canvas[v * row + u * 4], s, 3), f.canvas[v * row + u * 4 + 3] = 255; }
  f.at = i; return true;
}
static void ahead(std::shared_ptr<Flip> f) { { std::lock_guard<std::mutex> g(f->m); if (f->busy || f->bad || f->readyAt >= 0) return; f->busy = true; } aside([f] { bool ok = lay_(*f); Pixels p; if (ok) { p.w = f->w; p.h = f->h; p.px = f->canvas; } std::lock_guard<std::mutex> g(f->m); f->busy = false; if (!ok) { f->bad = true; return; } f->ready = std::move(p); f->readyAt = f->at; }); }
/* nothing when it is one picture only */
std::shared_ptr<Flip> flipOf(const wstring &path, Pixels &first) {
  auto e = path.rfind(L'.'); if (e == wstring::npos || _wcsicmp(path.c_str() + e, L".gif")) return nullptr; auto f = std::make_shared<Flip>(); UINT n = 0; if (FAILED(gfx.wic->CreateDecoderFromFilename(path.c_str(), nullptr, GENERIC_READ, WICDecodeMetadataCacheOnDemand, &f->dec)) || FAILED(f->dec->GetFrameCount(&n)) || n < 2) return nullptr; f->n = (int)min(n, 20000u);
  Ref<IWICMetadataQueryReader> q; f->dec->GetMetadataQueryReader(&q); f->w = number_(q, L"/logscrdesc/Width"); f->h = number_(q, L"/logscrdesc/Height"); if (f->w < 1 || f->h < 1 || (double)f->w * f->h > 4096. * 4096) return nullptr; f->canvas.assign((size_t)f->w * f->h * 4, 0);
  f->lasts.assign(f->n, 0); for (int i = 0; i < f->n; i++) { Ref<IWICBitmapFrameDecode> fr; Ref<IWICMetadataQueryReader> r; if (SUCCEEDED(f->dec->GetFrame(i, &fr))) fr->GetMetadataQueryReader(&r); int d = number_(r, L"/grctlext/Delay"); f->lasts[i] = d < 2 ? .1 : d / 100.; /* as every browser does */ }
  if (!lay_(*f)) return nullptr; first.w = f->w; first.h = f->h; first.px = f->canvas; f->left = f->lasts[0]; return f;
}
double paceOf(const Flip &f) { double s = 0; for (double q : f.lasts) s += q; return std::clamp(f.n / max(.02, s), 8., 50.); }
/* moves on; the picture to show when it is another one now */
Tex *turnOver(std::shared_ptr<Flip> f, double dt) {
  f->left -= dt; if (f->left > 0) { ahead(f); return nullptr; } Pixels p; int at = -1; { std::lock_guard<std::mutex> g(f->m); if (f->readyAt >= 0) { p = std::move(f->ready); f->ready = {}; at = f->readyAt; f->readyAt = -1; } } if (at < 0) { f->left = 0; ahead(f); return nullptr; }
  f->left = max(-.05, f->left) + f->lasts[at]; f->shown = at; f->side ^= 1; Tex &t = f->face[f->side]; if (!t.t) { D3D11_TEXTURE2D_DESC d{(UINT)f->w, (UINT)f->h, 1, 1, DXGI_FORMAT_B8G8R8A8_UNORM_SRGB, {1, 0}, D3D11_USAGE_DEFAULT, D3D11_BIND_SHADER_RESOURCE}; if (FAILED(gfx.d3d->CreateTexture2D(&d, nullptr, &t.t)) || FAILED(gfx.d3d->CreateShaderResourceView(t.t, nullptr, &t.v))) return nullptr; t.w = f->w; t.h = f->h; }
  gfx.ctx->UpdateSubresource(t.t, 0, nullptr, p.px.data(), f->w * 4, 0); ahead(f); return &t;
}
