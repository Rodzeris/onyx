// Our own settings: one window, a page for each thing.
#pragma once
#include "ui.h"
namespace tasks { void open(); void ground(); void settle(); }
#include "pc.h"
#include "theme.h"
#include "writing.h"
struct Installed { wstring name, maker, cmd, change, icon, where, version, put, pack; uint64_t size = 0; };
struct Boot { wstring name, path, value, task; bool on = true, machine = false, folder = false, own32 = false; uint64_t mem = 0; double cpu = 0; };
typedef std::function<void()> Do;
inline void run(const wstring &u) { if (dry(L"open", u)) return; aside([u] { ShellExecuteW(nullptr, nullptr, u.c_str(), nullptr, nullptr, SW_SHOWNORMAL); }); }
struct Settings : Panel {
  struct Page { const wchar_t *key, *name; wchar_t icon; bool gap; void (Settings::*draw)(); }; static const Page pages[]; static const int count;

  /* ---- the window (settings.cpp) ---- */
  int page = 0; bool rail = false, sizing = false, keyed = false, maxHot = false, asBig = false; float navW = 236, y = 0, L = 0, R = 0, L0 = 0, R0 = 0, ax = 0, inset = 0, navTo = 0, navMost = 0; Box view; Pic stone, before; bool carving = false, carveAgain = false, turning = false; int was = -1, dir = 1; float wasScroll = 0; vector<int> past; int mon_ = -1;
  float scrollTo = 0, scroll_ = 0, most = 0; double shownAt = 0; bool seek_ = false, railOut = false; uint64_t blinkAt = 0; vector<Do> live; int menuPick = -1, menuKey = 0;
  Settings(); void open(const wstring &p); const wchar_t *placeKey = L"set.win"; /* where its place is kept */ void stand(const wchar_t *title_, int W0, int H0); /* the window itself: also for the Task Manager (tasks.cpp) */ void corner(); void hide(); void go(int p, uint32_t row = 0, int t = -1, bool back = false); void settle(); void follow(); void sized(); void remember(); static int pageOf(const wchar_t *k); bool is(const wchar_t *k) const { return !wcscmp(pages[page].key, k); }
  LRESULT message(UINT m, WPARAM a, LPARAM b, bool &done) override; void typed(wchar_t c) override; void layout() override; void draw() override; float content(float W) override; void closed() override; void moved() override; void left() override;
  void nav(); wstring nowOf(int p); void head(); void deciding(); void toast(); void menu(); void drawPage(int p); void keys(WPARAM k); void ground(); wstring wallOf; /* the display whose wallpaper is seen through it */ void wallAgain(); /* what lies under the window (settings.cpp) */ struct Laid { float f[16]; const void *p; } laid{}; vector<uint64_t> net_[2]; vector<Ref<IUnknown>> kept_[2]; int netW = 0, turn_ = 0, pageAt = 0, wasAt = 0; float pageTop = 0; Ref<ID2D1CommandList> wasList; bool paints(ID3D11Texture2D *to) override; void forget(); /* set-draw.cpp */ Pic glow_[4]; float glowOf[8] = {}; bool stands() override; bool follows() override { return false; } void behindIt(float k); void fit(int cw, int ch); uint32_t lane() const; uint32_t laneWas = 0; struct Lane { Box b; uint32_t k; }; vector<Lane> lanes;

  /* ---- searching ---- */
  struct Row { int page, tab; wstring group, text, low; uint32_t k; }; vector<Row> rows; wstring q, qApps, grp; Writing inQ{q}, inApps{qApps}; int field = 0, chosen = 0, tabNow = -1; bool everything = false, gather = false; uint32_t only = 0, find = 0, lit = 0; float findY = -1; double litAt = -9; vector<int> found; void results(); void search(); bool dull() const { return gather || only; }

  /* ---- taking back ---- */
  struct Step { int page; uint32_t k; wstring what, now; Do back; double when; }; vector<Step> steps; double toastAt = -9; void did(const wstring &now_, Do back, bool same = false); void undo(); void undoPage(); void written(); bool changed(int p) const { for (auto &x : steps) if (x.page == p) return true; return false; }

