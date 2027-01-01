#pragma once
#include "ox.h"

/* ---- music ---- */
struct Track { wstring app, name, title, artist, album; bool playing = false, next = false, prev = false, seek = false, tube = false; /* it is a page of YouTube */ double pos = 0, len = 0, rate = 1, read = 0; std::shared_ptr<Pixels> cover, full; uint64_t coverId = 0; /* full: the whole wide picture of a film */ double at() const { double p = pos + (playing ? (seconds() - read) * rate : 0); return len > 0 ? min(max(p, 0.), len) : max(p, 0.); } };
namespace media { wstring nameOf(const wstring &app); }
struct Notice { UINT32 id = 0; double when = 0; wstring app, name, title, text; };
namespace notes { extern vector<Notice> list; extern std::function<void()> changed; extern double seen; bool there(); int fresh(); void start(); void look(); void nudge(); void rest(bool on); void remove(vector<UINT32> ids); int probe(); }
namespace mail { struct Letter { wstring id, from, title, text, url, box; double when = 0; bool fresh = false; }; struct Mailbox { wstring service, mail, url, write; int count = 0; vector<Letter> list; HWND via = nullptr; }; struct Browser { wstring name, exe, page, reg, lang; bool edge = false, fox = false; }; wstring foxHelper(); extern int heard; bool pageOpen(const Browser &b); HWND folderBox(const Browser &b); bool fillFolder(HWND dlg); extern vector<Mailbox> boxes; extern std::function<void()> changed; extern std::function<void(const Letter &, int)> came; bool on(); wstring use(); void use(const wstring &m); vector<Letter> letters(); int fresh(); void look(); bool take(HWND via, COPYDATASTRUCT *c); void ask(); void start(); void open(const wstring &url, const wstring &box); vector<Browser> browsers(); wstring helper(); void connect(const Browser &b); void forget(); bool can(); }
namespace media { extern vector<Track> tracks; extern int chosen; Track *now(); void start(); void toggle(int i); void next(int i); void prev(int i); void seek(int i, double sec); extern std::function<void()> changed; void only(bool music); /* only what whose:: knows, or all that plays */ }
namespace whose { int first(const wstring &app, const wstring &artist); int look(const wstring &app, const wstring &title, const wstring &artist, const wstring &album, bool playing, bool late); /* 0: not music, -1: a browser, its tabs must be asked, more: the site, 1 is YouTube */ }

/* ---- sound ---- */
struct Voice { wstring name, path; DWORD pid; float volume; bool mute; float peak; };
struct Speaker { wstring id, name; bool chosen; };
namespace sound {
void start(); extern float volume; extern bool mute; extern std::function<void()> changed; void set(float v); void setMute(bool m); void listen(bool on); bool bands(float *out16, float &energy, float &bass, int &beats, float &strength);  // the spectrum of what is heard
vector<Voice> voices(); void setVoice(DWORD pid, float v); void muteVoice(DWORD pid, bool m); vector<Speaker> outs(); vector<Speaker> ins(); float hears(bool *muted = nullptr); void hears(float v, bool muted); void choose(const wstring &id); bool audible(DWORD pid);
}

/* ---- programs ---- */
struct Win { HWND h; wstring title; bool flash = false; };
struct App { wstring key, aumid, exe, link, name; bool pinned = false; vector<Win> wins; Pic pic; bool asked = false; double born = 0, launched = 0; bool active = false; bool flash = false; double called = 0; int round = 0; float under = 0; Spring x; double xAt = 0; /* the picture for which x was moved last: several bars show it */ bool placed = false; };
namespace apps {
extern vector<std::shared_ptr<App>> list; extern std::function<void()> changed; void start(HWND hook); void refresh(); void later(); bool hook(UINT m, WPARAM w, LPARAM l); void open(App &a, bool fresh = false); void press(App &a); long lowest(RECT q, long none, long *from = nullptr, long *to = nullptr); void walk(App &a, float d); /* through its windows */ int look(); void front(HWND h); void close(HWND h); void pin(App &a, bool on); void save(); extern HWND before; bool full(const RECT &q, bool alone); /* a film or a game on this display */ bool real(HWND h); Pixels ourSign(); bool under(RECT r); extern std::function<void()> moved;
wstring processPath(DWORD pid); wstring niceName(const wstring &exe);
}

