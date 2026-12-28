#include "settings.h"
/* Time and language, notifications, account, privacy, updates. */
static Color white(float a) { return {1, 1, 1, a}; }
static wstring ago(double u) { return u > 0 ? agoText(u + 11644473600.0) : L"–"; } /* from seconds since 1970 */

/* ---- time and language ---- */
static wstring shiftText(int m) { wchar_t u[32]; swprintf(u, 32, L"UTC%c%d", m < 0 ? 0x2212 : L'+', std::abs(m) / 60); wstring t = u; if (m % 60) { swprintf(u, 32, L":%02d", std::abs(m) % 60); t += u; } return t; }
static wstring firstPlaces(const wstring &s) { auto a = s.find(L','); if (a == wstring::npos) return s; auto b = s.find(L',', a + 1); return s.substr(0, b); }
void Settings::times() {
  SYSTEMTIME t; GetLocalTime(&t); Box b; float lineH = 40; bool wide = R0 - L0 >= 620; if (stage(132 + (1 + cities.size()) * lineH, b, 30)) {
    float x = b.x, tw = text(timeText(t, false, false), x, b.y + 46, 84, Ink::full, 300, 0, Left, Font::Title); text(timeMark(t), x + tw + 12, b.y + 68, 24, Ink::quiet, 300, 0, Left, Font::Title); text(todayText(t), x + 4, b.y + 104, 16, Ink::full.with(.85f), Normal, b.w); wakeAt = seconds() + 60 - t.wSecond - t.wMilliseconds / 1000. + .02;
    /* the same day in each place: light where it is day there; the line is now */ float yy = b.y + 140, sx_ = b.x + (wide ? 300.f : 176.f), sw = b.r() - sx_ - 30, mins = t.wHour * 60.f + t.wMinute, cw = sw / 24, nx = sx_ + sw * mins / 1440; auto strip_ = [&](const wstring &name_, int shift, int i) {
      float cy = yy + lineH / 2 - 6; SYSTEMTIME o{}; int m = ((int)mins + shift - zone.shift) % 1440; if (m < 0) m += 1440; o.wYear = 2026; o.wMonth = 1; o.wDay = 1; o.wHour = (WORD)(m / 60); o.wMinute = (WORD)(m % 60); text(timeText(o), b.x, cy, 17, i < 0 ? Ink::accent : Ink::full, Semi, 0, Left, Font::Title); if (wide) { text(name_, b.x + 92, cy, 13.5f, Ink::full.with(.85f), Normal, 196); } else text(name_, b.x + 80, cy, 12.5f, Ink::quiet, Normal, 90);
      for (int h = 0; h < 24; h++) { float lh = std::fmod(h + .5f + (shift - zone.shift) / 60.f + 48, 24.f), l = clamp((3.4f + 5.2f * std::sin((lh - 6.5f) / 24 * 6.2832f)) / 7); Box c{sx_ + h * cw + .8f, cy - 7, cw - 1.6f, 14}; fill(c, 3.5f, white(.04f + .26f * l * l)); }
      if (i >= 0) { uint32_t k = id("cityx", i); float o_ = touch(k, {b.r() - 24, cy - 14, 28, 28}, [this, i] { auto was_ = cities; cities.erase(cities.begin() + i); auto save = [this](const vector<wstring> &v) { cities = v; wstring s_; for (auto &x : v) s_ += (s_.empty() ? L"" : L"|") + x; keep::set(L"clocks", s_); poke(); }; rk = id("clocks"); rn = tr(L"Laikrodis"); save(cities); did(L"", [save, was_] { save(was_); }); }); icon(0xE711, b.r() - 10, cy, 9.5f, Ink::full.with(.25f + .6f * o_)); } yy += lineH; };
    float top = yy + lineH / 2 - 6 - 14; strip_(zone.region.empty() ? firstPlaces(zone.place) : zone.region, zone.shift, -1); for (int i = 0; i < (int)cities.size(); i++) { wstring n = cities[i]; int sh = pc::shiftOf(cities[i]); for (auto &p : lands) if (p.key == cities[i]) n = firstPlaces(p.name); strip_(n, sh, i); } fill({nx - .8f, top, 1.6f, yy - top - lineH / 2 + 8}, .8f, Ink::accent);
  }
  group(tr(L"Laikas"), [&] {
    if (row(tr(L"Kiti miestai"))) act(tr(L"Pridėti"), [this, X = ax, Y = ry + rh / 2, m = now] { vector<Choice> c; for (auto &p : lands) if (std::find(cities.begin(), cities.end(), p.key) == cities.end()) c.push_back({0, shiftText(p.shift) + L"   " + p.name, [this, k = p.key] { auto was_ = cities; auto save = [this](const vector<wstring> &v) { cities = v; wstring s_; for (auto &x : v) s_ += (s_.empty() ? L"" : L"|") + x; keep::set(L"clocks", s_); poke(); }; auto v = cities; v.push_back(k); if (v.size() > 8) v.erase(v.begin()); rk = id("clocks"); rn = tr(L"Laikrodis"); save(v); did(L"", [save, was_] { save(was_); }); }}); menuAt(c, (m._31 + X * m._11) / s, (m._32 + (Y + 20) * m._22) / s); });
    if (row(tr(L"24 valandos"))) flip(hours24, [this](bool v) { hours24 = v; pc::day24(v); poke(); }); if (row(tr(L"Savaitė prasideda"))) { vector<wstring> d_; for (int i = 0; i < 7; i++) d_.push_back(weekday(i)); choose(d_, dayOne, [this](int i) { dayOne = i; pc::firstDay(i); }); }
    if (row(tr(L"Laikas ir laiko juosta"), zone.self ? tr(L"Laikas nustatomas automatiškai") : tr(L"Laikas nustatomas ranka"))) { text(zone.name, ax, ry + rh / 2, 13, Ink::full, Semi, R - ax - 26); icon(0xE8A7, R - 8, ry + rh / 2 + .5f, 11, Ink::faint); on([] { run(L"ms-settings:dateandtime"); }); }
  });
  group(tr(L"Kalba"), [&] {
    static double at = -9; static wstring now_; static const auto all = tongues(); if (seconds() - at > 1) { at = seconds(); now_ = spoken(); } vector<wstring> names{tr(L"Automatiškai")}; int me = 0; for (auto &x : all) { if (x.first == now_) me = (int)names.size(); names.push_back(x.second); } if (row(tr(L"Kalba"))) pick(names, me, [](int i) { wstring k = i ? all[i - 1].first : wstring(L"auto"); if (k != spoken()) speak(k); });
    if (row(tr(L"Regionas ir formatai"))) { text(zone.region + (zone.format.empty() ? L"" : L"   " + zone.format), ax, ry + rh / 2, 13, Ink::full, Semi, R - ax - 26); icon(0xE8A7, R - 8, ry + rh / 2 + .5f, 11, Ink::faint); on([] { run(L"ms-settings:regionformatting"); }); }
    wstring ts; for (auto &l : zone.tongues) ts += (ts.empty() ? L"" : L", ") + l; if (row(tr(L"Kalbos"))) { text(ts, ax, ry + rh / 2, 13, Ink::full, Semi, R - ax - 26); icon(0xE8A7, R - 8, ry + rh / 2 + .5f, 11, Ink::faint); on([] { run(L"ms-settings:regionlanguage"); }); }
  });
  if (!lang::all.empty()) group(tr(L"Klaviatūros kalba"), [&] { for (auto k : lang::all) { if (!row(lang::name(k))) continue; bool me = k == lang::now_; float cy = ry + rh / 2, a = glide(rk ^ 6, me ? 1.f : 0.f, 460, .9f); ring(ax + 9, cy, 8.4f, 0, 1, 1.6f, mix(white(.28f), Ink::accent, a)); if (a > .01f) circle(ax + 9, cy, 4.6f * a, Ink::accent); text(lang::brief(k), ax + 32, cy, 13, me ? Ink::full : Ink::quiet, Semi); on([this, k] { if (!dry(L"keyboard")) lang::choose(k); poke(); }); } });
  doors({{tr(L"Rašymas"), L"ms-settings:typing"}, {tr(L"Kalbėjimas"), L"ms-settings:speech"}});
}

