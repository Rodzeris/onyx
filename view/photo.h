// A picture file: reading it, its colours, its place on the graphics card.
#pragma once
#include "ox.h"
using Bytes = std::shared_ptr<vector<uint8_t>>; using Stop = std::atomic<bool>;

/// How the stored picture lies on the screen. A step across the screen is a step along x or, when swapped, along y.
struct Ori {
  bool swap = false, fx = false, fy = false;
  static Ori exif(int o) { return o == 2 ? Ori{0, 1, 0} : o == 3 ? Ori{0, 1, 1} : o == 4 ? Ori{0, 0, 1} : o == 5 ? Ori{1, 0, 0} : o == 6 ? Ori{1, 0, 1} : o == 7 ? Ori{1, 1, 1} : o == 8 ? Ori{1, 1, 0} : Ori{}; }
  void right() { if (!swap) fy = !fy; else fx = !fx; swap = !swap; } void left() { right(); right(); right(); } void mirror() { if (swap) fy = !fy; else fx = !fx; }
  bool same(const Ori &o) const { return swap == o.swap && fx == o.fx && fy == o.fy; }
  bool acrossFlip() const { return swap ? fy : fx; } bool downFlip() const { return swap ? fx : fy; }
};

/// Pixels in memory, BGRA (premultiplied when there is transparency), taken from Windows directly so that they really go back.
struct Raster {
  int w = 0, h = 0, pitch = 0; double scale = 1; bool alpha = false; uint8_t *px = nullptr;
  Raster() {} Raster(const Raster &) = delete; Raster(Raster &&o) { *this = std::move(o); } Raster &operator=(Raster &&o) { drop(); w = o.w; h = o.h; pitch = o.pitch; scale = o.scale; alpha = o.alpha; px = o.px; o.px = nullptr; o.w = o.h = 0; return *this; } ~Raster() { drop(); }
  void drop() { if (px) VirtualFree(px, 0, MEM_RELEASE); px = nullptr; w = h = 0; } bool make(int W_, int H_, int padW = 0, int padH = 0); explicit operator bool() const { return px; } uint8_t *row(int y) const { return px + (size_t)y * pitch; }
};
/// What the file says about itself.
struct Head { int w = 0, h = 0; Ori ori; bool alpha = false; Bytes icc; wstring profile; int frames = 1; bool thumbOnly = false; };
/// The picture on the card: all its sizes, cut into tiles when it is larger than the card allows.
struct Tex { Ref<ID3D11ShaderResourceView> v; int w = 0, h = 0, tile = 0, cols = 1, levels = 1; double scale = 1; size_t bytes = 0; explicit operator bool() const { return (bool)v; } };
struct Hist { uint32_t r[256] = {}, g[256] = {}, b[256] = {}; uint32_t most = 1; };
using Lut = Ref<ID3D11ShaderResourceView>;

/// The way of a large photo to the card, strip after strip while it is being read: its pixels are never in memory all at once.
void letGo(size_t bytes);  // the window tells the driver to give freed textures back
struct Into {
  double need = 1; Tex full; Raster small; Hist hist; bool used = false, alpha = false, direct = false; /* to the card at once, not first the size of the screen */ static bool wait(int64_t n) { return n > 24000000; } bool begin(int w, int h); bool add(Raster &strip, int y, int rows); bool end(); static const int S = 256;
 private: Ref<ID3D11Texture2D> x; int w = 0, h = 0, n = 0, keep = 0, step = 1; vector<Raster> lv;
};

struct Film {  // a moving picture
  Ref<IWICBitmapDecoder> dec; vector<uint8_t> bytes; int w = 0, h = 0, n = 0, at = 0; Raster canvas; struct { int x, y, w, h, way; } was{}; vector<uint8_t> under; vector<int> waits; bool woven = false; /* the decoder of WebP lays the frames together itself */
  bool open(const wstring &path); bool next(Raster &out, int &ms);
};