  /* ---- what a page is made of (set-kit.cpp) ---- */
  struct Stop { uint32_t k; float y, h, x, w; Do press; std::function<void(int)> step; }; vector<Stop> stops; uint32_t focusOn = 0; float focusAt = 0;
  uint32_t rk = 0; wstring rn; float ry = 0, rh = 0; int rowHot = -1; bool flowing_ = false; int gi = 0, cols = 1; float colW = 0, colY[3] = {}; std::map<uint32_t, int> colOf;
  bool stage(float h, Box &b, float gap = 34); float tall_(float least, float part, float greatest) const { return clamp(maxH * part, least, greatest); } void group(const wstring &t, const Do &f, const wstring &beside = L""); /* beside: its name where another group stands next to it */ int colsNow() const; int colMost = 3; void flowEnd(); void tabsOf(const vector<wstring> &names, const std::function<void(int)> &f);
  bool row(const wstring &t, const wstring &sub = L"", float h = 46); bool seen(float yy, float h) const; void on(Do press, std::function<void(int)> step = {}); void rowLight(float h);
  void flip(bool v, std::function<void(bool)> set, bool can = true); void choose(const vector<wstring> &t, int at, std::function<void(int)> set, bool can = true); void pick(const vector<wstring> &t, int at, std::function<void(int)> set, const wstring &shown = L""); void slide(float v, float def, const wstring &label, std::function<void(float)> set, int ticks = 0); void act(const wstring &t, Do f, Color c = Ink::full); void say(const wstring &t, Color c = Ink::quiet); void leave(const wstring &url); void colour(const wchar_t *k, Color c, bool mine, const vector<Color> &sw, std::function<void(Color)> set); void picker(Color c, std::function<void(Color)> set);
  struct Way { wstring name, url; }; void doors(const vector<Way> &v); void doors(const wstring &title, const vector<Way> &v); void sure(const wstring &head, const wstring &yes, Do f); void menuAt(vector<Choice> c, float x, float y, const wstring &head = L"");
  float para(const wstring &t, float x, float cy, float size, Color c, int weight, float width, int lines = 2, Font f = Font::Text); float button_(uint32_t k, const wstring &t, float x, float cy, Do f, Color c = Ink::full, bool strong = false, bool right = false); void turn(uint32_t k, float x, float cy, bool v, Do f, bool can = true); void area(uint32_t k, Box b, std::function<void(float, float, bool)> f); void path(const vector<D2D1_POINT_2F> &p, Color c, float w); void hill(const vector<D2D1_POINT_2F> &p, float base, Color a, Color b, float top); void grad(Box r, float round, Color a, Color b, bool down = true); void sign(const Pic &p, wchar_t g, float cx, float cy, float z, float a = 1); void fact(float x, float yy, const wstring &k, const wstring &v, float w, bool right = false); void strip(float h, const vector<std::pair<wstring, uint64_t>> &v, std::function<void(int)> f); void rounded(Box b, float r, const Do &f); void with(const Pic &p, wchar_t g = 0xE71D) { leadPic = p; leadG = g; leads = true; } Pic leadPic; wchar_t leadG = 0; bool leads = false; void spark(Box b, const vector<float> &v, Color c, float top = 1); float tip(const wstring &t, float x, float yy);
  Pic &pic_(const wstring &p, int size, bool photo); std::map<wstring, Pic> pics; std::map<wstring, bool> asked; int inWork = 0;
  template <class T, class F, class G> void fetch(F f, G g) { inWork++; aside([this, f, g] { auto v = std::make_shared<T>(f()); ui([this, v, g] { inWork--; g(*v); poke(); }); }); }

  /* ---- what has been read ---- */
  void read(int p); int tabs[24] = {}; Pic paper, face; Color fromWall[3]{}; wstring picking, typing; std::function<void(Color)> picked; Pic field_, wheel_;
  vector<wstring> walls; vector<Installed> list; vector<Boot> boots; bool busy = false; int wf = -1, bt = -1; float light = -1; vector<Voice> voices; vector<Speaker> outs, ins; float mic = -1; bool micOff = false; vector<std::pair<wstring, std::pair<uint64_t, uint64_t>>> discs; uint64_t binSize = 0, binN = 0; DWORD off[2][2] = {}; int keysDo[2][3] = {{-1, -1, -1}, {-1, -1, -1}}; bool plugWas = true; wstring opens_[6];
  vector<screen::Monitor> mons; int joined = 1, way = 0, mon = 0; screen::Night night; pc::Facts facts; pc::Battery cell; pc::Net net; vector<wstring> known; vector<pc::Thing> things; bool thingsRead = false; pc::Mouse ms; pc::More more; pc::Quiet quiet; vector<pc::Sender> senders; std::map<wstring, Pic> faces; vector<pc::Door> doors_; bool flags[4] = {}; pc::Update up_; bool upBusy = false; double upAt = -1e9; pc::Zone zone; pc::Files files; vector<Proc> heavy;
  vector<pc::Mark> marks; double marksAt = -1e9; vector<pc::Air> air; int airNow = 0; /* 1 looks, 2 has looked, -1 may not */ vector<pc::Guest> guests_[3]; vector<pc::Place> lands; vector<wstring> cities; bool hours24 = true; int dayOne = 0; wstring discNow; vector<wstring> inDisc; bool mapOff = false; double heavyAt = -9; int dragMon = -1; float dragX = 0, dragY = 0; bool hiber = false, hasLid = false;
  int deskSize = 1; bool deskShown = true; std::map<std::string, bool> desk; /* switches of the explorer that differ from on */ bool deskOn(const char *k) const { auto i = desk.find(k); return i == desk.end() || i->second; } void deskSet(const char *k, bool on); void readDesk(); void tellDesk(const char *key, int v);

  /* ---- pages ---- */
  void homePage(); void screens(); void look(); void barPage(); void sounds(); void powers(); void nets(); void blue(); void pointers(); void times(); void noticesPage(); void programs(); void bootsPage(); void filesPage(); void disks(); void account(); void privacy(); void updates(); void onyx();
  void alive(); void readApps(); void readBoots(); void readScreens(); void setBoot(const wstring &value, bool on); void miniBar(Box b); void dial(tune::K k); void drawScreen(Box b, const screen::Monitor *m, float round, bool sample, const Looks *T = nullptr); void keysOf(UINT scan, bool down);
};
void windowIn(Settings *S, Box w, float k, const Looks &T, Color ac, bool rim); Looks lookOf(const Ready &r); /* set-look.cpp */ void finished(double most); /* settings.cpp */ Pixels extImage(const wstring &ext); wstring defaults(const wchar_t *id); wstring opens(const wchar_t *ext); /* the program that opens such files */