/* ---- notifications: who spoke today, and who may ---- */
void Settings::noticesPage() {
  bool z = quiet.mode > 0; Box b; if (notes::there() && stage(156, b)) {
    SYSTEMTIME l; GetLocalTime(&l); FILETIME f; GetSystemTimeAsFileTime(&f); double tn = (((uint64_t)f.dwHighDateTime << 32) | f.dwLowDateTime) / 1e7, t0 = tn - l.wHour * 3600 - l.wMinute * 60 - l.wSecond; vector<const Notice *> v; for (auto &x : notes::list) if (x.when >= t0) v.push_back(&x); std::sort(v.begin(), v.end(), [](auto a, auto c) { return a->when < c->when; });
    float side = max(text(std::to_wstring(v.size()), b.x, b.y + 46, 72, z ? Ink::quiet : Ink::full, 300, 0, Left, Font::Title), text(tr(L"Šiandien"), b.x + 3, b.y + 102, 15, Ink::full.with(.85f))) + 60; Box c{b.x + side, b.y + 6, b.w - side - 12, b.h - 40}; auto X = [&](double t) { return c.x + (float)((t - t0) / 86400) * c.w; }; fill({c.x, c.b(), c.w, 1}, 0, white(.16f)); for (int h = 0; h <= 24; h += c.w < 420 ? 6 : 3) { SYSTEMTIME q_{2026, 1, 0, 1, (WORD)(h % 24), 0, 0, 0}; fill({X(t0 + h * 3600.) - .5f, c.b(), 1, 4}, 0, white(.20f)); text(timeText(q_, false, false), X(t0 + h * 3600.), c.b() + 17, 11.5f, Ink::quiet, Normal, 0, Center); }
    fill({X(tn) - .7f, c.y, 1.4f, c.h}, 0, Ink::accent.with(.6f)); std::map<int, int> high; const Notice *who = nullptr; float hx = 0, hy = 0; int i = 0; for (auto n : v) { float x = X(n->when); int col = (int)(x / 11); int k = high[col]++; float px = col * 11.f + 5.5f, py = c.b() - 9 - k * 11.f; if (py < c.y) continue; float h = touch(id("dot", i++), {px - 5.5f, py - 5.5f, 11, 11}, [] {}); circle(px, py, 4 + h, mix(white(.55f), Ink::accent, h)); if (h > .3f) { who = n; hx = px; hy = py; } } if (who) { FILETIME g; uint64_t q_ = (uint64_t)(who->when * 1e7); g = {(DWORD)q_, (DWORD)(q_ >> 32)}; SYSTEMTIME u, o; FileTimeToSystemTime(&g, &u); SystemTimeToTzSpecificLocalTime(nullptr, &u, &o); tip(who->name + L"   " + timeText(o), hx, max(c.y + 26, hy - 8)); }
  }
  group(L"", [&] {
    if (row(tr(L"Netrukdyti"))) { if (quiet.mode < 0) leave(L"ms-settings:notifications"); else choose({tr(L"Išjungta"), tr(L"Įjungta"), tr(L"Tik žadintuvai")}, quiet.mode, [this](int i) { quiet.mode = i; aside([i] { pc::quiet(i); }); }); }
    if (row(tr(L"Rodyti pranešimus"))) flip(quiet.on, [this](bool v) { quiet.on = v; pc::toasts(v); }); if (row(tr(L"Pranešimų garsai"))) flip(quiet.sound, [this](bool v) { quiet.sound = v; pc::toastFlag(L"NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND", v); }); if (row(tr(L"Rodyti užrakto ekrane"))) flip(quiet.lock, [this](bool v) { quiet.lock = v; pc::toastFlag(L"NOC_GLOBAL_SETTING_ALLOW_TOASTS_ABOVE_LOCK", v); }); if (row(tr(L"Netrukdyti pagal laiką"))) leave(L"ms-settings:notifications");
  }, tr(L"Pranešimai"));
  if (!senders.empty()) group(tr(L"Programos"), [&] { for (auto &x : senders) { with(faces[x.id]); if (row(x.name)) flip(x.on, [this, i = x.id](bool v) { for (auto &o : senders) if (o.id == i) o.on = v; pc::sender(i, v); }); } });
}

