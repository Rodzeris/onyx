/* onyx-window: one window of another program, live, in a tab of Onyx Code.
   The window itself lies exactly behind the editor, under the place where the tab shows its picture. When the hand goes there, the window is lifted
   in front of the editor: clicks, keys, menus and dragging are the app's own, and nothing is copied. When the hand leaves, the tab shows the picture again.
     onyx-window list <pid of the editor>          the windows there are, as JSON
     onyx-window show <window> <pid of the editor> the picture goes out, orders come in, a line each
     onyx-window wait <pid of the editor> <folder> [all]   the next window of what was started: "pid <number>" comes in as soon as it is known
     onyx-window back <window> <placement>         a window goes back where it was, after a helper that was killed */
#include <windows.h>
#include <dwmapi.h>
#include <d3d11.h>
#include <dxgi1_2.h>
#include <wincodec.h>
#include <shellapi.h>
#include <tlhelp32.h>
#include <roapi.h>
#include <winstring.h>
#include <windows.graphics.capture.h>
#include <windows.graphics.capture.interop.h>
#include <windows.graphics.directx.direct3d11.interop.h>
#include <io.h>
#include <fcntl.h>
#include <cstdio>
#include <cstdint>
#include <string>
#include <vector>
#include <map>
#include <deque>
#include <mutex>
#include <thread>
#include <atomic>
#include <algorithm>
using std::string; using std::wstring; using std::vector;
namespace gc = ABI::Windows::Graphics::Capture; namespace gd = ABI::Windows::Graphics::DirectX; namespace g3 = ABI::Windows::Graphics::DirectX::Direct3D11;
using Access = ::Windows::Graphics::DirectX::Direct3D11::IDirect3DDxgiInterfaceAccess; using Pool = gc::IDirect3D11CaptureFramePool; using Arrived = ABI::Windows::Foundation::ITypedEventHandler<gc::Direct3D11CaptureFramePool *, IInspectable *>;

template <class T> struct Ref { T *p = nullptr; Ref() = default; Ref(const Ref &) = delete; Ref &operator=(const Ref &) = delete; ~Ref() { drop(); } void drop() { if (p) { T *q = p; p = nullptr; q->Release(); } } T **out() { drop(); return &p; } T *operator->() const { return p; } operator T *() const { return p; } void take(Ref &o) { drop(); p = o.p; o.p = nullptr; } };
template <class T, class U> bool as(U *u, Ref<T> &t) { return u && SUCCEEDED(u->QueryInterface(__uuidof(T), (void **)t.out())); }
static double now() { static LARGE_INTEGER f; if (!f.QuadPart) QueryPerformanceFrequency(&f); LARGE_INTEGER t; QueryPerformanceCounter(&t); return t.QuadPart * 1000.0 / f.QuadPart; }

/* ---- words out ---- */
static string utf8(const wstring &w) { string s(WideCharToMultiByte(CP_UTF8, 0, w.data(), (int)w.size(), nullptr, 0, nullptr, nullptr), 0); WideCharToMultiByte(CP_UTF8, 0, w.data(), (int)w.size(), s.data(), (int)s.size(), nullptr, nullptr); return s; }
static string quote(const wstring &w) { string o = "\""; for (char c : utf8(w)) { if (c == '"' || c == '\\') { o += '\\'; o += c; } else if ((unsigned char)c < 32) { char b[8]; snprintf(b, 8, "\\u%04x", c); o += b; } else o += c; } return o + "\""; }
static void write(const void *d, size_t n) { const char *p = (const char *)d; while (n) { int k = _write(1, p, (unsigned)std::min<size_t>(n, 1 << 20)); if (k <= 0) ExitProcess(0); p += k; n -= k; } }
static void part(char kind, const string &head, const void *body = nullptr, size_t n = 0) { uint32_t len = (uint32_t)(1 + head.size() + n); write(&len, 4); write(&kind, 1); write(head.data(), head.size()); if (n) write(body, n); }
static void say(const string &json) { part('j', json); }

/* ---- what a window is ---- */
static wstring textOf(HWND h) { wchar_t b[512]; int n = InternalGetWindowText(h, b, 512); return wstring(b, std::max(0, n)); }
static wstring classOf(HWND h) { wchar_t b[128]; int n = GetClassNameW(h, b, 128); return wstring(b, std::max(0, n)); }
static DWORD pidOf(HWND h) { DWORD p = 0; GetWindowThreadProcessId(h, &p); return p; }
static wstring fileOf(DWORD pid) { HANDLE p = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, FALSE, pid); wchar_t b[1024]; DWORD n = 1024; if (!p || !QueryFullProcessImageNameW(p, 0, b, &n)) n = 0; if (p) CloseHandle(p); return wstring(b, n); }
// a program that runs as administrator cannot be moved by one that does not
static bool above(DWORD pid) { auto high = [](HANDLE p) { HANDLE t; TOKEN_ELEVATION e{}; DWORD n; bool r = false; if (p && OpenProcessToken(p, TOKEN_QUERY, &t)) { r = GetTokenInformation(t, TokenElevation, &e, sizeof e, &n) && e.TokenIsElevated; CloseHandle(t); } else r = true; return r; }; if (high(GetCurrentProcess())) return false; HANDLE p = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, FALSE, pid); bool r = high(p); if (p) CloseHandle(p); return r; }
static RECT frameOf(HWND h) { RECT r{}; if (FAILED(DwmGetWindowAttribute(h, DWMWA_EXTENDED_FRAME_BOUNDS, &r, sizeof r)) || r.right <= r.left) GetWindowRect(h, &r); return r; }
static bool cloaked(HWND h) { DWORD c = 0; DwmGetWindowAttribute(h, DWMWA_CLOAKED, &c, sizeof c); return c != 0; }
static HWND rootOf(HWND h) { return h ? GetAncestor(h, GA_ROOT) : nullptr; }

