// What our settings know about this computer, and how they change it.
#pragma once
#include "parts.h"
/* ---- the screens ---- */
namespace screen {
struct Monitor { wstring dev, name; int x = 0, y = 0, w = 0, h = 0, hz = 0, turn = 0, bits = 0; bool first = false, inner = false; vector<std::pair<int, int>> sizes; std::pair<int, int> best{}; vector<int> rates, scales; int scale = 0, scaleBest = 0; int hdr = -1; /* -1: cannot */ LUID a{}; UINT32 src = 0, dst = 0; };
vector<Monitor> read(); int joined(int &way); /* how many are plugged in; way: 1 only this, 2 the same, 4 wider, 8 only the other */
/* Each of these waits for keep(): without it the old view comes back by itself, even if Onyx itself dies. */
bool view(const Monitor &m, int w, int h, int hz, int turn, bool test = false); bool scale(const Monitor &m, int pct); bool way(int w, bool test = false); void keep(); void back(); double until(); void pretend(); bool arrange(const vector<Monitor> &m); /* only their places */ void rescue(); constexpr int seconds_ = 12;
bool hdr(const Monitor &m, bool on); float lamp(const Monitor &m); void lamp(const Monitor &m, float v); /* the light of a screen on a cable, if it listens */
/* the warm light of the evening */
struct Night { bool can = false, on = false; float warm = -1; }; Night night(); void night(bool on); void warm(float v); int nightProbe();
}
/* ---- the computer ---- */
wstring chargeText(); /* the battery, in one word (words.cpp) */
namespace pc {
struct Facts { wstring name, maker, cpu, gpu, windows, build, full, user; int threads = 0; double ram = 0; bool admin = false, microsoft = false; int days = 0; }; Facts facts(); Pixels wall(int most); Pixels face();
struct Battery { bool there = false; double design = 0, full = 0, now = 0; int cycles = 0; double watts = 0; }; Battery battery();
struct Net { wstring adapter, ip, gate, dns; uint64_t speed = 0, in = 0, out = 0; }; Net net(); vector<wstring> known(); void forget(const wstring &n);
struct Thing { wstring name; bool on = false; int part = -1; wchar_t icon = 0xE702; }; vector<Thing> things();
struct Mouse { int speed = 10, lines = 3, twice = 500; bool exact = false, left = false; int rate = 31, delay = 1; bool pad = false, padOn = true, tap = true, turned = false, withMouse = true, two = true, zoom = true; int padSpeed = 10; }; Mouse mouse(); void mouse(const Mouse &m, const Mouse &was);
struct Sender { wstring id, name; bool on = true; Pixels pic; }; struct Quiet { int mode = -1; bool on = true, lock = true, sound = true; }; Quiet quiet(); void quiet(int mode); void toasts(bool on); void toastFlag(const wchar_t *n, bool on); vector<Sender> senders(); void sender(const wstring &id, bool on);
struct Door { const wchar_t *key, *name; wchar_t icon; bool on = true, shut = false; /* shut: closed for the whole computer */ wstring last; double when = 0; bool here = false; /* used at this moment */ }; vector<Door> doors(); void door(const wchar_t *k, bool on); bool flag(int i); void flag(int i, bool on);
struct Update { bool read = false, again = false, paused = false; int waiting = -1; vector<wstring> names; struct Past { wstring name; double when; bool good; }; vector<Past> past; double looked = 0, put = 0; }; Update update();
struct Zone { wstring name, place, region, format; int shift = 0; bool self = true; vector<wstring> tongues; }; Zone zone();
/* ---- small things Windows hides (set-live.cpp) ---- */
struct More { bool routing = true, vanish = false, sonar = false, sticky = true, numlock = false, moves = true, clear = true; int pointer = 32; }; More more(); void more(const More &m, const More &was);
struct Files { bool ends = false, hidden = false, system = false, path = false; }; Files files(); void files(const Files &f, const Files &was);
int buttonDoes(int which, bool plugged); void buttonDoes(int which, bool plugged, int what); /* 0 lid, 1 power key, 2 sleep key; 0 nothing 1 sleep 2 hibernate 3 off */ bool canHibernate(); bool lid();
bool day24(); void day24(bool on); int firstDay(); void firstDay(int d); struct Place { wstring key, name; int shift = 0; }; vector<Place> places(); int shiftOf(const wstring &key);
/* the line of the battery, as Windows has written it down */
struct Mark { double t = 0; float part = 0; bool plugged = false, asleep = false; }; vector<Mark> charge();
/* what lives while its page is open; liveOff() ends all of it */
void liveOff(); void levelsOn(); float peak(const wstring &key); /* "out", the id of a device, or the path of a program */ vector<float> heard(); /* the last seconds, 30 to each */ void micOn(bool on); bool micIsOn(); struct Flow { double t = 0; float in = 0, out = 0; }; void flowOn(); vector<Flow> flow();
struct Air { wstring name; int part = 0; bool known = false, lock = true, here = false; }; bool around(vector<Air> &v); bool joinAir(const wstring &name);
struct Guest { wstring id, name, path; double when = 0; bool here = false, app = false, on = true; }; vector<Guest> guests(const wchar_t *door); void guest(const wchar_t *door, const wstring &id, bool on);
struct Weight { uint64_t mem = 0; double cpu = 0; }; vector<Weight> weigh(const vector<wstring> &exes); vector<Proc> busy(); /* programs under their own names, the heaviest first; the system stands together as one without a path */
/* the map of a disc */
struct Node { wstring name; std::atomic<uint64_t> size{0}, of[9] = {}; uint64_t own = 0; vector<std::unique_ptr<Node>> kids; Node *up = nullptr; int kind() const; wstring path() const; }; extern const uint32_t kindTone[9]; struct Map { std::shared_ptr<Node> root; wstring disc; bool done = false; double when = 0; uint64_t files = 0; }; Map map(); void mapStart(const wstring &disc, bool anew); void mapStop(); extern std::atomic<bool> mapSeen; bool mapWorks(); struct MapHold { MapHold(); ~MapHold(); }; /* the map stands still while it is drawn */
}
