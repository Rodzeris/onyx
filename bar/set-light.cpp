#include "settings.h"
/* A lighter Windows: one button, what it gains, and each switch with its price in plain words. */
void stale_();
/* what the button speaks of: the set that is chosen */
static bool meant(const light::State &s, int set) { return !s.shut && (set ? s.strong : s.gentle); }
void Settings::readLight() { fetch<light::All>([] { return light::look(); }, [this](light::All &a) { light_ = a; lightRead = true; if (lightSet < 0) lightSet = weak::pc().grade ? 1 : 0; stale_(); }); }
/* on a thread of its own: Windows may ask, and the person may think it over */
void Settings::lighten(std::function<light::Said()> f) { if (lightBusy) return; lightBusy = true; lightSaid = 0; poke(); apart([this, f] { int r = f(); ui([this, r] { lightBusy = false; lightSaid = r; readLight(); if (is(L"light")) readBoots(); poke(); }); }); }
void Settings::lightPage() {
  auto &a = light_; int left = 0, off = 0, procs = 0, freed = 0, waits = 0; uint64_t mem = 0, gone = 0; vector<wstring> ids; for (auto &s : a.v) { if (meant(s, lightSet) && s.on) { left++; procs += s.procs; mem += s.mem; ids.push_back(s.id); } if (s.ours && !s.on) { off++; if (s.had > s.procs) freed += s.had - s.procs; if (s.held > s.mem) gone += s.held - s.mem; waits += s.procs > 0; } }
  Box b; const bool light = lightRead && !left, any = off || a.boots; Do make = [this, ids] { lighten([ids] { return light::turn(ids, false); }); }, back_ = [this] { lighten([] { return light::back(); }); };
  if (stage(158, b, 30)) {
    wstring big = !lightRead ? tr(L"Tikrinama") : light ? tr(L"Windows lengvas") : tr(L"Windows gali būti lengvesnis"); float size = 44; while (size > 24 && measure(big, size, 300, Font::Title) > b.w) size -= 2; text(big, b.x, b.y + 28, size, lightRead ? Ink::full : Ink::quiet, 300, b.w, Left, Font::Title);
    /* only what was measured: now, and at the moment each part was switched off */
    float x = b.x + 2; auto word = [&](const wstring &v, const wstring &t) { float w_ = max(measure(v, 19, Semi, Font::Title), measure(t, 12.5f)); if (x + w_ > b.r()) return; text(v, x, b.y + 74, 19, Ink::full, Semi, 0, Left, Font::Title); text(t, x, b.y + 95, 12.5f, Ink::quiet); x += w_ + 38; };
    if (lightRead) { if (left) { word(std::to_wstring(left), tr(L"Dar įjungta")); if (procs) word(std::to_wstring(procs), tr(L"Procesai fone")); if (mem) word(sizeText(mem), tr(L"Jų atmintis")); } if (off) word(std::to_wstring(off), tr(L"Išjungė Onyx")); if (freed) word(L"\x2212" + std::to_wstring(freed), tr(L"Procesai fone")); if (gone) word(L"\x2212" + sizeText(gone), tr(L"Atmintis")); if (a.boots) word(L"\x2212" + std::to_wstring(a.boots), tr(L"Paleidžiant")); if (!left && !any) text(tr(L"Nereikalingos Windows dalys jau išjungtos."), b.x + 2, b.y + 80, 14, Ink::full.with(.85f), Normal, b.w); }
    x = b.x; if (left) x += button_(id("lighten"), tr(L"Palengvinti Windows"), x, b.y + 140, lightBusy ? Do() : make, Ink::full, true) + 12; if (any) x += button_(id("lightback"), tr(L"Grąžinti viską, kaip buvo"), x, b.y + 140, lightBusy ? Do() : back_) + 12;
    wstring said = lightBusy ? tr(L"Keičiama") : a.blind || lightSaid == light::NoNote ? tr(L"Nepavyko užsirašyti, kaip buvo, todėl niekas nepakeista.") : lightSaid == light::Refused ? tr(L"Kam reikia administratoriaus, liko kaip buvo.") : lightSaid == light::Partly ? tr(L"Dalies pakeisti Windows neleido.") : waits ? tr(L"Dalis įsigalios kitą kartą prisijungus.") : L""; if (!said.empty()) para(said, x + (x > b.x ? 6 : 2), b.y + 140, 13, lightSaid && !lightBusy ? Ink::danger : Ink::quiet, Normal, b.r() - x - 6);
  }
  if (dull()) group(L"", [&] { if (row(tr(L"Palengvinti Windows"))) act(tr(L"Palengvinti"), make); if (any && row(tr(L"Grąžinti viską, kaip buvo"))) act(tr(L"Grąžinti"), back_); });
  group(tr(L"Kiek lengvinti"), [&] {
    auto &p = weak::pc(); int wish = lightWish < 0 ? lightWish = weak::wish() : lightWish; wstring pc_ = trf(L"{0} GB", (int)std::lround(p.ram)) + L", " + trn(p.cores, L"{0} branduolys|{0} branduoliai|{0} branduolių") + (p.slowDisk ? L", " + wstring(tr(L"lėtas diskas")) : L"") + (p.plainCard ? L", " + wstring(tr(L"be vaizdo plokštės")) : p.why.find(L"card") != wstring::npos ? L", " + wstring(tr(L"vaizdo plokštė procesoriuje")) : L"");
    /* the reasons stand under the name and its buttons, over the whole width: beside three buttons a few words a line were left for them */
    auto lines = [&](const wstring &one, const wstring &two = L"") { if (only || gather) return; float y0 = y - 1; for (auto t_ : {&one, &two}) if (!t_->empty()) { int n = measure(*t_, 12) <= R - L ? 1 : (int)para(*t_, L, -9999, 12, Ink::quiet.with(0), Normal, R - L, 4); para(*t_, L, y0 + (n - 1) * 7.7f, 12, Ink::quiet, Normal, R - L, 4); y0 += n * 15.4f + 3; } y = y0 + 5; };
    wstring w1 = p.grade ? trf(L"{0}: verta stipraus rinkinio", pc_) : trf(L"{0}: pakanka švelnaus rinkinio", pc_); if (row(L"Windows", only ? w1 : L"")) choose({tr(L"Švelnus"), tr(L"Stiprus")}, max(0, lightSet), [this](int i) { lightSet = i; }); lines(w1);
    wstring o1 = tr(L"Mažiau kadrų fonui, valdikliams ir muzikos šviesai, mažesnė paveikslėlių atsarga aplankuose."), o2 = wish ? wstring() : p.grade == 2 ? trf(L"{0}: silpnas, taupoma viskas, kas galima", pc_) : p.grade ? trf(L"{0}: vidutinis, taupoma šiek tiek", pc_) : trf(L"{0}: stiprus, nieko netaupoma", pc_); if (row(L"Onyx", only ? o1 : L"")) choose({tr(L"Automatiškai"), tr(L"Visada"), tr(L"Niekada")}, wish, [this](int i) { lightWish = i; if (!shotMode() && !dry(L"spare Onyx")) weak::wish(i); }); lines(o1, o2);
  });
  static const wchar_t *heads[3] = {tr(L"Tą patį daro ir Onyx"), tr(L"Kas dirba fone"), tr(L"Greitis akiai")};
  for (int g = 0; g < 3; g++) if (std::any_of(a.v.begin(), a.v.end(), [&](auto &s) { return s.group == g; })) group(heads[g], [&] {
    for (auto &s : a.v) { if (s.group != g) continue; float k = ax; ax = only ? k : R - 128; float room = ax - L - 20; bool two = !dull() && measure(s.what, 12) > room; bool on_ = row(s.name, two ? wstring(L" ") : s.what, two ? 74 : 56); if (!on_) { ax = k; continue; } if (two) para(s.what, L, ry + rh / 2 + 17, 12, Ink::quiet, Normal, room);
      float cy = ry + rh / 2; if (!only) { ax = R - 42; if (s.on && s.mem >= 1000000) text(sizeText(s.mem), R - 56, cy, 13, Ink::full.with(.8f), Semi, 0, Right); else if (s.admin && !s.shut) icon(0xEA18, R - 64, cy, 12, Ink::faint); /* Windows will ask */ }
      if (s.shut) { text(tr(L"Išjungta"), R, cy, 13, Ink::quiet, Semi, 0, Right); ax = k; continue; }
      flip(s.on, [this, i = s.id](bool v) { for (auto &x : light_.v) if (x.id == i) x.on = v; lighten([i, v] { return light::turn({i}, v); }); }, !lightBusy); ax = k; }
  });
  /* programs of Microsoft that come with Windows: offered, never switched off by the button */
  static const wchar_t *theirs[] = {L"onedrive", L"teams", L"msedge", L"copilot", L"yourphone", L"phone link", L"skype", L"gamingapp", L"cortana"}; vector<Boot *> few; for (auto &q_ : boots) { if (q_.machine) continue; wstring n = fold(q_.name + L" " + q_.path + L" " + q_.value); for (auto t : theirs) if (n.find(t) != wstring::npos) { few.push_back(&q_); break; } }
  group(tr(L"Paleidžiama su Windows"), [&] {
    for (auto q_ : few) { with(q_->path.empty() || (!seen(y, 56) && !only) ? Pic{} : pic_(q_->path, 48, false)); float k = ax; ax = only ? k : R - 128; bool on_ = row(q_->name); if (!on_) { ax = k; continue; } if (!only) { ax = R - 42; if (q_->mem) text(sizeText(q_->mem), R - 56, ry + rh / 2, 13, Ink::full.with(.8f), Semi, 0, Right); }
      flip(q_->on, [this, v = q_->value](bool on2) { for (auto &x : boots) if (x.value == v) { x.on = on2; bool t = !x.task.empty(); wstring key = t ? L"Software\\Classes\\Local Settings\\Software\\Microsoft\\Windows\\CurrentVersion\\AppModel\\SystemAppData\\" + x.task : wstring(L"Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\StartupApproved\\") + (x.folder ? L"StartupFolder" : L"Run"), val = t ? wstring(L"State") : v; lighten([key, val, t, on2] { return light::boot(key, val, t, on2); }); break; } }, !lightBusy); ax = k; }
    if (row(tr(L"Visos paleidimo programos"))) { icon(0xE76C, R - 7, ry + rh / 2 + .5f, 12.5f, Ink::faint); on([this] { go(pageOf(L"boot")); }); }
  });
}
