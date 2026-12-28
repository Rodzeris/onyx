#include "app.h"
/* The words of a song and when each line is sung: from an .lrc beside it, or from inside the file. */
namespace verse {
static wstring textOf(const std::string &s) {
  if (s.size() > 1 && (uint8_t)s[0] == 0xFF && (uint8_t)s[1] == 0xFE) return wstring((const wchar_t *)(s.data() + 2), (s.size() - 2) / 2); size_t o = s.size() > 2 && !memcmp(s.data(), "\xEF\xBB\xBF", 3) ? 3 : 0; int n = (int)(s.size() - o); if (n <= 0) return L"";
  UINT cp = CP_UTF8; int k = MultiByteToWideChar(cp, MB_ERR_INVALID_CHARS, s.data() + o, n, nullptr, 0); if (!k) { cp = GetACP() == CP_UTF8 ? 1257 : GetACP(); k = MultiByteToWideChar(cp, 0, s.data() + o, n, nullptr, 0); } wstring w(k, 0); MultiByteToWideChar(cp, 0, s.data() + o, n, w.data(), k); return w;
}
/* 01:23.45 between the brackets; i stands behind the opening one and is left behind the closing one */
static bool mark(const wstring &s, size_t &i, wchar_t shut, double &t) {
  size_t k = i; double p[3] = {}; int n = 0; while (n < 3) { size_t b = k; double v = 0; while (k < s.size() && s[k] >= L'0' && s[k] <= L'9' && k - b < 6) v = v * 10 + (s[k++] - L'0'); if (k == b) return false; p[n++] = v; if (k < s.size() && s[k] == L':') { k++; continue; } break; } if (n < 2) return false; double f = 0, q = .1; if (k < s.size() && (s[k] == L'.' || s[k] == L',')) { k++; while (k < s.size() && s[k] >= L'0' && s[k] <= L'9') { f += (s[k++] - L'0') * q; q /= 10; } } if (k >= s.size() || s[k] != shut) return false; t = (n == 3 ? p[0] * 3600 + p[1] * 60 + p[2] : p[0] * 60 + p[1]) + f; i = k + 1; return true;
}
static wstring trim(const wstring &s) { size_t a = 0, b = s.size(); while (a < b && (iswspace(s[a]) || s[a] == 0xFEFF)) a++; while (b > a && iswspace(s[b - 1])) b--; return s.substr(a, b - a); }
std::shared_ptr<Sung> parse(const wstring &s) {
  auto o = std::make_shared<Sung>(); vector<Verse> plain; double shift = 0; size_t i = 0; while (i <= s.size() && o->v.size() < 4000 && plain.size() < 4000) {
    auto e = s.find_first_of(L"\r\n", i); if (e == wstring::npos) e = s.size(); auto l = trim(s.substr(i, min<size_t>(e - i, 600))); i = e + (e + 1 < s.size() && s[e] == L'\r' && s[e + 1] == L'\n' ? 2 : 1);
    vector<double> at; size_t k = 0; while (k < l.size() && l[k] == L'[') { size_t z = k + 1; double t; if (!mark(l, z, L']', t)) break; at.push_back(t); k = z; while (k < l.size() && iswspace(l[k])) k++; }
    if (at.empty()) { if (l.size() > 2 && l[0] == L'[' && l.back() == L']') { auto c = l.find(L':'); if (c != wstring::npos) { if (lower(l.substr(1, c - 1)) == L"offset") shift = _wtof(l.c_str() + c + 1) / 1000; continue; } } plain.push_back({-1, l}); continue; }
    wstring w; for (size_t q = k; q < l.size(); q++) { if (l[q] == L'<') { size_t z = q + 1; double t; if (mark(l, z, L'>', t)) { q = z - 1; continue; } } w += l[q]; } w = trim(w); for (double t : at) o->v.push_back({t, w}); }
  if (o->v.size() > 1) { o->timed = true; for (auto &q : o->v) q.t = max(0., q.t - shift); std::stable_sort(o->v.begin(), o->v.end(), [](auto &a, auto &b) { return a.t < b.t; }); /* an empty line is a rest; two in a row are one */ vector<Verse> r; for (auto &q : o->v) if (!q.text.empty() || (!r.empty() && !r.back().text.empty())) r.push_back(q); while (!r.empty() && r.back().text.empty()) r.pop_back(); o->v = std::move(r); return o; }
  while (!plain.empty() && plain.back().text.empty()) plain.pop_back(); size_t a = 0; while (a < plain.size() && plain[a].text.empty()) a++; o->v.assign(plain.begin() + a, plain.end()); o->timed = false; return o;
}
std::shared_ptr<Sung> find(const wstring &song) {
  auto base = folderOf(song) + L"\\" + fileName(song); for (auto &p : {base + L".lrc", folderOf(song) + L"\\Lyrics\\" + fileName(song) + L".lrc"}) { DWORD at = GetFileAttributesW(p.c_str()); if (at == INVALID_FILE_ATTRIBUTES || inCloud(at)) continue; HANDLE h = CreateFileW(p.c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, nullptr, OPEN_EXISTING, 0, nullptr); if (h == INVALID_HANDLE_VALUE) continue; std::string b(1 << 20, 0); DWORD got = 0; ReadFile(h, b.data(), (DWORD)b.size(), &got, nullptr); CloseHandle(h); b.resize(got); auto o = parse(textOf(b)); if (!o->v.empty()) return o; }
  auto o = parse(sungInside(song)); return o->v.empty() ? nullptr : o;
}
}
