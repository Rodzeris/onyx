#pragma once
/* How strong this computer is, and how much Onyx is to spare it. The bar and the wallpaper look here, and the explorer reads what the bar has written down (Weak.cs).
   weak::pc()      what stands in the computer, found out once: memory, cores, a slow disk, a graphics card that is none
   weak::light()   0 as fine as ever, 1 a little less, 2 as light as possible; sparing.txt in the folder of Onyx has the wish of the person: onyx=auto, on or off
   ONYX_PC=4,2,1,1 in the environment (tests): GB, cores, the disk turns, no real card */
#include <windows.h>
#include <string>
#include <vector>
#include <cstdio>
namespace weak {
struct Pc { double ram = 0; int cores = 1; bool slowDisk = false, plainCard = false; int grade = 0; /* 0 strong, 1 modest, 2 weak */ std::wstring why; /* what it is short of: ram,cores,disk,card */ };
inline std::wstring file() { wchar_t b[1024]{}; if (GetEnvironmentVariableW(L"ONYX_HOME", b, 1000) && *b) return std::wstring(b) + L"\\sparing.txt"; ExpandEnvironmentStringsW(L"%LOCALAPPDATA%\\Onyx\\sparing.txt", b, 1024); return b; }
inline std::string slurp() { HANDLE f = CreateFileW(file().c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE | FILE_SHARE_DELETE, nullptr, OPEN_EXISTING, 0, nullptr); if (f == INVALID_HANDLE_VALUE) return {}; char b[512]; DWORD n = 0; ReadFile(f, b, sizeof b, &n, nullptr); CloseHandle(f); return std::string(b, n); }
inline std::string line(const std::string &t, const char *k) { std::string q = std::string(k) + "="; size_t i = 0; while (i < t.size()) { auto j = t.find('\n', i); if (j == t.npos) j = t.size(); auto s = t.substr(i, j - i); while (!s.empty() && (unsigned char)s.back() <= 32) s.pop_back(); if (!s.compare(0, q.size(), q)) return s.substr(q.size()); i = j + 1; } return {}; }
/* the program says it once it has its graphics card: 1, the card is a part of the processor and takes its memory and its power from the others */ inline int &shares() { static int v = 0; return v; }
/* four points and more are a weak one: 4 GB and two cores, or 8 GB, four cores and a 4K display on a card inside the processor */
inline Pc judged(Pc p) { int n = 0; auto add = [&](int k, const wchar_t *w) { if (k) { n += k; p.why += p.why.empty() ? w : std::wstring(L",") + w; } }; add(p.ram <= 4.6 ? 2 : p.ram <= 8.6 ? 1 : 0, L"ram"); add(p.cores <= 2 ? 2 : p.cores <= 4 ? 1 : 0, L"cores"); add(p.slowDisk, L"disk"); { DEVMODEW m{}; m.dmSize = sizeof m; bool large = EnumDisplaySettingsW(nullptr, ENUM_CURRENT_SETTINGS, &m) && (double)m.dmPelsWidth * m.dmPelsHeight > 5e6; add(p.plainCard ? 2 : shares() ? large ? 2 : 1 : 0, L"card"); } p.grade = n >= 4 ? 2 : n >= 2 ? 1 : 0; return p; }
inline Pc look() {
  Pc p; wchar_t e[80]{}; if (GetEnvironmentVariableW(L"ONYX_PC", e, 79)) { int c = 1, d = 0, g = 0; swscanf(e, L"%lf,%d,%d,%d", &p.ram, &c, &d, &g); p.cores = c; p.slowDisk = d; p.plainCard = g; shares() = 0; return judged(p); }
  ULONGLONG kb = 0; MEMORYSTATUSEX m{sizeof m}; GlobalMemoryStatusEx(&m); p.ram = GetPhysicallyInstalledSystemMemory(&kb) && kb ? kb / 1048576. : m.ullTotalPhys / 1073741824.;
  DWORD n = 0; GetLogicalProcessorInformationEx(RelationProcessorCore, nullptr, &n); std::vector<BYTE> b(n + 8); int cores = 0; if (n && GetLogicalProcessorInformationEx(RelationProcessorCore, (PSYSTEM_LOGICAL_PROCESSOR_INFORMATION_EX)b.data(), &n)) for (DWORD i = 0; i < n;) { auto q = (PSYSTEM_LOGICAL_PROCESSOR_INFORMATION_EX)&b[i]; if (!q->Size) break; cores++; i += q->Size; } SYSTEM_INFO s; GetSystemInfo(&s); p.cores = cores ? cores : s.dwNumberOfProcessors > 1 ? (int)s.dwNumberOfProcessors : 1;
  wchar_t w[MAX_PATH]{}; GetWindowsDirectoryW(w, MAX_PATH); std::wstring v = std::wstring(L"\\\\.\\") + w[0] + L":"; HANDLE h = CreateFileW(v.c_str(), 0, FILE_SHARE_READ | FILE_SHARE_WRITE, nullptr, OPEN_EXISTING, 0, nullptr); if (h != INVALID_HANDLE_VALUE) { /* asked in plain numbers: winioctl.h quarrels with other headers */ const DWORD ask = 0x2D1400; DWORD q[3] = {7, 0, 0}, got = 0; struct { DWORD version, size; BYTE seeks; } d{}; if (DeviceIoControl(h, ask, q, sizeof q, &d, sizeof d, &got, nullptr) && got >= 9) p.slowDisk = d.seeks; /* the memory card that cheap laptops have for a disk */ q[0] = 0; struct { DWORD version, size; BYTE kind, more, removable, queues; DWORD at[4]; int bus; BYTE rest[1000]; } a{}; if (DeviceIoControl(h, ask, q, sizeof q, &a, sizeof a, &got, nullptr) && got >= 32 && (a.bus == 12 || a.bus == 13)) p.slowDisk = true; CloseHandle(h); }
  /* without a driver of its own Windows draws with the processor */ for (DWORD i = 0;; i++) { DISPLAY_DEVICEW d{}; d.cb = sizeof d; if (!EnumDisplayDevicesW(nullptr, i, &d, 0)) break; if ((d.StateFlags & DISPLAY_DEVICE_PRIMARY_DEVICE) && wcsstr(d.DeviceString, L"Basic Display")) p.plainCard = true; } return judged(p);
}
inline const Pc &pc() { static const Pc p = look(); return p; }
/* the wish: 0 as the computer is, 1 always light, 2 never */
inline int wish() { auto s = line(slurp(), "onyx"); return s == "on" ? 1 : s == "off" ? 2 : 0; }
/* writes the wish, and for the explorer what the computer is; less than 0: the wish stays */
inline void wish(int w) { int now = wish(); std::string t = "onyx=" + std::string((w < 0 ? now : w) == 1 ? "on" : (w < 0 ? now : w) == 2 ? "off" : "auto") + "\ngrade=" + std::to_string(pc().grade) + "\n"; if (t == slurp()) return; auto f = file(), g = f + L".new"; HANDLE h = CreateFileW(g.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, 0, nullptr); if (h == INVALID_HANDLE_VALUE) return; DWORD n = 0; bool ok = WriteFile(h, t.data(), (DWORD)t.size(), &n, nullptr) && n == t.size(); CloseHandle(h); if (!ok || !MoveFileExW(g.c_str(), f.c_str(), MOVEFILE_REPLACE_EXISTING)) DeleteFileW(g.c_str()); }
/* asked often: the file is looked at every few seconds and read only when it is another one */
inline int light() { static volatile LONG64 asked = -99999, stamp = -1; static volatile LONG is = 0; LONG64 t = (LONG64)GetTickCount64(); if (t - asked > 3000 || t < asked) { asked = t; WIN32_FILE_ATTRIBUTE_DATA a{}; LONG64 s = GetFileAttributesExW(file().c_str(), GetFileExInfoStandard, &a) ? (LONG64)a.ftLastWriteTime.dwHighDateTime << 32 | a.ftLastWriteTime.dwLowDateTime : 0; if (s != stamp) { int w = wish(); is = w == 1 ? 2 : w == 2 ? 0 : pc().grade; stamp = s; } } return is; }
}