/* ---- account ---- */
void Settings::account() {
  Box b; if (stage(tall_(170, .26f, 240), b)) {
    float r = b.h * .46f, cx = b.x + r, cy = b.cy(); if (face) pic(face, {cx - r, cy - r, r * 2, r * 2}, r); else { circle(cx, cy, r, Ink::accent.with(.22f)); text(facts.full.empty() ? L" " : headed(facts.full.substr(0, 1)), cx, cy, r * .8f, Ink::full, 300, 0, Center, Font::Title); }
    float x = cx + r + 38, w_ = b.r() - x; text(facts.full, x, cy - 30, 38, Ink::full, 300, w_, Left, Font::Title); text(facts.admin ? tr(L"Administratorius") : tr(L"Paprastas naudotojas"), x + 1, cy + 8, 14, Ink::full.with(.85f), Normal, w_); text(facts.microsoft ? tr(L"„Microsoft“ paskyra") : tr(L"Vietinė paskyra"), x + 1, cy + 30, 14, Ink::quiet, Normal, w_);
  }
  group(L"", [&] {
    if (row(tr(L"Užrakinti"))) { Do f = [] { if (!dry(L"lock")) LockWorkStation(); }; float w_ = button_(rk ^ 7, tr(L"Užrakinti"), ax, ry + rh / 2, f); on(f); text(L"Win + L", ax + w_ + 16, ry + rh / 2, 13, Ink::quiet); }
    if (row(tr(L"Atsijungti"))) act(tr(L"Atsijungti"), [this] { sure(facts.full, tr(L"Atsijungti"), [] { if (!dry(L"sign out")) ExitWindowsEx(EWX_LOGOFF, SHTDN_REASON_FLAG_PLANNED); }); });
  }, tr(L"Paskyra"));
  doors({{tr(L"Jūsų duomenys ir nuotrauka"), L"ms-settings:yourinfo"}, {tr(L"Prisijungimo būdai"), L"ms-settings:signinoptions"}, {tr(L"El. paštas ir paskyros"), L"ms-settings:emailandaccounts"}, {tr(L"Kiti naudotojai"), L"ms-settings:otherusers"}, {tr(L"Atsarginės kopijos"), L"ms-settings:backup"}, {tr(L"„Windows“ sauga"), L"windowsdefender:"}});
}

