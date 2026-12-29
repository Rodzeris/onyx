#pragma once
#include "film.h"
#include "edit.h"
struct Item { wstring path, name; uint64_t size = 0, time = 0; };
struct Info { wstring camera, lens, exposure, date; };
struct Photo {
  wstring path; uint64_t time = 0, bytes = 0; Head head; Ori ori; bool known = false, failed = false; wstring why, cure; /* a page of the store */ bool smallDone = false, fullDone = false; Tex small, full, thumb; Lut lut; wstring lutOf; std::shared_ptr<Hist> hist; std::shared_ptr<Info> info; bool infoAsked = false;
  bool movie = false; FilmFacts facts; std::shared_ptr<Film> film; Tex next; int nextMs = 0; bool frameBusy = false; double frameAt = 0;
  int W() const { return ori.swap ? head.h : head.w; } int H() const { return ori.swap ? head.w : head.h; } bool ready() const { return small || full; } const Tex &best() const { return full ? full : small ? small : thumb; }
};
using P = std::shared_ptr<Photo>;

/* ---- reading, away from the thread that draws ---- */
enum Kind { Small, Full, Frame, About };
struct Job { Kind kind; P p; double w = 0, h = 0; wstring path = {}; /* as it was called when it was asked for: a photo may be renamed meanwhile */ };
namespace work { void want(vector<Job> v); void start(int hands); void thumbs(const vector<std::pair<wstring, int>> &v); void quit(); bool busy(); extern std::function<void(const wstring &, int, Pixels)> thumbReady; extern std::function<void()> changed; extern std::function<void(const wstring &, double)> lengthReady; void setMonitor(const wstring &m); wstring monitorNow(); }
extern HANDLE gate;  // opens when the card is ready
namespace work { void shapes(vector<wstring> v); extern std::function<void(vector<std::pair<wstring, float>>)> shapesReady; }
namespace work { extern std::atomic<Photo *> centre, second; extern std::atomic<bool> zoomed; }
vector<Item> scan(const wstring &dir, bool deep); void watch(const wstring &dir, std::function<void()> f); bool isFolder(const wstring &p); wstring whyNot(const wstring &path, const FilmFacts *f, wstring &cure); wstring folderOf(const wstring &p); wstring nameOf(const wstring &p);

/* ---- what can be done with a file ---- */
namespace act {
  wstring saveFrame(const Raster &r, Ori turn, const wstring &film, double t); bool copyFrame(HWND h, const Raster &r, Ori turn); wstring playerPath(); bool player(const wstring &path);
  void copyPicture(HWND h, const wstring &path, Ori turn, std::function<void(bool)> done); bool copyText(HWND h, const wstring &s); void reveal(const wstring &path); void wallpaper(const wstring &path, std::function<void(bool)> done); wstring photoshopPath(); bool photoshop(const wstring &path); void openWith(HWND h, const wstring &path); void storePage(const wstring &product);
  extern std::atomic<int> busy; void onWorker(std::function<void()> f, std::function<void()> failed = {}); bool recycle(HWND h, const wstring &path, Ref<IShellItem> &binned, bool *none = nullptr); bool erase(const wstring &path); bool restore(IShellItem *binned, const wstring &path); wstring saveCopy(const wstring &path, Ori turn /* the whole turn, the one of the file included */, bool *lost = nullptr, const Edit *edit = nullptr, Ref<IShellItem> *over = nullptr /* takes the place of the photo, which goes to the bin */); bool canReplace(const wstring &path); void print(HWND h, const wstring &path, Ori turn, std::function<void(bool)> done); void dragOut(HWND h, const wstring &path); wstring rename(const wstring &path, const wstring &name); wstring ask(HWND h, bool folder, const wstring &at); HGLOBAL dib(const wstring &path, Ori turn);
}

struct Choice { wchar_t icon; wstring text, keys; std::function<void()> run; bool danger = false, line = false, swatches = false, signs = false; };
struct Glass { Box box; float round = 18, dark = .74f, alpha = 1, shade = 1; };
struct Canvas { Ref<ID3D11Texture2D> t; Ref<ID3D11RenderTargetView> r; Ref<ID3D11ShaderResourceView> v; int w = 0, h = 0; bool make(int W_, int H_, bool grow = false); void drop() { t.drop(); r.drop(); v.drop(); w = h = 0; } };

/// Where the photo lies: the point in the middle of the stage and the zoom. Every way between two such places keeps the point under the pointer where it is.
struct View {
  double z = 1, cx = 0, cy = 0, z0 = 1, x0 = 0, y0 = 0, z1 = 1, x1 = 0, y1 = 0, vx = 0, vy = 0; Spring u{1}; bool fit = true;
  bool moving() const { return !u.still() || vx || vy; } void put(double Z, double x, double y) { z = z0 = z1 = Z; cx = x0 = x1 = x; cy = y0 = y1 = y; u.set(1); vx = vy = 0; } void go(double Z, double x, double y); bool step(float dt);
};

