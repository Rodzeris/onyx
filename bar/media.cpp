#include "parts.h"
#include "winrt.h"
#include <windows.storage.streams.h>
#include <shcore.h>
/* Whatever plays on the computer tells Windows about itself: YouTube in a browser, Spotify, a film. This listens to it and lets through what is music (whose.cpp). */
static const GUID iidStatics = {0x2050c4ee, 0x11a0, 0x57de, {0xae, 0xd7, 0xc9, 0x7c, 0x70, 0x33, 0x82, 0x45}};
static const GUID iidSessions = {0x2e2a8630, 0xdc8c, 0x530a, {0x97, 0x46, 0xbc, 0x98, 0x4d, 0x4b, 0x02, 0x9e}}, iidCurrent = {0x228bd0ed, 0x1fa2, 0x5e9b, {0xa6, 0xec, 0x42, 0x56, 0x61, 0x73, 0x10, 0x3b}}, iidTimeline = {0xe8bf62af, 0xfac1, 0x5fff, {0x90, 0x53, 0x0b, 0xf1, 0x91, 0xae, 0x77, 0x7e}}, iidPlayback = {0x2bdf1426, 0xd41f, 0x5896, {0x89, 0x7f, 0xef, 0xc0, 0xb0, 0xfa, 0x73, 0x92}}, iidProps = {0x0f2ce2b7, 0xafa7, 0x5ed0, {0x8c, 0xb6, 0x8c, 0x40, 0xcf, 0x9b, 0x3a, 0x5f}};

