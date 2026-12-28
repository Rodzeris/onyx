#pragma once
#include "ox.h"
/* ---- what the person can turn ---- */
/* Air and AirMuch are only read from old settings: they become a layer. From Warm on: the colour tools, all 0 = the picture as it is */
enum Knob { Speed, Join, Sound, Bright, Sat, Blur, Hue, Tint, Vignette, Depth, Drift, Lamp, Air, AirMuch, Water, Beat, Day, FocusX, FocusY, Zoom, From, To, Warm /* -1..1 */, Contrast /* -1..1 */, Shadows /* -1..1 */, Lights /* -1..1 */, Table /* 0 none, 1..tableCount */, TableMuch /* 0..1 */, Grain /* 0..1 */, Knobs };
enum Sort { Photo = 1, Film = 2, Scene = 4 };

/* ---- layers: what moves in a picture, lies over it or stands in it. The first lies lowest ---- */
enum LayerKind { LayNone,
  /* effects, the same numbers as the old knob Air */ LayDust, LaySnow, LayRain, LayMist, LayDrops, LayStorm, LayFlies, LayCinders, LayLeaves, LayPetals, LayRays, LayStars, LayBokeh, LaySpells, LayCircle, LaySakura, LaySpeed, LayAura, LayPower, LayPortal, LayHolo, LayWings, LayFires, /* northern lights in the sky of the picture */ LayNorth, LayBirds,
  /* the picture itself moves, where it is painted */ LayFlow = 40, LaySway, LayWaves, LayGlow, LayHeat, LaySteam, /* rings on water that follow the pointer */ LayTouch, /* the eye itself moves through the picture */ LayCamera, /* what the pointer leaves behind it */ LayTrail,
  /* things that stand in it */ LayClock = 60, LayMusic, /* what a person adds of their own */ LayText, LayPicture, /* a moon or a planet in its sky */ LayWorld };
enum LayerGroup { GroupEffect, GroupMagic, GroupMove, GroupThing };
/* the knobs of a layer; which of them a kind has stands in its LayerInfo */
enum LKnob { LMuch, LSize, LSpeed, LTurn /* degrees */, LHue, LTint /* how much of that colour, 0 = its own */, LMore, LAlso /* two more, named by the kind */, LX, LY /* where it stands, parts of the screen */, LAt /* the line of Above and Below, the radius of Round, parts of the height */, LSoft, LAX, LAY /* the middle of Round */, LKnobs };
enum As { AsPart /* 0..1 shown as % */, AsTimes, AsDegrees, AsColour /* the rainbow */, AsNothing };
struct KnobInfo { int i; const wchar_t *name; float lo, hi, plain; As as; };
/* where it is seen. Near and Far go by the near sheet of the picture (Look::near_), or by the guess when there is none */
enum Area { Everywhere, Above, Below, Round, Near, Far, Painted, Areas }; extern const wchar_t *const areaNames[Areas];
enum Blend { BlendPlain, BlendAdd, BlendScreen, BlendShade, Blends }; extern const wchar_t *const blendNames[Blends];
enum Has : uint32_t { HasBlend = 1, HasArea = 2, NeedsPaint = 4 /* nothing happens before its sheet is painted */, HasArrows = 8 /* strokes give the direction too */, HasPlace = 16 /* LX LY: it can be taken by hand in the picture */, HasFace = 32, HasSound = 64 /* follows the music */, HasWords = 128 /* Layer::words is what is written, with line breaks */, HasPicture = 256 /* Layer::sheet names a picture that sheets::picture() has kept */ };
struct Layer {
  uint32_t id = 0; int kind = 0; bool on = true, flip = false; /* the area the other way round */ float v[LKnobs] = {}; int blend = 0, face = 0, area = 0; wstring sheet; /* what was painted for it, a name for sheets:: */ wstring words;
  float &operator[](int i) { return v[i]; } float operator[](int i) const { return v[i]; } bool operator==(const Layer &) const = default; };
struct LayerInfo { int kind; const wchar_t *name; int group; uint32_t has; vector<KnobInfo> knobs; vector<const wchar_t *> faces; const wchar_t *facesName; };
const vector<LayerInfo> &layerInfos(); /* in the order they are offered */ const LayerInfo *infoOf(int kind); Layer newLayer(int kind); /* with plain values and an id of its own */ wstring shown(const KnobInfo &k, float v); /* "45 %", "1,20×", "30°" */
extern const wchar_t *const tableNames[]; extern const int tableCount; /* Table: 1..tableCount, tableNames[Table - 1] */