enum Sign { None, TurnLeft, Mirror, PairS, SideS, TonesS, StripS, PsS }; constexpr float STEP = 52, pad_ = 28; /* the strip, the folder */
const wchar_t *className();  // tests have a name of their own, so that they never meet the window of the person
struct Cell { int kind; float w; int sign = 0; wchar_t icon = 0; const wchar_t *tip = L""; bool on = false; std::function<void()> f; std::function<void(bool)> hold; int rank = 0; };
struct Viewer : Pane {
  POINT hand{-99999, -99999}; bool handMoved() { POINT p; if (!hwnd || !GetCursorPos(&p)) return true; bool m = p.x != hand.x || p.y != hand.y; hand = p; return m; } bool farAway = false;
  Movie movie; std::unordered_map<wstring, double> lengths; void filmEnded(); void filmTick(); bool isMovie() const { return shown && shown->movie && !grid; } void toggleFilm() { if (!isMovie() || !movie.p || movie.broken) return; movie.play(!movie.on); awake(); } void setSound(float v, bool m); void badge(const wstring &path, Box r, float a); double resumeAt = 0; bool resumeStill = false; bool lineHeld = false, lineWasOn = false;
  HWND hwnd = nullptr; Ref<IDXGISwapChain2> chain; HANDLE beat = nullptr; Ref<ID3D11Texture2D> out; bool offscreen = false, visible = false; double wakeAt = 0, last = 0; int drawn = 0;
  Canvas scene, sceneB, mid, quarter, softA, soft; vector<double> sceneKey, keyB; bool blurOld = true;
  /* the folder */
  vector<Item> list; int cur = -1; wstring dir; std::unordered_map<wstring, P> photos; P shown, before; wstring wanted; double askedAt = 0; bool scanned = false, deep = false; int way = 1; uint32_t scanNo = 0;
  struct Thumb { Pic pic; int size = 0, asked = 0; bool failed = false; double used = 0; }; std::unordered_map<wstring, Thumb> thumbs; vector<std::pair<wstring, int>> thumbWant; size_t thumbBytes = 0;
  /* the stage */
  View view; Spring turnA{0}; int bg = 0; bool tones = false, side = false, holdPair = false; double tonesAt = 0; int pair = -1;
  /* two photos beside each other: the left one is `cur`, the right one `pair` or, from another folder, `guest`; what is chosen, turned or thrown away is the half that was touched last */
  wstring guest; int half = 1, picking = 0; double pairAt = 0; Box nameBox[2]; void compare(bool on); void choose(int h); void pick(int i); void bring(const wstring &path); void stepPair(int d); void front(); P sel(); double pairZoom(const Photo &p) const; float inL = 0, inT = 0, inR = 0, inB = 0, inF = 62 /* what a film leaves below itself for its line of time */; bool filmMoves = false, filmUnder = false;
  /* the controls */
  bool strip = true, info = false, grid = false, full = false, maxed = false; double awakeUntil = 0, zoomSeen = 0; float ctl = 1; Spring stripAt{0}, gridAt{0}; bool stripHeld = false; float grabX = 0, grabV = 0; double gridTop = 0, gridTo = 0; vector<Glass> low, high; Canvas room; double roomKey[4] = {}; Box rowBox; float rowA = 1; vector<Cell> tools; std::unordered_map<wstring, float> shapes; uint32_t shapesNo = 0; double gridKey[3] = {}; struct Row { int first, n; float y, h; }; vector<Row> rows; vector<Box> cellsAt; float gridTall = 0; Box from; double fromAt = -9; void layGrid(); void readShapes(); void grow(Box q); bool gridFind = false; vector<std::pair<float, float>> stripX; int stripFirst = 0; int stripAtX(float x) const; bool under_() const; wstring folderName() const; float crumbW();
  /* the editing */
  bool editing = false, edMay = false /* it may take the place of the photo */, edPeek = false, edSaved = false /* on its way to the disk, or there already */, fresh = false; wstring edNew; Edit edFrom; Box edLine[TONES]; float edRight = 0, edH = 340; void leaveEdit(); void renew(const wstring &path); int edTab = 0, edPart = -1; Edit ed, edWas, edGrab; vector<Edit> edPast, edNext; wstring edPath; Lut edLut; void *edOver = nullptr; Raster edSmall; Hist edHist; Box edBox; float edIn = 0, grabMx = 0, grabMy = 0; int hand_ = 0; struct Field { double x, y, w, h; }; Field frameOf(const Photo &p) const; Field onScreen() const; bool canEdit() const; void startEdit(int tab = 0); void endEdit(int how); void edDone(); void edTone(); void edStep(int by); void edTurn(int how); bool edFits(const Edit &e) const; void edAngle(double a); void edRatio(int k, bool tall); void edDrag(int part, float x, float y, bool end); void editPanel(); void editFrame(); void drawRoom(Canvas &to, const Photo *p, float k); bool pill(uint32_t i, Box r, const wchar_t *t, int kind, std::function<void()> f);
  Glass *islandG = nullptr; Box islandBox, stripBox, infoBox; float infoH = 420; bool infoTight = false; uint32_t tipId = 0; double tipAt = 0; wstring tipText; Box tipBox;
  vector<Choice> menu; float menuX = 0, menuY = 0; float menuK = 1; Box menuBox; wstring toast; std::function<void()> toastRun; wstring toastAct; double toastUntil = 0; bool renaming = false; wstring renameOf, field; int caret = 0, mark = 0; Box fieldBox;
  bool dry = false, quiet = false, early = false, autoFull = false; double probeX0 = -1, probeY0 = -1; void actions(); void endPlay(); double busySince = 0;
  bool dragging = false, dragMoved = false; float px0 = 0, py0 = 0; double dragT = 0; struct Trace { double t; float x, y; }; std::deque<Trace> trace; bool cursorHidden = false; uint8_t probe[4] = {}; bool probed = false; int probeX = 0, probeY = 0; wstring probeFor; bool playing = false; double playAt = 0, fadeFrom = 0; float fadeA = 1; struct Gone { wstring path; Ref<IShellItem> bin; bool over = false; /* another picture stands in its place */ }; vector<Gone> gone; WINDOWPLACEMENT place{}; bool sizing = false; double wholeAt = 0; /* a very large photo is read whole only when one stays with it */ void later() { if (wholeAt && seconds() >= wholeAt) plan(); } float gridV = 0; double fadeLen = .9, arrivedAt = 0; int roomW = 0, roomH = 0; /* of the surface, larger than the window while an edge is pulled */ void sized(int w, int h, bool most);

