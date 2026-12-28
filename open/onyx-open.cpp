#include <windows.h>
#include <shellapi.h>
#include <string>
/* onyx-open.exe "<a folder or a file>": says to our explorer what to open, and is gone. When it does not run yet, it is started with the same words. */
using std::wstring;
static wstring env(const wchar_t *n) { wchar_t b[2]; SetLastError(0); return GetEnvironmentVariableW(n, b, 2) || GetLastError() != ERROR_ENVVAR_NOT_FOUND ? L"1" : L""; }
static bool there(const wstring &p) { return GetFileAttributesW(p.c_str()) != INVALID_FILE_ATTRIBUTES; }
int WINAPI wWinMain(HINSTANCE, HINSTANCE, LPWSTR, int) {
  int n = 0; LPWSTR *a = CommandLineToArgvW(GetCommandLineW(), &n); wstring s = n > 1 ? a[1] : L""; while (!s.empty() && s.back() == L'"') s.pop_back(); /* "C:\" arrives as C:" */ if (s.size() == 2 && s[1] == L':') s += L'\\';
  bool full = s.size() > 2 && (s[1] == L':' || (s[0] == L'\\' && s[1] == L'\\')) ; if (!s.empty() && !full && s[0] != L':' && there(s)) { wchar_t b[2048]; DWORD k = GetFullPathNameW(s.c_str(), 2048, b, nullptr); if (k && k < 2048) s = b; }
  if (n < 3 && s.compare(0, 2, L"--") && s.find(L'\n') == wstring::npos) {
    DWORD me = 0; ProcessIdToSessionId(GetCurrentProcessId(), &me); wstring door = L"\\\\.\\pipe\\Onyx.One" + wstring(env(L"ONYX_HOME").empty() ? L"" : L".test") + L"." + std::to_wstring(me);
    for (int i = 0; i < 3; i++) {
      HANDLE p = CreateFileW(door.c_str(), GENERIC_WRITE, 0, nullptr, OPEN_EXISTING, 0, nullptr); if (p == INVALID_HANDLE_VALUE) { if (GetLastError() != ERROR_PIPE_BUSY || !WaitNamedPipeW(door.c_str(), 900)) break; continue; }
      AllowSetForegroundWindow(ASFW_ANY); auto line = s + L"\n"; int len = WideCharToMultiByte(CP_UTF8, 0, line.c_str(), (int)line.size(), nullptr, 0, nullptr, nullptr); std::string u(len, 0); WideCharToMultiByte(CP_UTF8, 0, line.c_str(), (int)line.size(), u.data(), len, nullptr, nullptr); DWORD done = 0; bool ok = WriteFile(p, u.data(), (DWORD)len, &done, nullptr) && (int)done == len; CloseHandle(p); if (ok) return 0; break;
    }
  }
  wchar_t own[MAX_PATH * 4]; GetModuleFileNameW(nullptr, own, MAX_PATH * 4); wstring dir = own; dir = dir.substr(0, dir.rfind(L'\\') + 1); const wchar_t *rest = GetCommandLineW(); /* everything after our own name, as it came */ bool q = false; while (*rest && (q || (*rest != L' ' && *rest != L'\t'))) { if (*rest == L'"') q = !q; rest++; } while (*rest == L' ' || *rest == L'\t') rest++;
  auto exe = dir + L"Onyx.exe"; if (!there(exe)) { ShellExecuteW(nullptr, nullptr, L"explorer.exe", s.empty() ? nullptr : (L"\"" + s + L"\"").c_str(), nullptr, SW_SHOWNORMAL); return 1; }
  AllowSetForegroundWindow(ASFW_ANY); wstring line = L"\"" + exe + L"\" " + rest; STARTUPINFOW si{sizeof si}; PROCESS_INFORMATION pi{}; if (!CreateProcessW(exe.c_str(), line.data(), nullptr, nullptr, FALSE, 0, nullptr, nullptr, &si, &pi)) return 2; AllowSetForegroundWindow(pi.dwProcessId); CloseHandle(pi.hThread); CloseHandle(pi.hProcess); return 0;
}