/* everything that is set on one wallpaper. Cheap to copy, can be compared; text() and lookFrom() are its one-line form (no tab, no line end) */
struct Look { float v[Knobs] = {}; vector<Layer> layers; wstring near_; /* the painted near things, a name for sheets:: */ float &operator[](int i) { return v[i]; } float operator[](int i) const { return v[i]; } bool operator==(const Look &) const = default; Layer *layer(uint32_t id) { for (auto &l : layers) if (l.id == id) return &l; return nullptr; } const Layer *layer(uint32_t id) const { return const_cast<Look *>(this)->layer(id); } };
wstring text(const Look &l); bool lookFrom(const wstring &t, Look &out); /* what is missing or strange becomes plain; false when it is not ours at all */

/* ---- what is painted: over the whole picture, not over the part that is seen. BGRA: R how much, G and B which way (128 = none), A 255 ---- */
using Sheet = std::shared_ptr<Pixels>;
namespace sheets {
Sheet blank(double aspect, int longSide = 960); Sheet load(const wstring &name); /* nullptr when it is gone */ wstring save(const Sheet &s); /* a new name each time, so that nobody shows an old one */ Sheet copy(const Sheet &s); bool empty(const Sheet &s); void sweep(); /* away with files no wallpaper names (not those of the last day) */
/* places are parts of the picture 0..1, r is a part of its height, soft 0..1 */
void brush(Sheet &s, float x0, float y0, float x1, float y1, float r, float soft, float much, bool rub = false); void arrow(Sheet &s, float x0, float y0, float x1, float y1, float r, float soft, float much); /* brushes, and what was brushed flows the way of the stroke */
void wand(Sheet &s, const Pixels &pic, float x, float y, float like, bool rub = false); /* everything joined to that place that looks like it; like 0..1 */ void fit(Sheet &s, const Pixels &pic); /* lays the edge of what was painted along the edges in the picture */ Sheet nearGuess(const Pixels &pic); Sheet skyGuess(const Pixels &pic); Sheet waterGuess(const Pixels &pic, double at = 0); /* at: the height of the shore, when it is known */ void turnOver(Sheet &s); void clean(Sheet &s);
wstring picture(const wstring &file); /* takes a picture, holes and all, into our own folder: its name for Layer::sheet, or nothing when it is no picture. Any thread */ wstring pictureFrom(const vector<uint8_t> &png);
}
/* A still picture comes to life: the same look with the layers that suit what is in it (clouds, water, leaves, lamps, stars, camera). Its clock and music stay, its other layers are replaced. Takes part of a second, may be called from any thread */ Look enliven(const Pixels &pic, const Look &from);
/* A key is a file, scene:name or list:number. The same picture can stand there several times with other settings: key + L">" + number */
wstring fileOf(const wstring &key); wstring another(const wstring &key); /* the next free one */ Sort sortOf(const wstring &key); Look plainLook(const wstring &key); wstring nameOf(const wstring &key);
struct SceneInfo { const wchar_t *key, *name; int w, h; bool once; }; extern const SceneInfo scenes[]; extern const int sceneCount;

namespace keep { wstring get(const wstring &k, const wstring &d = L""); bool on(const wstring &k, bool d); void set(const wstring &k, const wstring &v); void drop(const wstring &k); vector<std::pair<wstring, wstring>> with(const wstring &head); Look look(const wstring &key); void look(const wstring &key, const Look &l); extern bool frozen, silent; }

