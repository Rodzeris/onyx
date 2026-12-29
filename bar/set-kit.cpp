#include "settings.h"
/* What every page is made of: a stage with the real thing, groups that flow into columns, rows with their control on one line, and the few small tools the drawings share. */
static Color white(float a) { return {1, 1, 1, a}; }
static Ref<ID2D1StrokeStyle> &softEnds() { static Ref<ID2D1StrokeStyle> r; if (!r) gfx.d2f->CreateStrokeStyle(D2D1::StrokeStyleProperties(D2D1_CAP_STYLE_ROUND, D2D1_CAP_STYLE_ROUND, D2D1_CAP_STYLE_ROUND, D2D1_LINE_JOIN_ROUND), nullptr, 0, (ID2D1StrokeStyle **)&r.p); return r; }

/* ---- drawing ---- */
void Settings::grad(Box r, float round, Color a, Color b, bool down) { if (alpha <= .002f || r.w <= 0) return; D2D1_GRADIENT_STOP q[2] = {{0, {a.r, a.g, a.b, a.a * alpha}}, {1, {b.r, b.g, b.b, b.a * alpha}}}; Ref<ID2D1GradientStopCollection> c; ((ID2D1RenderTarget *)d.p)->CreateGradientStopCollection(q, 2, D2D1_GAMMA_2_2, D2D1_EXTEND_MODE_CLAMP, &c); Ref<ID2D1LinearGradientBrush> g; d->CreateLinearGradientBrush({{r.x, r.y}, {down ? r.x : r.r(), down ? r.b() : r.y}}, c, &g); d->FillRoundedRectangle({{r.x, r.y, r.r(), r.b()}, round, round}, g); }
static Ref<ID2D1PathGeometry> lineOf(const vector<D2D1_POINT_2F> &p, bool shut) { Ref<ID2D1PathGeometry> g; gfx.d2f->CreatePathGeometry((ID2D1PathGeometry **)&g.p); Ref<ID2D1GeometrySink> k; g->Open(&k); k->BeginFigure(p[0], shut ? D2D1_FIGURE_BEGIN_FILLED : D2D1_FIGURE_BEGIN_HOLLOW); k->AddLines(p.data() + 1, (UINT)p.size() - 1); k->EndFigure(shut ? D2D1_FIGURE_END_CLOSED : D2D1_FIGURE_END_OPEN); k->Close(); return g; }
void Settings::path(const vector<D2D1_POINT_2F> &p, Color c, float w) { if (p.size() < 2 || c.a * alpha <= .002f) return; brush->SetColor({c.r, c.g, c.b, c.a * alpha}); d->DrawGeometry(lineOf(p, false), brush, w, softEnds()); }
/* a sheet of glass on the ground of the window: lighter where the light falls, with an edge that catches it */
void Settings::rim(Box b, float r, float k) { if (alpha <= .002f) return; float w_ = 1 / s; D2D1_GRADIENT_STOP q[3] = {{0, {1, 1, 1, .15f * k * alpha}}, {.35f, {1, 1, 1, .065f * k * alpha}}, {1, {1, 1, 1, .04f * k * alpha}}}; Ref<ID2D1GradientStopCollection> c; ((ID2D1RenderTarget *)d.p)->CreateGradientStopCollection(q, 3, D2D1_GAMMA_2_2, D2D1_EXTEND_MODE_CLAMP, &c); Ref<ID2D1LinearGradientBrush> g; d->CreateLinearGradientBrush({{b.x, b.y}, {b.x, b.y + min(b.h, 160.f)}}, c, &g); d->DrawRoundedRectangle({{b.x + w_ / 2, b.y + w_ / 2, b.r() - w_ / 2, b.b() - w_ / 2}, r, r}, g, w_ * 1.5f); }
void Settings::pane(Box b, float r, float k) { grad(b, r, white(.068f * k), white(.036f * k)); rim(b, r, k); }
/* a small tile with a sign, as the pages at the side have it */
void Settings::tile(wchar_t g, float cx, float cy, float z, Color c, float on) { Box b{cx - z / 2, cy - z / 2, z, z}; float r = z * .29f; Color a = mix(c, Color{1, 1, 1}, .10f), e = mix(c, Color{0, 0, 0}, .22f); a.a = c.a; e.a = c.a; grad(b, r, a, e); rim(b, r, 1.6f); icon(g, cx, cy, z * .56f, on > .5f ? Ink::on : Ink::full); }
/* the space between a line and its ground, fading towards the ground */
void Settings::hill(const vector<D2D1_POINT_2F> &p, float base, Color a, Color b, float top) { if (p.size() < 2) return; auto q = p; q.push_back({p.back().x, base}); q.push_back({p.front().x, base}); D2D1_GRADIENT_STOP s_[2] = {{0, {a.r, a.g, a.b, a.a * alpha}}, {1, {b.r, b.g, b.b, b.a * alpha}}}; Ref<ID2D1GradientStopCollection> c; ((ID2D1RenderTarget *)d.p)->CreateGradientStopCollection(s_, 2, D2D1_GAMMA_2_2, D2D1_EXTEND_MODE_CLAMP, &c); Ref<ID2D1LinearGradientBrush> g; d->CreateLinearGradientBrush({{0, top}, {0, base}}, c, &g); d->FillGeometry(lineOf(q, true), g); }
void Settings::sign(const Pic &p, wchar_t g, float cx, float cy, float z, float a) { if (p) pic(p, {cx - z / 2, cy - z / 2, z, z}, 0, a, false); else if (g) icon(g, cx, cy, z * .72f, Ink::quiet.with(a)); }
/* a few words at the pointer */
float Settings::tip(const wstring &t, float x, float yy) { float tw = measure(t, 12.5f, Semi) + 24; x = clamp(x - tw / 2, L0, max(L0, R0 - tw)); Box b{x, yy - 30, tw, 28}; fill({b.x - 3, b.y - 1, b.w + 6, b.h + 6}, 17, {0, 0, 0, .16f}); fill(b, 14, theme::shade(.12f)); text(t, b.cx(), b.cy(), 12.5f, Ink::full, Semi, 0, Center); return tw; }
/* words that may take a second line; gives back how many lines they took */
float Settings::para(const wstring &t, float x, float cy, float size, Color c, int weight, float width, int lines, Font f) {
  if (t.empty() || width < 12) return 0; if (lines < 2 || measure(t, size, weight, f) <= width) { text(t, x, cy, size, c, weight, width, Left, f); return 1; }
  vector<wstring> v; wstring now_; size_t i = 0; while (i < t.size()) { auto e = t.find(L' ', i); if (e == wstring::npos) e = t.size(); wstring w_ = t.substr(i, e - i); if (now_.empty() && measure(w_, size, weight, f) > width) { /* one long word, or a script without spaces */ size_t n = w_.size(); while (n > 1 && measure(w_.substr(0, n), size, weight, f) > width) n--; v.push_back(w_.substr(0, n)); i += n; if ((int)v.size() == lines - 1) { now_ = t.substr(i); break; } continue; }
    wstring next = now_.empty() ? w_ : now_ + L" " + w_; if (!now_.empty() && measure(next, size, weight, f) > width) { v.push_back(now_); if ((int)v.size() == lines - 1) { now_ = t.substr(i); break; } now_ = w_; } else now_ = next; i = e + 1; } if (!now_.empty()) v.push_back(now_);
  float step = size * 1.28f, y0 = cy - step * (v.size() - 1) / 2; for (auto &s_ : v) { text(s_, x, y0, size, c, weight, width, Left, f); y0 += step; } return (float)v.size();
}
Pic &Settings::pic_(const wstring &p, int size, bool photo) { auto &x = pics[p]; if (!asked[p] && !p.empty()) { asked[p] = true; aside([this, p, size, photo] { auto q = std::make_shared<Pixels>(p[0] == L'*' ? extImage(p.substr(1)) : shellImage(p, size, !photo)); if (!photo) { float f; *q = trimmed(*q, f); } ui([this, p, q] { if (!asked.count(p)) return; pics[p] = gfx.upload(*q); poke(); }); }); } return x; }