void split(int n, int least, const std::function<void(int, int)> &f);  // rows shared among the cores
/// need = how many photo pixels per file pixel are wanted (0..1). whole says that nothing better can be read.
/// passing = only a neighbour: read in strips and made small on the way, so that the whole of it is never in memory.
namespace exif { vector<uint8_t> of(const wstring &path, int w, int h); bool put(const wstring &file, const vector<uint8_t> &block, const wstring &png); }
bool readPicture(const wstring &path, double needW, double needH, bool full, Head &head, Raster &out, bool &whole, const Stop *stop, bool passing = false, struct Into *into = nullptr);
extern void (*enter)(int64_t bytes, const Stop *stop);  // asked before much memory is taken: large photos wait for each other
bool readPsd(const wstring &path, double needW, double needH, bool full, Head &head, Raster &out, bool &whole, const Stop *stop, bool passing = false, struct Into *into = nullptr); bool resized(Raster &r, double scale); bool psdLayers(const uint8_t *p, uint64_t from, uint64_t to, bool big, int w, int h, int depth, int mode, int cut, Raster &out, const Stop *stop);
Tex toCard(Raster &r, bool consume = true); Raster halved(const Raster &a); void count(const Raster &r, Hist &h);
Pixels shellThumb(const wstring &path, int size, bool cachedOnly); Pixels shrink(const Raster &r, const Ori &o, int size);
Lut lutFor(const Bytes &icc, const wstring &monitor); void toSrgb(Raster &r, const Bytes &icc); wstring profileName(const Bytes &icc);
bool turnedTif(const wstring &path); bool isPicture(const wchar_t *name); vector<wstring> allFormats(); wstring extOf(const wstring &path);
extern int tileLimit;  // the largest side one texture may have
#ifndef __IWICBitmapSourceTransform_INTERFACE_DEFINED__
struct IWICBitmapSourceTransform : IUnknown {
  virtual HRESULT STDMETHODCALLTYPE CopyPixels(const WICRect *r, UINT w, UINT h, WICPixelFormatGUID *f, WICBitmapTransformOptions o, UINT line, UINT size, BYTE *p) = 0;
  virtual HRESULT STDMETHODCALLTYPE GetClosestSize(UINT *w, UINT *h) = 0; virtual HRESULT STDMETHODCALLTYPE GetClosestPixelFormat(WICPixelFormatGUID *f) = 0; virtual HRESULT STDMETHODCALLTYPE DoesSupportTransform(WICBitmapTransformOptions o, BOOL *yes) = 0;
};
__CRT_UUID_DECL(IWICBitmapSourceTransform, 0x3B16811B, 0x6A43, 0x4ec9, 0xB7, 0x13, 0x3D, 0x5A, 0x0C, 0x13, 0xB9, 0x40)
#endif
#ifndef __IWICMetadataBlockReader_INTERFACE_DEFINED__
struct IWICMetadataBlockReader : IUnknown { virtual HRESULT STDMETHODCALLTYPE GetContainerFormat(GUID *g) = 0; virtual HRESULT STDMETHODCALLTYPE GetCount(UINT *n) = 0; virtual HRESULT STDMETHODCALLTYPE GetReaderByIndex(UINT i, IUnknown **r) = 0; virtual HRESULT STDMETHODCALLTYPE GetEnumerator(IEnumUnknown **e) = 0; };
struct IWICMetadataBlockWriter : IWICMetadataBlockReader { virtual HRESULT STDMETHODCALLTYPE InitializeFromBlockReader(IWICMetadataBlockReader *r) = 0; };
__CRT_UUID_DECL(IWICMetadataBlockReader, 0xFEAA2A8D, 0xB3F3, 0x43E4, 0xB2, 0x5C, 0xD1, 0xDE, 0x99, 0x0A, 0x1A, 0xE1)
__CRT_UUID_DECL(IWICMetadataBlockWriter, 0x08FB9676, 0xB444, 0x41E8, 0x8D, 0xBE, 0x6A, 0x53, 0xA5, 0x42, 0xBF, 0xF1)
#endif