/* ---- films ---- */
struct Shape { int w = 0, h = 0; RECT cut{}; double aspect = 1, fps = 0; int turn = 0, matrix = 0, full = 0, hdr = 0; DXGI_FORMAT fmt = DXGI_FORMAT_NV12; int stride = 0; int cw() const { return cut.right - cut.left; } int ch() const { return cut.bottom - cut.top; } double dw() const { return turn & 1 ? ch() : cw() * aspect; } double dh() const { return turn & 1 ? cw() * aspect : ch(); } };
struct Seam { bool hard = true, known = false; double from = 0, to = 0, fade = 0, cost = 0; };  // plays from..to; the last `fade` seconds melt into the picture that leads up to `from`
struct Leaf { Ref<ID3D11Texture2D> t; Ref<ID3D11ShaderResourceView> y, c; double pts = 0, dur = 0; };  // one picture of a film, ours to keep
struct Feed;
struct Movie {
  wstring path; Shape sh; double len = 0; Seam seam; std::shared_ptr<Feed> a, b, spare; double at = 0; std::shared_ptr<Leaf> a0, a1, b0, b1; float mixA = 0, mixB = 0, melt = 0; bool there = false, broken = false; int changes = 0; std::shared_ptr<int> alive = std::make_shared<int>(0); double joinWish = 0, start = 0, stop = 0; /* the part that plays, 0 = to the end */ double notYet = 0; bool held = false; double want = 0, asked = -1; std::shared_ptr<std::atomic<int>> order = std::make_shared<std::atomic<int>>(0); Ref<IMFMediaEngine> voice; float voiceAt = -1; double voiceRate = 0;
  bool open(const wstring &p, double joinWish, double from = 0, double to = 0); void scrub(double t); /* one picture, held still */ void play(double from); double last() const { return stop > 0 ? min(stop, len > 0 ? len : stop) : len; } void close(); /* on by dt seconds of the film's own time; true when something new is to be shown */ bool step(double dt, bool blend); void sound(float volume, double rate); void hush(); void rejoin(double wish, double from, double to); ~Movie();
};
Seam findSeam(const wstring &path, double wish, double from = 0, double to = 0); /* the two pictures near those places that follow each other best */ bool matchPair(const wstring &path, double &from, double &to); vector<Pixels> filmStrip(const wstring &path, int n, int w, int h, std::weak_ptr<int> alive); bool filmReady(); extern std::atomic<int> feeds;
struct Decoded { Pixels px; double pts = 0; }; vector<Decoded> decodeSmall(const wstring &path, double from, double to, int w, int h, double *len = nullptr, double *fps = nullptr);

/* ---- lists of wallpapers. On a screen a list stands as the key list:<id> ---- */
enum Order { InOrder, ByChance }; enum When { EveryMinutes, ByTheHour, AtStart }; enum Cross { Melt, Sweep, Dye, Through, Crossings, AnyCross = -1, NoCross = -2 }; extern const wchar_t *const crossNames[Crossings];
struct List { int id = 0; wstring name; struct Item { wstring key; int from = 0; /* minute of the day it begins at, for ByTheHour */ bool operator==(const Item &) const = default; }; vector<Item> items; int order = 0, when = 0, minutes = 30, cross = Melt; float secs = 1.8f; bool operator==(const List &) const = default; };
namespace lists { vector<List> all(); List get(int id); int put(List l); /* id 0: a new one; gives its number */ void drop(int id); int idOf(const wstring &key); /* 0: not a list */ wstring keyOf(int id); }

/* ---- a wallpaper with everything on it as one file .onyxwall. May be called from any thread ---- */
struct Given { wstring key; Look look; wstring name, why; /* why it could not be read, in words */ };
bool pack(const wstring &to, const wstring &key, const Look &l, bool withPicture, wstring &why); bool unpack(const wstring &from, Given &out); /* its picture and sheets lie in Onyx' own folder then; the look is not yet kept */

/* ---- one picture on one screen ---- */
struct Tex { Ref<ID3D11Texture2D> t; Ref<ID3D11ShaderResourceView> v; Ref<ID3D11RenderTargetView> r; int w = 0, h = 0; bool make(int w, int h, DXGI_FORMAT f); };
struct Show;
struct Stage {
  std::weak_ptr<Show> after; bool twin = false; /* the same wallpaper on another display: only its picture is taken, time, look and layers are its own */ wstring key; Look look{}; Sort sort = Scene; int w = 0, h = 0; Movie film; Tex photo, scene, veil, soft1, soft2, low; std::shared_ptr<struct More> more; /* what its layers need */ Box part{0, 0, 1, 1}; /* which part of the whole wall this screen is */ bool smallDone = false; Ref<ID3D11ShaderResourceView> depth; float mean[3] = {.1f, .1f, .1f}; float px = 0, py = 0, tx = 0, ty = 0; double t = 0, sceneAt = -1; bool ready = false, broken = false, softDone = false, fresh = true, photoSharp = false; int sceneIx = 0; float loud = 0, hour = -1; uint32_t frames = 0; bool mute = false; float detail = .6f; /* how finely a scene is drawn: as much as this computer carries easily */ int gen = 0; std::shared_ptr<int> alive = std::make_shared<int>(0); double shotFilm = -1;
  void open(const wstring &key, const Look &l, int w, int h); void size(int w, int h); void set(const Look &l); void close(); /// moves on; true when a new picture is due
  /// a sheet given from memory under a name of the caller's choice, as often as the hand moves; the look names it like any other
  void give(const wstring &sheet, const Sheet &s); int marked = 0; /* shows what is painted: 0 nothing, -1 the near sheet, else the id of a layer */ void borrow(const Stage &from); /* instead of open: the same picture with another look, nothing is read again */ Box seen() const; /* the part of the picture that is on the screen, without the shift by the pointer */ Pixels plainPicture(int longSide); /* the picture itself, bare, for the wand and the guesses */
  bool step(double dt, bool forced = false); void draw(ID3D11Texture2D *to); bool moving() const; double pace() const; /* how many pictures a second what moves here needs */ bool hears() const; /* asks what sounds now */ double fps() const; void pointer(float x, float y); /// the pointer on this picture, 0 to 1 each way, or far away when it is over something else; does any layer want to know
  void touch(float x, float y, bool down); bool feels() const; /// finds the best place for a clock that stands behind what is near and sets it (LX LY, area); false while the depth is not known
  bool stand(Layer &l) const; bool measured() const; bool swaying() const { return std::fabs(tx - px) > .0015f || std::fabs(ty - py) > .0015f; }
  void drop(); ~Stage() { close(); }
private: void loadPhoto(); void wants(); void deepen(std::weak_ptr<int> v, const wstring &file, bool ask);
};
bool shadersReady(); Pixels readBack(ID3D11Texture2D *t); Pixels decodeFile(const wstring &p, int w, int h, bool cover); void png(const Pixels &p, const wchar_t *path); bool jpg(const Pixels &p, const wchar_t *path);