/* ---- the plan of a page ---- */
bool Settings::seen(float yy, float h) const { return yy + h > scroll_ + view.y - 420 && yy < scroll_ + view.b() + 420; }
bool Settings::stage(float h, Box &b, float gap) { flowEnd(); b = {L0 + 22, y + 22, R0 - L0 - 44, h}; if (dull()) return false; y += h + 44 + min(gap, 20.f); L = L0; R = R0; if (seen(b.y, h)) pane({L0, b.y - 22, R0 - L0, h + 44}, 18); return seen(b.y, h); }
/* a group goes into the shortest column and stays there as long as the page is open */
int Settings::colsNow() const { float all = R0 - L0; return dull() || colMost < 2 ? 1 : all > 1720 ? colMost : std::clamp((int)((all + 20) / (470 + 20)), 1, 2); }
void Settings::group(const wstring &t0, const Do &f, const wstring &beside) {
  grp = t0; if (dull()) { f(); return; } const wstring &t = t0.empty() && colsNow() > 1 ? beside : t0;
  if (!flowing_) { flowing_ = true; float all = R0 - L0, gap = 20; cols = colsNow(); colW = cols == 1 && page ? min(all, 1180.f) : (all - gap * (cols - 1)) / cols; for (auto &c : colY) c = y; }
  int c = 0; if (cols > 1) { uint32_t k = id("col", page * 4096 + tabs[page] * 512 + cols * 64 + gi); auto i = colOf.find(k); if (i == colOf.end()) { for (int j = 1; j < cols; j++) if (colY[j] < colY[c] - 1) c = j; i = colOf.emplace(k, c).first; } c = i->second; } gi++;
  const float X = L0 + c * (colW + 20), P = inner(), pad = 7, y1 = colY[c], head_ = t.empty() ? 0.f : 32.f; L = X + P; R = X + colW - P; ax = L + std::clamp((R - L) * .46f, 170.f, 372.f); const float y0 = y1 + head_ + pad; uint32_t k = id("card", page * 4096 + tabs[page] * 512 + cols * 64 + gi);
  if (!tallOf.count(k)) { /* seen for the first time: once without being drawn */ size_t a = hots.size(), b = stops.size(), e = live.size(), g = lanes.size(); float al = alpha, dt_ = dt; double w0 = wakeAt; alpha = 0; dt = 0; y = y0; firstRow = true; carded = true; f(); tallOf[k] = y - y0; alpha = al; dt = dt_; wakeAt = w0; hots.resize(a); stops.resize(b); live.resize(e); lanes.resize(g); leads = false; }
  float tall__ = tallOf[k], h_ = glide(k, tall__, 620, 1); if (tall__ > 1) { if (!t.empty()) text(t, X + 4, y1 + 13, 14, Ink::full.with(.92f), Semi, colW - 8, Left, Font::Title); if (seen(y0 - pad, h_ + 2 * pad)) pane({X, y0 - pad, colW, h_ + 2 * pad}); }
  y = y0; firstRow = true; carded = true; f(); carded = false; float now_ = y - y0; if (std::fabs(now_ - tall__) > .5f) { tallOf[k] = now_; poke(); } colY[c] = now_ > 1 ? y + pad + 24 : y1; y = colY[c];
}
void Settings::flowEnd() { if (!flowing_) return; flowing_ = false; y = *std::max_element(colY, colY + cols); L = L0; R = R0; }
/* parts of one page, as words in a line; the search looks into all of them */
void Settings::tabsOf(const vector<wstring> &n, const std::function<void(int)> &f) {
  if (dull()) { for (int i = 0; i < (int)n.size(); i++) { tabNow = i; f(i); } tabNow = -1; return; }
  flowEnd(); int &at = tabs[page]; if (at >= (int)n.size()) at = 0; float all = 0, size = 16; for (auto &x : n) all += measure(x, size, Semi, Font::Title); float gap = clamp((R0 - L0 - all) / max(1, (int)n.size() - 1), 14, 32); if (all + gap * (n.size() - 1) > R0 - L0) size = 14; float x = L0, u0 = L0, uw = 0;
  for (int i = 0; i < (int)n.size(); i++) { float w_ = measure(n[i], size, Semi, Font::Title); uint32_t k = id("tab", page * 16 + i); float h = touch(k, {x - 8, y, w_ + 16, 36}, [this, i] { if (tabs[page] == i) return; tabs[page] = i; picking.clear(); scrollTo = min(scrollTo, scroll_); lit = 0; springs.erase(id("tabin")); poke(); }); text(n[i], x, y + 14, size, Ink::full.with(i == at ? 1 : .5f + .3f * h), Semi, 0, Left, Font::Title); if (i == at) { u0 = x; uw = w_; } x += w_ + gap; }
  float a = glide(id("tabx", page), u0, 420, .92f), b = glide(id("tabw", page), uw, 420, .95f); fill({a, y + 29, b, 2.2f}, 1.1f, Ink::accent); y += 56; float in_ = glide(id("tabin"), 1, 300, 1, 0), al = alpha; tabNow = at; alpha = al * clamp(in_); f(at); flowEnd(); alpha = al; tabNow = -1;
}

