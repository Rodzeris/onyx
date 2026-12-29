#include "ui.h"
#include <taskschd.h>
#include <winsvc.h>
/* A lighter Windows. Every part is one or more small settings that Windows itself knows: a value in the registry, a service, a task. Nothing is removed. Safety, updates, the search index, sound, networks and notifications are never touched. */
extern bool testGrounded;
namespace light {
enum Kind { User, Machine, Service, Task, Spi, Mode }; /* Machine, Service and Task need an administrator */
struct Part { Kind kind; const wchar_t *where, *name, *less, *full; }; /* less: how it is when it is light; full: how Windows has it by itself */
struct Item { const wchar_t *id, *name, *what; int group; int sets; /* 1 the gentle set, 2 the strong one, 4 the strong one on a weak computer: it makes the widgets of Onyx stand still too, 8 not with a slow disc */ vector<Part> parts; };
#define CV L"Software\\Microsoft\\Windows\\CurrentVersion\\"
static const wchar_t *cdm = CV L"ContentDeliveryManager", *adv = CV L"Explorer\\Advanced", *edge = L"SOFTWARE\\Policies\\Microsoft\\Edge", *fast = L"g:{DED574B5-45A0-4F42-8737-46345C09C238}", *even = L"g:{00000000-0000-0000-0000-000000000000}";
static const vector<Item> &items() {
  static const vector<Item> v = {
    /* The policy is the documented way; the switch of the taskbar itself (TaskbarDa) is guarded by Windows against other programs. */
    {L"widgets", tr(L"Windows valdikliai"), tr(L"Onyx turi savo. Windows valdikliai veikia fone, net kai jų nematyti."), 0, 3, {{Machine, L"SOFTWARE\\Policies\\Microsoft\\Dsh", L"AllowNewsAndInterests", L"d:0", L"-"}}},
    {L"web", tr(L"Internetas Windows paieškoje"), tr(L"Windows paieška fone laiko naršyklę. Failų ir programų paieška lieka."), 0, 3, {{User, CV L"SearchSettings", L"IsWebSuggestionsEnabled", L"d:0", L"d:1"}, {User, CV L"SearchSettings", L"IsDynamicSearchBoxEnabled", L"d:0", L"d:1"}, {User, CV L"Search", L"BingSearchEnabled", L"d:0", L"-"}}},
    {L"game", tr(L"Žaidimų įrašymas fone"), tr(L"Win + G nebeįrašys. Ekraną filmuoja Onyx."), 0, 3, {{User, CV L"GameDVR", L"AppCaptureEnabled", L"d:0", L"d:1"}, {User, CV L"GameDVR", L"HistoricalCaptureEnabled", L"d:0", L"-"}, {User, L"System\\GameConfigStore", L"GameDVR_Enabled", L"d:0", L"d:1"}}},
    {L"edge", tr(L"„Edge“ fone"), tr(L"Lieka paleista ir uždaryta. Išjungus pirmą kartą atsivers lėčiau ir rašys, kad yra valdoma."), 1, 3, {{Machine, edge, L"StartupBoostEnabled", L"d:0", L"-"}, {Machine, edge, L"BackgroundModeEnabled", L"d:0", L"-"}}},
    {L"ads", tr(L"Pasiūlymai ir reklama"), tr(L"Windows pati atsiunčia siūlomas programas, patarimus ir skelbimus."), 1, 3, {{User, cdm, L"SilentInstalledAppsEnabled", L"d:0", L"d:1"}, {User, cdm, L"SystemPaneSuggestionsEnabled", L"d:0", L"d:1"}, {User, cdm, L"SoftLandingEnabled", L"d:0", L"d:1"}, {User, cdm, L"SubscribedContent-338388Enabled", L"d:0", L"d:1"}, {User, cdm, L"SubscribedContent-338389Enabled", L"d:0", L"d:1"}, {User, cdm, L"SubscribedContent-310093Enabled", L"d:0", L"d:1"}, {User, adv, L"Start_IrisRecommendations", L"d:0", L"-"}, {User, adv, L"ShowSyncProviderNotifications", L"d:0", L"-"}, {User, CV L"UserProfileEngagement", L"ScoobeSystemSettingEnabled", L"d:0", L"-"}}},
    {L"reports", tr(L"Ataskaitos „Microsoft“"), tr(L"Naudojimo duomenų tarnyba ir jos užduotys. Reikalinga tik „Windows Insider“."), 1, 3, {{Service, L"DiagTrack", L"", L"v:4", L"v:2"}, {Task, L"\\Microsoft\\Windows\\Customer Experience Improvement Program", L"Consolidator", L"t:0", L"t:1"}, {Task, L"\\Microsoft\\Windows\\Customer Experience Improvement Program", L"UsbCeip", L"t:0", L"t:1"}, {Task, L"\\Microsoft\\Windows\\DiskDiagnostic", L"Microsoft-Windows-DiskDiagnosticDataCollector", L"t:0", L"t:1"}, {Task, L"\\Microsoft\\Windows\\Autochk", L"Proxy", L"t:0", L"t:1"}, {Task, L"\\Microsoft\\Windows\\Feedback\\Siuf", L"DmClient", L"t:0", L"t:1"}, {Task, L"\\Microsoft\\Windows\\Feedback\\Siuf", L"DmClientOnScenarioDownload", L"t:0", L"t:1"}}},
    {L"share", tr(L"Naujinimų siuntimas kitiems"), tr(L"Jūsų kompiuteris nebedalys naujinimų kitiems. Pats juos gaus kaip visada."), 1, 3, {{Machine, L"SOFTWARE\\Policies\\Microsoft\\Windows\\DeliveryOptimization", L"DODownloadMode", L"d:0", L"-"}}},
    {L"compat", tr(L"Suderinamumo tikrinimas"), tr(L"Peržiūri visas programas ir ilgai naudoja diską. Didįjį atnaujinimą Windows gali pasiūlyti vėliau."), 1, 2, {{Task, L"\\Microsoft\\Windows\\Application Experience", L"Microsoft Compatibility Appraiser", L"t:0", L"t:1"}, {Task, L"\\Microsoft\\Windows\\Application Experience", L"Microsoft Compatibility Appraiser Exp", L"t:0", L"t:1"}}},
    {L"menus", tr(L"Meniu delsa"), tr(L"Gilesni meniu atsiveria beveik iškart, o ne po 0,4 s."), 2, 3, {{Spi, L"menus", L"", L"d:60", L"d:400"}}},
    {L"delay", tr(L"Paleidimo delsa"), tr(L"Windows su programomis palaukia po prisijungimo. Lėtam diskui tai padeda."), 2, 11, {{User, CV L"Explorer\\Serialize", L"StartupDelayInMSec", L"d:0", L"-"}}},
    {L"clear", tr(L"Skaidrūs Windows langai"), tr(L"Mažiau darbo vaizdo plokštei. Onyx stiklas lieka."), 2, 2, {{User, CV L"Themes\\Personalize", L"EnableTransparency", L"d:0", L"d:1"}}},
    {L"moves", tr(L"Langų ir meniu animacija"), tr(L"Langai atsiveria ir užsiveria iškart. Onyx juda kaip anksčiau."), 2, 2, {{Spi, L"window", L"", L"d:0", L"d:1"}, {Spi, L"menu", L"", L"d:0", L"d:1"}, {Spi, L"combo", L"", L"d:0", L"d:1"}, {Spi, L"list", L"", L"d:0", L"d:1"}, {Spi, L"fade", L"", L"d:0", L"d:1"}, {Spi, L"tip", L"", L"d:0", L"d:1"}, {User, adv, L"TaskbarAnimations", L"d:0", L"d:1"}}},
    {L"alive", tr(L"Judesiai programose ir Onyx"), tr(L"Sustoja ir Onyx valdikliai bei gyvas fonas. Tik silpniems kompiuteriams."), 2, 4, {{Spi, L"client", L"", L"d:0", L"d:1"}}},
    {L"power", tr(L"Taupymas prijungus prie tinklo"), tr(L"Išjungus procesorius įsibėgėja greičiau, bet labiau šyla ir ūžia."), 2, 2, {{Mode, L"ac", L"", fast, even}}},
  };
  return v;
}
static bool lone(const Part &p) { return p.kind == Machine || p.kind == Service || p.kind == Task; } static std::mutex lock;

/* ---- one setting, read and written as a short text: "-" is not there, "d:1" a number, "b:.." bytes, "v:start,late,runs" a service, "t:1" a task, "g:.." a way of power, "" cannot be told ---- */
static wstring num(DWORD v) { return L"d:" + std::to_wstring(v); }
static wstring regRead(HKEY r, const wstring &k, const wstring &n) { BYTE b[256]; DWORD l = sizeof b, t = 0; auto e = RegGetValueW(r, k.c_str(), n.c_str(), RRF_RT_ANY, &t, b, &l); if (e == ERROR_FILE_NOT_FOUND || e == ERROR_PATH_NOT_FOUND) return L"-"; if (e || (t != REG_DWORD && t != REG_BINARY)) return L""; if (t == REG_DWORD) return num(*(DWORD *)b); wstring o = L"b:"; for (DWORD i = 0; i < l; i++) { wchar_t h[4]; swprintf(h, 4, L"%02x", b[i]); o += h; } return o; }
/* a key that we had to make goes again when nothing else is in it */
static bool regWrite(HKEY r, const wstring &k, const wstring &n, const wstring &v) {
  if (v == L"-") { auto e = RegDeleteKeyValueW(r, k.c_str(), n.c_str()); HKEY h; if (!RegOpenKeyExW(r, k.c_str(), 0, KEY_QUERY_VALUE | KEY_ENUMERATE_SUB_KEYS, &h)) { DWORD s = 1, c = 1; RegQueryInfoKeyW(h, nullptr, nullptr, nullptr, &s, nullptr, nullptr, &c, nullptr, nullptr, nullptr, nullptr); RegCloseKey(h); if (!s && !c && k.find(L"\\Policies\\") != wstring::npos) RegDeleteKeyW(r, k.c_str()); } return !e || e == ERROR_FILE_NOT_FOUND || e == ERROR_PATH_NOT_FOUND; }
  if (!v.rfind(L"d:", 0)) { DWORD d = wcstoul(v.c_str() + 2, nullptr, 10); return !RegSetKeyValueW(r, k.c_str(), n.c_str(), REG_DWORD, &d, 4); } if (!v.rfind(L"b:", 0)) { vector<BYTE> b; for (size_t i = 2; i + 1 < v.size(); i += 2) b.push_back((BYTE)wcstoul(v.substr(i, 2).c_str(), nullptr, 16)); return !RegSetKeyValueW(r, k.c_str(), n.c_str(), REG_BINARY, b.data(), (DWORD)b.size()); } return false;
}
static const struct { const wchar_t *n; UINT get, set; bool in; /* the value stands in the first place */ } spis[] = {{L"menus", 0x6A, 0x6B, true}, {L"window", 0x48, 0x49, false}, {L"menu", 0x1002, 0x1003, false}, {L"combo", 0x1004, 0x1005, false}, {L"list", 0x1006, 0x1007, false}, {L"fade", 0x1014, 0x1015, false}, {L"tip", 0x1016, 0x1017, false}, {L"client", 0x1042, 0x1043, false}};
static wstring spiRead(const wstring &n) { for (auto &s : spis) if (n == s.n) { if (s.get == 0x48) { ANIMATIONINFO a{sizeof a}; return SystemParametersInfoW(s.get, sizeof a, &a, 0) ? num(a.iMinAnimate ? 1 : 0) : L""; } DWORD v = 0; return SystemParametersInfoW(s.get, 0, &v, 0) ? num(v) : L""; } return L""; }
static bool spiWrite(const wstring &n, const wstring &v) { if (v.rfind(L"d:", 0)) return false; DWORD d = wcstoul(v.c_str() + 2, nullptr, 10); constexpr UINT f = SPIF_UPDATEINIFILE | SPIF_SENDCHANGE; for (auto &s : spis) if (n == s.n) { if (s.set == 0x49) { ANIMATIONINFO a{sizeof a, (int)d}; return SystemParametersInfoW(s.set, sizeof a, &a, f); } return s.in ? SystemParametersInfoW(s.set, d, nullptr, f) : SystemParametersInfoW(s.set, 0, (void *)(uintptr_t)d, f); } return false; }
template <class F> static F power(const char *n) { static HMODULE m = LoadLibraryW(L"powrprof.dll"); return m ? (F)(void *)GetProcAddress(m, n) : nullptr; }
static wstring modeRead() { static auto f = power<DWORD(WINAPI *)(GUID *)>("PowerGetUserConfiguredACPowerMode"); GUID g{}; if (!f || f(&g)) return L""; wchar_t b[48]; StringFromGUID2(g, b, 48); return wstring(L"g:") + b; }
static bool modeWrite(const wstring &v) { static auto f = power<DWORD(WINAPI *)(const GUID *)>("PowerSetUserConfiguredACPowerMode"); GUID g; return f && v.size() > 2 && !CLSIDFromString(v.c_str() + 2, &g) && !f(&g); }
struct Svc { SC_HANDLE m = nullptr, s = nullptr; Svc(const wstring &n, DWORD how) { m = OpenSCManagerW(nullptr, nullptr, SC_MANAGER_CONNECT); if (m) s = OpenServiceW(m, n.c_str(), how); } ~Svc() { if (s) CloseServiceHandle(s); if (m) CloseServiceHandle(m); } };
static wstring svcRead(const wstring &n, DWORD *pid = nullptr) {
  Svc h(n, SERVICE_QUERY_CONFIG | SERVICE_QUERY_STATUS); if (!h.s) return L""; vector<BYTE> b(8192); DWORD need = 0; auto q = (QUERY_SERVICE_CONFIGW *)b.data(); if (!QueryServiceConfigW(h.s, q, (DWORD)b.size(), &need)) return L""; DWORD start = q->dwStartType; SERVICE_DELAYED_AUTO_START_INFO d{}; QueryServiceConfig2W(h.s, SERVICE_CONFIG_DELAYED_AUTO_START_INFO, (BYTE *)&d, sizeof d, &need); SERVICE_STATUS_PROCESS s{}; QueryServiceStatusEx(h.s, SC_STATUS_PROCESS_INFO, (BYTE *)&s, sizeof s, &need); if (pid) *pid = s.dwProcessId;
  return L"v:" + std::to_wstring(start) + (d.fDelayedAutostart ? L",1" : L",0") + (s.dwCurrentState == SERVICE_RUNNING ? L",1" : L",0");
}
static bool svcWrite(const wstring &n, const wstring &v) {
  int start = 0, late = 0, runs = 0; int got = swscanf(v.c_str(), L"v:%d,%d,%d", &start, &late, &runs); if (got < 1 || start < 2 || start > 4) return false; Svc h(n, SERVICE_CHANGE_CONFIG | SERVICE_START | SERVICE_STOP | SERVICE_QUERY_STATUS); if (!h.s || !ChangeServiceConfigW(h.s, SERVICE_NO_CHANGE, start, SERVICE_NO_CHANGE, nullptr, nullptr, nullptr, nullptr, nullptr, nullptr, nullptr)) return false;
  if (start == 2 && got > 1) { SERVICE_DELAYED_AUTO_START_INFO d{late != 0}; ChangeServiceConfig2W(h.s, SERVICE_CONFIG_DELAYED_AUTO_START_INFO, &d); } if (start == 4) { SERVICE_STATUS s; ControlService(h.s, SERVICE_CONTROL_STOP, &s); } else if (runs || (got == 1 && start == 2)) StartServiceW(h.s, 0, nullptr); return true;
}
struct Bstr { BSTR s; Bstr(const wstring &w) : s(SysAllocString(w.c_str())) {} ~Bstr() { SysFreeString(s); } operator BSTR() const { return s; } };
static bool taskOf(const wstring &dir, const wstring &n, Ref<IRegisteredTask> &t) { static thread_local bool com = false; if (!com) { CoInitializeEx(nullptr, COINIT_MULTITHREADED); com = true; } Ref<ITaskService> s; Ref<ITaskFolder> f; VARIANT e{}; return SUCCEEDED(CoCreateInstance(CLSID_TaskScheduler, nullptr, CLSCTX_INPROC_SERVER, IID_ITaskService, (void **)&s)) && SUCCEEDED(s->Connect(e, e, e, e)) && SUCCEEDED(s->GetFolder(Bstr(dir), &f)) && SUCCEEDED(f->GetTask(Bstr(n), &t)) && t; }
static wstring taskRead(const wstring &dir, const wstring &n) { Ref<IRegisteredTask> t; VARIANT_BOOL b = 0; return taskOf(dir, n, t) && SUCCEEDED(t->get_Enabled(&b)) ? b ? L"t:1" : L"t:0" : L""; }
static bool taskWrite(const wstring &dir, const wstring &n, const wstring &v) { Ref<IRegisteredTask> t; return taskOf(dir, n, t) && SUCCEEDED(t->put_Enabled(v == L"t:1" ? VARIANT_TRUE : VARIANT_FALSE)); }

/* A test writes nothing of this person: with a registry of its own everything stands there, services and tasks too; without one it is only kept in mind. */
static std::map<wstring, wstring> mind; static const wchar_t *stand = L"Software\\OnyxStand";
static wstring markOf(Kind k, const wstring &w, const wstring &n) { return std::to_wstring((int)k) + L"|" + w + L"|" + n; }
static wstring standRead(const wstring &m) { wchar_t b[300]; DWORD l = sizeof b; return RegGetValueW(HKEY_CURRENT_USER, stand, m.c_str(), RRF_RT_REG_SZ, nullptr, b, &l) ? L"" : b; }
static wstring get(Kind k, const wstring &w, const wstring &n) {
  if (auto i = mind.find(markOf(k, w, n)); i != mind.end()) return i->second; if (testGrounded && k > Machine) return standRead(markOf(k, w, n));
  switch (k) { case User: return regRead(HKEY_CURRENT_USER, w, n); case Machine: return regRead(HKEY_LOCAL_MACHINE, w, n); case Service: return svcRead(w); case Task: return taskRead(w, n); case Spi: return spiRead(w); case Mode: return modeRead(); } return L"";
}
static bool put(Kind k, const wstring &w, const wstring &n, const wstring &v) {
  if (testing() && !testGrounded) { note("dry: light %ls %ls", markOf(k, w, n).c_str(), v.c_str()); mind[markOf(k, w, n)] = v; return true; }
  if (testing() && k > Machine) return !RegSetKeyValueW(HKEY_CURRENT_USER, stand, markOf(k, w, n).c_str(), REG_SZ, v.c_str(), (DWORD)(v.size() + 1) * 2);
  switch (k) { case User: return regWrite(HKEY_CURRENT_USER, w, n, v); case Machine: return regWrite(HKEY_LOCAL_MACHINE, w, n, v); case Service: return svcWrite(w, v); case Task: return taskWrite(w, n, v); case Spi: return spiWrite(w, v); case Mode: return modeWrite(v); } return false;
}
/* the same setting? Of a service only how it starts counts, not whether it runs just now */
static bool same(Kind k, const wstring &a, const wstring &b) { return k == Service ? a.substr(0, 3) == b.substr(0, 3) : a == b; }
/* is it light? A menu that is quicker still is so too */
static bool less(const Part &p, const wstring &v) { return p.kind == Spi && !wcscmp(p.where, L"menus") ? wcstoul(v.c_str() + 2, nullptr, 10) <= 60 : same(p.kind, v, p.less); }

/* ---- the notes: what was there before us ---- */
struct Note { wstring id; Kind kind; wstring where, name, was, ours; }; struct Cost { int procs = 0; uint64_t mem = 0; };
static vector<Note> kept; static std::map<wstring, Cost> costs; static bool blind = false; static wstring file() { return home() + L"light.txt"; }
static vector<wstring> cut(const wstring &s, wchar_t c) { vector<wstring> v; size_t i = 0; for (;;) { auto e = s.find(c, i); v.push_back(s.substr(i, e == wstring::npos ? e : e - i)); if (e == wstring::npos) return v; i = e + 1; } }
static void readNotes() {
  if (shotMode()) return; kept.clear(); costs.clear(); auto t = say::slurp(file()); WIN32_FILE_ATTRIBUTE_DATA a{}; blind = t.empty() && GetFileAttributesExW(file().c_str(), GetFileExInfoStandard, &a) && a.nFileSizeLow > 0;
  for (auto l : cut(t, L'\n')) { while (!l.empty() && l.back() == L'\r') l.pop_back(); auto f = cut(l, L'\t'); if (f.size() == 7 && f[0] == L"was") { int k = _wtoi(f[2].c_str()); if (k >= User && k <= Mode) kept.push_back({f[1], (Kind)k, f[3], f[4], f[5], f[6]}); } if (f.size() == 4 && f[0] == L"cost") costs[f[1]] = {_wtoi(f[2].c_str()), _wcstoui64(f[3].c_str(), nullptr, 10)}; }
}
static bool writeNotes() {
  if (shotMode()) return true; if (blind) return false; if (kept.empty()) { costs.clear(); return DeleteFileW(file().c_str()) || GetLastError() == ERROR_FILE_NOT_FOUND; }
  std::erase_if(costs, [](auto &c) { return std::none_of(kept.begin(), kept.end(), [&](auto &n) { return n.id == c.first; }); }); wstring o; for (auto &n : kept) o += L"was\t" + n.id + L"\t" + std::to_wstring((int)n.kind) + L"\t" + n.where + L"\t" + n.name + L"\t" + n.was + L"\t" + n.ours + L"\r\n"; for (auto &c : costs) o += L"cost\t" + c.first + L"\t" + std::to_wstring(c.second.procs) + L"\t" + std::to_wstring(c.second.mem) + L"\r\n"; return writeSafe(file(), utf8(o), true);
}
static Note *noteOf(Kind k, const wstring &w, const wstring &n) { for (auto &x : kept) if (x.kind == k && x.where == w && x.name == n) return &x; return nullptr; }
bool notes() { std::lock_guard<std::mutex> g(lock); readNotes(); return !kept.empty(); }

/* ---- what each part takes now: the memory only it uses, as the Task Manager counts ---- */
static std::map<wstring, Cost> weighed() {
  struct Spi_ { ULONG next, threads; LARGE_INTEGER priv; ULONG hard, high; ULONGLONG cycles; LARGE_INTEGER born, user, kernel; struct { USHORT l, most; wchar_t *p; } name; LONG prio; HANDLE pid, parent; }; struct P { wstring n; DWORD up; int64_t born; uint64_t mem; }; static auto query = (NTSTATUS(NTAPI *)(int, void *, ULONG, ULONG *))(void *)GetProcAddress(GetModuleHandleW(L"ntdll.dll"), "NtQuerySystemInformation"); std::map<wstring, Cost> o; if (!query) return o;
  vector<char> b(1 << 20); ULONG n = 0; NTSTATUS r; while ((r = query(5, b.data(), (ULONG)b.size(), &n)) == (NTSTATUS)0xC0000004) b.resize(n + 65536); if (r) return o; std::map<DWORD, P> all; for (char *p = b.data();;) { auto s = (Spi_ *)p; if (s->name.l) { wstring w(s->name.p, s->name.l / 2); CharLowerBuffW(w.data(), (DWORD)w.size()); all[(DWORD)(uintptr_t)s->pid] = {w, (DWORD)(uintptr_t)s->parent, s->born.QuadPart, (uint64_t)s->priv.QuadPart}; } if (!s->next) break; p += s->next; }
  DWORD spy = 0; svcRead(L"DiagTrack", &spy); bool edgeSeen = false; EnumWindows([](HWND h, LPARAM l) -> BOOL { wchar_t c[40]; if (IsWindowVisible(h) && GetClassNameW(h, c, 40) && !wcscmp(c, L"Chrome_WidgetWin_1")) { DWORD p = 0; GetWindowThreadProcessId(h, &p); if (!_wcsicmp(PathFindFileNameW(apps::processPath(p).c_str()), L"msedge.exe")) { *(bool *)l = true; return FALSE; } } return TRUE; }, (LPARAM)&edgeSeen);
  for (auto &[pid, p] : all) {
    const wchar_t *who = nullptr; auto of = [](const wstring &w) -> const wchar_t * { if (!w.rfind(L"widget", 0)) return L"widgets"; if (w == L"searchhost.exe") return L"web"; return nullptr; }; if (p.n == L"msedgewebview2.exe") { /* whose browser is it? */ DWORD at = pid; for (int i = 0; i < 8 && !who; i++) { auto &c = all[at]; auto u = all.find(c.up); if (u == all.end() || u->second.born > c.born) break; at = u->first; who = of(u->second.n); } } else if (!p.n.rfind(L"widget", 0)) who = L"widgets"; /* the search itself stays: only its browser counts */
    if (p.n == L"msedge.exe" && !edgeSeen) who = L"edge"; if (pid == spy && spy) who = L"reports"; if (p.n == L"compattelrunner.exe") who = L"compat"; if (p.n == L"gamebar.exe" || p.n == L"gamebarftserver.exe" || p.n == L"gamebarpresencewriter.exe" || p.n == L"bcastdvr.exe") who = L"game"; if (who) { o[who].procs++; o[who].mem += p.mem; }
  }
  return o;
}
static bool here(const Item &i) { /* a computer without it is not asked about it */
  if (packaged()) for (auto &p : i.parts) if (lone(p)) return false; /* there the registry for all people is not ours to touch */ if (testGrounded) return true; wstring d = i.id; HKEY k; if (d == L"widgets") { if (RegOpenKeyExW(HKEY_CURRENT_USER, L"Software\\Classes\\Local Settings\\Software\\Microsoft\\Windows\\CurrentVersion\\AppModel\\SystemAppData\\MicrosoftWindows.Client.WebExperience_cw5n1h2txyewy", 0, KEY_READ, &k)) return false; RegCloseKey(k); } if (d == L"edge") return exists(grown(L"%ProgramFiles(x86)%\\Microsoft\\Edge\\Application\\msedge.exe")); return true;
}
/* somebody has closed it for the whole computer: then our switch would say something untrue */
static bool closed(const wstring &d) { if (d == L"game") return regRead(HKEY_LOCAL_MACHINE, L"SOFTWARE\\Policies\\Microsoft\\Windows\\GameDVR", L"AllowGameDVR") == L"d:0"; if (d == L"web") return regRead(HKEY_CURRENT_USER, L"Software\\Policies\\Microsoft\\Windows\\Explorer", L"DisableSearchBoxSuggestions") == L"d:1"; return false; }
All look() {
  std::lock_guard<std::mutex> g(lock); readNotes(); All a; a.blind = blind; auto w = weighed(); auto &pc = weak::pc();
  for (auto &i : items()) { if (!here(i)) continue; State s; s.id = i.id; s.name = i.name; s.what = i.what; s.group = i.group; int all = 0, off = 0; for (auto &p : i.parts) { auto v = get(p.kind, p.where, p.name); if (v.empty()) continue; all++; off += less(p, v); s.admin |= lone(p); if (auto n = noteOf(p.kind, p.where, p.name); n && same(p.kind, v, n->ours)) s.ours = true; } if (!all) continue; s.on = off < all; s.shut = closed(s.id); s.gentle = i.sets & 1 && !(i.sets & 8 && pc.slowDisk); s.strong = (i.sets & 2 || (i.sets & 4 && pc.grade > 1)) && !(i.sets & 8 && pc.slowDisk); if (auto c = w.find(s.id); c != w.end()) { s.procs = c->second.procs; s.mem = c->second.mem; } if (auto c = costs.find(s.id); c != costs.end()) { s.had = c->second.procs; s.held = c->second.mem; } a.v.push_back(s); }
  std::map<wstring, int> b; for (auto &n : kept) if (n.id == L"boot" && same(n.kind, get(n.kind, n.where, n.name), n.ours)) b[n.where + n.name] = 1; a.boots = (int)b.size(); return a;
}

/* ---- changing ---- */
/* those who draw by these settings are told; whoever does not answer is not waited for long */
static void tell(bool looks) { if (testing()) return; for (auto t : {L"ImmersiveColorSet", L"TraySettings", L"Policy"}) if (looks || !wcscmp(t, L"Policy")) { DWORD_PTR r; SendMessageTimeoutW(HWND_BROADCAST, WM_SETTINGCHANGE, 0, (LPARAM)t, SMTO_ABORTIFHUNG, 200, &r); } }
struct Want { wstring id; Kind kind; wstring where, name, to; };
/* One prompt of Windows for all that needs it. Only the place in our own list and a plain value are handed over: the other process writes nothing but these. */
static Said consent(const vector<Want> &v) {
  wstring line; for (auto &w : v) for (auto &i : items()) for (size_t k = 0; k < i.parts.size(); k++) if (auto &p = i.parts[k]; p.kind == w.kind && w.where == p.where && w.name == p.name) line += L" " + wstring(i.id) + L"." + std::to_wstring(k) + L"=" + w.to; if (line.empty()) return Done;
  if (testing()) { note("dry: consent%ls", line.c_str()); if (_wgetenv(L"ONYX_REFUSE")) return Refused; int n = 0; auto a = CommandLineToArgvW((L"x" + line).c_str(), &n); int r = hand(n - 1, a + 1); LocalFree(a); return r ? Partly : Done; }
  auto m = self(); line = L"--lighten" + line; SHELLEXECUTEINFOW x{sizeof x}; x.fMask = SEE_MASK_NOCLOSEPROCESS | SEE_MASK_NOASYNC | SEE_MASK_FLAG_NO_UI; x.lpVerb = L"runas"; x.lpFile = m.c_str(); x.lpParameters = line.c_str(); x.nShow = SW_HIDE; if (!ShellExecuteExW(&x) || !x.hProcess) return Refused; DWORD e = 1; if (WaitForSingleObject(x.hProcess, 40000) == WAIT_OBJECT_0) GetExitCodeProcess(x.hProcess, &e); CloseHandle(x.hProcess); return e ? Partly : Done;
}
int hand(int n, wchar_t **a) {
  int bad = 0; for (int q = 0; q < n; q++) { wstring s = a[q]; auto d = s.find(L'.'), e = s.find(L'='); if (d == wstring::npos || e == wstring::npos || d > e) return 2; wstring who = s.substr(0, d), v = s.substr(e + 1); size_t k = wcstoul(s.c_str() + d + 1, nullptr, 10); const Part *p = nullptr; for (auto &i : items()) if (who == i.id && k < i.parts.size()) p = &i.parts[k]; if (!p || !lone(*p)) return 2;
    int x = 0, y = 0, z = 0; bool fit = p->kind == Machine ? v == L"-" || (swscanf(v.c_str(), L"d:%d", &x) == 1 && x >= 0 && x <= 100 && v == num(x)) : p->kind == Task ? v == L"t:0" || v == L"t:1" : swscanf(v.c_str(), L"v:%d,%d,%d", &x, &y, &z) >= 1 && x >= 2 && x <= 4; if (!fit) return 2; if (!put(p->kind, p->where, p->name, v)) { bad++; note("light: %ls was not written, %lu", s.c_str(), GetLastError()); } }
  return bad ? 1 : 0;
}
/* The earlier value is on the disc before anything is changed. Afterwards each is read again: only what truly holds stays in the notes. */
static Said change(vector<Want> v, bool forget) {
  if (blind) { note("light.txt cannot be read"); return NoNote; } vector<Want> mine, his; bool looks = false; std::map<wstring, wstring> before;
  for (auto &w : v) { auto now_ = get(w.kind, w.where, w.name); if (now_.empty()) continue; auto n = noteOf(w.kind, w.where, w.name); if (!n) { if (!same(w.kind, now_, w.to)) kept.push_back({w.id, w.kind, w.where, w.name, now_, w.to}); } else if (!forget || !same(w.kind, w.to, n->was)) { before[markOf(w.kind, w.where, w.name)] = n->ours; n->ours = w.to; } if (same(w.kind, now_, w.to)) continue; (w.kind == Machine || w.kind == Service || w.kind == Task ? his : mine).push_back(w); looks |= w.kind == User; }
  if (!writeNotes()) { readNotes(); note("no note, so nothing is changed"); return NoNote; } Said r = Done; for (auto &w : mine) if (!put(w.kind, w.where, w.name, w.to)) r = Partly; if (!his.empty()) if (auto c = consent(his); c != Done) r = c;
  std::erase_if(kept, [&](Note &n) { bool touched = false; for (auto &w : v) touched |= w.kind == n.kind && w.where == n.where && w.name == n.name; return touched && same(n.kind, get(n.kind, n.where, n.name), n.was); }); for (auto &n : kept) if (auto b = before.find(markOf(n.kind, n.where, n.name)); b != before.end() && !same(n.kind, get(n.kind, n.where, n.name), n.ours)) n.ours = b->second; /* refused: it stands as it stood */ if (!writeNotes()) note("light.txt was not written"); if (!mine.empty() || !his.empty()) tell(looks); return r;
}
Said turn(const vector<wstring> &ids, bool on) {
  std::lock_guard<std::mutex> g(lock); readNotes(); vector<Want> v; auto w = on ? std::map<wstring, Cost>{} : weighed(); for (auto &i : items()) if (std::find(ids.begin(), ids.end(), i.id) != ids.end() && here(i)) { bool was = false; for (auto &p : i.parts) { auto c = get(p.kind, p.where, p.name); if (c.empty()) continue; auto n = noteOf(p.kind, p.where, p.name);
      if (!on) { if (!less(p, c)) { v.push_back({i.id, p.kind, p.where, p.name, p.less}); was = true; } continue; } /* on again: as it was; and what was off before us goes to what Windows has by itself */ if (n && same(p.kind, c, n->ours) && !less(p, n->was)) v.push_back({i.id, p.kind, p.where, p.name, n->was}); else if (less(p, c)) v.push_back({i.id, p.kind, p.where, p.name, p.full}); } if (was && !costs.count(i.id)) costs[i.id] = w[i.id]; }
  auto r = change(v, on); note("light: %ls %d of %d, said %d", on ? L"on" : L"off", (int)v.size(), (int)ids.size(), (int)r); return r;
}
/* everything as it was. What somebody else has changed since stays as that one wants it. */
Said back() {
  std::lock_guard<std::mutex> g(lock); readNotes(); if (blind) return NoNote; if (kept.empty()) return Done; vector<Want> v; std::erase_if(kept, [&](Note &n) { if (!same(n.kind, get(n.kind, n.where, n.name), n.ours)) return true; v.push_back({n.id, n.kind, n.where, n.name, n.was}); return false; }); auto r = change(v, true); note("light: %d given back, %d left, said %d", (int)v.size(), (int)kept.size(), (int)r); return kept.empty() ? Done : r == Done ? Partly : r;
}
/* a program that starts with Windows, the way the Task Manager does it, but with a note */
Said boot(const wstring &key, const wstring &value, bool task, bool on) {
  std::lock_guard<std::mutex> g(lock); readNotes(); wstring to = task ? on ? L"d:2" : L"d:1" : L""; auto n = noteOf(User, key, value); if (on && n && same(User, get(User, key, value), n->ours)) to = n->was; if (to.empty()) { BYTE d[12] = {(BYTE)(on ? 2 : 3)}; if (!on) { FILETIME f; GetSystemTimeAsFileTime(&f); memcpy(d + 4, &f, 8); } to = L"b:"; for (auto b : d) { wchar_t h[4]; swprintf(h, 4, L"%02x", b); to += h; } } return change({{L"boot", User, key, value, to}}, on);
}

/* ---- pictures and tests ---- */
void pretend(const wstring &how) { if (how == L"done") { for (auto &i : items()) for (auto &p : i.parts) { bool in = i.sets & 1; mind[markOf(p.kind, p.where, p.name)] = in ? p.less : p.full; if (in) kept.push_back({i.id, p.kind, p.where, p.name, p.full, p.less}); } costs[L"widgets"] = {9, 214000000}; costs[L"web"] = {6, 96000000}; costs[L"edge"] = {7, 131000000}; } else for (auto &i : items()) for (auto &p : i.parts) mind[markOf(p.kind, p.where, p.name)] = p.full; }
/* In a registry of its own: every switch there and back, all of it, a prompt that is refused, notes that cannot be written, a value that somebody else changes, a stop in the middle. 0: all as it should be */
int walk() {
  if (!testing()) return 9; RegDeleteTreeW(HKEY_CURRENT_USER, L"Software\\OnyxTest"); DWORD one = 1, l_ = 4; for (auto k : {L"Software\\OnyxTest\\U", L"Software\\OnyxTest\\M"}) RegSetKeyValueW(HKEY_CURRENT_USER, k, L"mark", REG_DWORD, &one, 4); if (!testGround()) return 9; for (auto r : {HKEY_CURRENT_USER, HKEY_LOCAL_MACHINE}) { DWORD v = 0; l_ = 4; if (RegGetValueW(r, L"", L"mark", RRF_RT_REG_DWORD, nullptr, &v, &l_) || v != 1) return 9; } /* only when both truly stand in for the real ones */ int bad = 0; auto check = [&](bool ok, const char *what) { printf("%s  %s\n", ok ? "ok " : "BAD", what); bad += !ok; }; DeleteFileW(file().c_str());
  auto all = [] { std::map<wstring, wstring> m; for (auto &i : items()) for (auto &p : i.parts) m[markOf(p.kind, p.where, p.name)] = get(p.kind, p.where, p.name); return m; }; auto prime = [] { int n = 0; for (auto &i : items()) for (auto &p : i.parts) { wstring v = p.full; if (p.kind == Service) v = L"v:2,1,1"; if (p.kind == Machine && !wcscmp(p.name, L"DODownloadMode")) v = L"d:3"; if (p.kind == User && n++ % 3 == 0) v = L"-"; put(p.kind, p.where, p.name, v); } }; prime(); auto first = all(); check(first.size() > 35, "the stand-in is filled");
  auto off = [&](const wstring &d) { for (auto &s : look().v) if (s.id == d) return !s.on; return false; }; vector<wstring> ids; for (auto &i : items()) ids.push_back(i.id); for (auto &d : ids) { auto r = turn({d}, false); check(r == Done && off(d) && notes(), utf8(d + L": off, with a note").c_str()); r = turn({d}, true); check(r == Done && !off(d) && all() == first && !exists(file()), utf8(d + L": on, exactly as before, no note left").c_str()); }
  check(turn(ids, false) == Done, "all off"); bool dark = true; for (auto &d : ids) dark &= off(d); check(dark, "each of them is off"); check(turn(ids, false) == Done, "all off once more changes nothing"); check(back() == Done && all() == first && !exists(file()), "all back, exactly as before"); { HKEY k; bool left = !RegOpenKeyExW(HKEY_LOCAL_MACHINE, L"SOFTWARE\\Policies\\Microsoft\\Dsh", 0, KEY_READ, &k); if (left) RegCloseKey(k); check(!left, "no empty key of ours is left"); }
  /* refused */ _wputenv_s(L"ONYX_REFUSE", L"1"); check(turn({L"widgets", L"web"}, false) == Refused && !off(L"widgets") && off(L"web"), "refused: the rest works without the administrator"); { int m = 0; readNotes(); for (auto &n : kept) m += n.kind == Machine; check(!m, "refused: no note about what was not changed"); } _wputenv_s(L"ONYX_REFUSE", L""); check(back() == Done && all() == first, "back after a refusal");
  turn(ids, false); _wputenv_s(L"ONYX_REFUSE", L"1"); check(back() == Refused && notes(), "giving back refused: the notes stay"); _wputenv_s(L"ONYX_REFUSE", L""); check(back() == Done && all() == first && !exists(file()), "giving back the second time");
  /* somebody else */ turn({L"clear", L"share"}, false); put(User, CV L"Themes\\Personalize", L"EnableTransparency", L"d:1"); put(Machine, L"SOFTWARE\\Policies\\Microsoft\\Windows\\DeliveryOptimization", L"DODownloadMode", L"d:2"); check(back() == Done && get(Machine, L"SOFTWARE\\Policies\\Microsoft\\Windows\\DeliveryOptimization", L"DODownloadMode") == L"d:2", "what another has changed since stays"); prime(); check(all() == first, "filled again");
  /* off before us, switched on by the person, then all back: off again */ put(User, CV L"Themes\\Personalize", L"EnableTransparency", L"d:0"); turn({L"clear"}, true); check(!off(L"clear") && notes(), "off before us: on, with a note"); check(back() == Done && off(L"clear"), "and back to off"); prime();
  /* stopped between the note and the change */ readNotes(); kept.push_back({L"web", User, CV L"SearchSettings", L"IsWebSuggestionsEnabled", get(User, CV L"SearchSettings", L"IsWebSuggestionsEnabled"), L"d:0"}); writeNotes(); check(back() == Done && all() == first && !exists(file()), "stopped in the middle: nothing is spoilt");
  /* no note, no change */ CreateDirectoryW(file().c_str(), nullptr); check(turn({L"web"}, false) == NoNote && all() == first, "no note can be written: nothing is changed"); RemoveDirectoryW(file().c_str()); { HANDLE h = CreateFileW(file().c_str(), GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, 0, nullptr); DWORD n; WriteFile(h, "x", 1, &n, nullptr); FlushFileBuffers(h); check(turn({L"web"}, false) == NoNote && back() == NoNote && all() == first, "notes that cannot be read: nothing is changed"); CloseHandle(h); DeleteFileW(file().c_str()); }
  /* programs that start with Windows */ const wstring k = CV L"Explorer\\StartupApproved\\Run"; check(boot(k, L"Try", false, false) == Done && get(User, k, L"Try").rfind(L"b:03", 0) == 0 && look().boots == 1, "a program no longer starts"); check(boot(k, L"Try", false, true) == Done && get(User, k, L"Try") == L"-" && !exists(file()), "and starts again, exactly as before"); boot(k, L"Try", false, false); check(back() == Done && get(User, k, L"Try") == L"-", "and comes back with all the others");
  /* what the hand of the administrator takes */ for (auto t : {L"web.0=d:0", L"widgets.0=d:101", L"widgets.0=s:x", L"nobody.0=d:0", L"widgets.7=d:0", L"reports.0=v:0", L"reports.0=v:9", L"reports.1=t:2", L"widgets"}) { wchar_t b[64]; wcscpy_s(b, 64, t); wchar_t *a[] = {b}; check(hand(1, a) == 2, utf8(wstring(L"refuses ") + t).c_str()); } check(all() == first, "and nothing was changed by that");
  RegOverridePredefKey(HKEY_CURRENT_USER, nullptr); RegOverridePredefKey(HKEY_LOCAL_MACHINE, nullptr); testGrounded = false; RegDeleteTreeW(HKEY_CURRENT_USER, L"Software\\OnyxTest"); printf("%d wrong\n", bad); fflush(stdout); return bad ? 1 : 0;
}
}
