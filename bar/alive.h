#pragma once
#include "ox.h"
/* what lives in the tiles beside the sky (alive.cpp): a ring with its number and its past, the song, the photo. Each of them paints its whole tile, with the
   words in it, moves for a moment when something about it is new, and then rests */
/* a value that goes over softly. Every new place is one more gentle step laid over those still under way: so it keeps its speed, never jumps and never passes what it was told */
struct Flow {
  float to = 0; struct Step { double at; float d, T; } way[6]; int n = 0; static float ease(double x) { return smooth((float)clamp((float)x)); }
  float at(double t) const { float v = to; for (int i = 0; i < n; i++) v -= way[i].d * (1 - ease((t - way[i].at) / way[i].T)); return v; } bool moves(double t) const { return n && t < way[n - 1].at + way[n - 1].T; } void set(float v) { to = v; n = 0; }
  void go(float v, double t, float T) { if (v == to) return; int k = 0; for (int i = 0; i < n; i++) if (t < way[i].at + way[i].T) way[k++] = way[i]; n = k; if (n == 6) { const float x = at(t); n = 0; to = x; } way[n++] = {t, v - to, T}; to = v; }
};
/* a colour that does the same */
struct Hue { Color from, to; double at = -9; static constexpr float T = 1.8f; Color is(double t) const { return mix(from, to, Flow::ease((t - at) / T)); } bool moves(double t) const { return t < at + T; } void set(Color c) { from = to = c; at = -9; } void go(Color c, double t) { if (c.r == to.r && c.g == to.g && c.b == to.b) return; from = is(t); to = c; at = t; } };
/* the tone of a metre goes by what it shows at this moment, so it changes as softly as the ring moves. It cools a little lower than it warmed: at a limit it does not go to and fro */ Color heat(Color own, float v, bool memory); /* widgets.cpp */ inline Color warm(Color own, float v, bool memory, float &hot) { hot = clamp(hot, v, v + .04f); return heat(own, hot, memory); }
/* so long a reading takes to arrive: a little longer than it is until the next one, so the one flows into the other */ static constexpr float Arrives = 2.6f;
struct Dial : Living {
  enum Kind { Metre, Timer, Short }; struct Is { Kind kind = Metre; float w = 168, h = 156, veil = .05f, hand = 0, cx = 84, cy = 68, R = 48, wide = 8, from = .625f, all = .75f, ticks[4] = {}; Box past; float line = 1.2f, area = 0, panel = 0; int more = 0; Color ground{0, 0, 0, 0}; } is;
  struct News { float v = 0; Color tone; int heats = 0; /* 1: its tone grows warm when it is much; 2: memory, a little later */ const float *past = nullptr; float most = 1; std::function<wstring(float v, float &held)> say; /* a metre: what is written while it is at v; held: what was, so that it does not waver between two */ wstring number, rest; /* all other words in one, to see whether they are others */ float x = 0, y = 0, size = 0, wide = 0; /* where the number begins, its middle; a metre: how much room it has */ float cell = 0; /* more than 0: every digit has a place so wide, and the others need not move when one of them changes */ int weight = Semi; std::function<void(Pane &, const wstring &number, Color tone)> write; float hand = 0; bool runs = false; double next = 0; /* when it has to be asked again */ };
  std::function<News()> ask; const uint32_t *count = nullptr; /* goes on whenever there is something new to ask for */
  double paint(ID3D11RenderTargetView *to, int w, int h, float ofx, float ofy, float s, double t, bool still) override; bool stale() override { return !begun || (count && *count != seen) || keyOf(is) != painted; } bool plain() override { return true; } void anew() override { begun = false; }
  /* for a test too */ Flow flow; wstring written; /* which parts of the last picture were new: 1 the ring, 2 the line, 4 all */ int news = 4;
private:
  static uint32_t keyOf(const Is &v); uint32_t seen = 0, painted = 0; bool begun = false; News now; float line[60] = {}, W = 0, H = 0, S = 0, held = -1, gap = 2, handFrom = 0, cols[4][2] = {}, roll[4] = {0, 0, 1, 1}; Flow most; float hot = 0; Hue hue; Color inked, shone; double at = -9, wrote = -9, born = -9, slid = -9, heard = -9, told = -9; /* what the last picture was */ float drawn[5] = {}; Ref<ID3D11Texture2D> paper; Ref<ID3D11ShaderResourceView> words; float handAt(double t) const;
};
/* the song: its cover, its colours moving slowly behind the words while it plays, and how far it is */
struct Hung { Ref<ID3D11ShaderResourceView> full, soft; int w = 0, h = 0; uint64_t id = 0; explicit operator bool() const { return (bool)full; } };
struct Song : Living {
  struct Is { float w = 348, h = 156; bool whole = false; /* the cover is the tile */ Box art, bar; float round = 13, dim = 0, foot = .66f, hand = 0; Color tone; bool playing = false; double from = 0 /* when it would have begun */, pos = 0, len = 0, rate = 1; uint64_t cover = 0; int beat = 0; } is; std::shared_ptr<Pixels> pixels;
  double paint(ID3D11RenderTargetView *to, int w, int h, float ofx, float ofy, float s, double t, bool still) override; bool stale() override { return keyOf(is) != painted; } bool plain() override { return true; }
private: static uint32_t keyOf(const Is &v); uint32_t painted = 0; Hung now, was; bool begun = false; double changed = -9, last = 0, gone = 0; float lit = 0;
};
/* a photo: on the board the eye goes slowly over it, on the desktop it stands still; another one comes softly */
struct Photo : Living {
  struct Is { float w = 168, h = 156, hand = 0; bool drifts = false; uint64_t of = 0; } is; std::shared_ptr<Pixels> pixels;
  double paint(ID3D11RenderTargetView *to, int w, int h, float ofx, float ofy, float s, double t, bool still) override; bool stale() override { return keyOf(is) != painted; } bool plain() override { return true; }
private: static uint32_t keyOf(const Is &v); uint32_t painted = 0; Hung now, was; bool begun = false; double changed = -9, last = 0, gone = 0;
};
/* how full the drives are: grooves with a colour in them */
struct Tubes : Living {
  struct Bar { Box b; float v = 0; Color tone; }; struct Is { float w = 168, h = 156, veil = .05f, hand = 0; Color ground{0, 0, 0, 0}; int many = 0; Bar bars[3]; } is;
  double paint(ID3D11RenderTargetView *to, int w, int h, float ofx, float ofy, float s, double t, bool still) override; bool stale() override { return !begun || keyOf(is) != painted; } bool plain() override { return true; } void anew() override { begun = false; }
private: static uint32_t keyOf(const Is &v); uint32_t painted = 0; bool begun = false; Flow flow[3]; Hue hue[3];
};
/* the light of a tile, for those that do not live: the same as in alive.hlsl */ void tileBody(Pane &p, Box r, float round, float veil, float hand); void tileRim(Pane &p, Box r, float round, float hand); /* something that lies deeper than the glass: a field to write in */ void tileSunk(Pane &p, Box r, float round); /* a white edge, so bright above and so bright below */ void tileLip(Pane &p, Box r, float round, float above, float under, float wide);