namespace media {
vector<Track> tracks; int chosen = 0; std::function<void()> changed; static HANDLE wake; static std::mutex lock; static vector<std::function<void()>> orders; static std::atomic<bool> listChanged{true}, propsChanged{true}, stateChanged{true};
Track *now() { return chosen >= 0 && chosen < (int)tracks.size() ? &tracks[chosen] : nullptr; }

struct Live { Ref<IUnknown> s; __int64 t1 = 0, t2 = 0, t3 = 0; wstring app; Track t; wstring coverOf; int coverTries = 0; /* is it music: 0 no, -1 not known yet, more: its site. Until it is known the last song stays. */ int site = 0, looks = 0; double due = 0; bool was = false, busy = false; wstring key, keyTitle; Track held; };
static vector<std::shared_ptr<Live>> live; static Ref<IUnknown> manager;
static std::atomic<bool> strict{true}, choice{false}; struct Answer { std::shared_ptr<Live> l; wstring key; int site; }; static vector<Answer> answers; static std::map<wstring, int> known; /* the songs that were let through, so that they come back at once */
void only(bool music) { if (strict.exchange(music) != music) { choice = true; if (wake) SetEvent(wake); } }
static uint64_t hashOf(const Pixels &p) { uint64_t h = 1469598103934665603ull; for (size_t i = 0; i < p.px.size(); i += 97) h = (h ^ p.px[i]) * 1099511628211ull; return h ^ p.w; }

static void readProps(Live &l) {
  Ref<IUnknown> op, props; if (FAILED(call(l.s, 7, &op)) || !wait(op, (void **)&props)) return; auto title = ask(props, 6), artist = ask(props, 9), album = ask(props, 10); if (artist.empty()) artist = ask(props, 8); if (title.empty() && !l.t.title.empty()) { return; }
  bool other = title != l.t.title || artist != l.t.artist; l.t.title = title; l.t.artist = artist; l.t.album = album; if (other) l.coverTries = 0;
  Ref<IUnknown> thumb; call(props, 15, &thumb); std::shared_ptr<Pixels> pic;
  if (thumb) { auto r = thumb.as<ABI::Windows::Storage::Streams::IRandomAccessStreamReference>(); Ref<IUnknown> o2, st; if (r && SUCCEEDED(call(r, 6, &o2)) && wait(o2, (void **)&st)) { Ref<IStream> is; if (SUCCEEDED(CreateStreamOverRandomAccessStream(st, __uuidof(IStream), (void **)&is))) { auto p = decode(is, 1000); if (p) pic = std::make_shared<Pixels>(std::move(p)); } } }
  if (pic) { /* video sites send a wide picture with bars; take its middle */ l.t.full = nullptr; if (pic->w > pic->h * 5 / 4) { l.t.full = std::make_shared<Pixels>(*pic); Pixels q; q.w = q.h = pic->h; q.px.resize(q.w * q.h * 4); int off = (pic->w - pic->h) / 2; for (int y = 0; y < q.h; y++) memcpy(&q.px[y * q.w * 4], &pic->px[(y * pic->w + off) * 4], q.w * 4); *pic = std::move(q); } l.t.coverId = hashOf(*pic); l.t.cover = pic; } else if (other) { l.t.cover = l.t.full = nullptr; l.t.coverId = 0; }
}
static void readState(Live &l) {
  Ref<IUnknown> info, can; if (SUCCEEDED(call(l.s, 9, &info)) && info) { int st = 0; call(info, 7, &st); l.t.playing = st == 4; if (SUCCEEDED(call(info, 6, &can)) && can) { boolean b = 0; call(can, 12, &b); l.t.next = b; b = 0; call(can, 13, &b); l.t.prev = b; b = 0; call(can, 20, &b); l.t.seek = b; } Ref<IUnknown> rate; if (SUCCEEDED(call(info, 10, &rate)) && rate) { double v = 1; if (SUCCEEDED(call(rate, 6, &v)) && v > 0) l.t.rate = v; } }
  Ref<IUnknown> tl; if (SUCCEEDED(call(l.s, 8, &tl)) && tl) { __int64 a = 0, e = 0, p = 0, up = 0; call(tl, 6, &a); call(tl, 7, &e); call(tl, 10, &p); call(tl, 11, &up); l.t.len = (e - a) / 1e7; FILETIME ft; GetSystemTimePreciseAsFileTime(&ft); double old = ((((__int64)ft.dwHighDateTime << 32) | ft.dwLowDateTime) - up) / 1e7; l.t.pos = (p - a) / 1e7; if (old < 0 || old > 86400) old = 0; l.t.read = seconds() - (l.t.playing ? old : 0); if (l.t.len < 1 || l.t.len > 86400) l.t.len = 0; }
}
static void drop(Live &l) { call(l.s, 26, l.t1); call(l.s, 28, l.t2); call(l.s, 30, l.t3); }
static void readList() {
  Ref<IUnknown> view; if (FAILED(call(manager, 7, &view)) || !view) return; UINT32 n = 0; call(view, 7, &n); vector<std::shared_ptr<Live>> fresh; vector<std::shared_ptr<Live>> old = live;
  for (UINT32 i = 0; i < n; i++) {
    Ref<IUnknown> s; if (FAILED(call(view, 6, i, &s)) || !s) continue; std::shared_ptr<Live> f; for (auto &o : old) if (o && o->s.p == s.p) { f = o; o = nullptr; break; }
    if (!f) { f = std::make_shared<Live>(); f->s = s; f->app = ask(s, 6); for (auto &o : live) if (o->app == f->app) { f->t = o->t; f->held = o->held; break; } f->t.app = f->app; auto on = [&](int slot, const GUID &g, std::atomic<bool> *fl, __int64 *tok) { auto h = new Heard(g, [fl] { *fl = true; SetEvent(wake); }); call(s, slot, (IUnknown *)&h->table, tok); h->Release(); }; on(25, iidTimeline, &stateChanged, &f->t1); on(27, iidPlayback, &stateChanged, &f->t2); on(29, iidProps, &propsChanged, &f->t3); propsChanged = true; }
    fresh.push_back(f);
  }
  for (auto &o : old) if (o) drop(*o); live = fresh; stateChanged = true;
}
static wstring low_(wstring s) { for (auto &c : s) c = towlower(c); return s; }
wstring nameOf(const wstring &app) {
  static std::map<wstring, wstring> kept; static std::mutex m; { std::lock_guard<std::mutex> g(m); auto i = kept.find(app); if (i != kept.end()) return i->second; } wstring n; Ref<IShellItem> it; if (SUCCEEDED(SHCreateItemFromParsingName((L"shell:AppsFolder\\" + app).c_str(), nullptr, __uuidof(IShellItem), (void **)&it))) { LPWSTR p = nullptr; if (SUCCEEDED(it->GetDisplayName(SIGDN_NORMALDISPLAY, &p))) { n = p; CoTaskMemFree(p); } } if (low_(app).find(L"onyx-play") != wstring::npos) n = tr(L"Onyx Grotuvas"); if (n.empty()) { n = app; auto k = n.rfind(L".exe"); if (k != wstring::npos) n = n.substr(0, k); auto b = n.find_last_of(L"\\!"); if (b != wstring::npos) n = n.substr(b + 1); if (!n.empty()) n[0] = towupper(n[0]); } std::lock_guard<std::mutex> g(m); return kept[app] = n;
}
/* A new song or a new page in the same browser: whose is it? The strip of tabs follows the song a little later, so it is looked at up to three times; then nothing more is asked until the song is another one or is started again. */
static double weigh() {
  static const double at[] = {.25, .8, 1.7}; vector<Answer> in; { std::lock_guard<std::mutex> g(lock); in.swap(answers); } double t = seconds(), next = 0; for (auto &a : in) { a.l->busy = false; if (a.key != a.l->key || a.l->site > 0) continue; if (a.site > 0) { a.l->site = a.site; a.l->due = 0; if (known.size() > 300) known.clear(); known[a.key] = a.site; } else if (a.l->looks > 1) a.l->site = 0; }
  for (auto &p : live) {
    auto &l = *p; if (l.t.title.empty()) continue; auto key = l.app + L"\n" + l.t.title + L"\n" + l.t.artist; bool begun = l.t.playing && !l.was; l.was = l.t.playing;
    if (key != l.key) { bool same = l.site > 0 && l.t.title == l.keyTitle; int f = whose::first(l.app, l.t.artist); l.key = key; l.keyTitle = l.t.title; l.looks = 0; l.due = 0; auto k = known.find(key); if (f == -1 && k != known.end()) f = k->second; if (f == -1 && same) f = l.site; l.site = f; if (f < 0) l.due = t + at[0]; } else if (begun && !l.site && whose::first(l.app, l.t.artist) < 0) { l.looks = 0; l.due = t + at[0]; }
    if (l.due > 0 && !l.busy && t >= l.due) { int n = l.looks++; l.due = n < 2 ? t + at[n + 1] : 0; l.busy = true; aside([p, key, a = l.app, x = l.t, late = n > 1] { int s = whose::look(a, x.title, x.artist, x.album, x.playing, late); { std::lock_guard<std::mutex> g(lock); answers.push_back({p, key, s}); } SetEvent(wake); }); }
    if (l.due > 0 && !l.busy) next = next > 0 ? min(next, l.due) : l.due;
  } return next;
}
static void publish() {
  vector<Track> v; for (auto &l : live) { if (l->t.title.empty()) continue; l->t.name = nameOf(l->app); l->t.tube = l->site == 1; if (l->site > 0) l->held = l->t; else if (!l->site) l->held = Track(); if (l->site > 0 || !strict) v.push_back(l->t); else if (l->site < 0 && !l->held.title.empty()) v.push_back(l->held); }
  ui([v] { wstring was = now() ? now()->app : L"", title = now() ? now()->title : L""; bool wasPlaying = false; tracks = v; int pick = -1; for (int i = 0; i < (int)tracks.size(); i++) if (tracks[i].app == was) { pick = i; wasPlaying = tracks[i].playing; if (tracks[i].title == title) break; } if (!wasPlaying) for (int i = 0; i < (int)tracks.size(); i++) if (tracks[i].playing) { pick = i; break; } chosen = pick < 0 && !tracks.empty() ? 0 : pick; if (changed) changed(); });
}
static void run() {
  RoInitialize(RO_INIT_MULTITHREADED); SetThreadPriority(GetCurrentThread(), THREAD_PRIORITY_BELOW_NORMAL); const wchar_t *n = L"Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager";
  for (int i = 0;; i++) { /* right after signing in the service may not be there yet */ HSTRING cls; Ref<IUnknown> st, op; WindowsCreateString(n, (UINT32)wcslen(n), &cls); HRESULT hr = RoGetActivationFactory(cls, iidStatics, (void **)&st); WindowsDeleteString(cls); if (SUCCEEDED(hr) && SUCCEEDED(hr = call(st, 6, &op)) && wait(op, (void **)&manager, 10000) && manager) break; manager.drop(); if (!i || i == 12) note("music: %08lx", hr); if (i == 12) return; Sleep(min(60000, 2000 << i)); }
  __int64 a, b; auto h1 = new Heard(iidCurrent, [] { listChanged = true; SetEvent(wake); }), h2 = new Heard(iidSessions, [] { listChanged = true; SetEvent(wake); }); call(manager, 8, (IUnknown *)&h1->table, &a); call(manager, 10, (IUnknown *)&h2->table, &b); int again = 0; double coverAt = 0;
  for (;;) {
    vector<std::function<void()>> todo; { std::lock_guard<std::mutex> g(lock); todo.swap(orders); } for (auto &f : todo) f(); bool any = false;
    if (listChanged.exchange(false)) { readList(); any = true; } if (propsChanged.exchange(false)) { for (auto &l : live) readProps(*l); any = true; again = 0; for (auto &l : live) if (!l->t.cover && l->coverTries++ < 4) again = 1; coverAt = seconds() + .9; } if (stateChanged.exchange(false)) { for (auto &l : live) readState(*l); any = true; }
    vector<int> before; for (auto &l : live) before.push_back(l->site); double next = weigh(); for (size_t i = 0; i < before.size(); i++) any |= before[i] != live[i]->site; if (choice.exchange(false)) any = true; if (any) publish();
    /* browsers send the picture a moment after the title */ if (again) next = next > 0 ? min(next, coverAt) : coverAt; DWORD rest = next > 0 ? (DWORD)(max(0., next - seconds()) * 1000) + 1 : INFINITE; WaitForSingleObject(wake, rest); if (again && seconds() >= coverAt) { again = 0; propsChanged = true; }
    Sleep(30);
  }
}
void start() { if (testing() && _wgetenv(L"ONYX_SONG")) { /* a made-up song, to see what the light costs */ ui([] { Track t; t.app = L"x"; t.name = L"Test"; t.title = L"Midnight City"; t.artist = L"M83"; t.playing = t.next = t.prev = t.seek = true; t.len = 243; t.pos = 6; t.read = seconds(); tracks = {t}; chosen = 0; if (changed) changed(); }); return; } strict = keep::on(L"show.songs", true); wake = CreateEventW(nullptr, FALSE, FALSE, nullptr); std::thread(run).detach(); }
static void order(int i, std::function<void(IUnknown *)> f) { if (i < 0 || i >= (int)tracks.size()) return; auto app = tracks[i].app, title = tracks[i].title; { std::lock_guard<std::mutex> g(lock); orders.push_back([=] { std::shared_ptr<Live> to; for (auto &l : live) if (l->app == app && (!to || l->t.title == title)) to = l; if (to) f(to->s); }); } SetEvent(wake); }
void toggle(int i) { order(i, [](IUnknown *s) { Ref<IUnknown> o; call(s, 20, &o); }); }
void next(int i) { order(i, [](IUnknown *s) { Ref<IUnknown> o; call(s, 16, &o); }); }
void prev(int i) { order(i, [](IUnknown *s) { Ref<IUnknown> o; call(s, 17, &o); }); }
void seek(int i, double sec) { if (i >= 0 && i < (int)tracks.size()) { tracks[i].pos = sec; tracks[i].read = seconds(); } order(i, [sec](IUnknown *s) { Ref<IUnknown> o; call(s, 24, (__int64)(sec * 1e7), &o); }); }
}
