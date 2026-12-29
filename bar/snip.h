#pragma once
#include "ui.h"
#include "theme.h"
/* ---- the screenshot: the screen stands still, a part of it is chosen, drawn on, kept ---- */
namespace snip {
void start(); void flags(); /* the switches of the settings were changed */ void take(); /* as Win+Shift+S */ bool up(); bool holds(); /* it has the hand */ bool busy(); void frame(double t); void takeFilm(); /* as Win+Shift+R: the chosen part is filmed at once; while filming it stops */ void film(RECT r); void filmAhead(); /* wakes the encoder while the part is still being chosen */ bool filmOn(); void filmStop(); void filmEnd(); bool canFilm(); int filmWalk(const wchar_t *out); int walk(const wchar_t *still, const wchar_t *out); /* only for the tests */ void pump(double t); void picture(const wstring &f);
}
/* ---- what was copied, and signs ---- */
namespace clip {
void start(); void flags(); void open(bool signs = false); void forget(bool pins = false); int walk(const wchar_t *out); int earWalk();
}

/* emoji and signs in groups, found by words */
namespace signs { struct Group { const wchar_t *name; wchar_t icon; bool letters; const wchar_t *all; }; extern const Group groups[]; extern const int count; const vector<wstring> &of(int g); vector<wstring> cut(const wchar_t *s); vector<wstring> find(const wstring &q); bool toned(const wstring &s); wstring tone(const wstring &s, int t);
/* the colour letters of Windows take a thousandth of a second each, every time: they are drawn once on workers, kept as one picture on the disk, and that picture is on the graphics card only while the window is there */
void paper(float s, int tone, std::function<void()> came); void paperOff(); void paperAhead(float s, int tone); bool stamp(Pane &p, const wstring &s, float cx, float cy); void wanted(const wstring &s); bool ready(int rows); }

/* ---- shared by the parts of the screenshot ---- */
namespace ink {
typedef D2D1_POINT_2F Pt;
/* one screen as it was in that moment */
struct Sheet { RECT at{}; float s = 1; Ref<ID3D11Texture2D> tex; Ref<ID2D1Bitmap1> bmp; };
struct Still { vector<Sheet> sheets; RECT all{}; const Sheet *of(LONG x, LONG y) const; };
enum Kind { Hand, Arrow, Line, Frame, Pen, Marker, Words, Number, Blur, Grain, Read, Kinds };
struct Mark { Kind kind = Arrow; vector<Pt> p; Color c; float w = 4; wstring text; int n = 1; bool dark = false; Pic cache; RECT cached{}; };
struct Doc { std::shared_ptr<Still> still; RECT cut{}; float round = 0, s = 1; vector<Mark> inks; vector<vector<Mark>> back, ahead; wstring file; void keep(); bool undo(); bool redo(); int nextNumber() const; };
Ref<ID2D1Bitmap1> over(ID3D11Texture2D *t); Sheet blankSheet(RECT at, float s); bool sheetFrom(Sheet &s, const Pixels &p);
RECT bounds(const Mark &k); bool hit(const Mark &k, float x, float y, float slack); void paint(ID2D1DeviceContext *c, Doc &d, const RECT &r); Pixels cutOut(Doc &d, bool bare = false); std::shared_ptr<Doc> tight(Doc &d);
Ref<IDWriteTextLayout> layout(const Mark &k); float letters(const Mark &k); Color against(Color c);
/* files and the clipboard; all of these may be called on any thread */
vector<uint8_t> png(const Pixels &p, float dpi, bool quick); wstring newFile(bool lasting); bool save(const wstring &path, const vector<uint8_t> &b); bool giveOut(const vector<std::pair<UINT, vector<uint8_t>>> &all); void copyPicture(const Pixels &p, const vector<uint8_t> &png); void copyText(const wstring &t);
struct Word { RECT r; wstring t; int line; }; bool canRead(); vector<Word> readWords(const Pixels &p);
}