/* ---- pictures ---- */
static IWICImagingFactory *wic() { static IWICImagingFactory *f = nullptr; if (!f) CoCreateInstance(CLSID_WICImagingFactory, nullptr, CLSCTX_INPROC_SERVER, __uuidof(IWICImagingFactory), (void **)&f); return f; }
static vector<uint8_t> pack(const uint8_t *px, UINT w, UINT h, UINT stride, bool png, float quality = .86f) {
  vector<uint8_t> out; Ref<IStream> s; Ref<IWICBitmapEncoder> e; Ref<IWICBitmapFrameEncode> f; Ref<IPropertyBag2> b; if (!wic() || FAILED(CreateStreamOnHGlobal(nullptr, TRUE, s.out())) || FAILED(wic()->CreateEncoder(png ? GUID_ContainerFormatPng : GUID_ContainerFormatJpeg, nullptr, e.out())) || FAILED(e->Initialize(s, WICBitmapEncoderNoCache)) || FAILED(e->CreateNewFrame(f.out(), b.out()))) return out;
  PROPBAG2 o{}; VARIANT v; VariantInit(&v); if (png) { o.pstrName = (LPOLESTR)L"FilterOption"; v.vt = VT_UI1; v.bVal = WICPngFilterSub; } else { o.pstrName = (LPOLESTR)L"ImageQuality"; v.vt = VT_R4; v.fltVal = quality; } b->Write(1, &o, &v);
  WICPixelFormatGUID k = png ? GUID_WICPixelFormat32bppBGRA : GUID_WICPixelFormat24bppBGR; if (FAILED(f->Initialize(b)) || FAILED(f->SetSize(w, h)) || FAILED(f->SetPixelFormat(&k)) || FAILED(f->WritePixels(h, stride, stride * h, (BYTE *)px)) || FAILED(f->Commit()) || FAILED(e->Commit())) return out;
  HGLOBAL g; if (FAILED(GetHGlobalFromStream(s, &g))) return out; STATSTG t{}; s->Stat(&t, STATFLAG_NONAME); const uint8_t *p = (const uint8_t *)GlobalLock(g); out.assign(p, p + t.cbSize.QuadPart); GlobalUnlock(g); return out;
}
static string base64(const vector<uint8_t> &d) { static const char *A = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/"; string o; for (size_t i = 0; i < d.size(); i += 3) { uint32_t v = d[i] << 16 | (i + 1 < d.size() ? d[i + 1] : 0) << 8 | (i + 2 < d.size() ? d[i + 2] : 0); o += A[v >> 18]; o += A[v >> 12 & 63]; o += i + 1 < d.size() ? A[v >> 6 & 63] : '='; o += i + 2 < d.size() ? A[v & 63] : '='; } return o; }
static string iconOf(HWND h, const wstring &file) {
  HICON i = nullptr; bool mine = false; DWORD_PTR r = 0; for (WPARAM w : { (WPARAM)ICON_BIG, (WPARAM)ICON_SMALL2 }) if (!i && SendMessageTimeoutW(h, WM_GETICON, w, 0, SMTO_ABORTIFHUNG | SMTO_BLOCK, 60, &r)) i = (HICON)r;
  if (!i) i = (HICON)GetClassLongPtrW(h, GCLP_HICON); if (!i && !file.empty()) { SHFILEINFOW s{}; if (SHGetFileInfoW(file.c_str(), 0, &s, sizeof s, SHGFI_ICON | SHGFI_LARGEICON)) { i = s.hIcon; mine = true; } } if (!i) return "";
  const int N = 40; BITMAPINFO b{}; b.bmiHeader = { sizeof(BITMAPINFOHEADER), N, -N, 1, 32, BI_RGB }; uint32_t *px = nullptr; HDC dc = CreateCompatibleDC(nullptr); HBITMAP m = CreateDIBSection(dc, &b, DIB_RGB_COLORS, (void **)&px, nullptr, 0); HGDIOBJ was = SelectObject(dc, m); vector<uint8_t> out;
  if (px) { DrawIconEx(dc, 0, 0, i, N, N, 0, nullptr, DI_NORMAL); GdiFlush(); bool any = false; for (int k = 0; k < N * N; k++) any |= px[k] >> 24 != 0; if (!any) for (int k = 0; k < N * N; k++) if (px[k]) px[k] |= 0xff000000; out = pack((uint8_t *)px, N, N, N * 4, true); } SelectObject(dc, was); DeleteObject(m); DeleteDC(dc); if (mine) DestroyIcon(i); return base64(out);
}

/* ---- the list ---- */
struct Found { DWORD editor; vector<HWND> all; };
static bool worth(HWND h, DWORD editor) {
  if (!IsWindowVisible(h) || cloaked(h) || GetWindow(h, GW_OWNER)) return false; LONG_PTR ex = GetWindowLongPtrW(h, GWL_EXSTYLE); if (ex & (WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE)) return false; if (textOf(h).empty() || pidOf(h) == editor) return false;
  wstring c = classOf(h); if (c == L"Progman" || c == L"WorkerW" || c == L"Shell_TrayWnd" || c == L"Windows.UI.Core.CoreWindow") return false; RECT r; GetWindowRect(h, &r); return IsIconic(h) || (r.right - r.left > 60 && r.bottom - r.top > 40);
}
static std::map<DWORD, DWORD> parents() { std::map<DWORD, DWORD> up; if (HANDLE s = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0); s != INVALID_HANDLE_VALUE) { PROCESSENTRY32W e{ sizeof e }; for (BOOL k = Process32FirstW(s, &e); k; k = Process32NextW(s, &e)) up[e.th32ProcessID] = e.th32ParentProcessID; CloseHandle(s); } return up; }
static vector<HWND> windows(DWORD editor) { Found f{ editor, {} }; EnumWindows([](HWND h, LPARAM l) -> BOOL { Found &f = *(Found *)l; if (worth(h, f.editor)) f.all.push_back(h); return TRUE; }, (LPARAM)&f); return f.all; }
static int list(DWORD editor) {
  Found f{ editor, windows(editor) }; std::map<DWORD, DWORD> up = parents();
  string o = "["; for (HWND h : f.all) { DWORD p = pidOf(h); wstring file = fileOf(p); char b[128]; snprintf(b, 128, "%s{\"window\":\"%llu\",\"pid\":%lu,\"small\":%s,\"high\":%s,\"title\":", o.size() > 1 ? "," : "", (unsigned long long)h, p, IsIconic(h) ? "true" : "false", above(p) ? "true" : "false"); o += b; o += quote(textOf(h)) + ",\"file\":" + quote(file) + ",\"icon\":\"" + iconOf(h, file) + "\",\"line\":["; for (int i = 0; i < 8 && up.count(p) && up[p]; i++) { p = up[p]; o += (i ? "," : "") + std::to_string(p); } o += "]}"; } o += "]"; write(o.data(), o.size()); return 0;
}

/* ---- the live window ---- */
enum State { Behind, Front, Out, Small, Large }; // behind the editor, lifted, on its own, minimised, as large as the screen
static const char *NAMES[] = { "in", "front", "out", "small", "large" };
static HWND app, editor; static DWORD appPid, editorPid; static HANDLE process; static State state = Behind; static bool shown = false, fill = true, followed = false; static WINDOWPLACEMENT before{ sizeof before }; static bool given = false;
static POINT origin{ LONG_MIN, 0 }; static SIZE room{}; static double leftAt = 0, putAt = 0, lifted = 0; static bool barred = false, going = false; static RECT placed{}; static bool held = false;
static HANDLE frameEv, lineEv; static std::mutex lock; static std::deque<string> lines; static std::atomic<bool> over{ false };

