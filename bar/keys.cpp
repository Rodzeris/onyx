#include "ui.h"
#include "keys.h"
/* The register of the keys. The hook only looks into a small table and posts a word; everything else happens on the thread that draws. */
namespace keys {
struct Want { int held = 0; DWORD vk = 0; std::atomic<bool> live{false}; std::function<void()> run; };
static Want wants[96]; static std::atomic<int> count{0}; static std::atomic<bool> known[256]; static std::atomic<unsigned> sent{0}, done{0}, over{0}; static std::atomic<ULONGLONG> asked{0}; static const UINT word = WM_APP + 60;
std::atomic<int (*)(const KBDLLHOOKSTRUCT &, bool)> first{nullptr}; std::function<void(int, LPARAM)> other;
int on(int held, DWORD vk, std::function<void()> run, bool live_) { int n = count; if (n >= 96 || !vk || vk > 255) { note("no room for a key"); return -1; } auto &w = wants[n]; w.held = held; w.vk = vk; w.run = std::move(run); w.live = live_; known[vk] = true; count = n + 1; return n; }
void live(int k, bool yes) { if (k >= 0 && k < count) wants[k].live = yes; }
int (*feel)() = nullptr; int held() { if (feel) return feel(); auto d = [](int k) { return (GetAsyncKeyState(k) & 0x8000) != 0; }; return (d(VK_CONTROL) ? Ctrl : 0) | (d(VK_MENU) ? Alt : 0) | (d(VK_SHIFT) ? Shift : 0) | (d(VK_LWIN) || d(VK_RWIN) ? Win : 0); }
void mask() { INPUT q[2] = {}; for (auto &e : q) { e.type = INPUT_KEYBOARD; e.ki.wVk = 0xFF; e.ki.dwExtraInfo = 0x0A1E; } q[1].ki.dwFlags = KEYEVENTF_KEYUP; SendInput(2, q, sizeof(INPUT)); }
/* a word that was sent and not heard for so long: our program stands still, Windows is to have its keys */
bool awake() { return sent == done || GetTickCount64() - asked < 700; }
bool send(int what, LPARAM l) { if (!host || !awake()) return false; if (sent == done) asked = GetTickCount64(); sent++; if (PostMessageW(host, word, (WPARAM)what, l)) return true; sent--; return false; }
bool said(UINT m, WPARAM w, LPARAM l) { if (m != word) return false; done++; asked = GetTickCount64(); int i = (int)w; if (i >= 1000) { if (other) other(i, l); } else if (i >= 0 && i < count && wants[i].run) wants[i].run(); over++; return true; }
bool idle() { return sent == over; }
bool take(const KBDLLHOOKSTRUCT &k, bool up) {
  if (k.dwExtraInfo == 0x0A1F || k.dwExtraInfo == 0x0A1E) return false; if (auto f = first.load()) if (f(k, up)) return true;
  static bool ate[256]; static DWORD at[256]; DWORD vk = k.vkCode & 255; static bool lies[256]; bool anew = !lies[vk] || k.time - at[vk] > 1200; lies[vk] = !up; if (up) { bool mine = ate[vk]; ate[vk] = false; return mine; }
  /* still down since it was taken: not one letter of it may reach a program. A long silence means its rise was never seen (the screen was locked) */
  bool again = ate[vk] && k.time - at[vk] < 1200; at[vk] = k.time; if (!again) ate[vk] = false; if (!again && !known[vk]) return false;
  int h = held(), n = count; for (int i = 0; i < n; i++) { auto &w = wants[i]; if (w.vk != vk || !w.live) continue; if (w.held & Only) { int q = w.held & 15; if (anew && (w.held & Free ? (h & q) == q : h == q)) send(i); continue; } int q = w.held & 15; if (w.held & Free ? (h & q) != q : h != q) continue; if (again && !(w.held & Again)) return true; if (!send(i)) return again; ate[vk] = true; if (!again && h & (Win | Alt)) mask(); return true; }
  return again;
}
}