/* ---- a row: its name at the left edge, its control on the line all controls share ---- */
void Settings::rowLight(float h) {
  { float k = 1 / s; Box b{(now._31 + (L - 12) * now._11) * k, (now._32 + ry * now._22) * k, (R - L + 24) * now._11 * k, h * now._22 * k}; if (b.y < view.y) { b.h -= view.y - b.y; b.y = view.y; } lanes.push_back({b, rk}); }
  bool here = inside && pop_.empty() && mx * s >= now._31 + (L - 12) * now._11 && mx * s < now._31 + (R + 12) * now._11 && my * s >= now._32 + ry * now._22 && my * s < now._32 + (ry + h) * now._22 && view.has(mx, my) && (!held || held == over); float a = glide(rk ^ 0x51, here ? 1.f : 0.f, 700, 1); fill({L - 12, ry + 1, R - L + 24, h - 2}, 12, white(.045f * a));
  if (lit == rk) { float q_ = 1 - (float)((seconds() - litAt) / 2.2); if (q_ <= 0) lit = 0; else { fill({L - 12, ry + 1, R - L + 24, h - 2}, 12, Ink::accent.with(.24f * smooth(q_))); poke(); } }
  if (keyed && focusOn == rk) line({L - 12, ry + 1, R - L + 24, h - 2}, 12, Ink::accent.with(.8f), 1.5f);
}
bool Settings::row(const wstring &t, const wstring &sub, float h) {
  bool led = leads; leads = false; if (carded && !dull()) h = h < 50 ? 50 : h; rn = t; rk = id("row", grp + L"/" + t + L"/" + std::to_wstring(page * 32 + max(0, tabNow))); if (gather) { if (!t.empty()) rows.push_back({page, tabNow, grp, t, L"", rk}); return false; } if (only && rk != only) return false;
  float in_ = led ? 34 : 0; wstring s_ = sub; if (only) { s_ = grp.empty() || grp == t ? wstring(pages[page].name) : pages[page].name + wstring(L", ") + grp; h = 58; } if (!s_.empty()) h = max(h, 56.f); float name_ = ax - L - 20 - in_; bool two = s_.empty() && measure(t, 14) > name_; if (two) h = max(h, 54.f); ry = y; rh = h; y += h; if (find == rk) findY = ry; if (!only && !seen(ry, h)) return false;
  rowHot = (int)hots.size(); touch(rk, {L - 12, ry, R - L + 24, h}); if (carded && !firstRow) fill({L + in_, ry - .5f / s, R - L - in_, 1 / s}, 0, white(.075f)); firstRow = false; rowLight(h); if (only) { uint32_t go_ = rk; hots[rowHot].click = [this, p = page, go_, tb = tabNow] { go(p, go_, tb); }; }
  if (led) sign(leadPic, leadG, L + 11, ry + h / 2, 22); float x_ = L + in_; if (s_.empty()) para(t, x_, ry + h / 2, 14, Ink::full, Normal, name_); else { text(t, x_, ry + h / 2 - 9.5f, 14, Ink::full, Normal, name_); text(s_, x_, ry + h / 2 + 10, 12, Ink::quiet, Normal, name_); } return true;
}
/* what the row itself does under the hand and the keys */
void Settings::on(Do press, std::function<void(int)> step) { if (press && !only && rowHot >= 0) hots[rowHot].click = press; stops.push_back({rk, ry, rh, L, R - L, press, step}); }