static ID3D11Device *dev; static ID3D11DeviceContext *ctx; static Ref<g3::IDirect3DDevice> wdev; static Ref<gc::IGraphicsCaptureItem> item; static Ref<Pool> pool; static Ref<gc::IGraphicsCaptureSession> session; static ABI::Windows::Graphics::SizeInt32 poolSize; static Ref<gc::IDirect3D11CaptureFrame> latest; static bool fresh = false; static ABI::Windows::Graphics::SizeInt32 content; static double grewAt = 0;
static Ref<ID3D11Texture2D> stage; static UINT stW = 0, stH = 0;
struct Handler : Arrived { LONG n = 1; HRESULT STDMETHODCALLTYPE QueryInterface(REFIID r, void **o) override { if (r == __uuidof(IUnknown) || r == __uuidof(IAgileObject) || r == __uuidof(Arrived)) { *o = this; AddRef(); return S_OK; } *o = nullptr; return E_NOINTERFACE; } ULONG STDMETHODCALLTYPE AddRef() override { return InterlockedIncrement(&n); } ULONG STDMETHODCALLTYPE Release() override { return InterlockedDecrement(&n); } HRESULT STDMETHODCALLTYPE Invoke(Pool *, IInspectable *) override { SetEvent(frameEv); return S_OK; } } static handler;
MIDL_INTERFACE("67c0ea62-1f85-5061-925a-239be0ac09cb") Paced : public IInspectable { public: virtual HRESULT STDMETHODCALLTYPE get(ABI::Windows::Foundation::TimeSpan *) = 0; virtual HRESULT STDMETHODCALLTYPE put(ABI::Windows::Foundation::TimeSpan) = 0; };
__CRT_UUID_DECL(Paced, 0x67c0ea62, 0x1f85, 0x5061, 0x92, 0x5a, 0x23, 0x9b, 0xe0, 0xac, 0x09, 0xcb)

template <class T> static bool factory(const wchar_t *name, Ref<T> &t) { HSTRING s; WindowsCreateString(name, (UINT32)wcslen(name), &s); HRESULT r = RoGetActivationFactory(s, __uuidof(T), (void **)t.out()); WindowsDeleteString(s); return SUCCEEDED(r); }
static bool card() {
  if (dev) return true; UINT fl = D3D11_CREATE_DEVICE_BGRA_SUPPORT; if (FAILED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_HARDWARE, nullptr, fl, nullptr, 0, D3D11_SDK_VERSION, &dev, nullptr, &ctx)) && FAILED(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_WARP, nullptr, fl, nullptr, 0, D3D11_SDK_VERSION, &dev, nullptr, &ctx))) return false;
  Ref<IDXGIDevice> d; Ref<IInspectable> i; if (!as(dev, d) || FAILED(CreateDirect3D11DeviceFromDXGIDevice(d, i.out()))) return false; Ref<IDXGIDevice1> d1; if (as(dev, d1)) d1->SetMaximumFrameLatency(1); return as<g3::IDirect3DDevice>(i.p, wdev);
}
static void unwatch() { latest.drop(); fresh = false; Ref<ABI::Windows::Foundation::IClosable> c; if (as(session.p, c)) c->Close(); session.drop(); if (as(pool.p, c)) c->Close(); pool.drop(); item.drop(); }
static bool watch() {
  if (session) return true; Ref<IGraphicsCaptureItemInterop> io; Ref<gc::IDirect3D11CaptureFramePoolStatics2> ps; if (!card() || !factory(RuntimeClass_Windows_Graphics_Capture_GraphicsCaptureItem, io) || !factory(RuntimeClass_Windows_Graphics_Capture_Direct3D11CaptureFramePool, ps)) return false;
  if (FAILED(io->CreateForWindow(app, __uuidof(gc::IGraphicsCaptureItem), (void **)item.out())) || FAILED(item->get_Size(&poolSize))) return false; poolSize.Width = std::max(1, (int)poolSize.Width); poolSize.Height = std::max(1, (int)poolSize.Height); content = poolSize; grewAt = 0;
  if (FAILED(ps->CreateFreeThreaded(wdev, gd::DirectXPixelFormat_B8G8R8A8UIntNormalized, 2, poolSize, pool.out()))) return false; EventRegistrationToken t; pool->add_FrameArrived(&handler, &t); if (FAILED(pool->CreateCaptureSession(item, session.out()))) return false;
  Ref<gc::IGraphicsCaptureSession2> s2; if (as(session.p, s2)) s2->put_IsCursorCaptureEnabled(false); Ref<gc::IGraphicsCaptureSession3> s3; if (as(session.p, s3)) s3->put_IsBorderRequired(false); Ref<Paced> s5; if (as(session.p, s5)) s5->put({ 330000 }); return SUCCEEDED(session->StartCapture());
}
// only the newest picture is kept: the last one there is must be the last one shown
static void drain() {
  if (!pool) return; for (;;) { Ref<gc::IDirect3D11CaptureFrame> f; if (FAILED(pool->TryGetNextFrame(f.out())) || !f) break; ABI::Windows::Graphics::SizeInt32 s; f->get_ContentSize(&s); if (s.Width < 1 || s.Height < 1) continue; if (s.Width > poolSize.Width || s.Height > poolSize.Height) { poolSize = { std::max(s.Width, poolSize.Width), std::max(s.Height, poolSize.Height) }; latest.drop(); f.drop(); fresh = false; grewAt = now(); pool->Recreate(wdev, gd::DirectXPixelFormat_B8G8R8A8UIntNormalized, 2, poolSize); continue; } content = s; grewAt = 0; latest.take(f); fresh = true; }
}

