#include "ui.h"
#include <uiautomationclient.h>
/* Whose song is it? Windows tells only which program plays. A music program is known by its name; for a browser the names of its open tabs tell the page, and they are read here on the computer only. What is not known for sure is not music. */
namespace whose {
static wstring low(wstring s) { CharLowerBuffW(s.data(), (DWORD)s.size()); wstring o; for (wchar_t c : s) { if (c == 0xAD || (c >= 0x200B && c <= 0x200F) || (c >= 0x202A && c <= 0x202E) || (c >= 0x2060 && c <= 0x2069) || c == 0xFEFF) continue; if (iswspace(c) || c == 0xA0) { if (!o.empty() && o.back() != L' ') o += L' '; } else o += c; } while (!o.empty() && o.back() == L' ') o.pop_back(); return o; }
static bool letter(wchar_t c) { return IsCharAlphaNumericW(c) != 0; } static bool rule_(wchar_t c) { return wcschr(L"-|\x2013\x2014\x2022\xB7", c) && c; }
/* the name as the page writes it at the end of its title, and its addresses; the number of the row + 1 is the site */
static const struct { const wchar_t *name; std::initializer_list<const wchar_t *> at; } sites[] = {{L"youtube", {L"youtube.com", L"youtu.be", L"youtube-nocookie.com"}}, {L"spotify", {L"spotify.com"}}, {L"soundcloud", {L"soundcloud.com"}}, {L"deezer", {L"deezer.com"}}, {L"tidal", {L"tidal.com"}}, {L"apple music", {L"music.apple.com"}}, {L"amazon music", {L"music.amazon.com", L"music.amazon.de", L"music.amazon.co.uk", L"music.amazon.fr", L"music.amazon.it", L"music.amazon.es", L"music.amazon.co.jp", L"music.amazon.ca", L"music.amazon.in", L"music.amazon.com.au", L"music.amazon.com.br", L"music.amazon.com.mx"}}, {L"bandcamp", {L"bandcamp.com"}}, {L"mixcloud", {L"mixcloud.com"}}, {L"qobuz", {L"qobuz.com"}}, {L"audiomack", {L"audiomack.com"}}, {L"pandora", {L"pandora.com"}}, {L"beatport", {L"beatport.com"}}};
static const wchar_t *others[] = {L"facebook", L"instagram", L"tiktok", L"twitch", L"netflix", L"twitter", L"reddit", L"vimeo", L"dailymotion", L"linkedin", L"telegram", L"whatsapp"};
/* "https://www.a.b/c" -> "a.b"; empty when it is no address */
static wstring host(wstring s) { s = low(s); auto i = s.find(L"://"); if (i != wstring::npos) s = s.substr(i + 3); s = s.substr(0, s.find_first_of(L"/?#:")); if (s.rfind(L"www.", 0) == 0) s = s.substr(4); auto d = s.rfind(L'.'); if (d == wstring::npos || !d || s.size() - d < 3) return L""; for (wchar_t c : s) if (!(c >= L'a' && c <= L'z') && !(c >= L'0' && c <= L'9') && c != L'.' && c != L'-') return L""; for (size_t k = d + 1; k < s.size(); k++) if (s[k] < L'a') return L""; return s; }
static int siteAt(const wstring &h) { int n = 0; for (auto &s : sites) { n++; for (auto a : s.at) { size_t l = wcslen(a); if (h == a || (h.size() > l && h[h.size() - l - 1] == L'.' && !h.compare(h.size() - l, l, a))) return n; } } return 0; }
static bool other(const wstring &s) { for (auto o : others) if (s.find(o) != wstring::npos) return true; return false; }
/* does s, what follows the title in the name of a tab, end with a music site? strict: nothing but the word of the browser itself may follow, such as "- Audio playing" */
static int siteIn(const wstring &s, bool strict) {
  int n = 0; for (auto &q : sites) { n++; size_t l = wcslen(q.name); for (size_t i = 0; (i = s.find(q.name, i)) != wstring::npos; i += l) { size_t a = i; while (a && s[a - 1] == L' ') a--; bool fore = !a || rule_(s[a - 1]) || (a >= 2 && !s.compare(a - 2, 2, L"on") && (a == 2 || !letter(s[a - 3]))); if (!fore && a && !letter(s[a - 1])) { fore = true; for (size_t k = 0; k < a; k++) if (IsCharAlphaW(s[k])) fore = false; } /* "(35) YouTube" */ if (!fore) continue; size_t b = i + l; if (!s.compare(b, 6, L" music")) b += 6; if (b < s.size() && letter(s[b])) continue; while (b < s.size() && s[b] == L' ') b++; if (b == s.size()) return n; if (!rule_(s[b]) && !wcschr(L"\"'\x201C\x201D\x2019\xBB", s[b])) continue; if (!strict) return n; bool more = s.size() - b > 44; for (size_t k = b + (rule_(s[b]) ? 1 : 0), r = 0; k < s.size(); k++) if (rule_(s[k]) && s[k - 1] == L' ' && (r++ || rule_(s[b]))) more = true; if (!more) return n; } } return 0;
}
/* one tab, or one window by its title */
struct Tab { wstring name, address; bool loud = false; /* it makes a sound */ };
static int siteOf(const Tab &t) { auto h = host(t.address); if (!h.empty()) return siteAt(h); auto n = low(t.name); auto back = [&n] { for (size_t i = n.size(); i-- > 1;) if (rule_(n[i]) && n[i - 1] == L' ') return i; return (size_t)0; }; /* "- Memory usage - 120 MB" behind it says nothing */ if (size_t i = back(); i && n.size() - i < 14 && i + 2 < n.size() && iswdigit(n[i + 2]) && letter(n.back())) { n.resize(i - 1); if ((i = back())) n.resize(i - 1); } return other(n) ? 0 : siteIn(n, true); }
static wstring bare(const wstring &title, const wstring &artist) { auto t = low(title); if (artist.empty()) for (auto e : {L" - youtube", L" - youtube music"}) { size_t l = wcslen(e); if (t.size() > l && !t.compare(t.size() - l, l, e)) return t.substr(0, t.size() - l); } return t; }

enum { No = 0, Program = 100, Unsure = -1 };
/* the browsers: a part of the name they give Windows, and their file. Firefox gives a number of 16 signs. */
static const wchar_t *browsers[][2] = {{L"chrome", L"chrome.exe"}, {L"msedge", L"msedge.exe"}, {L"microsoftedge", L"msedge.exe"}, {L"brave", L"brave.exe"}, {L"opera", L"opera.exe"}, {L"vivaldi", L"vivaldi.exe"}, {L"firefox", L"firefox.exe"}, {L"librewolf", L"librewolf.exe"}, {L"waterfox", L"waterfox.exe"}, {L"floorp", L"floorp.exe"}, {L"zen", L"zen.exe"}, {L"chromium", L"chrome.exe"}, {L"browsercompany.arc", L"arc.exe"}, {L"yandex", L"browser.exe"}};
static bool begins(const wstring &s, const wchar_t *w) { for (size_t i = 0; (i = s.find(w, i)) != wstring::npos; i++) if (!i || !letter(s[i - 1])) return true; return false; }
static vector<wstring> filesOf(const wstring &app) { auto a = low(app); vector<wstring> v; if (a.size() == 16 && a.find_first_not_of(L"0123456789abcdef") == wstring::npos) return {L"firefox.exe", L"librewolf.exe", L"waterfox.exe", L"floorp.exe", L"zen.exe"}; for (auto &b : browsers) if (begins(a, b[0])) v.push_back(b[1]); return v; }

/* what can be told without looking at the tabs: a site or Program, No, or Unsure for a browser */
int first(const wstring &app, const wstring &artist) {
  auto a = low(app); for (auto m : {L"spotify", L"soundcloud", L"deezer", L"tidal", L"applemusic", L"apple music", L"amazonmusic", L"amazon music", L"qobuz", L"youtube", L"bandcamp", L"mixcloud", L"pandora", L"audiomack", L"zunemusic", L"mediaplayer32", L"wmplayer", L"vlc", L"foobar2000", L"aimp", L"winamp", L"musicbee", L"mediamonkey", L"itunes", L"plexamp", L"onyx-play"}) if (begins(a, m)) return Program;
  if (filesOf(app).empty()) return No; /* a page without words of its own: Chrome gives its address for the artist */ auto h = host(artist); if (h.empty()) return Unsure; if (int s = siteAt(h)) return s; return other(h) || h == L"x.com" ? No : Unsure;
}
/* the same with the names of the tabs. late: the tabs have had their time to follow the song, now weaker signs count too */
int judge(const wstring &app, const wstring &title, const wstring &artist, const wstring &album, bool playing, bool late, const vector<Tab> &tabs) {
  int f = first(app, artist); if (f != Unsure) return f; auto t = bare(title, artist), who = low(artist); who = who.substr(0, who.find(L',')); if (t.empty()) return No; bool page = !host(artist).empty();
  for (auto &q : tabs) {
    auto n = low(q.name); auto h = host(q.address); int at = h.empty() ? 0 : siteAt(h); if (!h.empty() && !at) continue; auto i = n.find(t); if (i == wstring::npos) continue; auto fore = n.substr(0, i), rest = n.substr(i + t.size()); if (at > 1 && t.size() > 3 && (!i || !letter(n[i - 1]))) { size_t k = rest.find_first_not_of(L' '); if (k == wstring::npos || !letter(rest[k]) || !rest.compare(k, 3, L"by ")) return at; } /* its own page is in front */ auto s = fore.find(L"spotify"); if (s != wstring::npos) fore.erase(s, 7); bool words = false; for (wchar_t c : fore) words |= IsCharAlphaW(c) != 0; if (words) continue; /* "(35) Title", "Spotify - Title", but not "Another - Title" */
    if (!rest.compare(0, 10, L" - youtube") && (rest.size() == 10 || !letter(rest[10]))) return 1; if (!who.empty() && !rest.compare(0, 3 + who.size(), L" \x2022 " + who) && (rest.size() == 3 + who.size() || !letter(rest[3 + who.size()])) && !other(rest)) return 2; if (!rest.empty() && !letter(rest[0]) && !other(rest)) if (int k = siteIn(rest, false); k && (k > 1 || rest.find(L"youtube music") != wstring::npos)) return k;
  }
  if (!late || page) return No; int loud = 0, one = 0; for (auto &q : tabs) if (q.loud) { loud++; int k = siteOf(q); if (!k) return No; one = k; } if (loud) return playing ? one : No; /* every tab that sounds is one of music */
  if (!album.empty() && !artist.empty()) for (auto &q : tabs) if (int k = siteOf(q); k > 1 || (k == 1 && low(q.name).find(L"youtube music") != wstring::npos)) return k; /* only music has an album */ return No;
}

/* ---- the tabs ---- */
struct Seek { vector<wstring> files; vector<HWND> found; };
static BOOL CALLBACK each(HWND h, LPARAM l) { auto &s = *(Seek *)l; wchar_t c[64] = {}; if (!IsWindowVisible(h) || !GetClassNameW(h, c, 64) || (wcsncmp(c, L"Chrome_WidgetWin_", 17) && wcscmp(c, L"MozillaWindowClass")) || !GetWindowTextLengthW(h)) return TRUE; DWORD p = 0; GetWindowThreadProcessId(h, &p); auto e = low(apps::processPath(p)); e = e.substr(e.rfind(L'\\') + 1); for (auto &f : s.files) if (e == f) { s.found.push_back(h); break; } return TRUE; }
struct Eye {
  Ref<IUIAutomationCacheRequest> cr; vector<Tab> tabs; double until = 0; int left = 700; size_t from = 0; wstring address; int front = -1;
  static wstring say(IUIAutomationElement *e, PROPERTYID p) { VARIANT v; VariantInit(&v); wstring s; if (SUCCEEDED(e->GetCachedPropertyValue(p, &v)) && v.vt == VT_BSTR && v.bstrVal) s = v.bstrVal; VariantClear(&v); return s; }
  /* goes down to the strip of tabs and the address, never into the page: its insides would cost the browser memory */
  void walk(IUIAutomationElement *old, int deep) {
    if (deep > 16 || left < 0 || seconds() > until) return; Ref<IUIAutomationElement> e; Ref<IUIAutomationElementArray> a; if (FAILED(old->BuildUpdatedCache(cr, &e)) || !e || FAILED(e->GetCachedChildren(&a)) || !a) return; int n = 0; a->get_Length(&n);
    for (int i = 0; i < n && left-- > 0; i++) { Ref<IUIAutomationElement> k; CONTROLTYPEID t = 0; if (FAILED(a->GetElement(i, &k)) || !k) continue; k->get_CachedControlType(&t); if (t == UIA_TabItemControlTypeId) { Tab q; q.name = say(k, UIA_NamePropertyId); VARIANT v; VariantInit(&v); if (SUCCEEDED(k->GetCachedPropertyValue(UIA_SelectionItemIsSelectedPropertyId, &v)) && v.vt == VT_BOOL && v.boolVal) front = (int)tabs.size(); VariantClear(&v); Ref<IUIAutomationElement> f; Ref<IUIAutomationElementArray> b; int m = 0; if (SUCCEEDED(k->BuildUpdatedCache(cr, &f)) && f && SUCCEEDED(f->GetCachedChildren(&b)) && b) b->get_Length(&m); for (int j = 0; j < m; j++) { Ref<IUIAutomationElement> c; if (SUCCEEDED(b->GetElement(j, &c)) && c && say(c, UIA_ClassNamePropertyId).find(L"AlertIndicator") != wstring::npos) q.loud = true; } tabs.push_back(q); }
      else if (t == UIA_EditControlTypeId) { if (address.empty()) address = say(k, UIA_ValueValuePropertyId); } else if (t != UIA_DocumentControlTypeId && t != UIA_ButtonControlTypeId && t != UIA_SeparatorControlTypeId && t != UIA_TextControlTypeId && t != UIA_ImageControlTypeId && t != UIA_MenuItemControlTypeId && say(k, UIA_ClassNamePropertyId) != L"BookmarkBarView") walk(k, deep + 1); }
  }
};
static vector<Tab> open_(const vector<HWND> &ws) {
  Eye y; y.until = seconds() + 3; Ref<IUIAutomation> u; if (FAILED(CoCreateInstance(__uuidof(CUIAutomation8), nullptr, CLSCTX_INPROC_SERVER, __uuidof(IUIAutomation), (void **)&u)) || !u) return {}; if (auto u2 = u.as<IUIAutomation2>()) { u2->put_ConnectionTimeout(1000); u2->put_TransactionTimeout(1000); }
  if (FAILED(u->CreateCacheRequest(&y.cr)) || !y.cr) return {}; y.cr->put_TreeScope((TreeScope)(TreeScope_Element | TreeScope_Children)); for (PROPERTYID p : {UIA_NamePropertyId, UIA_ClassNamePropertyId, UIA_ControlTypePropertyId, UIA_ValueValuePropertyId, UIA_SelectionItemIsSelectedPropertyId}) y.cr->AddProperty(p);
  for (HWND h : ws) { Ref<IUIAutomationElement> top; y.address.clear(); y.front = -1; if (IsHungAppWindow(h) || FAILED(u->ElementFromHandle(h, &top)) || !top) continue; y.walk(top, 0); if (y.front >= 0) y.tabs[y.front].address = y.address; } return y.tabs;
}
/* on a worker: the titles of the windows first, they cost nothing; only then the strips of tabs */
int look(const wstring &app, const wstring &title, const wstring &artist, const wstring &album, bool playing, bool late) {
  Seek s; s.files = filesOf(app); EnumWindows(each, (LPARAM)&s); vector<Tab> t; for (HWND h : s.found) { wchar_t b[512] = {}; InternalGetWindowText(h, b, 512); Tab q; q.name = b; t.push_back(q); } if (int k = judge(app, title, artist, album, playing, false, t)) return k; auto in = open_(s.found); t.insert(t.end(), in.begin(), in.end()); return judge(app, title, artist, album, playing, late, t);
}
}