/* ---- controls ---- */
void Settings::turn(uint32_t k, float x, float cy, bool v, Do f, bool can) { float a = glide(k ^ 3, v ? 1.f : 0.f, 460, .84f), h = can ? touch(k, {x - 5, cy - 16, 52, 32}, f) : 0, p = glide(k ^ 5, pressed(k) ? 1.f : 0.f, 800, .9f), o = can ? 1 : .4f; Box b{x, cy - 11.5f, 42, 23}; fill(b, 11.5f, mix(white(.13f + .05f * h), Ink::accent, clamp(a)).fade(o)); float r = 7.8f, w_ = 3.5f * p; Box n{b.x + 11.5f - r + 19 * a - w_ * clamp(a), cy - r, r * 2 + w_, r * 2}; fill(n, r, mix(Color{1, 1, 1}, Ink::on, clamp(a)).fade(o)); }
void Settings::flip(bool v, std::function<void(bool)> set, bool can) { Do press = [this, v, set, k = rk, nm = rn] { rk = k; rn = nm; set(!v); did(v ? tr(L"Išjungta") : tr(L"Įjungta"), [set, v] { set(v); }, true); poke(); }; turn(rk ^ 0x70, R - 42, ry + rh / 2, v, press, can); if (can) on(press); }
float Settings::button_(uint32_t k, const wstring &t, float x, float cy, Do f, Color c, bool strong, bool right) { float w_ = measure(t, 13, Semi) + 30; if (right) x -= w_; Box b{x, cy - 16, w_, 32}; float h = f ? touch(k, b, f) : 0, p = glide(k ^ 5, pressed(k) ? 1.f : 0.f, 900, 1); b = b.in(p * .8f); if (strong) { fill(b, 16, Ink::accent.with(.92f + .08f * h)); text(t, b.cx(), cy, 13, Ink::on, Semi, 0, Center); } else { fill(b, 16, c.with(.075f + .07f * h)); text(t, b.cx(), cy, 13, c.with(f ? 1 : .4f), Semi, 0, Center); } return w_; }
void Settings::act(const wstring &t, Do f, Color c) { Do press = [f] { f(); }; button_(rk ^ 0x71, t, R, ry + rh / 2, press, c, false, true); on(press); }
void Settings::say(const wstring &t, Color c) { text(t, R, ry + rh / 2, 13, c, Semi, R - ax, Right); }
void Settings::radio(bool on_) { float cy = ry + rh / 2, x = R - 11, a = glide(rk ^ 6, on_ ? 1.f : 0.f, 460, .9f); ring(x, cy, 8.4f, 0, 1, 1.6f, mix(white(.28f), Ink::accent, a)); if (a > .01f) circle(x, cy, 4.6f * a, Ink::accent); }
void Settings::outside(const wstring &t, Color c) { text(t, R - 26, ry + rh / 2, 13, c, Semi, R - 26 - ax, Right); icon(0xE8A7, R - 8, ry + rh / 2 + .5f, 11, Ink::faint); }
void Settings::beside(const wstring &w_, const wstring &t, Color c) { float x = R - measure(w_, 13, Semi) - 30 - 14; text(t, x, ry + rh / 2, 13, c, Semi, max(20.f, x - ax), Right); }
void Settings::leave(const wstring &u) { icon(u.rfind(L"ms-", 0) == 0 || u.rfind(L"windows", 0) == 0 ? 0xE8A7 : 0xE76C, R - 7, ry + rh / 2 + .5f, 12.5f, Ink::faint); on([u] { run(u); }); }
void Settings::choose(const vector<wstring> &t, int at, std::function<void(int)> set, bool can) {
  float tw = 0; vector<float> w_; for (auto &x : t) { w_.push_back(measure(x, 13, Semi) + 26); tw += w_.back(); } if (tw > R - ax + 2) { pick(t, at, set); return; }
  const float ax = R - tw; /* it ends where all of them end */ float x = ax, cy = ry + rh / 2, o = can ? 1 : .4f, tx = x, cw = 0; for (int i = 0; i < (int)t.size(); i++) { if (i == at) { tx = x; cw = w_[i]; } x += w_[i]; } Box b{ax, cy - 16, tw, 32}; fill(b, 16, {0, 0, 0, .22f}); line(b, 16, white(.05f), 1); if (at >= 0 && at < (int)t.size()) { float a = glide(rk ^ 0x21, tx, 460, .9f), c = glide(rk ^ 0x22, cw, 460, .95f); fill({a + 2, cy - 14, c - 4, 28}, 14, white(.17f * o)); }
  auto put = [this, at, set, t, k = rk, nm = rn](int i) { if (i == at) return; rk = k; rn = nm; set(i); did(t[i], at >= 0 ? Do([set, at] { set(at); }) : Do()); poke(); }; x = ax; for (int i = 0; i < (int)t.size(); i++) { float h = can ? touch(rk ^ (0x100 + i), {x, cy - 16, w_[i], 32}, [put, i] { put(i); }) : 0; text(t[i], x + w_[i] / 2, cy, 13, Ink::full.with((i == at ? 1 : .55f + .3f * h) * o), Semi, 0, Center); x += w_[i]; } if (can) on({}, [put, at, n = (int)t.size()](int s_) { put(std::clamp(at + s_, 0, n - 1)); });
}
/* one of a few that are better seen than read: a small picture of each, its name under it */
void Settings::shapes(const wstring &t, const vector<wstring> &names, int at, std::function<void(int)> set, std::function<void(Box, int)> draw_) {
  if (dull()) { if (row(t)) choose(names, at, set); return; } const float gap = 16, ch = 74; if (!row(t, L"", ch + 50)) return; int n = (int)names.size(); float cw = min(148.f, (R - ax - 6 - gap * (n - 1)) / n), x = R - 3 - cw * n - gap * (n - 1), y0 = ry + 12;
  auto put = [this, at, set, names, k = rk, nm = rn](int i) { if (i == at) return; rk = k; rn = nm; set(i); did(names[i], [set, at] { set(at); }); poke(); };
  for (int i = 0; i < n; i++) { Box b{x, y0, cw, ch}; float h = touch(rk ^ (0x200 + i), {x - 4, y0 - 4, cw + 8, ch + 34}, [put, i] { put(i); }), on_ = glide(rk ^ (0x210 + i), i == at ? 1.f : 0.f, 460, 1); rounded(b, 9, [&] { if (paper) pic(paper, b, 0, 1, true); else fill(b, 0, theme::shade(.12f)); fill(b, 0, {0, 0, 0, .10f}); draw_(b, i); }); line(b, 9, white(.13f + .10f * h), 1); if (on_ > .01f || h > .01f) line(b.in(-3), 12, mix(white(.35f * h), Ink::accent, on_), 2); text(names[i], b.cx(), b.b() + 18, 12.5f, Ink::full.with(mix(.62f + .25f * h, 1.f, on_)), i == at ? Semi : Normal, cw + gap - 2, Center); x += cw + gap; }
  on({}, [put, at, n](int s_) { put(std::clamp(at + s_, 0, n - 1)); });
}
/* the value, and on a click everything else it could be */
void Settings::pick(const vector<wstring> &t, int at, std::function<void(int)> set, const wstring &shown_) {
  wstring v = !shown_.empty() ? shown_ : at >= 0 && at < (int)t.size() ? t[at] : wstring(L"–"); float w_ = min(measure(v, 13, Semi) + 46, R - ax), cy = ry + rh / 2; const float ax = R - w_; Box b{ax, cy - 16, w_, 32}; float px = (now._31 + ax * now._11) / s, py = (now._32 + (cy + 20) * now._22) / s;
  Do press = [this, t, at, set, px, py, k = rk, nm = rn] { vector<Choice> c; for (int i = 0; i < (int)t.size(); i++) c.push_back({0, t[i], [this, i, at, set, t, k, nm] { if (i == at) return; rk = k; rn = nm; set(i); did(t[i], at >= 0 ? Do([set, at] { set(at); }) : Do()); poke(); }, false, t[i].empty(), i == at}); menuAt(c, px, py); };
  if (shotMode() && pop_.empty()) if (auto e = _wgetenv(L"ONYX_ASK"); e && fold(rn).find(fold(e)) == 0) press(); float h = touch(rk ^ 0x72, b, press); fill(b, 16, white(.06f + .05f * h)); text(v, b.x + 15, cy, 13, Ink::full, Semi, w_ - 40); icon(0xE70D, b.r() - 17, cy + .5f, 9.5f, Ink::quiet); on(press, [set, at, n = (int)t.size(), this, t, k = rk, nm = rn](int s_) { int i = at + s_; if (at < 0 || i < 0 || i >= n || t[i].empty()) return; rk = k; rn = nm; set(i); did(t[i], [set, at] { set(at); }); });
}
/* a line and a knob; the small notch shows where it stood at first, a double click goes back there */
void Settings::slide(float v, float def, const wstring &label, std::function<void(float)> set, int ticks) {
  const float lw_ = max(52.f, measure(label, 13, Semi) + 18), W = min(300.f, R - this->ax - lw_), ax = R - lw_ - W; float cy = ry + rh / 2, r = 8; uint32_t k = rk ^ 0x73; bool mine = held == k; if (!steps.empty() && steps.back().k == rk) steps.back().now = label;
  area(k, {ax - 8, ry, W + 16, rh}, [this, v, def, set, ticks, kk = rk, nm = rn, W, r](float px, float, bool) { float t = clamp((px * (W + 16) - 8 - r) / (W - 2 * r)); if (ticks > 1) t = std::round(t * ticks) / ticks; if (twice && def >= 0) t = def; else if (def >= 0 && std::fabs(t - def) < .012f && !ticks) t = def; if (std::fabs(t - v) < 1e-5f) return; rk = kk; rn = nm; set(t); did(L"", [set, v] { set(v); }); });
  float a = glide(k ^ 3, clamp(v), mine ? 4000.f : 520.f, 1), g = glide(k ^ 4, mine ? 1.f : over == k ? .4f : 0.f, 800, .9f), x = ax + r + a * (W - 2 * r); fill({ax, cy - 1.6f, W, 3.2f}, 1.6f, white(.13f)); fill({ax, cy - 1.6f, x - ax, 3.2f}, 1.6f, Ink::accent); if (ticks > 1 && ticks < 21) for (int i = 0; i <= ticks; i++) circle(ax + r + (W - 2 * r) * i / ticks, cy + 12, 1.1f, white(.20f)); if (def >= 0 && std::fabs(v - def) > .004f) fill({ax + r + def * (W - 2 * r) - .8f, cy - 13, 1.6f, 5}, .8f, white(.42f));
  circle(x, cy + .8f, r + 1.4f * g + 1, {0, 0, 0, .28f}); circle(x, cy, r + 1.4f * g, Ink::full); text(label, R, cy, 13, Ink::full, Semi, 0, Right); on({}, [this, set, v, ticks, k = rk, nm = rn](int d_) { float t = clamp(v + d_ * (ticks > 1 ? 1.f / ticks : .05f)); if (t == v) return; rk = k; rn = nm; set(t); did(L"", [set, v] { set(v); }); });
}
/* ---- figures ---- */
void Settings::fact(float x, float yy, const wstring &k, const wstring &v, float w_, bool right) { text(k, x, yy, 12, Ink::quiet, Normal, w_, right ? Right : Left); text(v.empty() ? L"–" : v, x, yy + 19, 14, Ink::full, Semi, w_, right ? Right : Left); }
void Settings::rounded(Box b, float r, const Do &f) { Ref<ID2D1RoundedRectangleGeometry> g; gfx.d2f->CreateRoundedRectangleGeometry(D2D1_ROUNDED_RECT{{b.x, b.y, b.r(), b.b()}, r, r}, &g); d->PushLayer(D2D1::LayerParameters1({b.x, b.y, b.r(), b.b()}, g), nullptr); f(); d->PopLayer(); }
void Settings::spark(Box b, const vector<float> &v, Color c, float top) { if (v.size() < 2 || top <= 0) return; vector<D2D1_POINT_2F> p; for (size_t i = 0; i < v.size(); i++) p.push_back({b.x + b.w * i / (v.size() - 1), b.b() - b.h * clamp(v[i] / top)}); hill(p, b.b(), c.with(.20f), c.with(0), b.y); path(p, c, 1.6f); circle(p.back().x, p.back().y, 2.6f, c); }
/* who takes how much, side by side; the widest first */
void Settings::strip(Box all_, const vector<std::pair<wstring, uint64_t>> &v, std::function<void(int)> f) {
  uint64_t all = 0; for (auto &x : v) all += x.second; if (!all) return; const float h = all_.h, y = all_.y; float W = all_.w, x = all_.x; int n = (int)v.size(); for (int i = 0; i < n; i++) { float w_ = (float)((double)v[i].second / all * (W - 3.f * (n - 1))); if (w_ < 7 || x + w_ > all_.r() + 1) break; auto cut = v[i].first.find(L'\t'); wstring at = v[i].first.substr(0, cut), nm = v[i].first.substr(cut + 1); uint32_t k = id("strip", nm); Box b{x, y, w_, h}; float a = touch(k, b, [f, i] { f(i); }); fill(b, min(10.f, w_ / 2), white(.11f - .05f * i / max(1, n) + .07f * a)); float z = min(min(34.f, w_ - 14), h * .4f); if (z >= 13) sign(pic_(at, 64, false), 0xE71D, b.cx(), b.y + h * (w_ > 84 ? .36f : .5f), z); if (w_ > 84) { text(nm, b.cx(), b.y + h * .66f, 12.5f, Ink::full, Normal, w_ - 14, Center); text(sizeText(v[i].second), b.cx(), b.y + h * .66f + 18, 12, Ink::quiet, Normal, w_ - 12, Center); } x += w_ + 3; }
}
/* the hand on a place: how far across and down it is, 0 to 1 */
void Settings::area(uint32_t k, Box b, std::function<void(float, float, bool)> f) { touch(k, b, {}, {}, {}, [this, b, f, X = now](float px, float py, bool up_) { float m = X._11 / s, n = X._22 / s; f(clamp((px - X._31 / s - b.x * m) / (b.w * m)), clamp((py - X._32 / s - b.y * n) / (b.h * n)), up_); poke(); }); }
void Settings::sure(const wstring &head_, const wstring &yes, Do f) { menuAt({{0, yes, f, true}, {0, tr(L"Atšaukti"), [] {}}}, mx, my, head_); }

