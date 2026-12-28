#pragma once
#include "ui.h"
/* A line that is written in, with all that every field in Windows can do: choosing with Shift, by the word with Ctrl,
   with the mouse, by a double and a triple click; cutting, copying, pasting; taking back. The text itself belongs to
   whoever owns the line. */
struct Writing {
  wstring &s; int at = 0, from = 0, most = 200; bool secret = false; double lit = 0; /* the caret begins to blink anew */
  explicit Writing(wstring &text) : s(text) {}
  bool any() const { return at != from; } int a() const { return min(at, from); } int b() const { return max(at, from); }
  void end() { at = from = (int)s.size(); lit = seconds(); } /* after the text was changed from outside */
  void fresh() { s.clear(); past.clear(); next.clear(); run = 0; kind = 0; holds = false; end(); }
  /* the answers: did it take the key, and is the text another one now */
  struct Said { bool took = false, changed = false; };
  Said typed(wchar_t c, HWND w) {
    fit(); wstring was = s; switch (c) {
      case 1: from = 0; at = (int)s.size(); break; case 3: copy(w); return {true, false}; case 24: if (any() && !secret) { copy(w); keep(3); cut(); } break;
      case 8: if (any()) { keep(3); cut(); } else if (at) { keep(2); from = before(at); cut(); } break; case 127: if (any()) { keep(3); cut(); } else if (at) { keep(3); from = wordBefore(at); cut(); } break;
      case 22: { auto t = taken(w); if (!t.empty()) { keep(3); put(t); } break; } case 26: turn(past, next); break; case 25: turn(next, past); break;
      default: if (c < 32) return {}; if (kind != 1 || any() || c == L' ' || seconds() - last > 2) keep(1, true); put(wstring(1, c)); }
    lit = last = seconds(); return {true, s != was};
  }
  Said key(WPARAM k, bool ctrl, bool shift, HWND w) {
    fit(); wstring was = s; auto go = [&](int to) { at = to; if (!shift) from = at; kind = 0; }; int n = (int)s.size(); switch (k) {
      case VK_LEFT: if (any() && !shift && !ctrl) go(a()); else go(ctrl ? wordBefore(at) : before(at)); break; case VK_RIGHT: if (any() && !shift && !ctrl) go(b()); else go(ctrl ? wordAfter(at) : after(at)); break;
      case VK_HOME: go(0); break; case VK_END: go(n); break; case VK_DELETE: if (shift) return typed(24, w); if (any()) { keep(3); cut(); } else if (at < n) { keep(4); from = ctrl ? wordAfter(at) : after(at); cut(); } break;
      case VK_INSERT: if (ctrl) return typed(3, w); if (shift) return typed(22, w); return {}; default: return {}; }
    lit = last = seconds(); return {true, s != was};
  }
  /* what can be done with it, for a menu */
  vector<Choice> menu(HWND w, std::function<void()> changed) {
    auto does = [this, w, changed](wchar_t c) { return [this, w, changed, c] { if (typed(c, w).changed) changed(); }; }; vector<Choice> c; if (any() && !secret) { c.push_back({0xE8C6, tr(L"Iškirpti"), does(24)}); c.push_back({0xE8C8, tr(L"Kopijuoti"), does(3)}); }
    if (IsClipboardFormatAvailable(CF_UNICODETEXT)) c.push_back({0xE77F, tr(L"Įklijuoti"), does(22)}); if (!s.empty()) c.push_back({0xE8B3, tr(L"Pažymėti viską"), does(1)}); return c;
  }
  /* r: where the words stand; hot: all that can be clicked. The caret blinks only while the line is awake. */
  template <class P> void show(P &p, uint32_t i, Box r, Box hot, float size, const wstring &hint, Color hinted, bool still, std::function<void()> right = {}) {
    fit(); const wstring v = seen(); float all = p.measure(v, size), cx = p.measure(v.substr(0, at), size); run = clamp(cx - run > r.w ? cx - r.w : cx < run ? cx : run, 0, max(0.f, all - r.w)); float rx = r.x - std::round(run * p.s) / p.s;
    p.touch(i, hot, {}, right, {}, [this, &p, X = p.now, rx, size](float px, float, bool up) { grip(p, (px * p.s - X._31) / X._11 * 1.f - rx, size, up); });
    p.clip({r.x - 3, hot.y, r.w + 6, hot.h}); if (any()) { float x0 = p.measure(v.substr(0, a()), size), x1 = p.measure(v.substr(0, b()), size); p.fill({rx + x0 - 1, r.cy() - size * .82f, x1 - x0 + 2, size * 1.64f}, 4, Ink::accent.with(.42f)); }
    if (v.empty()) p.text(hint, r.x + 2, r.cy(), size, hinted, Normal, r.w); else p.text(v, rx, r.cy(), size, Ink::full);
    double t = seconds(), since = max(0., t - lit), turn_ = std::fmod(since, 1.06); if (!any() && (still || since > 60 || turn_ < .53)) p.fill({rx + cx + (v.empty() ? -2.f : .5f), r.cy() - 10, 1.6f, 20}, .8f, Ink::accent); if (!still && !any() && since < 60) { double w = t + (turn_ < .53 ? .53 - turn_ : 1.06 - turn_) + .004; if (p.wakeAt < t || p.wakeAt > w) p.wakeAt = w; } p.unclip();
  }
  static wstring taken(HWND w) { wstring r; if (OpenClipboard(w)) { if (auto h = GetClipboardData(CF_UNICODETEXT)) { if (auto p = (const wchar_t *)GlobalLock(h)) { size_t n = GlobalSize(h) / 2; for (size_t i = 0; i < n && p[i] && r.size() < 400; i++) { wchar_t c = p[i] < 32 ? L' ' : p[i]; if (c != L' ' || (!r.empty() && r.back() != L' ')) r += c; } GlobalUnlock(h); } } CloseClipboard(); } while (!r.empty() && r.back() == L' ') r.pop_back(); return r; }
  static void give(HWND w, const wstring &r) { if (!OpenClipboard(w)) return; EmptyClipboard(); if (HGLOBAL g = GlobalAlloc(GMEM_MOVEABLE, (r.size() + 1) * 2)) { memcpy(GlobalLock(g), r.c_str(), (r.size() + 1) * 2); GlobalUnlock(g); if (!SetClipboardData(CF_UNICODETEXT, g)) GlobalFree(g); } CloseClipboard(); }

private:
  struct Was { wstring s; int at, from; }; vector<Was> past, next; int kind = 0; double last = 0; float run = 0; bool holds = false; int byWord = 0, w0 = 0, w1 = 0; DWORD twiceAt = 0;
  void fit() { int n = (int)s.size(); at = std::clamp(at, 0, n); from = std::clamp(from, 0, n); } wstring seen() const { return secret ? wstring(s.size(), L'●') : s; }
  void copy(HWND w) { if (any() && !secret) give(w, s.substr(a(), b() - a())); } void cut() { int x = a(); s.erase(x, b() - x); at = from = x; }
  void put(const wstring &t) { cut(); auto u = t.substr(0, max(0, most - (int)s.size())); if (!u.empty() && IS_HIGH_SURROGATE(u.back()) && t.size() > 1) u.pop_back(); s.insert(at, u); at = from = at + (int)u.size(); }
  /* one step back for each word written, and for each stroke that took something away */
  void keep(int k, bool always = false) { if (always || k == 3 || k != kind) { past.push_back({s, at, from}); if (past.size() > 60) past.erase(past.begin()); } next.clear(); kind = k; }
  void turn(vector<Was> &a_, vector<Was> &b_) { if (a_.empty()) return; b_.push_back({s, at, from}); s = a_.back().s; at = a_.back().at; from = a_.back().from; a_.pop_back(); kind = 0; }
  /* one sign can be several letters, an emoji is */
  int before(int i) const { if (i <= 0) return 0; wstring t = s.substr(0, i); backOne(t); return (int)t.size(); } int after(int i) const { int n = (int)s.size(), r = min(i + 1, n); for (int j = i + 2; j <= n && j <= i + 16; j++) if (!IS_HIGH_SURROGATE(s[j - 1]) && before(j) <= i) r = j; return r; }
  static int sort(wchar_t c) { return iswspace(c) ? 0 : iswpunct(c) ? 1 : 2; }
  int wordBefore(int i) const { while (i > 0 && !sort(s[i - 1])) i--; if (i > 0) for (int k = sort(s[i - 1]); i > 0 && sort(s[i - 1]) == k;) i--; return i; } int wordAfter(int i) const { int n = (int)s.size(); if (i < n) for (int k = sort(s[i]); i < n && k && sort(s[i]) == k;) i++; while (i < n && !sort(s[i])) i++; return i; }
  template <class P> int nearest(P &p, float x, float size) const { auto v = seen(); int lo = 0, hi = (int)v.size(); while (lo < hi) { int m = (lo + hi + 1) / 2; if (p.measure(v.substr(0, m), size) <= x) lo = m; else hi = m - 1; } int n = after(lo); if (lo < (int)v.size() && x > (p.measure(v.substr(0, lo), size) + p.measure(v.substr(0, n), size)) / 2) lo = n; else if (lo && after(before(lo)) != lo) lo = before(lo); return lo; }
  template <class P> void grip(P &p, float x, float size, bool up) {
    fit(); if (up) { holds = false; return; } int i = nearest(p, x, size); if (!holds) { holds = true; kind = 0; DWORD t = GetTickCount(); bool third = t - twiceAt < GetDoubleClickTime() && !p.twice; byWord = third ? 2 : p.twice ? 1 : 0; twiceAt = p.twice ? t : 0; if (byWord == 2) { from = 0; at = (int)s.size(); } else if (byWord == 1) { int k = i < (int)s.size() ? i : i - 1; w0 = w1 = i; if (k >= 0) { int q = sort(s[k]); w0 = k; w1 = k + 1; while (w0 > 0 && sort(s[w0 - 1]) == q) w0--; while (w1 < (int)s.size() && sort(s[w1]) == q) w1++; } from = w0; at = w1; } else { at = i; if (GetKeyState(VK_SHIFT) >= 0) from = i; } }
    else if (byWord == 1) { if (i < w0) { from = w1; at = i > 0 ? wordBefore(i + (sort(s[i]) ? 1 : 0)) : 0; } else if (i > w1) { from = w0; at = i; while (at < (int)s.size() && sort(s[at]) && sort(s[at]) == sort(s[at - 1])) at++; } else { from = w0; at = w1; } } else if (!byWord) at = i;
    lit = seconds(); if (testing()) note("field: mouse, %d..%d chosen", a(), b()); p.poke();
  }
};
