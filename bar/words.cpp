#include "ui.h"
/* Dates, times, sizes and counts, said the way this person's language and region say them. */
wstring headed(wstring s) { if (s.empty()) return s; wchar_t b[4] = {}; int n = LCMapStringEx(say::locale().c_str(), LCMAP_UPPERCASE | LCMAP_LINGUISTIC_CASING, s.c_str(), 1, b, 4, nullptr, nullptr, 0); return n > 0 ? wstring(b, n) + s.substr(1) : s; }
static bool is(const wchar_t *c) { return say::code() == c; }
static wstring date(const SYSTEMTIME &t, DWORD f, const wchar_t *form = nullptr) { wchar_t b[160] = {}; SYSTEMTIME q = t; if (!GetDateFormatEx(say::locale().c_str(), form ? 0 : f, &q, form, b, 160, nullptr)) return std::to_wstring(t.wYear) + L"-" + std::to_wstring(t.wMonth) + L"-" + std::to_wstring(t.wDay); return b; }
/* the flag for a date without its year is refused by some builds of Windows, the pattern itself is always there */
wstring dateText(const SYSTEMTIME &t, bool year) { if (year) return date(t, DATE_LONGDATE); wchar_t f[80] = {}; if (!GetLocaleInfoEx(say::locale().c_str(), LOCALE_SMONTHDAY, f, 80)) wcscpy(f, L"d MMMM"); return date(t, 0, f); }
/* the day of today in one line: its name and its date */
wstring todayText(const SYSTEMTIME &t) { auto n = date(t, 0, L"dddd"), d = dateText(t, false); return is(L"ja") || is(L"zh") || is(L"ko") ? d + L" " + n : headed(n) + L", " + d; }
/* under the clock of the bar there is room for very little */
wstring shortDay(const SYSTEMTIME &t) { return is(L"ja") ? date(t, 0, L"d'日('ddd')'") : is(L"zh") ? date(t, 0, L"d'日 'ddd") : is(L"ko") ? date(t, 0, L"d'일('ddd')'") : headed(date(t, 0, L"ddd d")); }
wstring monthText(int y, int m) { SYSTEMTIME t{}; t.wYear = (WORD)y; t.wMonth = (WORD)m; t.wDay = 1; return headed(date(t, DATE_YEARMONTH)); }
/* 0 is Monday */
wstring weekday(int d) { wchar_t b[16] = {}; GetLocaleInfoEx(say::locale().c_str(), LOCALE_SSHORTESTDAYNAME1 + d % 7, b, 16); return headed(b); }
int firstWeekday() { static const int d = [] { DWORD v = 0; GetLocaleInfoEx(LOCALE_NAME_USER_DEFAULT, LOCALE_IFIRSTDAYOFWEEK | LOCALE_RETURN_NUMBER, (LPWSTR)&v, sizeof v / sizeof(wchar_t)); return (int)v % 7; }(); return d; }
bool livesIn(const wchar_t *land) { static const wstring g = [] { wchar_t b[16] = {}; GetUserDefaultGeoName(b, 16); return wstring(b); }(); return g == land; }
/* the hours as this person has them in Windows: 15:42 or 3:42 PM */
wstring timeText(const SYSTEMTIME &t, bool sec, bool mark) { wchar_t b[40] = {}; DWORD f = (sec ? 0 : TIME_NOSECONDS) | (mark ? 0 : TIME_NOTIMEMARKER); if (!GetTimeFormatEx(LOCALE_NAME_USER_DEFAULT, f, &t, nullptr, b, 40)) swprintf(b, 40, L"%d:%02d", t.wHour, t.wMinute); wstring s = b; while (!s.empty() && s.back() == L' ') s.pop_back(); while (!s.empty() && s.front() == L' ') s.erase(0, 1); return s; }
wstring timeMark(const SYSTEMTIME &t) { wchar_t f[80] = {}, b[24] = {}; GetLocaleInfoEx(LOCALE_NAME_USER_DEFAULT, LOCALE_SSHORTTIME, f, 80); if (!wcschr(f, L't')) return L""; GetTimeFormatEx(LOCALE_NAME_USER_DEFAULT, 0, &t, L"tt", b, 24); return b; }
wstring percent(float v) { return trf(L"{0} %", (int)std::lround(v * 100)); }
wstring sizeText(uint64_t b) { double g = b / 1073741824.; if (g >= 1000) return trf(L"{0} TB", say::number(g / 1024, 1)); if (g >= 1) return trf(L"{0} GB", say::number(g, g >= 10 ? 0 : 1)); if (b >= 1048576) return trf(L"{0} MB", say::number(b / 1048576., 0)); return trf(L"{0} KB", say::number(max(b ? 1. : 0., b / 1024.), 0)); }
/* how long ago; the time is in seconds since 1601, as Windows counts */
wstring agoText(double when) {
  FILETIME f; GetSystemTimeAsFileTime(&f); uint64_t n = (uint64_t)f.dwHighDateTime << 32 | f.dwLowDateTime; double s = n / 1e7 - when; if (when <= 0) return L"–"; if (s < 60) return tr(L"ką tik"); if (s < 3600) return trf(L"prieš {0} min.", (int)(s / 60)); if (s < 86400) return trf(L"prieš {0} val.", (int)(s / 3600));
  auto local = [](uint64_t t, SYSTEMTIME &o) { FILETIME a{(DWORD)t, (DWORD)(t >> 32)}; SYSTEMTIME u; FileTimeToSystemTime(&a, &u); SystemTimeToTzSpecificLocalTime(nullptr, &u, &o); SYSTEMTIME d = o; d.wHour = d.wMinute = d.wSecond = d.wMilliseconds = 0; SystemTimeToFileTime(&d, &a); return (int)(((uint64_t)a.dwHighDateTime << 32 | a.dwLowDateTime) / 864000000000ull); };
  SYSTEMTIME t, now; int days = local(n, now) - local((uint64_t)(when * 1e7), t); if (days <= 1) return tr(L"vakar"); if (days < 14) return trf(L"prieš {0} d.", days); return t.wYear == now.wYear ? dateText(t, false) : date(t, DATE_SHORTDATE);
}
/* what the battery does, said the same everywhere */
wstring chargeText() { SYSTEM_POWER_STATUS s; if (!GetSystemPowerStatus(&s)) return L""; if (s.ACLineStatus == 1) return s.BatteryFlag != 255 && (s.BatteryFlag & 8) ? tr(L"Kraunama") : s.BatteryLifePercent >= 99 ? tr(L"Įkrauta") : tr(L"Prijungta prie elektros"); return s.BatteryLifeTime == (DWORD)-1 ? tr(L"Iš baterijos") : leftText((int)(s.BatteryLifeTime / 60)); }
wstring leftText(int min_) { return min_ >= 60 ? trf(L"Liko {0} val. {1} min.", min_ / 60, min_ % 60) : trf(L"Liko {0} min.", min_); }
/* for searching: small letters without their marks, so "zyme" finds "žymė" and "uber" finds "über" */
wstring fold(const wstring &s) {
  if (s.empty()) return s; wstring l(s.size() + 1, 0); int n = LCMapStringEx(LOCALE_NAME_INVARIANT, LCMAP_LOWERCASE, s.c_str(), (int)s.size(), l.data(), (int)l.size(), nullptr, nullptr, 0); if (n <= 0) return s; l.resize(n); int k = FoldStringW(MAP_COMPOSITE, l.c_str(), n, nullptr, 0); wstring d(max(k, 1), 0); if (k > 0) { k = FoldStringW(MAP_COMPOSITE, l.c_str(), n, d.data(), k); d.resize(max(k, 0)); } else d = l;
  wstring o; for (auto c : d) { if (c >= 0x300 && c <= 0x36F) continue; switch (c) { case L'ł': o += L'l'; break; case L'ß': o += L"ss"; break; case L'ø': o += L'o'; break; case L'đ': o += L'd'; break; case L'ı': o += L'i'; break; case L'æ': o += L"ae"; break; case L'œ': o += L"oe"; break; case L'„': case L'“': case L'”': case L'«': case L'»': case L'"': break; case 0xA0: o += L' '; break; default: o += c; } } return o;
}
int inOrder(const wstring &a, const wstring &b) { return CompareStringEx(say::locale().c_str(), LINGUISTIC_IGNORECASE | SORT_DIGITSASNUMBERS, a.c_str(), -1, b.c_str(), -1, nullptr, nullptr, 0) - CSTR_EQUAL; }
/* a word in the language of another program (a browser may speak another one than we do) */
/* only what the file of that language itself holds; empty when it has no such text */
wstring wordOf(const wstring &lang, const wchar_t *lt) { auto c = say::plain(lang); if (c == L"lt") return L""; if (!say::have(c)) c = L"en"; auto s = L"\n" + say::slurp(say::folder() + c + L".txt"), k = L"\n" + wstring(lt) + L"\t"; auto i = s.find(k); if (i == wstring::npos) return L""; i += k.size(); return s.substr(i, s.find_first_of(L"\r\n", i) - i); }
wstring wordIn(const wstring &lang, const wchar_t *lt) { auto c = say::plain(lang); if (c == say::code()) return tr(lt); if (c == L"lt") return lt; for (auto &x : {c, wstring(L"en")}) if (say::have(x) && x != L"lt") { auto s = L"\n" + say::slurp(say::folder() + x + L".txt"); auto k = L"\n" + wstring(lt) + L"\t"; if (auto i = s.find(k); i != wstring::npos) { i += k.size(); return s.substr(i, s.find_first_of(L"\r\n", i) - i); } } return tr(lt); }
