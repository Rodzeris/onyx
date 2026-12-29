// How everything looks: one small file for all our programs, and the dials of the bar.
#pragma once
#include "ox.h"
/* as it comes: the theme Graphite, the first of `ready`, whatever colour Windows has */
struct Looks { bool windows = false; Color own = hex(0xC9CCD3), ground = hex(0x141416); float tint = 0, see = .4f, light = .4f; wstring style = L"graphite", folders = L"kind", motion = L"full"; };
struct Ready { const wchar_t *name; uint32_t accent, ground; float tint, see, light; const wchar_t *style; };
namespace theme {
extern Looks now; extern const Ready ready[]; extern const int readies; extern const uint32_t accents[11], grounds[5];
Color lifted(Color c); Color shade(float k = 0); float dark(float base); Color hsv(float h, float s, float v); void toHsv(Color c, float &h, float &s, float &v); uint32_t code(Color c); int walk(); wstring six(Color c); bool parse(const wstring &t, Color &c); bool same(Color a, Color b); Color turned(Color c, float by);
void read(); void watch(); void touched(); void accent(Color c); void likeWindows(); void take(const Ready &r); bool is(const Ready &r); void reset(); void live(); void rest(); bool alike(const Looks &a, const Looks &b); void apply(const Looks &l); /* all at once, before the program has a clock */ Color folderTone();
Pixels back(int w, int h, const Looks &l, Color accent);  // the ground of a window, drawn on a worker
}
namespace tune {
enum K { Bright, Sat, Reach, Thick, Glow, Halo, Spread, Speed, Sense, Waves, Tint, Rest, Height, Round, Gap, Tall, Lesser, Linger, Icon, Space, Swell, Wide, Cover, Slide, Delay, Blend, Dark, Blur, Colour, Edge, Black, Count };
struct Dial { const wchar_t *key, *name; wchar_t glyph; float def, lo, hi; const wchar_t *unit; float scale; };
extern const Dial dials[]; extern float v[]; inline float of(K k) { return v[k]; } void load(); void set(K k, float x); float place(K k, float x); float value(K k, float at); wstring say(K k); void back(K from, K to); bool shows(const wchar_t *what, bool d = true); void show(const wchar_t *what, bool on);
extern int from; /* colour of the light: cover, accent, own, slowly changing */ extern Color own; extern bool lit, split, peeks, big; /* the bar over the whole width of the screen, on its edge; its programs at the left and not in the middle; the song in the middle with Start at its left side and the programs at its right; without the wallpaper in its glass */ extern bool broad, leftly, around, solid; void shape(bool b); void side(int l) /* 0 middle, 1 left, 2 around the song */; inline int sided() { return around ? 2 : leftly; } void body(bool s_); void source(int f); void ownColour(Color c); void flags();
}
