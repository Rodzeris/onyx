#pragma once
/* The words of Onyx in the language of the computer. The source is written in Lithuanian and that text is the key; lang/<code>.txt holds "key<TAB>translation", one a line.
   tr(L"Atverti")                         a plain text; the pointer stays good for the life of the program
   trf(L"Liko {0} min", 5)                with things put in ({0} {1} {2}; numbers or texts)
   trn(n, L"{0} failas|{0} failai|{0} failų")  counted things; a translation has as many forms as its language needs, in the order of say::form
   say::code() "lt", say::locale() L"lt-LT" for dates and sorting, say::number(3.5, 1) with the right decimal mark
   ONYX_LANG=de in the environment (tests) or lang=de in settings.txt wins over the language of Windows. */
#include <windows.h>
#include <string>
#include <unordered_map>
#include <vector>
#include <cstdio>
#include <cmath>
namespace say {
inline std::wstring slurp(const std::wstring &p) { HANDLE f = CreateFileW(p.c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, nullptr, OPEN_EXISTING, 0, nullptr); if (f == INVALID_HANDLE_VALUE) return {}; LARGE_INTEGER n{}; GetFileSizeEx(f, &n); std::string b; if (n.QuadPart > 0 && n.QuadPart < 4000000) { b.resize((size_t)n.QuadPart); DWORD got = 0; ReadFile(f, b.data(), (DWORD)b.size(), &got, nullptr); b.resize(got); } CloseHandle(f); size_t at = b.rfind("\xEF\xBB\xBF", 0) == 0 ? 3 : 0; int k = MultiByteToWideChar(CP_UTF8, 0, b.data() + at, (int)(b.size() - at), nullptr, 0); std::wstring w(k, 0); MultiByteToWideChar(CP_UTF8, 0, b.data() + at, (int)(b.size() - at), w.data(), k); return w; }
inline std::wstring folder() { static const std::wstring f = [] { wchar_t p[1024]{}; GetModuleFileNameW(nullptr, p, 1023); std::wstring s = p; for (int i = 0; i < 5; i++) { auto k = s.find_last_of(L'\\'); if (k == std::wstring::npos) break; s.resize(k); if (GetFileAttributesW((s + L"\\lang\\en.txt").c_str()) != INVALID_FILE_ATTRIBUTES) return s + L"\\lang\\"; } return std::wstring(); }(); return f; }
inline bool have(const std::wstring &c) { return c == L"lt" || (!folder().empty() && GetFileAttributesW((folder() + c + L".txt").c_str()) != INVALID_FILE_ATTRIBUTES); }
inline std::wstring plain(std::wstring c) { for (auto &x : c) x = x == L'_' ? L'-' : (wchar_t)towlower(x); auto k = c.find(L'-'); if (k != std::wstring::npos) c.resize(k); if (c == L"no" || c == L"nn") c = L"nb"; return c; }
inline const std::wstring &code() { static const std::wstring c = [] {
  wchar_t b[1024]{}; if (GetEnvironmentVariableW(L"ONYX_LANG", b, 80) && have(plain(b))) return plain(b);
  std::wstring home; if (GetEnvironmentVariableW(L"ONYX_HOME", b, 1000)) home = b; else if (GetEnvironmentVariableW(L"LOCALAPPDATA", b, 1000)) home = std::wstring(b) + L"\\Onyx"; auto s = L"\n" + slurp(home + L"\\settings.txt"); for (auto key : {L"\nlang=", L"\nlang\t"}) { auto k = s.find(key); if (k != std::wstring::npos) { k += 6; auto v = plain(s.substr(k, s.find_first_of(L"\r\n", k) - k)); if (v != L"auto" && !v.empty() && have(v)) return v; } }
  ULONG n = 0, m = 1023; if (GetUserPreferredUILanguages(MUI_LANGUAGE_NAME, &n, b, &m)) for (const wchar_t *p = b; *p; p += wcslen(p) + 1) { auto v = plain(p); if (have(v)) return v; }
  return have(L"en") ? std::wstring(L"en") : std::wstring(L"lt"); }(); return c; }
/* dates, months and sorting: the user's own region when it speaks this language, else the usual one of the language */
inline const std::wstring &locale() { static const std::wstring l = [] { wchar_t b[LOCALE_NAME_MAX_LENGTH]{}; GetUserDefaultLocaleName(b, LOCALE_NAME_MAX_LENGTH); if (plain(b) == code()) return std::wstring(b); wchar_t r[LOCALE_NAME_MAX_LENGTH]{}; return ResolveLocaleName(code().c_str(), r, LOCALE_NAME_MAX_LENGTH) && r[0] ? std::wstring(r) : code(); }(); return l; }
inline const std::unordered_map<std::wstring, std::wstring> &words() { static const std::unordered_map<std::wstring, std::wstring> w = [] { std::unordered_map<std::wstring, std::wstring> m; auto open = [](std::wstring s) { std::wstring o; for (size_t i = 0; i < s.size(); i++) if (s[i] == L'\\' && i + 1 < s.size() && (s[i + 1] == L'n' || s[i + 1] == L't')) o += s[++i] == L'n' ? L'\n' : L'\t'; else o += s[i]; return o; };
  auto take = [&](const std::wstring &c) { auto s = slurp(folder() + c + L".txt"); size_t i = 0; while (i < s.size()) { auto e = s.find(L'\n', i); if (e == std::wstring::npos) e = s.size(); auto z = e; if (z > i && s[z - 1] == L'\r') z--; auto t = s.find(L'\t', i); if (t < z && t + 1 < z && s[i] != L'#') m[open(s.substr(i, t - i))] = open(s.substr(t + 1, z - t - 1)); i = e + 1; } };
  if (code() != L"lt") { take(L"en"); if (code() != L"en") take(code()); } return m; }(); return w; }
/* which form a count takes; the order of the forms in the files: few-form languages: one|few|many, Latvian: other|one|zero, the rest: one|other, or a single form */
inline int form(long long n) { if (n < 0) n = -n; const auto &c = code(); int a = (int)(n % 10), b = (int)(n % 100); auto is = [&](const wchar_t *s) { return c == s; };
  if (is(L"lt")) return a == 1 && b != 11 ? 0 : a >= 2 && !(b >= 11 && b <= 19) ? 1 : 2;
  if (is(L"ru") || is(L"uk")) return a == 1 && b != 11 ? 0 : a >= 2 && a <= 4 && !(b >= 12 && b <= 14) ? 1 : 2;
  if (is(L"pl")) return n == 1 ? 0 : a >= 2 && a <= 4 && !(b >= 12 && b <= 14) ? 1 : 2;
  if (is(L"cs") || is(L"sk")) return n == 1 ? 0 : n >= 2 && n <= 4 ? 1 : 2;
  if (is(L"ro")) return n == 1 ? 0 : n == 0 || (b >= 1 && b <= 19) ? 1 : 2;
  if (is(L"lv")) return a == 1 && b != 11 ? 1 : a == 0 || (b >= 11 && b <= 19) ? 2 : 0;
  if (is(L"fr") || is(L"pt")) return n <= 1 ? 0 : 1;
  if (is(L"ja") || is(L"ko") || is(L"zh")) return 0;
  return n == 1 ? 0 : 1; }
inline const std::wstring &decimal() { static const std::wstring d = [] { wchar_t b[8]{}; GetLocaleInfoEx(locale().c_str(), LOCALE_SDECIMAL, b, 8); return std::wstring(b[0] ? b : L"."); }(); return d; }
inline std::wstring number(double v, int places) { wchar_t b[64]; swprintf(b, 64, L"%.*f", places, v); std::wstring s = b; for (auto &x : s) if (x == L'.' || x == L',') { x = decimal()[0]; break; } return s; }
inline std::wstring text(const std::wstring &v) { return v; } inline std::wstring text(const wchar_t *v) { return v ? v : L""; } inline std::wstring text(int v) { return std::to_wstring(v); } inline std::wstring text(unsigned v) { return std::to_wstring(v); } inline std::wstring text(long v) { return std::to_wstring(v); } inline std::wstring text(unsigned long v) { return std::to_wstring(v); } inline std::wstring text(long long v) { return std::to_wstring(v); } inline std::wstring text(unsigned long long v) { return std::to_wstring(v); }
inline std::wstring fill(const std::wstring &f, const std::vector<std::wstring> &a) { std::wstring o; for (size_t i = 0; i < f.size(); i++) if (f[i] == L'{' && i + 2 < f.size() && f[i + 2] == L'}' && f[i + 1] >= L'0' && (size_t)(f[i + 1] - L'0') < a.size()) { o += a[f[i + 1] - L'0']; i += 2; } else o += f[i]; return o; }
}
#define TR(x) x /* marks a text in a table that is said later by tr(name) */
inline const wchar_t *tr(const wchar_t *lt) { if (!lt || !*lt || say::code() == L"lt") return lt; auto &w = say::words(); auto i = w.find(lt); return i == w.end() ? lt : i->second.c_str(); }
inline std::wstring tr(const std::wstring &lt) { return tr(lt.c_str()); }
template <class... A> std::wstring trf(const wchar_t *lt, const A &...a) { return say::fill(tr(lt), {say::text(a)...}); }
template <class... A> std::wstring trn(long long n, const wchar_t *lt, const A &...a) { std::wstring s = tr(lt); int k = say::form(n); size_t i = 0; for (; k > 0; k--) { auto e = s.find(L'|', i); if (e == std::wstring::npos) break; i = e + 1; } auto e = s.find(L'|', i); return say::fill(s.substr(i, e == std::wstring::npos ? e : e - i), {std::to_wstring(n), say::text(a)...}); }
