// What is changed in a photo: the frame, the light and the colours. The same arithmetic on the screen and in the saved file.
#pragma once
#include "photo.h"
enum Tone { Exposure, Contrast, Lights, Shades, Warmth, Tint, Colour, TONES };
struct Edit {
  float v[TONES] = {}; double x = 0, y = 0, w = 1, h = 1, qx = 0, qy = 0, qw = 1, qh = 1 /* the frame as it was drawn by hand; a turned photo may leave less of it */, angle = 0; int ratio = 0; bool tall = false; Ori ori;
  bool toned() const { for (float a : v) if (std::fabs(a) > .004f) return true; return false; } bool cut() const { return x > 1e-5 || y > 1e-5 || w < 1 - 1e-5 || h < 1 - 1e-5 || std::fabs(angle) > .004; }
  bool same(const Edit &o) const { for (int i = 0; i < TONES; i++) if (std::fabs(v[i] - o.v[i]) > .004f) return false; return std::fabs(x - o.x) + std::fabs(y - o.y) + std::fabs(w - o.w) + std::fabs(h - o.h) < 1e-6 && std::fabs(angle - o.angle) < .004 && ori.same(o.ori) && ratio == o.ratio && tall == o.tall; }
};
/// The arithmetic of the tones, on numbers from 0 to 1 as they stand in the file.
struct Toner { float r, g, b, k, c, hi, lo, s; vector<float> line[3]; explicit Toner(const Edit &e); void run(float &R, float &G, float &B) const; };
Lut lutOver(const Lut &base, const Edit &e);
bool smallCopy(const Tex &t, Raster &out);  // the photo at about 256 pixels, for counting
/// px: turned already, bits per channel 8 or 16, n channels (3 or 4), blue first or red first. Gives the new pixels and their size.
bool applyEdit(vector<uint8_t> &px, int &w, int &h, size_t &line, int bits, int n, bool blueFirst, const Edit &e);
Edit autoTone(const Raster &small_, const Edit &from);