/* ---- the machine ---- */
struct Wifi { bool there = false, on = false; wstring name; int bars = 0; bool cable = false; };
struct Power { bool there = false, plugged = false; int part = 100; int minutes = -1; };
struct Proc { wstring name, path; float cpu = 0; uint64_t mem = 0; vector<DWORD> pids; vector<uint64_t> born; /* when each of them began */ bool eco = false; bool windowed = false; };
namespace sys {
extern Wifi wifi; extern Power power; extern float cpu, ram; extern double ramGb, ramAll; extern float cpuPast[60], ramPast[60]; extern std::function<void()> changed; void start(HWND h); void sample(); void readPower(); void readWifi();
float brightness(); void setBrightness(float v); void radios(std::function<void(int wifi, int bt)> f); void setRadio(bool bluetooth, bool on); bool dark(); void setDark(bool on); void darkBack(); int mode(); void setMode(int m); bool awake(); void setAwake(bool on);
void procs(std::function<void(vector<Proc>)> f); void eco(const vector<DWORD> &p, bool on); bool end(const vector<DWORD> &p); void end(const Proc &p); void kill(const Proc &p); void restart(const Proc &p); void calm(bool on); bool calming(); void calmStep(HWND front); void letGo(); /* all that were slowed run as before */ void sayColours(bool frames); bool saidAll(int ms); /* the word to other programs that the colours have changed */ bool ours(const wstring &exe);
}

/* ---- tray signs of other programs ---- */
struct Sign { Sign() = default; Sign(const Sign &) = delete; Sign &operator=(const Sign &) = delete; ~Sign() { if (icon) DestroyIcon(icon); } HWND h = nullptr; UINT id = 0; UINT msg = 0; UINT version = 0; HICON icon = nullptr; wstring tip; GUID guid{}; bool hidden = false; Pic pic; bool stale = true; wstring exe; int px = 0; bool fine = false, twin = false; /* fine: the large sign of the program itself */ };
namespace lang { extern vector<HKL> all; extern HKL now_; extern std::function<void()> changed; void look(); wstring brief(HKL k); wstring name(HKL k); void choose(HKL k); void next(); }
namespace tray { void ready(); void tidy(); bool ours(const Sign &s); bool always(const Sign &s); void always(Sign &s, bool on); void draw(Pane *p, Sign &s, float cx, float cy, float a = 1); extern vector<std::shared_ptr<Sign>> signs; extern std::function<void()> changed; void start(); void stop(); void click(Sign &s, UINT button, POINT at); extern std::function<void(Sign *, wstring title, wstring text)> said; }

/* ---- the taskbar of Windows ---- */
namespace taskbar { int edge(HWND h, RECT r, int height, bool anew); /* another process asks for the place of a bar */ void hide(bool guarded); void giveBack(); void reserve(HWND h, const RECT &q, int height); void release(HWND h); bool isHidden(); int before(); int rescue(DWORD pid, int was); int signIn(); wstring guardFile(); /* the second process that puts the taskbar back */ }

/* ---- settings ---- */
namespace keep { wstring get(const wstring &k, const wstring &d = L""); void set(const wstring &k, const wstring &v); bool on(const wstring &k, bool d); }

/* ---- a lighter Windows (light-win.cpp, its page is set-light.cpp) ---- */
/* Parts of Windows that cost something and that nobody needs beside Onyx. Before one is touched, its earlier value is written into light.txt; from there everything goes back. */
namespace light {
struct State { wstring id, name, what; int group = 0; bool on = true, ours = false, admin = false, shut = false; /* shut: closed for the whole computer by somebody else */ bool gentle = false, strong = false; int procs = 0, had = 0; uint64_t mem = 0, held = 0; /* had, held: what it took when it was switched off */ };
struct All { vector<State> v; int boots = 0; /* programs that no longer start by themselves */ bool blind = false; /* the notes are there but cannot be read */ };
enum Said { Done, Refused, NoNote, Partly }; All look(); Said turn(const vector<wstring> &ids, bool on); Said back(); /* all of it; these three wait, never on the thread that draws */ Said boot(const wstring &key, const wstring &value, bool task, bool on); bool notes();
int hand(int n, wchar_t **a); /* the part that needs an administrator, in a process of its own */ int walk(); /* a test */ void pretend(const wstring &how); /* for pictures */
}
