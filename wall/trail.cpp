#include "layer.h"
/* What the pointer leaves behind it over the desktop: dust of stars, embers, a band of light, petals, bubbles. Every grain is thrown once, flies by itself and goes out; when the last is gone nothing is drawn any more. Lengths are parts of the height of the screen. */
static const double TAU = 6.283185307179586;
enum { Dust_, Embers, Band, Petals_, Bubbles };
float Trail::r() { q ^= q << 13; q ^= q >> 17; q ^= q << 5; return (q >> 8) / 16777216.f; }
static Bit bit(float shape, float x, float y, float w, float h, float turn = 0) { Bit b{}; b.x = x; b.y = y; b.w = w; b.h = h; b.c = std::cos(turn); b.s = std::sin(turn); b.shape = shape; return b; }
static void ink(Bit &b, float r, float g, float bl, float a) { b.r = r; b.g = g; b.b = bl; b.a = a; }
void Trail::throw_(int face, float px, float py, float vx, float vy, float size, bool burst) {
  if (v.size() >= 1400) return;
  Mote m{}; float an = r() * (float)TAU, far_ = std::sqrt(r()), bx = std::cos(an), by = std::sin(an), k = r(), wide = 0, keeps = 0, loose = 0, s = 0; m.seed = r();
  if (face == Dust_) { wide = .019f * far_ * far_; keeps = .04f + .20f * k; loose = .034f; m.life = .8f + 2.4f * r() * r(); m.size = .0008f + .0025f * std::pow(r(), 9.f); s = .06f + .46f * r(); }
  else if (face == Embers) { wide = .009f * far_; keeps = .08f + .22f * k; loose = .045f; m.life = .7f + 1.9f * r() * r(); m.size = .0009f + .0015f * r() * r(); s = .10f + .55f * r(); }
  else if (face == Petals_) { wide = .012f; keeps = .10f; loose = .03f; m.life = 3.2f + 2.6f * r(); m.size = .0078f + .0068f * r(); s = .08f + .26f * r(); }
  else { wide = .010f; keeps = .07f; loose = .02f; m.life = 1.6f + 2.6f * r(); m.size = .0032f + .0135f * std::pow(r(), 2.4f); s = .05f + .22f * r(); }
  m.size *= size; m.x = px + bx * wide * size; m.y = py + by * wide * size; if (burst) m.vx = bx * s, m.vy = by * s - (face == Embers ? .12f : 0); else m.vx = vx * keeps + bx * loose, m.vy = vy * keeps + by * loose; v.push_back(m);
}
/* the way from one place to the next: bent through the places where the pointer was seen, so that a quick turn has no corners */
void Trail::go(int face, float x0, float y0, float cx, float cy, float x1, float y1, float secs, float much, float size) {
  float len = std::hypot(cx - x0, cy - y0) + std::hypot(x1 - cx, y1 - cy); if (len < 1e-5f) return; float vx = (x1 - x0) / max(.004f, secs), vy = (y1 - y0) / max(.004f, secs); { float s = std::hypot(vx, vy); if (s > 2.2f) vx *= 2.2f / s, vy *= 2.2f / s; }
  auto at = [&](float u, float &x, float &y) { float a = (1 - u) * (1 - u), b = 2 * u * (1 - u), c = u * u; x = a * x0 + b * cx + c * x1; y = a * y0 + b * cy + c * y1; };
  if (face == Band) { float step = .0042f; owed += len; int n = min(260, (int)(owed / step)); owed -= n * step; for (int i = 0; i < n && v.size() < 1400; i++) { float u = (i + 1) / (float)n; Mote m{}; at(u, m.x, m.y); m.seed = r(); m.life = .55f + .8f * much; m.age = secs * (1 - u); m.size = size; m.vx = vx * .012f; m.vy = vy * .012f; m.first = cut; cut = false; v.push_back(m); } return; }
  static const float dense[5] = {620, 300, 0, 40, 40}; owed += len * dense[face] * (.35f + 1.3f * much); int n = min(170, (int)owed); owed -= n; for (int i = 0; i < n; i++) { float x, y; at(r(), x, y); throw_(face, x, y, vx, vy, size, false); }
}
void Trail::to(int face, float x, float y, float secs, float much, float size) { if (px > -5) { float mx = (px + x) / 2, my = (py + y) / 2; if (sx > -5) go(face, sx, sy, px, py, mx, my, secs, much, size); else cut = true; sx = mx; sy = my; } px = x; py = y; }
void Trail::step(const Layer &l, float dt, float aspect, bool alone) {
  int face = std::clamp(l.face, 0, 4); float much = l[LMuch], size = l[LSize]; still += dt;
  if (alone && still > .9) { /* in the small picture where it is chosen it shows itself */ own += dt; double a = own * 1.5; to(face, aspect * (.5f + .36f * (float)std::sin(a)), .5f + .27f * (float)std::sin(a * 2 + .5), dt, much, size); }
  else if (!seen.empty()) { float part_ = dt / seen.size(); for (auto &p : seen) { if (p.x < -5) { px = sx = -9; continue; } float x = p.x * aspect, y = p.y; if (p.down) { static const int n[5] = {60, 60, 0, 9, 14}; for (int i = 0; i < n[face] * (.5f + much); i++) throw_(face, x, y, 0, 0, size, true); } if (px > -5 && std::hypot(x - px, y - py) < .0012f) continue; to(face, x, y, part_, much, size); } }
  seen.clear(); float d = dt * l[LSpeed]; t += d;
  for (auto &m : v) { m.age += d; float s = m.seed * 40, drag = face == Band ? 1.2f : face == Petals_ ? 1.5f : 1.9f; m.vx *= std::exp(-drag * d); m.vy *= std::exp(-drag * d); auto turn = [&](float k) { m.vx += k * d * (float)std::sin(t * 1.7 + m.y * 17 + s); m.vy += k * d * (float)std::cos(t * 1.3 + m.x * 15 + s * 1.7); };
    if (face == Dust_) turn(.10f), m.vy += .055f * d; else if (face == Embers) turn(.26f), m.vy -= .22f * d; else if (face == Band) m.vx += .030f * d * (float)std::sin(t * 1.1 + m.x * 9 + m.y * 7), m.vy += .030f * d * (float)std::cos(t * .9 + m.x * 8) - .012f * d; else if (face == Petals_) m.vx += .14f * d * (float)std::sin(t * 1.5 + s), m.vy += .105f * d; else turn(.05f), m.vy -= (.055f + .03f * m.seed) * d;
    m.x += m.vx * d; m.y += m.vy * d; }
  v.erase(std::remove_if(v.begin(), v.end(), [](const Mote &m) { return m.age >= m.life || m.y > 1.08f || m.y < -.1f; }), v.end()); if (v.empty()) owed = 0;
}
void Trail::bits(const Layer &l, const AirLight &al, vector<Bit> &o) const {
  int face = std::clamp(l.face, 0, 4);
  /* never finer than the screen can draw: paler instead */
  auto small = [&](float x, float y, float r, float w, float h, float turn, float a, const float c[3]) { float thin = min(1.f, r * al.tall / 1.8f); Bit b = bit(Flake, x, y, w * r / thin, h * r / thin, turn); a *= thin; ink(b, c[0] * a, c[1] * a, c[2] * a, 0); o.push_back(b); };
  auto glow = [&](float x, float y, float r, float a, const float c[3]) { Bit b = bit(Glow, x, y, r, r); b.u0 = 1; ink(b, c[0] * a, c[1] * a, c[2] * a, 0); o.push_back(b); };
  /* the band: one light after another, close enough to be one line; it grows thin and cool towards its end */
  if (face == Band) { for (size_t i = 0; i < v.size(); i++) { auto &m = v[i]; float e = 1 - m.age / m.life, R = .0105f * m.size * std::pow(e, .75f); if (R < .0002f) continue; float gap = i && !m.first ? std::hypot(m.x - v[i - 1].x, m.y - v[i - 1].y) : .0042f; gap = clamp(gap, .0008f, .012f); float a = std::pow(e, 1.3f), hot = e * e * e, k = a * gap / R; const float c[3] = {mix(.10f, .42f, hot), mix(.62f, .74f, hot), mix(.80f, 1.f, hot)}, w[3] = {.88f, .96f, 1.f}; float in = max(R * .40f, gap * 1.25f), out = max(R, gap * 1.4f); small(m.x, m.y, in, 1, 1, 0, a * gap / in * 1.05f * clamp(R / in * 2.4f), w); small(m.x, m.y, out, 1, 1, 0, a * gap / out * .85f, c); if (i % 3 == 0) glow(m.x, m.y, R * 7 + .004f, k * .20f, c); } return; }
  for (auto &m : v) { float u = m.age / m.life, s = m.seed;
    if (face == Dust_) { static const float gold[3] = {1.f, .74f, .36f}, ice[3] = {.62f, .82f, 1.f}; float c[3]; for (int j = 0; j < 3; j++) c[j] = mix(s > .68f ? ice[j] : gold[j], 1.f, .55f * (1 - u) * (1 - u)); float tw = .35f + .65f * (float)std::pow(.5 + .5 * std::sin(m.age * (7 + 11 * s) + s * 60), 2), a = smooth(u / .04f) * std::pow(1 - u, 1.4f) * tw * 2.3f; small(m.x, m.y, m.size, 1.5f, 1.5f, 0, a, c); if (m.size > .00125f * l[LSize]) glow(m.x, m.y, m.size * 8, a * .10f, c); if (s > .86f) glow(m.x, m.y, .034f * l[LSize], (1 - u) * (1 - u) * .030f, c); /* a haze of light where they are thick */
      if (m.size > .0021f * l[LSize]) { /* the largest shine like a star */ float L = (5.5f + 5 * tw) * (1 - .5f * u); small(m.x, m.y, m.size, .42f, L, .12f, a * .75f, c); small(m.x, m.y, m.size, .42f, L, .12f + (float)TAU / 4, a * .75f, c); } }
    else if (face == Embers) { float heat = std::pow(1 - u, 1.2f), a = smooth(u / .05f) * heat * 1.9f * (.75f + .25f * (float)std::sin(m.age * 19 + s * 50)), v_ = std::hypot(m.vx, m.vy); const float c[3] = {1.25f, .20f + .62f * heat, .03f + .34f * heat * heat}; small(m.x, m.y, m.size, 1.25f, 1.35f + min(9.f, v_ * 15), std::atan2(-m.vx, m.vy), a, c); if (s > .72f) glow(m.x, m.y, m.size * 9, a * .10f, c); }
    else if (face == Petals_) { float fl = m.age * (2.2f + 2.4f * s) * (s > .5f ? 1 : -1) + s * 40, co = std::cos(fl), wide = std::sqrt(co * co + .02f), a = smooth(u / .05f) * smooth((1 - u) / .25f); Bit b = bit(Petal, m.x, m.y, m.size * .80f * wide, m.size, s * 20 + .9f * std::sin(m.age * 1.4f + s * 30)); b.soft = clamp(.0012f / m.size, .02f, .3f); b.u0 = std::fmod(s * 97, 1.f); b.u1 = co > 0 ? 1.f : -1.f; b.u2 = wide; b.u3 = .80f; float up = (.30f + .72f * al.up) * (.70f + .36f * std::pow(std::fabs(std::sin(fl + .9f)), 1.2f)), k = std::fmod(s * 31, 1.f), c3[3] = {.97f, mix(.47f, .74f, k), mix(.58f, .80f, k)}; for (int j = 0; j < 3; j++) c3[j] *= up * mix(1.f, al.lit[j], .6f); ink(b, c3[0], c3[1], c3[2], a); o.push_back(b); }
    else { float grow = smooth(u / .10f), last = smooth((u - .965f) / .035f), R = m.size * (.55f + .45f * grow) * (1 + .30f * last), a = grow * (1 - last) * (.32f + .5f * al.up), wob = 1 + .05f * std::sin(m.age * 6 + s * 40); Bit f = bit(Disc, m.x, m.y, R * wob * .9f, R / wob * .9f); f.soft = .5f; ink(f, .80f * a * .10f, .90f * a * .10f, a * .10f, 0); o.push_back(f); Bit b = bit(Splash, m.x, m.y, R * wob, R / wob, -.7f); ink(b, .82f, .93f, 1.f, min(1.f, a * .72f)); o.push_back(b); static const float w[3] = {1, 1, 1}; small(m.x - R * .36f, m.y - R * .42f, R * .11f, 1.7f, .95f, -.8f, a * 2.3f, w); small(m.x + R * .34f, m.y + R * .44f, R * .13f, 1.8f, .8f, -.8f, a * .7f, w); } }
}
