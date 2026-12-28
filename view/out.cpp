#include "view.h"
/* ---- the photo leaves the window: to paper, to another program ---- */
static const GUID dataObject = {0xb8c0bd9f, 0xed24, 0x455c, {0x83, 0xe6, 0xd5, 0x39, 0x0c, 0x4f, 0xe8, 0xc4}};
namespace act {
bool plain(const wstring &path, Ori turn, Raster &out);  // files.cpp
/// One photo on one sheet, as large as the sheet allows, the sheet lying as the photo does.
void print(HWND h, const wstring &path, Ori turn, std::function<void(bool)> done) {
  PRINTDLGW q{sizeof q}; q.hwndOwner = h; q.Flags = PD_RETURNDEFAULT; bool ready = PrintDlgW(&q); auto p = viewer && viewer->shown ? viewer->shown : P(); if (ready && q.hDevMode && p) { if (auto m = (DEVMODEW *)GlobalLock(q.hDevMode)) { m->dmFields |= DM_ORIENTATION; m->dmOrientation = p->W() > p->H() ? DMORIENT_LANDSCAPE : DMORIENT_PORTRAIT; GlobalUnlock(q.hDevMode); } }
  q.Flags = PD_RETURNDC | PD_NOPAGENUMS | PD_NOSELECTION | PD_USEDEVMODECOPIESANDCOLLATE; q.nCopies = 1; bool go = PrintDlgW(&q); DWORD why = go ? 0 : CommDlgExtendedError(); HDC dc = q.hDC; if (q.hDevMode) GlobalFree(q.hDevMode); if (q.hDevNames) GlobalFree(q.hDevNames); if (!go || !dc) { if (dc) DeleteDC(dc); if (why) done(false); return; }
  onWorker([=] { bool ok = false; try { Raster r; if (plain(path, turn, r)) {
      int W = GetDeviceCaps(dc, HORZRES), H = GetDeviceCaps(dc, VERTRES), dx = max(1, GetDeviceCaps(dc, LOGPIXELSX)), dy = max(1, GetDeviceCaps(dc, LOGPIXELSY)); double k = min(W / (double)r.w, H / ((double)r.h * dy / dx)); int w = max(1, (int)std::lround(r.w * k)), hh = max(1, (int)std::lround(r.h * k * dy / dx)); double most = 600. / dx * k; if (most < .999) resized(r, most); /* finer than 600 points an inch is only a longer wait */
      size_t line = ((size_t)r.w * 3 + 3) & ~(size_t)3; vector<uint8_t> v(line * r.h); split(r.h, 64, [&](int a, int b) { for (int y = a; y < b; y++) { auto i = r.row(y); auto o = &v[line * (r.h - 1 - y)]; for (int x = 0; x < r.w; x++, i += 4, o += 3) { int m = r.alpha ? 255 - i[3] : 0; for (int c = 0; c < 3; c++) o[c] = (uint8_t)min(255, i[c] + m); } } }); BITMAPINFO b{}; b.bmiHeader = {sizeof(BITMAPINFOHEADER), r.w, r.h, 1, 24, BI_RGB, (DWORD)v.size()};
      auto n = nameOf(path); DOCINFOW d{sizeof d}; d.lpszDocName = n.c_str(); if (StartDocW(dc, &d) > 0) { if (StartPage(dc) > 0) { SetStretchBltMode(dc, HALFTONE); SetBrushOrgEx(dc, 0, 0, nullptr); ok = StretchDIBits(dc, (W - w) / 2, (H - hh) / 2, w, hh, 0, 0, r.w, r.h, v.data(), &b, DIB_RGB_COLORS, SRCCOPY) > 0; ok = EndPage(dc) > 0 && ok; } if (ok) ok = EndDoc(dc) > 0; else AbortDoc(dc); } } } catch (...) {} DeleteDC(dc); ui([=] { done(ok); }); }, [=] { done(false); });
}
/// The file itself, taken by the hand into another window. It is always copied, never moved away.
void dragOut(HWND h, const wstring &path) {
  static bool once = SUCCEEDED(OleInitialize(nullptr)); if (!once) return; ReleaseCapture(); Ref<IShellItem> i; Ref<IDataObject> d; if (FAILED(SHCreateItemFromParsingName(path.c_str(), nullptr, __uuidof(IShellItem), (void **)&i)) || FAILED(i->BindToHandler(nullptr, dataObject, __uuidof(IDataObject), (void **)&d))) return; DragAcceptFiles(h, FALSE); /* not into itself */ DWORD e = 0; SHDoDragDrop(h, d, nullptr, DROPEFFECT_COPY | DROPEFFECT_LINK, &e); DragAcceptFiles(h, TRUE);
}
}