/* ---- colours ---- */
/* a row of ready colours, the last circle opens the field of all colours */
void Settings::colour(const wchar_t *key_, Color c, bool mine, const vector<Color> &sw, std::function<void(Color)> set) {
  float gap = min(33.f, (R - ax - 12) / (sw.size() + 1)), x = R - 14 - gap * sw.size(), cy = ry + rh / 2; bool open_now = picking == key_, among = false; for (auto &z : sw) if (mine && theme::same(z, c)) among = true; auto put = [this, set, c, k = rk, nm = rn](Color z) { rk = k; rn = nm; typing.clear(); set(z); did(L"", [set, c] { set(c); }); poke(); };
  for (int i = 0; i < (int)sw.size(); i++) { Color z = sw[i]; bool on_ = mine && theme::same(z, c); float h = touch(id("sw", wstring(key_) + std::to_wstring(i)), {x - gap / 2, cy - 17, gap, 34}, [put, z] { put(z); }), r = min(11.f, gap * .36f) + 1.2f * h; circle(x, cy, r, z); ring(x, cy, r, 0, 1, 1, white(.18f)); if (on_) ring(x, cy, r + 4, 0, 1, 1.8f, white(.85f)); x += gap; }
  uint32_t k = id("other", wstring(key_)); float h = touch(k, {x - gap / 2, cy - 17, gap, 34}, [this, key_ = wstring(key_)] { bool was_ = picking == key_; picking = was_ ? L"" : key_; typing.clear(); field = was_ ? 0 : 2; poke(); }), r = min(10.5f, gap * .34f) + h; for (int i = 0; i < 12; i++) ring(x, cy, r, i / 12.f, 1 / 12.f + .004f, 3.2f, theme::hsv(i / 12.f + .04f, .62f, 1)); if (mine && !among) circle(x, cy, r - 4.4f, c); else icon(open_now ? 0xE70E : 0xE710, x, cy, 8.5f, Ink::full.with(.8f)); if ((mine && !among) || open_now) ring(x, cy, r + 4.6f, 0, 1, 1.6f, white(.6f));
  if (open_now && !only) picker(c, put);
}
/* hue to the right, less colour downwards; under it the brightness and the code */
void Settings::picker(Color c, std::function<void(Color)> set) {
  static float H = 0, S = 0, V = 1; if (!theme::same(theme::hsv(H, S, V), c)) { float h = H; theme::toHsv(c, h, S, V); H = h; } picked = set; Box f{ax, y + 4, R - ax, 128}, l{f.x, f.b() + 12, f.w - 112, 20}, t{f.r() - 98, l.y - 8, 98, 36};
  if (!field_) { Pixels p; p.h = 64; p.w = 192; p.px.resize(p.w * p.h * 4); for (int j = 0; j < p.h; j++) for (int i = 0; i < p.w; i++) { Color q_ = theme::hsv((i + .5f) / p.w, 1 - (j + .5f) / p.h, 1); auto o = &p.px[(j * p.w + i) * 4]; o[0] = (uint8_t)(q_.b * 255); o[1] = (uint8_t)(q_.g * 255); o[2] = (uint8_t)(q_.r * 255); o[3] = 255; } field_ = gfx.upload(p); }
  if (field_) { Ref<ID2D1BitmapBrush1> b; D2D1_BITMAP_BRUSH_PROPERTIES1 bp{D2D1_EXTEND_MODE_CLAMP, D2D1_EXTEND_MODE_CLAMP, D2D1_INTERPOLATION_MODE_LINEAR}; D2D1_BRUSH_PROPERTIES pp{alpha, D2D1::Matrix3x2F(f.w / field_.w, 0, 0, f.h / field_.h, f.x, f.y)}; d->CreateBitmapBrush(field_.bmp, &bp, &pp, &b); d->FillRoundedRectangle({{f.x, f.y, f.r(), f.b()}, 12, 12}, b); } line(f, 12, white(.12f)); if (V < .999f) fill(f, 12, {0, 0, 0, (1 - V) * .55f});
  area(id("pfield"), f, [set](float u, float v, bool) { H = min(u, .9999f); S = 1 - v; if (V < .05f) V = 1; set(theme::hsv(H, S, V)); }); float kx = f.x + H * f.w, ky = f.y + (1 - S) * f.h; circle(kx, ky, 9.5f, {0, 0, 0, .35f}); circle(kx, ky, 8.2f, {1, 1, 1}); circle(kx, ky, 6.2f, theme::hsv(H, S, V));
  grad(l, 10, {0, 0, 0}, theme::hsv(H, S, 1), false); line(l, 10, white(.12f)); area(id("pline"), l, [set](float u, float, bool) { V = u; set(theme::hsv(H, S, V)); }); float lx = l.x + clamp(V * l.w, 10, l.w - 10); circle(lx, l.cy(), 9.4f, {0, 0, 0, .35f}); circle(lx, l.cy(), 8.1f, {1, 1, 1}); circle(lx, l.cy(), 6, theme::hsv(H, S, V));
  float h = touch(id("pcode"), t, [this] { field = 2; typing.clear(); poke(); }); bool on_ = field == 2; fill(t, 12, white(.06f + .03f * h)); if (on_) line(t, 12, Ink::accent.with(.75f), 1.3f); text(L"#", t.x + 17, t.cy(), 13, Ink::quiet, Semi, 0, Center); text(on_ && !typing.empty() ? typing : theme::six(c), t.x + 27, t.cy(), 13, on_ && typing.empty() ? Ink::quiet : Ink::full, Semi); y += 188;
}