/* what the tab has: only squares that differ go out. A few as they are, many as a JPEG, and once it is calm the exact picture follows */
static const int T = 64; static vector<uint32_t> last; static int LW = 0, LH = 0; static vector<uint8_t> rough; static bool anyRough = false; static int inFlight = 0; static double sentAt = 0, calmAt = 0;
static inline uint32_t turn(uint32_t p) { uint32_t a = p >> 24; if (a != 255 && a) { auto f = [&](uint32_t c) { return std::min(255u, c * 255 / a); }; p = a << 24 | f(p >> 16 & 255) << 16 | f(p >> 8 & 255) << 8 | f(p & 255); } return (p & 0xff00ff00) | (p & 255) << 16 | (p >> 16 & 255); }
struct Box { int x, y, w, h; };
static void put32(string &s, uint32_t v) { s.append((char *)&v, 4); }
static void squares(const vector<Box> &b, int how) { // 0 as it is, 1 JPEG, 2 PNG
  string out; put32(out, LW); put32(out, LH); put32(out, (uint32_t)b.size()); for (const Box &q : b) {
    vector<uint8_t> d; if (how == 0) { d.resize((size_t)q.w * q.h * 4); uint32_t *o = (uint32_t *)d.data(); for (int y = 0; y < q.h; y++) { const uint32_t *p = &last[(size_t)(q.y + y) * LW + q.x]; for (int x = 0; x < q.w; x++) *o++ = turn(p[x]); } }
    else if (how == 1) { UINT st = (q.w * 3 + 3) & ~3u; vector<uint8_t> t((size_t)st * q.h); for (int y = 0; y < q.h; y++) { const uint32_t *p = &last[(size_t)(q.y + y) * LW + q.x]; uint8_t *o = &t[(size_t)y * st]; for (int x = 0; x < q.w; x++) { uint32_t v = p[x]; *o++ = v; *o++ = v >> 8; *o++ = v >> 16; } } d = pack(t.data(), q.w, q.h, st, false); }
    else { vector<uint32_t> t((size_t)q.w * q.h); for (int y = 0; y < q.h; y++) for (int x = 0; x < q.w; x++) { uint32_t v = turn(last[(size_t)(q.y + y) * LW + q.x + x]); t[(size_t)y * q.w + x] = (v & 0xff00ff00) | (v & 255) << 16 | (v >> 16 & 255); } d = pack((uint8_t *)t.data(), q.w, q.h, q.w * 4, true); }
    for (uint32_t v : { (uint32_t)q.x, (uint32_t)q.y, (uint32_t)q.w, (uint32_t)q.h, (uint32_t)how, (uint32_t)d.size() }) put32(out, v); out.append((char *)d.data(), d.size()); out.append((4 - d.size() % 4) % 4, 0); }
  part('p', string(3, 0), out.data(), out.size()); inFlight++; sentAt = now();
}
static Box around(const vector<uint8_t> &m, int nx, int ny) { int a = nx, b = ny, c = -1, d = -1; for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) if (m[y * nx + x]) { a = std::min(a, x); b = std::min(b, y); c = std::max(c, x); d = std::max(d, y); } if (c < 0) return {}; return { a * T, b * T, std::min(LW, (c + 1) * T) - a * T, std::min(LH, (d + 1) * T) - b * T }; }
static bool look() { // the newest picture against the last one
  fresh = false; Ref<g3::IDirect3DSurface> s; Ref<Access> a; Ref<ID3D11Texture2D> t; if (!latest || FAILED(latest->get_Surface(s.out())) || !as(s.p, a) || FAILED(a->GetInterface(__uuidof(ID3D11Texture2D), (void **)t.out()))) return false;
  D3D11_TEXTURE2D_DESC d; t->GetDesc(&d); int w = std::min<int>(d.Width, content.Width), h = std::min<int>(d.Height, content.Height); if (stW != d.Width || stH != d.Height || !stage) { D3D11_TEXTURE2D_DESC q = d; q.Usage = D3D11_USAGE_STAGING; q.BindFlags = 0; q.CPUAccessFlags = D3D11_CPU_ACCESS_READ; q.MiscFlags = 0; if (FAILED(dev->CreateTexture2D(&q, nullptr, stage.out()))) return false; stW = d.Width; stH = d.Height; }
  ctx->CopyResource(stage, t); D3D11_MAPPED_SUBRESOURCE m; if (FAILED(ctx->Map(stage, 0, D3D11_MAP_READ, 0, &m))) return false; bool whole = w != LW || h != LH; if (whole) { LW = w; LH = h; last.assign((size_t)w * h, 0); } int nx = (w + T - 1) / T, ny = (h + T - 1) / T; if (whole) { rough.assign(nx * ny, 0); anyRough = false; }
  vector<uint8_t> hit(nx * ny, whole); size_t area = 0; for (int y = 0; y < h; y++) { const uint8_t *p = (const uint8_t *)m.pData + (size_t)y * m.RowPitch; uint32_t *o = &last[(size_t)y * w]; if (!whole && !memcmp(o, p, (size_t)w * 4)) continue; for (int x = 0, i = y / T * nx; x < w; x += T, i++) { int n = std::min(T, w - x) * 4; if (memcmp(o + x, p + x * 4, n)) { hit[i] = 1; memcpy(o + x, p + x * 4, n); } } } ctx->Unmap(stage, 0);
  vector<Box> b; for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) if (hit[y * nx + x]) { int e = x; while (e < nx && hit[y * nx + e]) e++; Box q{ x * T, y * T, std::min(w, e * T) - x * T, std::min(h, (y + 1) * T) - y * T }; area += (size_t)q.w * q.h; if (!b.empty() && b.back().x == q.x && b.back().w == q.w && b.back().y + b.back().h == q.y) b.back().h += q.h; else b.push_back(q); x = e; }
  if (b.empty()) return false; bool few = area < 200000; if (few) { squares(b, 0); for (int i = 0; i < nx * ny; i++) if (hit[i]) rough[i] = 0; } else { squares({ around(hit, nx, ny) }, 1); Box q = around(hit, nx, ny); for (int y = q.y / T; y * T < q.y + q.h; y++) for (int x = q.x / T; x * T < q.x + q.w; x++) rough[y * nx + x] = 1; }
  anyRough = std::any_of(rough.begin(), rough.end(), [](uint8_t v) { return v; }); calmAt = now(); return true;
}
static void sharpen() { int nx = (LW + T - 1) / T, ny = (LH + T - 1) / T; Box b = around(rough, nx, ny); std::fill(rough.begin(), rough.end(), 0); anyRough = false; if (b.w) squares({ b }, 2); }

