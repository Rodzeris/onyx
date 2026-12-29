#pragma once
#include "wall.h"
#include "air.h"
#include <functional>
/* What a stage keeps for its layers between two pictures. */
struct Flip; std::shared_ptr<Flip> flipOf(const wstring &path, Pixels &first); double paceOf(const Flip &f); Tex *turnOver(std::shared_ptr<Flip> f, double dt); /* a gif */
bool depthThere(); wstring depthFile(const wstring &pic); void depthAsk(const wstring &pic, const wstring &file, std::function<void(bool)> done); /* how far things are, measured once for a picture */
/* the grains that the pointer threw; in heights of the screen */
struct Trail {
  struct Mote { float x = 0, y = 0, vx = 0, vy = 0, age = 0, life = 1, size = 0, seed = 0; bool first = false; }; struct Seen { float x, y; bool down; }; vector<Mote> v; vector<Seen> seen; float px = -9, py = -9, sx = -9, sy = -9, owed = 0; double still = 0, own = 0, t = 0; bool cut = true, held = false, alone = false; uint32_t q = 0x2545F491;
  void step(const Layer &l, float dt, float aspect, bool alone); void bits(const Layer &l, const AirLight &al, vector<Bit> &out) const;
private: float r(); void throw_(int face, float x, float y, float vx, float vy, float size, bool burst); void to(int face, float x, float y, float secs, float much, float size); void go(int face, float x0, float y0, float cx, float cy, float x1, float y1, float secs, float much, float size);
};
/* ---- the weather outside, over any wallpaper (mood.cpp) ---- */
namespace mood {
enum What { Fog, Clouds, Shafts, Veil, Fall, Beads, Snow, Storm, Stars, Moon, Bloom, Corners, /* the light: how much colour, and red green blue */ GSat, GR, GG, GB, /* where it comes from and its colour */ LightX, LightY, CR, CG, CB, Slant, Wind, Snowy, Heavy, Sets };
struct Set { float v[Sets] = {}; float &operator[](int i) { return v[i]; } float operator[](int i) const { return v[i]; } }; static constexpr double GLIDE = 6.5; /* seconds from one weather to the next */
struct Air {
  Set now, from, to, told; bool toldOnce = false; float u = 1; bool begun = false; int seen = -1, minute = -1, of = -2; double t = 40, cloud = 0, drift = 0, fell = 40, shot = 70, blown = 0; /* its own clock, how far the clouds and the fog have gone */
  Tex mul, add, wide, wide2; DropsRef drops; double drawnAt = -9, bitsAt = -1; bool dirty = true; Ref<ID3D11ShaderResourceView> sky; bool skyAsked = false;
  bool step(double dt, const Look &look, int scene, float up); float pace() const; bool due() const; bool passes() const; bool fine() const;
};
Set aim(const Look &look, int scene, float up); float skyLine(int scene); void rainBits(const AirLight &l, const Set &s, double shot, vector<Bit> &o); void snowBits(const AirLight &l, const Set &s, double fell, double blown, vector<Bit> &o); float glow(double t, float &where);
}
struct More {
  std::map<uint32_t, Trail> trails;
  Ref<ID3D11ShaderResourceView> nearM, nextWide, nextNear; bool measured = false, noMeasure = false; std::shared_ptr<vector<uint8_t>> plan, planLight; /* the same, 160 by 90, for the processor */ float deepIn = 1; /* the pointer's shift fades out and in while the depth is changed under it */
  std::shared_ptr<Flip> flip;
  struct Painted { Ref<ID3D11Texture2D> t; Ref<ID3D11ShaderResourceView> v, prep[4]; Sheet from; int w = 0, h = 0; float y0 = 0, y1 = 1; bool some = false, asked = false; }; std::map<wstring, Painted> sheets;
  struct Run { double t = 40, airT = -1; DropsRef drops; }; std::map<uint32_t, Run> runs;
  struct Pond { Tex a, b; double owed = 0, still = 99, rain = 0; float x = -9, y = -9; bool down = false, calm = true, on = false; struct Fall { float v[8]; }; vector<Fall> falls; }; std::map<uint32_t, Pond> ponds; /* the water of a layer, and what fell into it */
  struct Word { Ref<ID3D11ShaderResourceView> v; int w = 0, h = 0; wstring of, asked; }; std::map<uint32_t, Word> words;
  mood::Air air; Tex mul, add, field, flow, turns, shade, shade0, ground, nothing, where; float shadeOf[16] = {}, shade0Of[16] = {}; vector<Tex> pool; Ref<ID3D11ShaderResourceView> lut, near_; wstring nearOf; float lutOf[8] = {}; float bands[48] = {}; double soundAt = 0; int minute = -1; bool lent = false, sounded = false; std::weak_ptr<Pixels> plain;
};
wstring wordsNow(const Layer &l, int H); Pixels wordsPicture(const Layer &l, int H); Pixels withShade(IWICBitmap *bmp, int w, int h, float u); Ref<ID3D11ShaderResourceView> pictureTexture(const wstring &name, int &w, int &h); /* an empty name: a balloon; w and h without the empty edge that lies round it */ inline int pictureEdge(int side) { return max(8, side * 20 / 100); } wstring clockNow(const Layer &l, int H); Pixels clockPicture(const Layer &l, int H); /* two bytes a point: the letters and their shadow */ bool graded(const Look &l); void grade(const Look &l, vector<uint16_t> &out);