/* ---- what is still only in Windows: words in a line, not a list ---- */
void Settings::doors(const vector<Way> &v) { doors(tr(L"Dar Windows nustatymuose"), v); }
void Settings::doors(const wstring &title, const vector<Way> &v) {
  group(title, [&] {
    if (dull()) { for (auto &x : v) if (row(x.name)) leave(x.url); return; }
    float x = L, cy = y + 26; for (auto &o : v) {
      rn = o.name; rk = id("row", grp + L"/" + o.name + L"/" + std::to_wstring(page * 32 + max(0, tabNow))); float w_ = measure(o.name, 13, Semi) + 48; if (x > L && x + w_ > R) { x = L; cy += 42; } if (find == rk) findY = cy; float h = touch(rk, {x, cy - 17, w_, 34}, [u = o.url] { run(u); }); fill({x, cy - 17, w_, 34}, 17, white(.055f + .06f * h));
      if (lit == rk) { float a = 1 - (float)((seconds() - litAt) / 2.2); if (a > 0) { fill({x, cy - 17, w_, 34}, 17, Ink::accent.with(.24f * smooth(a))); poke(); } else lit = 0; } if (keyed && focusOn == rk) line({x, cy - 17, w_, 34}, 17, Ink::accent.with(.8f), 1.5f);
      text(o.name, x + 16, cy, 13, Ink::full.with(.80f + .20f * h), Semi, R - x - 34); icon(0xE8A7, x + min(w_ - 18, R - x - 9), cy + .5f, 9.5f, Ink::quiet); stops.push_back({rk, cy - 17, 34, x, w_, [u = o.url] { run(u); }, {}}); x += w_ + 8; } y = cy + 26; });
}