/* ---- its place ---- */
static void tell(State s, const char *more = "") { state = s; say(string("{\"is\":\"state\",\"state\":\"") + NAMES[s] + "\"" + more + "}"); }
static bool shut(HWND h) { return IsHungAppWindow(h); }
// a window is a little larger than what one sees of it; a minimised one says nothing about that
static RECT rim{}; static bool sleepy = false;
static RECT outer(RECT want) { if (!IsIconic(app) && !IsZoomed(app)) { RECT w, f = frameOf(app); GetWindowRect(app, &w); rim = { f.left - w.left, f.top - w.top, w.right - f.right, w.bottom - f.bottom }; } return { want.left - rim.left, want.top - rim.top, want.right + rim.right, want.bottom + rim.bottom }; }
static void wake() { ShowWindowAsync(app, SW_SHOWNOACTIVATE); for (double t = now(); IsIconic(app) && now() - t < 400;) Sleep(5); }
static vector<HWND> family() { struct S { vector<HWND> v; } s; EnumWindows([](HWND h, LPARAM l) -> BOOL { if (h != app && pidOf(h) == appPid && IsWindowVisible(h) && !cloaked(h)) { HWND o = h; while ((o = GetWindow(o, GW_OWNER)) && o != app) { } if (o == app) ((S *)l)->v.push_back(h); } return TRUE; }, (LPARAM)&s); return s.v; }
static const UINT QUIET = SWP_NOACTIVATE | SWP_ASYNCWINDOWPOS;
static void below() { if (!editor) return; vector<HWND> f = family(); SetWindowPos(app, editor, 0, 0, 0, 0, QUIET | SWP_NOMOVE | SWP_NOSIZE | SWP_NOOWNERZORDER); for (size_t i = f.size(); i--;) SetWindowPos(f[i], editor, 0, 0, 0, 0, QUIET | SWP_NOMOVE | SWP_NOSIZE | SWP_NOOWNERZORDER); }
// right over the editor, not over what lies on top of it
static HWND overEditor() { HWND p = GetWindow(editor, GW_HWNDPREV); while (p && (p == app || pidOf(p) == appPid || !IsWindowVisible(p))) p = GetWindow(p, GW_HWNDPREV); return !p || (GetWindowLongPtrW(p, GWL_EXSTYLE) & WS_EX_TOPMOST) ? HWND_TOP : p; }
static bool isOver() { for (HWND h = app; h; h = GetWindow(h, GW_HWNDNEXT)) if (h == editor) return true; return false; }
static void moveTo(RECT want, HWND z, bool sized) { RECT o = outer(want), w; GetWindowRect(app, &w); UINT f = QUIET | (z ? 0 : SWP_NOZORDER); if (!sized) { o.right = o.left + w.right - w.left; o.bottom = o.top + w.bottom - w.top; f |= SWP_NOSIZE; } placed = want; putAt = now(); if (EqualRect(&o, &w)) f |= SWP_NOMOVE | SWP_NOSIZE; if ((f & SWP_NOMOVE) && !z) return; SetWindowPos(app, z, o.left, o.top, o.right - o.left, o.bottom - o.top, f); }
static HWND findEditor() { HWND f = GetForegroundWindow(); if (pidOf(f) == editorPid) return rootOf(f); struct S { HWND h; } s{}; EnumWindows([](HWND h, LPARAM l) -> BOOL { if (pidOf(h) == editorPid && IsWindowVisible(h) && !GetWindow(h, GW_OWNER) && !textOf(h).empty()) { ((S *)l)->h = h; return FALSE; } return TRUE; }, (LPARAM)&s); return s.h; }
static bool fits(RECT &w, RECT e) { return w.left >= e.left && w.top >= e.top && w.right <= e.right && w.bottom <= e.bottom; }
/* Chromium and what is built on it stop drawing once other windows cover them wholly. Every window has an edge to grab it by that nobody sees:
   while it lies behind, this one looks out under the editor by a hair, and the app goes on. */