/* ---- privacy: three doors, and who went through them ---- */
void Settings::privacy() {
  Box b; if (!doors_.empty() && stage(150, b)) { float cw = b.w / 3; for (int i = 0; i < 3 && i < (int)doors_.size(); i++) { auto &o = doors_[i]; float x = b.x + i * cw; bool open_ = o.on && !o.shut; float a = glide(id("doorg", i), open_ ? 1.f : 0.f, 380, 1); icon(o.icon, x + 20, b.y + 26, 36, o.here ? Ink::accent : Ink::full.with(.30f + .70f * a)); if (!open_) line({x + 1, b.y + 25, 38, 0}, 0, Ink::quiet, 1.6f); text(o.name, x, b.y + 72, 20, Ink::full, 350, cw - 20, Left, Font::Title); text(!open_ ? tr(L"Uždaryta") : o.here ? tr(L"Dabar naudojama") : o.last.empty() ? tr(L"Leidžiama") : o.last, x, b.y + 99, 13.5f, o.here ? Ink::accent : Ink::full.with(.85f), Normal, cw - 24); if (open_ && !o.last.empty()) text(o.here ? o.last : o.when > 0 ? ago(o.when) : L"", x, b.y + 119, 12.5f, Ink::quiet, Normal, cw - 24); } }
  group(tr(L"Kas prieinama programoms"), [&] { for (int i = 0; i < (int)doors_.size(); i++) { auto &o = doors_[i]; if (!row(o.name)) continue; if (o.shut) { text(tr(L"Uždaryta visam kompiuteriui"), ax, ry + rh / 2, 13, Ink::quiet, Semi, R - ax - 26); icon(0xE8A7, R - 8, ry + rh / 2 + .5f, 11, Ink::faint); on([k = wstring(o.key)] { run(k == L"location" ? L"ms-settings:privacy-location" : L"ms-settings:privacy"); }); } else flip(o.on, [this, i](bool v) { doors_[i].on = v; pc::door(doors_[i].key, v); }); } });
  group(L"Windows", [&] { static const wchar_t *fl[4] = {tr(L"Reklama pagal pomėgius"), tr(L"Įsiminti paleistas programas"), tr(L"Pasiūlymai nustatymuose"), tr(L"Svetainėms rodyti mano kalbas")}; for (int i = 0; i < 4; i++) if (row(fl[i])) flip(flags[i], [this, i](bool v) { flags[i] = v; pc::flag(i, v); }); });
  for (int i = 0; i < 3 && i < (int)doors_.size(); i++) if (!guests_[i].empty()) group(doors_[i].name, [&] { if (gather) return; for (auto &g : guests_[i]) { with(pic_(g.path, 48, false)); if (!row(g.name)) continue; float cy = ry + rh / 2; if (g.app) flip(g.on, [this, i, k = g.id](bool v) { for (auto &x : guests_[i]) if (x.id == k) x.on = v; pc::guest(doors_[i].key, k, v); }); text(g.here ? wstring(tr(L"dabar")) : g.when > 0 ? agoText(g.when) : L"", g.app ? R : ax, cy, 13, g.here ? Ink::accent : Ink::quiet, g.here ? Semi : Normal, g.app ? R - ax - 60 : R - ax, g.app ? Right : Left); } });
  doors({{tr(L"Visi privatumo nustatymai"), L"ms-settings:privacy"}});
}