  bool create(bool quiet); void resize(int w, int h, float scale); void frame(double t0); void warm(); void show(bool front); void toFront(); void insist(); LRESULT message(UINT m, WPARAM a, LPARAM b, bool &done); Pixels shot(); void trim(); void lighten(); double freedAt = 0; size_t freedBytes = 0;
  void open(const wstring &path); vector<wstring> chosen, burst; double burstAt = -9; /* some photos given together are the whole list */ void openAll(vector<wstring> files); void given(const wstring &path); void rescan(); void took(vector<Item> v, const wstring &d, bool deep_); void go(int i); void stepBy(int d) { if (side && !grid) stepPair(d); else if (!list.empty()) go(cur + d); } P photo(const wstring &path); P at(int i); void plan(); void arrive(); int count() const { return (int)list.size(); } bool has() const { return cur >= 0 && cur < count(); } int pairIndex() const; P other();
  Box area(const Photo *p = nullptr) const; double fitZoom(const Photo &p) const; void toFit(bool ease); void zoomTo(double z, float sx, float sy, bool ease = true); void zoomBy(double k, float sx, float sy, bool ease = true); void hold(double &z, double &cx, double &cy) const; void turnPhoto(int how); bool paints(float x, float y) const; double shownZoom() const { return view.u.still() ? view.z : view.z1; } void photoAt(float x, float y, double &ax, double &ay) const;
  void drawScene(); void placeholder(); bool waiting() const; void drawPhoto(Canvas &to, const Photo &p, double ox, double oy, double z, RECT clip, float a, float angle, const double *pivot = nullptr); void softly(); void panes(vector<Glass> &g, ID3D11RenderTargetView *to); void use(ID3D11RenderTargetView *to, int w, int h, const RECT *clip, ID3D11PixelShader *ps, bool blend); void readProbe();
  vector<Cell> cells; float stripOff = 0; bool stripMoved = false; float wheelRest = 0; Pic zoomless;
  void layout(); void controls(); void buildIsland(); void topBar(); void island(); void row(); void drawCells(vector<Cell> &c, float x, float cy, uint32_t salt); void drawStrip(); void infoPanel(); void drawGrid(); void popups(); void sign(int k, float cx, float cy, Color c); bool button(uint32_t i, float cx, float cy, int sign, wchar_t icon, const wchar_t *tip, bool on, std::function<void()> f, std::function<void(bool)> hold = {}); void drawThumb(const wstring &path, Box r, float round, float a, int size); void awake(double s = 2.2) { awakeUntil = max(awakeUntil, seconds() + s); dirty = true; }
  void openMenu(float x, float y); void say(const wstring &s, const wstring &a = L"", std::function<void()> f = {}); void key(WPARAM k, bool up); void typed(wchar_t c); void fullScreen(bool on); void play(bool on); void pressPhoto(float x, float y); void close(); void begin(); void remove(); void removeForGood(const wstring &path); void undo(); void startRename(); void endRename(bool ok); void save(); void print(); void askOpen(bool folder); void keepPlace(); void useWheel(float d, bool ctrl); void newMonitor(); HMONITOR onMonitor = nullptr; bool wasDown = false, leaving = false; void stayAwake(); bool chip(uint32_t i, float cx, float cy, const wchar_t *t, bool main_, bool onLight, std::function<void()> f); bool boxed() const { return !full && !maxed; } Color stageColor() const; Color stageOf(int i) const;
};
extern Viewer *viewer; void drawHist(Viewer &v, const Hist &h, Box b, float a);