static bool chromium() { auto is = [](HWND h) { return classOf(h).rfind(L"Chrome_WidgetWin", 0) == 0; }; if (is(app)) return true; struct S { bool y; } s{}; EnumChildWindows(app, [](HWND h, LPARAM l) -> BOOL { if (classOf(h).rfind(L"Chrome_WidgetWin", 0) == 0) { ((S *)l)->y = true; return FALSE; } return TRUE; }, (LPARAM)&s); return s.y; }
static void peek(RECT &q) { if (!sleepy || rim.bottom < 4) return; RECT e; if (IsZoomed(editor)) { MONITORINFO m{ sizeof m }; GetMonitorInfoW(MonitorFromWindow(editor, MONITOR_DEFAULTTONEAREST), &m); if (m.rcWork.bottom >= m.rcMonitor.bottom) return; e = m.rcWork; } else GetWindowRect(editor, &e); OffsetRect(&q, 0, e.bottom + 2 - (q.bottom + rim.bottom)); }
// under the editor, wholly covered by it
static void settle() {
  if (!editor || !IsWindow(editor)) editor = findEditor(); if (!editor || IsIconic(editor) || state >= Out) return; RECT e = frameOf(editor), f = frameOf(app); int w = fill && room.cx ? room.cx : f.right - f.left, h = fill && room.cy ? room.cy : f.bottom - f.top; RECT q; q.left = origin.x != LONG_MIN ? origin.x : e.right - w - 24; q.top = origin.x != LONG_MIN ? origin.y : e.bottom - h - 48; q.right = q.left + w; q.bottom = q.top + h;
  if (!fits(q, e)) { int dx = std::max(0L, e.left - q.left) - std::max(0L, q.right - e.right), dy = std::max(0L, e.top - q.top) - std::max(0L, q.bottom - e.bottom); OffsetRect(&q, dx, dy); } sleepy = chromium(); outer(q); if (state != Front) peek(q); moveTo(q, state == Front ? nullptr : editor, fill && room.cx);
}
static void take() { // the window comes into the tab
  if (IsIconic(app)) wake(); if (IsZoomed(app)) { WINDOWPLACEMENT p = before; p.showCmd = SW_SHOWNOACTIVATE; p.flags = WPF_ASYNCWINDOWPLACEMENT; SetWindowPlacement(app, &p); for (double t = now(); IsZoomed(app) && now() - t < 400;) Sleep(5); } state = Behind; going = false; settle(); below(); tell(Behind);
}
static void give(bool front) { if (given) return; given = true; if (!IsWindow(app)) return; WINDOWPLACEMENT p = before; p.flags |= WPF_ASYNCWINDOWPLACEMENT; if (p.showCmd == SW_SHOWNORMAL) p.showCmd = SW_SHOWNOACTIVATE; if (front && p.showCmd == SW_SHOWMINIMIZED) p.showCmd = SW_SHOWNOACTIVATE; SetWindowPlacement(app, &p); if (front) { SetWindowPos(app, HWND_TOP, 0, 0, 0, 0, QUIET | SWP_NOMOVE | SWP_NOSIZE); SetForegroundWindow(app); } }
static bool pressed() { return ((GetAsyncKeyState(VK_LBUTTON) | GetAsyncKeyState(VK_RBUTTON) | GetAsyncKeyState(VK_MBUTTON)) & 0x8000) != 0; }
static bool lift(int button, RECT want) {
  if (state != Behind || !editor) return false; if (shut(app)) { say("{\"is\":\"hung\"}"); return false; } HWND z = overEditor(); moveTo(want, z, false); vector<HWND> f = family(); for (size_t i = f.size(); i--;) SetWindowPos(f[i], overEditor(), 0, 0, 0, 0, QUIET | SWP_NOMOVE | SWP_NOSIZE | SWP_NOOWNERZORDER); double t = now(); while (!isOver() && now() - t < 120) Sleep(2);
  if (!isOver()) { SetWindowPos(app, HWND_TOPMOST, 0, 0, 0, 0, QUIET | SWP_NOMOVE | SWP_NOSIZE); SetWindowPos(app, HWND_NOTOPMOST, 0, 0, 0, 0, QUIET | SWP_NOMOVE | SWP_NOSIZE); t = now(); while (!isOver() && now() - t < 120) Sleep(2); if (!isOver()) return false; }
  state = Front; going = false; leftAt = 0; barred = false; lifted = now(); say("{\"is\":\"state\",\"state\":\"front\"}");
  if (button) { POINT c; GetCursorPos(&c); t = now(); while (pidOf(WindowFromPoint(c)) != appPid && now() - t < 80) Sleep(2); // the press went to the editor: it is given to the app instead
    if (pidOf(WindowFromPoint(c)) == appPid) { bool sw = GetSystemMetrics(SM_SWAPBUTTON); int b = button == 1 ? (sw ? 2 : 1) : button == 2 ? (sw ? 1 : 2) : 3; DWORD dn = b == 1 ? MOUSEEVENTF_LEFTDOWN : b == 2 ? MOUSEEVENTF_RIGHTDOWN : MOUSEEVENTF_MIDDLEDOWN, up = dn << 1; int vk = b == 1 ? VK_LBUTTON : b == 2 ? VK_RBUTTON : VK_MBUTTON; bool still = GetAsyncKeyState(vk) & 0x8000; INPUT i[2]{}; i[0].type = i[1].type = INPUT_MOUSE; i[0].mi.dwFlags = still ? up : dn; i[1].mi.dwFlags = still ? dn : up; SendInput(2, i, sizeof(INPUT)); } }
  return true;
}
static void lower() { going = false; if (state != Front) return; state = Behind; below(); if (sleepy) settle(); say(barred ? "{\"is\":\"state\",\"state\":\"in\",\"barred\":true}" : "{\"is\":\"state\",\"state\":\"in\"}"); }
static void leave() { if (state != Front || going) return; going = true; leftAt = now(); drain(); if (!shown || !latest || inFlight || !look()) { if (inFlight == 0 || !shown) lower(); } } // the picture first, then the window goes down
static void hand() { // while it is in front: is the hand still there?
  if (state != Front) return; POINT c; if (!GetCursorPos(&c)) return; HWND fg = GetForegroundWindow(), u = rootOf(WindowFromPoint(c)); RECT f = frameOf(app); bool mine = pidOf(fg) == appPid, held = pressed(), in = PtInRect(&f, c) || pidOf(u) == appPid;
  if (held && mine) followed = true; else if (followed && !held) { followed = false; RECT p = placed; if (!IsZoomed(app) && !IsIconic(app) && (labs(f.left - p.left) > 40 || labs(f.top - p.top) > 40)) return tell(Out); } // dragged away: it is on its own now
  if (rootOf(fg) == editor && now() - lifted > 150 && ((GetAsyncKeyState(VK_CONTROL) | GetAsyncKeyState(VK_MENU) | GetAsyncKeyState(VK_SHIFT) | GetAsyncKeyState(VK_F1)) & 0x8000)) { barred = true; return leave(); } // a command of the editor: what it opens must not lie under the app
  if (held || (mine && !family().empty() && (in || !PtInRect(&f, c)) && GetWindow(app, GW_ENABLEDPOPUP) != app && !IsWindowEnabled(app))) { leftAt = 0; return; } if (in) { leftAt = 0; going = false; return; } if (!leftAt) leftAt = now(); if (now() - leftAt > 50) leave();
}

