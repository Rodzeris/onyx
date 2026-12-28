#include "parts.h"
#include <msctf.h>
extern HWND host;
/* The language of the keyboard. */
namespace lang {
vector<HKL> all; HKL now_ = nullptr; std::function<void()> changed;
static HWND front() { HWND f = GetForegroundWindow(); DWORD p = 0; GetWindowThreadProcessId(f, &p); return p == GetCurrentProcessId() && IsWindow(apps::before) ? apps::before : f; }
void look() { HKL b[16]; int n = GetKeyboardLayoutList(16, b); vector<HKL> v(b, b + max(0, n)); HWND f = front(); GUITHREADINFO g{sizeof g}; DWORD t = GetWindowThreadProcessId(f, nullptr); if (GetGUIThreadInfo(t, &g) && g.hwndFocus) t = GetWindowThreadProcessId(g.hwndFocus, nullptr); HKL k = GetKeyboardLayout(t); if (!k) k = now_; if (v != all || (k && k != now_)) { all = v; now_ = k; if (changed) changed(); } }
wstring brief(HKL k) { wchar_t b[16] = {}; GetLocaleInfoW(MAKELCID(LOWORD(k), SORT_DEFAULT), LOCALE_SISO639LANGNAME, b, 16); CharUpperW(b); return b; }
wstring name(HKL k) { wchar_t b[96] = {}; GetLocaleInfoW(MAKELCID(LOWORD(k), SORT_DEFAULT), LOCALE_SLOCALIZEDLANGUAGENAME, b, 96); wstring s = b; if (!s.empty()) s[0] = (wchar_t)(uintptr_t)CharUpperW((LPWSTR)(uintptr_t)s[0]); return s; }
void choose(HKL k) {
  HWND f = front(); GUITHREADINFO g{sizeof g}; if (GetGUIThreadInfo(GetWindowThreadProcessId(f, nullptr), &g) && g.hwndFocus) PostMessageW(g.hwndFocus, WM_INPUTLANGCHANGEREQUEST, 0, (LPARAM)k); if (f) PostMessageW(f, WM_INPUTLANGCHANGEREQUEST, 0, (LPARAM)k);
  Ref<ITfInputProcessorProfiles> p; if (SUCCEEDED(CoCreateInstance(CLSID_TF_InputProcessorProfiles, nullptr, CLSCTX_INPROC_SERVER, IID_ITfInputProcessorProfiles, (void **)&p))) if (auto m = p.as<ITfInputProcessorProfileMgr>()) m->ActivateProfile(TF_PROFILETYPE_KEYBOARDLAYOUT, LOWORD(k), CLSID{}, GUID{}, k, 0x20000000 | 4);
  now_ = k; if (changed) changed(); SetTimer(::host, 9, 350, nullptr);
}
void next() { if (all.size() < 2) return; size_t i = 0; while (i < all.size() && all[i] != now_) i++; choose(all[(i + 1) % all.size()]); }
}