/* what one screen shows: a wallpaper, and how the next one takes its place. Never black: the old one stays until the new one stands there */
struct Show { std::shared_ptr<Stage> now, next; Tex was, fresh; int cross = 0; double since = -1, secs = 1.8; int seed = 0; bool drew = false, failed = false; /* the next one could not be read; the old one stays */ void open(const wstring &key, const Look &l, int w, int h); void turnTo(const wstring &key, const Look &l, int cross, double secs, bool anew = false); bool twin = false; void alone(const Look &l); /* reads its picture itself from now on */ static bool handOver(const std::shared_ptr<Show> &from, const std::shared_ptr<Show> &to); /* what one of them reads goes over to the one that looked on, without a break */ bool turning() const { return next || since >= 0; } bool crossing() const { return since >= 0; } Box part{0, 0, 1, 1}; std::weak_ptr<Show> after; /* a screen beside this one that leads: its picture is taken, not read again */ bool step(double dt, bool forced = false); void draw(ID3D11Texture2D *to); void close(); };

/* ---- behind the icons ---- */
struct Screen { wstring id, name, title; RECT r{}; float s = 1; bool first = false; double hz = 0; /* only with several displays */ int no = 1; /* counted from the left */ };
/* the look a wallpaper has on one display only: under its key and the name of the display */ inline wstring onScreen(const wstring &key, const wstring &id) { return key + L"|@" + id; }
vector<Screen> screens();
namespace desk { bool begin(); void show(bool on); bool on(); void apply(); void look(const wstring &key, const Look &l); void end(); extern std::atomic<int> covered; wstring keyFor(const Screen &s); wstring nameOn(const Screen &s, const wstring &key); /* under which name its look is kept there */ bool one(); /* one picture over several displays */ bool hangs(const wstring &screen); bool put(const wstring &key, const wstring &screen /* empty = all */); extern std::atomic<bool> fell; /* what stands on a screen: a wallpaper or list:<id>; and the wallpaper that is seen there now */ wstring chosenFor(const Screen &s); wstring playing(const Screen &s); void turn(const wstring &screen /* empty = all */); /* the next of the list */ bool spans(); void spans(bool on); /* one picture stretched over all screens */ struct Ease { int frames = 30 /* 24 30 60 */, fine = 0 /* 0 as much as this computer carries, 100, 75, 50 */; bool yield = true; /* rests while another program needs the card */ }; Ease ease(); void ease(const Ease &e); void off(); wstring report(); extern bool remote; void kept(const wstring &k); /* the gallery changed this setting */ void send(const wstring &what); void battery(int mode); int battery(); extern bool testing; }
extern std::atomic<float> level; void listen(bool on); void hear(float bands[48]); /* what sounds now, low to high; it listens for as long as it is asked */
void openPick(); void pickScreens(); /* a display came, went or was moved */ struct Panel; Pane *pickPane(); void pickScene(const wstring &what); bool pickUp(); void obey(const wchar_t *c);
void readTheme(); void watchTheme(); DWORD_PTR buildStamp(); bool startCard(); bool startDrawing(); bool shotMode(); extern HWND host; extern bool going, lost, better;