/* ---- updates ---- */
void Settings::updates() {
  auto &u = up_; bool wait = u.waiting > 0 || u.again; Box b; Do look_ = [wait] { run(wait ? L"ms-settings:windowsupdate" : L"ms-settings:windowsupdate-action"); }; if (stage(150, b)) {
    wstring big = !u.read ? tr(L"Tikrinama") : u.again ? tr(L"Reikia paleisti iš naujo") : u.waiting > 0 ? trn(u.waiting, L"Laukia {0} naujinimas|Laukia {0} naujinimai|Laukia {0} naujinimų") : u.paused ? wstring(tr(L"Naujinimai pristabdyti")) : wstring(tr(L"Viskas įdiegta")); float size = 44; while (size > 24 && measure(big, size, 300, Font::Title) > b.w) size -= 2; text(big, b.x, b.y + 28, size, !u.read ? Ink::quiet : Ink::full, 300, b.w, Left, Font::Title); text((facts.windows.empty() ? L" " : facts.windows + L"   " + facts.build) + (u.looked > 0 ? L"      " + trf(L"Tikrinta: {0}", ago(u.looked)) : L""), b.x + 2, b.y + 68, 13.5f, Ink::quiet, Normal, b.w); button_(id("uplook"), wait ? tr(L"Įdiegti") : tr(L"Ieškoti naujinimų"), b.x, b.y + 112, look_, Ink::full, true);
  }
  if (dull()) group(L"", [&] { if (row(tr(L"Ieškoti naujinimų"))) act(tr(L"Ieškoti"), look_); });
  if (!u.names.empty()) group(tr(L"Laukia"), [&] { if (dull()) return; float k = ax; ax = R; for (auto &n : u.names) row(n); ax = k; });
  if (!u.past.empty()) group(tr(L"Įdiegta"), [&] { if (dull()) return; float k = ax; ax = R - 120; for (auto &p : u.past) if (row(p.name, p.good ? L"" : tr(L"Nepavyko"))) text(ago(p.when), R, ry + rh / 2, 13, p.good ? Ink::quiet : Ink::danger, Normal, 0, Right); ax = k; });
  doors({{tr(L"Pristabdyti naujinimus"), L"ms-settings:windowsupdate"}, {tr(L"Visa istorija"), L"ms-settings:windowsupdate-history"}, {tr(L"Papildomos parinktys"), L"ms-settings:windowsupdate-options"}});
}
