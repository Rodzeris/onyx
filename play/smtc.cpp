#include "app.h"
#include "winrt.h"
#include <systemmediatransportcontrolsinterop.h>
#include <windows.media.h>
#include <windows.storage.streams.h>
#include <shcore.h>
/* Tells Windows what is playing, so the bar, the lock screen and the media keys know it too. A thread of its own: Windows is sometimes slow to listen. */
namespace smtc {
using namespace ABI::Windows::Media; using namespace ABI::Windows::Storage::Streams; std::function<void(int)> pressed; std::function<void(double)> seeked; static HWND wnd; static std::atomic<bool> dead{false}; /* Windows has no media controls to give */ static std::mutex M; static std::condition_variable C; static std::deque<std::function<void()>> todo; static Ref<ISystemMediaTransportControls> c; static Ref<ISystemMediaTransportControlsDisplayUpdater> up;
static const GUID onButton = {0x0557e996, 0x7b23, 0x5bae, {0xaa, 0x81, 0xea, 0x0d, 0x67, 0x11, 0x43, 0xa4}}, onPlace = {0x44e34f15, 0xbdc0, 0x50a7, {0xac, 0xe4, 0x39, 0xe9, 0x1f, 0xb7, 0x53, 0xf1}};
static void tell(std::function<void()> f) { if (!wnd || dead) return; { std::lock_guard<std::mutex> g(M); todo.push_back(std::move(f)); } C.notify_one(); }
struct Str { HSTRING h = nullptr; Str(const wstring &s) { WindowsCreateString(s.c_str(), (UINT32)s.size(), &h); } ~Str() { WindowsDeleteString(h); } };
static void run() {
  RoInitialize(RO_INIT_MULTITHREADED); Ref<ISystemMediaTransportControlsInterop> in; HRESULT hr = factory(L"Windows.Media.SystemMediaTransportControls", __uuidof(ISystemMediaTransportControlsInterop), (void **)&in); if (in) hr = in->GetForWindow(wnd, __uuidof(ISystemMediaTransportControls), (void **)&c); if (!c) { note("no media controls: %08lx", hr); dead = true; std::lock_guard<std::mutex> g(M); todo.clear(); return; }
  c->put_IsEnabled(FALSE); c->put_IsPlayEnabled(TRUE); c->put_IsPauseEnabled(TRUE); c->put_IsStopEnabled(TRUE); c->get_DisplayUpdater(&up); __int64 t1, t2; auto h1 = new Heard(onButton, [](IUnknown *a) { int b = -1; if (SUCCEEDED(call(a, 6, &b))) ui([b] { if (pressed) pressed(b); }); }), h2 = new Heard(onPlace, [](IUnknown *a) { __int64 t = 0; if (SUCCEEDED(call(a, 6, &t))) ui([t] { if (seeked) seeked(t / 1e7); }); });
  c->add_ButtonPressed((__FITypedEventHandler_2_Windows__CMedia__CSystemMediaTransportControls_Windows__CMedia__CSystemMediaTransportControlsButtonPressedEventArgs *)&h1->table, (EventRegistrationToken *)&t1); auto c2 = c.as<ISystemMediaTransportControls2>(); if (c2) c2->add_PlaybackPositionChangeRequested((__FITypedEventHandler_2_Windows__CMedia__CSystemMediaTransportControls_Windows__CMedia__CPlaybackPositionChangeRequestedEventArgs *)&h2->table, (EventRegistrationToken *)&t2);
  for (;;) { std::unique_lock<std::mutex> l(M); C.wait(l, [] { return !todo.empty(); }); auto f = std::move(todo.front()); todo.pop_front(); l.unlock(); try { f(); } catch (...) {} }
}
void start(HWND h) { wnd = h; std::thread(run).detach(); }
/* the picture travels as a small file in memory */
static Ref<IRandomAccessStreamReference> pictureOf(const Pixels &p) {
  Ref<IStream> m; Ref<IWICBitmapEncoder> e; Ref<IWICBitmapFrameEncode> f; Ref<IWICBitmap> b; Ref<IRandomAccessStreamReference> r; if (FAILED(CreateStreamOnHGlobal(nullptr, TRUE, &m)) || FAILED(gfx.wic->CreateEncoder(GUID_ContainerFormatPng, nullptr, &e)) || FAILED(e->Initialize(m, WICBitmapEncoderNoCache)) || FAILED(e->CreateNewFrame(&f, nullptr))) return r; f->Initialize(nullptr); f->SetSize(p.w, p.h); GUID g = GUID_WICPixelFormat32bppBGRA; f->SetPixelFormat(&g); f->WritePixels(p.h, p.w * 4, (UINT)p.px.size(), (BYTE *)p.px.data()); f->Commit(); e->Commit();
  Ref<IRandomAccessStream> s; if (FAILED(CreateRandomAccessStreamOverStream(m, BSOS_DEFAULT, __uuidof(IRandomAccessStream), (void **)&s))) return r; Ref<IRandomAccessStreamReferenceStatics> st; if (SUCCEEDED(factory(L"Windows.Storage.Streams.RandomAccessStreamReference", __uuidof(IRandomAccessStreamReferenceStatics), (void **)&st))) st->CreateFromStream(s, &r); return r;
}
void song(bool film, const wstring &title, const wstring &artist, const wstring &album, std::shared_ptr<Pixels> cover) {
  tell([=] { if (!up) return; up->ClearAll(); up->put_Type(film ? MediaPlaybackType_Video : MediaPlaybackType_Music); if (film) { Ref<IVideoDisplayProperties> v; up->get_VideoProperties(&v); if (v) { v->put_Title(Str(title).h); v->put_Subtitle(Str(artist).h); } } else { Ref<IMusicDisplayProperties> v; up->get_MusicProperties(&v); if (v) { v->put_Title(Str(title).h); v->put_Artist(Str(artist).h); if (auto v2 = v.as<IMusicDisplayProperties2>()) v2->put_AlbumTitle(Str(album).h); } } if (cover && *cover) if (auto r = pictureOf(*cover)) up->put_Thumbnail(r); up->Update(); });
}
void state(bool playing, bool there, bool prev, bool next) { tell([=] { if (!c) return; c->put_IsEnabled(there); c->put_IsPreviousEnabled(prev); c->put_IsNextEnabled(next); c->put_PlaybackStatus(!there ? MediaPlaybackStatus_Closed : playing ? MediaPlaybackStatus_Playing : MediaPlaybackStatus_Paused); }); }
void time(double at, double len) { tell([=] { auto c2 = c.as<ISystemMediaTransportControls2>(); if (!c2) return; HSTRING n; const wchar_t *k = L"Windows.Media.SystemMediaTransportControlsTimelineProperties"; WindowsCreateString(k, (UINT32)wcslen(k), &n); Ref<IInspectable> i; RoActivateInstance(n, &i); WindowsDeleteString(n); auto t = i.as<ISystemMediaTransportControlsTimelineProperties>(); if (!t) return; auto s = [](double v) { ABI::Windows::Foundation::TimeSpan q; q.Duration = (INT64)(v * 1e7); return q; }; t->put_StartTime(s(0)); t->put_EndTime(s(len)); t->put_MinSeekTime(s(0)); t->put_MaxSeekTime(s(len)); t->put_Position(s(at)); c2->UpdateTimelineProperties(t); }); }
}