/* ---- what happens to the windows ---- */
static void CALLBACK happened(HWINEVENTHOOK, DWORD e, HWND h, LONG obj, LONG child, DWORD, DWORD) {
  if (obj != OBJID_WINDOW || child != CHILDID_SELF || !h) return; if (e == EVENT_OBJECT_DESTROY && h == app) { over = true; return; }
  if (h == app && e == EVENT_OBJECT_NAMECHANGE) say("{\"is\":\"title\",\"text\":" + quote(textOf(app)) + "}"); if (h == app && e == EVENT_SYSTEM_FOREGROUND && state == Behind) { if (!shown) say("{\"is\":\"wanted\"}"); if (editor && !IsIconic(editor)) { SetWindowPos(editor, HWND_TOP, 0, 0, 0, 0, QUIET | SWP_NOMOVE | SWP_NOSIZE); below(); } else if (editor && IsIconic(editor)) ShowWindowAsync(editor, SW_SHOWNOACTIVATE); }
  if (h == app && e == EVENT_OBJECT_LOCATIONCHANGE && now() - putAt > 400) { if (IsIconic(app)) { if (state != Small && editor && !IsIconic(editor)) { unwatch(); tell(Small); } } else if (IsZoomed(app)) { if (state != Large) tell(Large); } else if (state == Small || state == Large) { take(); } }
  if (h == editor && (e == EVENT_OBJECT_LOCATIONCHANGE)) { if (IsIconic(editor)) { if (state <= Front && !IsIconic(app)) { held = true; state = Behind; putAt = now(); ShowWindowAsync(app, SW_SHOWMINNOACTIVE); } } else if (held) { held = false; putAt = now(); wake(); state = Behind; settle(); below(); } else if (state == Behind) { static RECT was{}; RECT r = frameOf(editor); if (!EqualRect(&r, &was)) { if (origin.x != LONG_MIN && was.right) { origin.x += r.left - was.left; origin.y += r.top - was.top; } was = r; settle(); } } }
}
static void order(const string &l) {
  int a, b, c, d, k, j; if (l == "drawn") { if (inFlight) inFlight--; if (going && !inFlight) lower(); return; }
  if (l == "show") { shown = true; LW = LH = 0; inFlight = 0; if (state <= Front && !watch()) say("{\"is\":\"wrong\",\"text\":\"Windows didn't give a picture of this window.\"}"); if (latest) fresh = true; return; } if (l == "hide") { shown = false; inFlight = 0; if (state == Front) lower(); unwatch(); return; }
  if (sscanf(l.c_str(), "room %d %d %d", &a, &b, &c) == 3) { room = { a, b }; bool was = fill; fill = c != 0; if (was && !fill) { RECT n = before.rcNormalPosition, e = editor ? frameOf(editor) : n; RECT f = frameOf(app); placed = f; RECT q{ f.left, f.top, f.left + std::min(n.right - n.left, e.right - e.left - 40), f.top + std::min(n.bottom - n.top, e.bottom - e.top - 40) }; moveTo(q, nullptr, true); } settle(); return; }
  if (sscanf(l.c_str(), "over %d %d %d %d %d %d", &a, &b, &c, &d, &k, &j) == 6) { // where the picture stands, how large it is shown in thousandths, a button, and where the hand is in the picture
    if (state != Behind) return; POINT p; GetCursorPos(&p); HWND u = rootOf(WindowFromPoint(p)); if (pidOf(u) == editorPid) editor = u; else return; if (abs(a + k - p.x) > 80 || abs(b + j - p.y) > 80) { a = p.x - k; b = p.y - j; } /* screens of different sharpness count differently: the hand itself is the measure then */ RECT f = frameOf(app); int w = f.right - f.left, h = f.bottom - f.top; RECT q; if (c >= 1000) { origin = { a, b }; q = { a, b, a + w, b + h }; } else { double s = c / 1000.0; q.left = p.x - (int)((p.x - a) / s); q.top = p.y - (int)((p.y - b) / s); MONITORINFO m{ sizeof m }; GetMonitorInfoW(MonitorFromPoint(p, MONITOR_DEFAULTTONEAREST), &m); q.left = std::max(m.rcWork.left, std::min(q.left, m.rcWork.right - w)); q.top = std::max(m.rcWork.top, std::min(q.top, m.rcWork.bottom - h)); q.right = q.left + w; q.bottom = q.top + h; } lift(d, q); return; }
  if (l == "calm") { if (state == Front && pidOf(GetForegroundWindow()) != appPid) leave(); return; } if (l == "take") { take(); if (shown) { unwatch(); LW = LH = 0; inFlight = 0; watch(); } return; } if (l == "give") { give(true); return; } if (l == "large") { if (state <= Front) { state = Out; } ShowWindowAsync(app, SW_SHOWMAXIMIZED); SetForegroundWindow(app); return; } if (l == "close") { PostMessageW(app, WM_CLOSE, 0, 0); return; }
  if (l == "picture") { bool own = !session; if (own) watch(); double t = now(); while (now() - t < 600) { drain(); if (latest) break; Sleep(10); } int w = LW, h = LH; vector<uint32_t> keep; keep.swap(last); vector<uint8_t> r; r.swap(rough); bool ar = anyRough; int fl = inFlight; LW = LH = 0; vector<uint8_t> png; // the very newest, whole
    Ref<g3::IDirect3DSurface> s; Ref<Access> ac; Ref<ID3D11Texture2D> tx; if (latest && SUCCEEDED(latest->get_Surface(s.out())) && as(s.p, ac) && SUCCEEDED(ac->GetInterface(__uuidof(ID3D11Texture2D), (void **)tx.out()))) { D3D11_TEXTURE2D_DESC q; tx->GetDesc(&q); q.Usage = D3D11_USAGE_STAGING; q.BindFlags = 0; q.CPUAccessFlags = D3D11_CPU_ACCESS_READ; q.MiscFlags = 0; Ref<ID3D11Texture2D> st; if (SUCCEEDED(dev->CreateTexture2D(&q, nullptr, st.out()))) { ctx->CopyResource(st, tx); D3D11_MAPPED_SUBRESOURCE m; if (SUCCEEDED(ctx->Map(st, 0, D3D11_MAP_READ, 0, &m))) { int W = std::min<int>(q.Width, content.Width), H = std::min<int>(q.Height, content.Height); vector<uint32_t> o((size_t)W * H); for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { uint32_t v = turn(((uint32_t *)((uint8_t *)m.pData + (size_t)y * m.RowPitch))[x]); o[(size_t)y * W + x] = (v & 0xff00ff00) | (v & 255) << 16 | (v >> 16 & 255); } ctx->Unmap(st, 0); png = pack((uint8_t *)o.data(), W, H, W * 4, true); } } }
    LW = w; LH = h; last.swap(keep); rough.swap(r); anyRough = ar; inFlight = fl; part('i', string(3, 0), png.data(), png.size()); if (own) unwatch(); return; }
}
/* ---- the next window of what was started ---- */
static HANDLE stirred;
static void CALLBACK stir(HWINEVENTHOOK, DWORD, HWND, LONG obj, LONG child, DWORD, DWORD) { if (obj == OBJID_WINDOW && child == CHILDID_SELF) SetEvent(stirred); }
static void listen() { lineEv = CreateEventW(nullptr, FALSE, FALSE, nullptr); std::thread([] { string s; char c[4096]; for (;;) { int n = _read(0, c, sizeof c); if (n <= 0) break; for (int i = 0; i < n; i++) if (c[i] == '\n') { std::lock_guard<std::mutex> g(lock); lines.push_back(s); s.clear(); } else if (c[i] != '\r') s += c[i]; SetEvent(lineEv); } { std::lock_guard<std::mutex> g(lock); lines.push_back("end"); } SetEvent(lineEv); }).detach(); }
static bool next(string &l) { std::lock_guard<std::mutex> g(lock); if (lines.empty()) return false; l = lines.front(); lines.pop_front(); return true; }
static int wait(DWORD ed, wstring dir, bool all) {
  vector<HWND> before; if (!all) before = windows(ed); DWORD root = 0; stirred = CreateEventW(nullptr, FALSE, TRUE, nullptr); listen(); if (!dir.empty() && dir.back() != L'\\') dir += L'\\'; const DWORD F = WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS; SetWinEventHook(EVENT_OBJECT_SHOW, EVENT_OBJECT_SHOW, nullptr, stir, 0, 0, F); SetWinEventHook(EVENT_OBJECT_NAMECHANGE, EVENT_OBJECT_NAMECHANGE, nullptr, stir, 0, 0, F); say("{\"is\":\"ready\"}");
  for (HANDLE hs[] = { stirred, lineEv };;) {
    DWORD r = MsgWaitForMultipleObjectsEx(2, hs, 2000, QS_ALLINPUT, MWMO_INPUTAVAILABLE); MSG m; while (PeekMessageW(&m, nullptr, 0, 0, PM_REMOVE)) DispatchMessageW(&m); string l; while (next(l)) { if (l == "end") return 0; if (!l.rfind("pid ", 0)) { root = strtoul(l.c_str() + 4, nullptr, 10); SetEvent(stirred); } } if (r != WAIT_OBJECT_0 && r != WAIT_TIMEOUT) continue;
    std::map<DWORD, DWORD> up; for (HWND h : windows(ed)) { if (IsIconic(h) || std::find(before.begin(), before.end(), h) != before.end()) continue; DWORD p = pidOf(h); wstring f = fileOf(p); bool mine = !dir.empty() && f.size() > dir.size() && CompareStringOrdinal(f.c_str(), (int)dir.size(), dir.c_str(), (int)dir.size(), TRUE) == CSTR_EQUAL;
      if (!mine && root) { if (up.empty()) up = parents(); DWORD q = p; for (int i = 0; i < 9 && q && !mine; i++) { mine = q == root; auto k = up.find(q); q = k == up.end() ? 0 : k->second; } } if (!mine) continue;
      char b[96]; snprintf(b, 96, "{\"is\":\"found\",\"window\":\"%llu\",\"pid\":%lu,\"title\":", (unsigned long long)h, p); say(b + quote(textOf(h)) + ",\"file\":" + quote(f) + "}"); return 0; } Sleep(25);
  }
}
// a window that was just born has taken the keys: they go back to the editor, where somebody is writing
static void keysBack() { if (!editor || pidOf(GetForegroundWindow()) != appPid) return; INPUT i{}; i.type = INPUT_MOUSE; SendInput(1, &i, sizeof i); SetForegroundWindow(editor); }
static int show(HWND h, DWORD ed, bool young) {
  app = h; editorPid = ed; appPid = pidOf(app); if (!IsWindow(app) || !appPid) { say("{\"is\":\"gone\"}"); return 0; } if (above(appPid)) { say("{\"is\":\"wrong\",\"text\":\"This app runs as administrator. Onyx Code would have to run as administrator too.\"}"); return 0; }
  process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION | SYNCHRONIZE, FALSE, appPid); GetWindowPlacement(app, &before); editor = findEditor(); frameEv = CreateEventW(nullptr, FALSE, FALSE, nullptr);
  { char b[256]; RECT r = before.rcNormalPosition; snprintf(b, 256, "{\"is\":\"before\",\"was\":\"%u,%ld,%ld,%ld,%ld\",\"dpi\":%u,\"pid\":%lu,\"title\":", before.showCmd, r.left, r.top, r.right, r.bottom, GetDpiForWindow(app), appPid); say(b + quote(textOf(app)) + ",\"file\":" + quote(fileOf(appPid)) + ",\"class\":" + quote(classOf(app)) + "}"); }
  listen();
  const DWORD F = WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS; SetWinEventHook(EVENT_SYSTEM_FOREGROUND, EVENT_SYSTEM_FOREGROUND, nullptr, happened, appPid, 0, F); SetWinEventHook(EVENT_OBJECT_DESTROY, EVENT_OBJECT_DESTROY, nullptr, happened, appPid, 0, F); SetWinEventHook(EVENT_OBJECT_LOCATIONCHANGE, EVENT_OBJECT_NAMECHANGE, nullptr, happened, appPid, 0, F); SetWinEventHook(EVENT_OBJECT_LOCATIONCHANGE, EVENT_OBJECT_LOCATIONCHANGE, nullptr, happened, editorPid, 0, F); take(); if (young) keysBack(); double born = now();
  HANDLE hs[] = { frameEv, lineEv, process }; int n = process ? 3 : 2;
  for (bool on = true; on;) {
    DWORD ms = INFINITE; double t = now(); if (state == Front) ms = 15; else if (shown && fresh && !inFlight) ms = (DWORD)std::max(0.0, 32 - (t - sentAt)); else if (shown && anyRough && !inFlight) ms = (DWORD)std::max(1.0, 200 - (t - calmAt)); if (grewAt) ms = std::min<DWORD>(ms, 30); if (young) ms = std::min<DWORD>(ms, 60); if (going) ms = 10;
    MsgWaitForMultipleObjectsEx(n, hs, ms, QS_ALLINPUT, MWMO_INPUTAVAILABLE); MSG m; while (PeekMessageW(&m, nullptr, 0, 0, PM_REMOVE)) DispatchMessageW(&m); drain();
    for (string l; next(l);) { if (l == "end") { on = false; break; } order(l); } if (over || !IsWindow(app)) break;
    if (grewAt && now() - grewAt > 90) { unwatch(); if (shown || state == Front) watch(); } if (young) { if (now() - born > 1500) young = false; else if (state == Behind) keysBack(); } if (state == Front) hand(); if (going && now() - leftAt > 200) lower(); t = now(); if (state == Behind && shown && !inFlight) { if (fresh && t - sentAt >= 31) look(); else if (!fresh && anyRough && t - calmAt >= 199) sharpen(); } if (inFlight && t - sentAt > 3000) inFlight = 0;
  }
  if (over || !IsWindow(app)) { DWORD code = STILL_ACTIVE; if (process) { WaitForSingleObject(process, 1500); GetExitCodeProcess(process, &code); } char b[96]; if (code == STILL_ACTIVE) snprintf(b, 96, "{\"is\":\"gone\"}"); else snprintf(b, 96, "{\"is\":\"gone\",\"code\":%lu}", code); say(b); return 0; } give(false); return 0;
}
int wmain(int n, wchar_t **a) {
  SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2); _setmode(0, _O_BINARY); _setmode(1, _O_BINARY); RoInitialize(RO_INIT_MULTITHREADED); if (n > 1 && !wcscmp(a[1], L"list")) return list(n > 2 ? wcstoul(a[2], nullptr, 10) : 0); if (n > 3 && !wcscmp(a[1], L"show")) return show((HWND)(uintptr_t)wcstoull(a[2], nullptr, 10), wcstoul(a[3], nullptr, 10), n > 4 && !wcscmp(a[4], L"young"));
  if (n > 3 && !wcscmp(a[1], L"wait")) return wait(wcstoul(a[2], nullptr, 10), a[3], n > 4);
  if (n > 3 && !wcscmp(a[1], L"back")) { app = (HWND)(uintptr_t)wcstoull(a[2], nullptr, 10); RECT &r = before.rcNormalPosition; if (IsWindow(app) && swscanf(a[3], L"%u,%ld,%ld,%ld,%ld", &before.showCmd, &r.left, &r.top, &r.right, &r.bottom) == 5) give(false); return 0; } return 2;
}
