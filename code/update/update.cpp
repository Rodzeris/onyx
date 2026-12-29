// onyx-update: what the updater of Onyx Code can't do from inside the editor.
//   trial <exe> [arguments]     starts a program on a desktop nobody sees, prints its number, ends it with everything it started once our input closes
//   wait <pid> <program> <work> waits until the editor is closed, then puts the version in <work>\new in its place (or the one in <work>\old, when <work>\goback is there)
//   back <program> <work>       the same from the Start menu, when the new version doesn't even start
//   mend <program> <work>       finishes or undoes a change that was cut off (a power cut); Windows runs it at the next sign-in
// A version is changed by three renames on one disk: the user's data into the new one, the old one away, the new one in its place. If one fails, the ones before are taken back.
#include <windows.h>
#include <shlobj.h>
#include <shobjidl.h>
#include <tlhelp32.h>
#include <cstdio>
#include <string>
#include <vector>
using std::wstring; using std::vector;
static const wchar_t *EXE = L"\\Onyx Code.exe", *NAME = L"Onyx Code";
static bool there(const wstring &p) { return GetFileAttributesW(p.c_str()) != INVALID_FILE_ATTRIBUTES; }
static wstring logTo;
static void note(const wstring &t) { if (logTo.empty()) return; FILE *f = _wfopen(logTo.c_str(), L"a, ccs=UTF-8"); if (!f) return; SYSTEMTIME s; GetLocalTime(&s); fwprintf(f, L"%04d-%02d-%02d %02d:%02d:%02d  %ls\n", s.wYear, s.wMonth, s.wDay, s.wHour, s.wMinute, s.wSecond, t.c_str()); fclose(f); }
static void put(const wstring &p, const char *t) { HANDLE h = CreateFileW(p.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, 0, nullptr); if (h == INVALID_HANDLE_VALUE) return; DWORD n; WriteFile(h, t, (DWORD)strlen(t), &n, nullptr); CloseHandle(h); }
// a link to another folder is taken away as a link, never followed
static bool wipe(const wstring &p) {
  DWORD a = GetFileAttributesW(p.c_str()); if (a == INVALID_FILE_ATTRIBUTES) return true; if (a & FILE_ATTRIBUTE_READONLY) SetFileAttributesW(p.c_str(), a & ~FILE_ATTRIBUTE_READONLY); if (!(a & FILE_ATTRIBUTE_DIRECTORY)) return DeleteFileW(p.c_str()); if (a & FILE_ATTRIBUTE_REPARSE_POINT) return RemoveDirectoryW(p.c_str());
  WIN32_FIND_DATAW d; HANDLE h = FindFirstFileExW((p + L"\\*").c_str(), FindExInfoBasic, &d, FindExSearchNameMatch, nullptr, FIND_FIRST_EX_LARGE_FETCH); bool ok = true; if (h != INVALID_HANDLE_VALUE) { do { if (wcscmp(d.cFileName, L".") && wcscmp(d.cFileName, L"..")) ok &= wipe(p + L"\\" + d.cFileName); } while (FindNextFileW(h, &d)); FindClose(h); } return RemoveDirectoryW(p.c_str()) && ok;
}
static vector<DWORD> running(const wstring &dir) {
  vector<DWORD> l; const wstring d = dir + L"\\"; HANDLE s = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0); PROCESSENTRY32W e{sizeof e}; if (s == INVALID_HANDLE_VALUE) return l;
  if (Process32FirstW(s, &e)) do { HANDLE p = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, FALSE, e.th32ProcessID); if (!p) continue; wchar_t b[1024]; DWORD n = 1024; if (e.th32ProcessID != GetCurrentProcessId() && QueryFullProcessImageNameW(p, 0, b, &n) && !_wcsnicmp(b, d.c_str(), d.size())) l.push_back(e.th32ProcessID); CloseHandle(p); } while (Process32NextW(s, &e)); CloseHandle(s); return l;
}
// a version may only be deleted without data in it, or with the data of a trial: that has a mark. Everything else could be the user's own
static bool drop(const wstring &d) { return (!there(d + L"\\data") || there(d + L"\\data\\onyx-trial")) && wipe(d); }
static wstring sum(const wstring &p) { unsigned long long h = 1469598103934665603ull; for (wchar_t c : p) h = (h ^ towlower(c)) * 1099511628211ull; wchar_t b[20]; swprintf(b, 20, L"%08x", (unsigned)(h ^ h >> 32)); return b; }

/* ---- the change ---- */
static DWORD move(const wstring &a, const wstring &b) { return MoveFileExW(a.c_str(), b.c_str(), 0) ? 0 : GetLastError(); }
static void guard(const wstring &prog, const wstring &work, bool on) {
  HKEY k; if (RegCreateKeyExW(HKEY_CURRENT_USER, L"Software\\Microsoft\\Windows\\CurrentVersion\\RunOnce", 0, nullptr, 0, KEY_SET_VALUE, nullptr, &k, nullptr)) return; const wstring n = L"OnyxCode-" + sum(prog), c = L"\"" + work + L"\\onyx-update.exe\" mend \"" + prog + L"\" \"" + work + L"\"";
  if (on) RegSetValueExW(k, n.c_str(), 0, REG_SZ, (const BYTE *)c.c_str(), (DWORD)(c.size() + 1) * 2); else RegDeleteValueW(k, n.c_str()); RegFlushKey(k); RegCloseKey(k);
}
// whatever was cut off: the program is in its place again, and the user's data in it
static bool mend(const wstring &prog, const wstring &work) {
  const wstring from[] = {work + L"\\new", work + L"\\old", work + L"\\gone"}; bool did = false; if (!there(prog + EXE)) { for (auto &d : from) if (there(d + L"\\data") && there(d + EXE) && !move(d, prog)) { note(L"mended: the program is back in its place"); did = true; break; } if (!there(prog + EXE)) for (auto &d : {from[1], from[0], from[2]}) if (there(d + EXE) && !move(d, prog)) { note(L"mended: the program is back in its place, the data comes after"); did = true; break; } }
  if (there(prog + EXE) && !there(prog + L"\\data")) for (auto &d : from) if (there(d + L"\\data") && !move(d + L"\\data", prog + L"\\data")) { note(L"mended: the data is back"); did = true; break; } return did;
}
static DWORD change(const wstring &prog, const wstring &in, const wstring &out, const wstring &work) {
  if (!there(in + EXE)) return ERROR_FILE_NOT_FOUND; if (!there(prog + L"\\data")) return ERROR_PATH_NOT_FOUND; if (there(in + L"\\data") && (!there(in + L"\\data\\onyx-trial") || !wipe(in + L"\\data"))) return ERROR_DIR_NOT_EMPTY; if (there(out) && !drop(out)) return ERROR_DIR_NOT_EMPTY;
  guard(prog, work, true); DWORD e = move(prog + L"\\data", in + L"\\data");
  if (e) note(L"something still uses the data"); else { e = move(prog, out); if (!e) { e = move(in, prog); if (e) move(out, prog); } else note(L"something still uses the program"); if (e) move(in + L"\\data", prog + L"\\data"); } guard(prog, work, false); return e;
}
static wstring linkFile() { wchar_t b[1024]; if (GetEnvironmentVariableW(L"ONYX_LINKS", b, 1024)) return wstring(b) + L"\\Onyx Code (go back).lnk"; PWSTR p = nullptr; wstring r; if (!SHGetKnownFolderPath(FOLDERID_Programs, 0, nullptr, &p)) r = wstring(p) + L"\\Onyx Code (go back).lnk"; CoTaskMemFree(p); return r; }
// a way back for the case that the new version doesn't start; Onyx Code takes it away again once it has started well
static void link(const wstring &prog, const wstring &work) {
  IShellLinkW *l = nullptr; if (FAILED(CoCreateInstance(CLSID_ShellLink, nullptr, CLSCTX_INPROC_SERVER, IID_PPV_ARGS(&l)))) return; l->SetPath((work + L"\\onyx-update.exe").c_str()); l->SetArguments((L"back \"" + prog + L"\" \"" + work + L"\"").c_str()); l->SetWorkingDirectory(work.c_str()); l->SetIconLocation((prog + EXE).c_str(), 0); l->SetDescription(L"Brings back the version of Onyx Code before the last update"); IPersistFile *f = nullptr; if (SUCCEEDED(l->QueryInterface(IID_PPV_ARGS(&f)))) { f->Save(linkFile().c_str(), TRUE); f->Release(); } l->Release();
}
static void start(const wstring &prog) { SHELLEXECUTEINFOW x{sizeof x}; const wstring e = prog + EXE; x.fMask = SEE_MASK_FLAG_NO_UI; x.lpFile = e.c_str(); x.lpDirectory = prog.c_str(); x.nShow = SW_SHOWNORMAL; note(ShellExecuteExW(&x) ? L"started again" : L"could not be started again"); }
static int waiting(DWORD pid, const wstring &prog, const wstring &work) {
  HANDLE one = CreateMutexW(nullptr, TRUE, (L"Local\\OnyxCodeUpdate-" + sum(prog)).c_str()); if (!one || GetLastError() == ERROR_ALREADY_EXISTS) return 3; const wstring ready = work + L"\\ready", back = work + L"\\goback", again = work + L"\\start", told = work + L"\\switched"; DeleteFileW(told.c_str());
  if (pid) if (HANDLE p = OpenProcess(SYNCHRONIZE, FALSE, pid)) { WaitForSingleObject(p, INFINITE); CloseHandle(p); } mend(prog, work); DWORD e = 0;
  for (int tries = 0; tries < 200;) {
    const bool b = there(back); if (!b && !there(ready)) return 0; // it was thrown away in the meantime
    if (!running(prog).empty()) { Sleep(1500); continue; } // opened again, or still going out
    const bool did = !there(work + (b ? L"\\old" : L"\\new") + EXE) && there(work + (b ? L"\\gone" : L"\\old") + EXE); // it was only cut off after the change, and is mended
    e = did ? 0 : b ? change(prog, work + L"\\old", work + L"\\gone", work) : change(prog, work + L"\\new", work + L"\\old", work);
    if (!e) {
      for (auto d : {L"\\data\\user-data\\CachedData", L"\\data\\user-data\\Code Cache"}) wipe(prog + d); // worked out in advance from the other version's files
      DeleteFileW(ready.c_str()); DeleteFileW(back.c_str()); if (b) { DeleteFileW(linkFile().c_str()); note(L"the version before is back"); } else { link(prog, work); note(L"the new version is in its place"); } put(told, b ? "back" : "new"); if (there(again)) { DeleteFileW(again.c_str()); start(prog); } if (b) drop(work + L"\\gone"); return 0;
    }
    note(L"not possible yet, Windows says " + std::to_wstring(e)); tries++; Sleep(3000);
  }
  char t[60]; snprintf(t, 60, "failed %lu", e); put(told, t); DeleteFileW(back.c_str()); if (there(again)) { DeleteFileW(again.c_str()); start(prog); } return 1;
}
// Windows hands the open files of the editor on to what it starts, and with those we would be in our own way: so the one that waits is started by us, with none
static int stay(int n, wchar_t **a) {
  wchar_t me[1024]; GetModuleFileNameW(nullptr, me, 1024); wstring c = L"\"" + wstring(me) + L"\" stay"; for (int i = 2; i < n; i++) c += L" \"" + wstring(a[i]) + L"\""; vector<wchar_t> l(c.begin(), c.end()); l.push_back(0); STARTUPINFOW s{sizeof s}; PROCESS_INFORMATION p{};
  if (!CreateProcessW(me, l.data(), nullptr, nullptr, FALSE, DETACHED_PROCESS | CREATE_NEW_PROCESS_GROUP, nullptr, nullptr, &s, &p)) return 1; CloseHandle(p.hThread); CloseHandle(p.hProcess); return 0;
}
static BOOL CALLBACK ask(HWND w, LPARAM l) { DWORD p; GetWindowThreadProcessId(w, &p); for (DWORD x : *(vector<DWORD> *)l) if (x == p && IsWindowVisible(w)) PostMessageW(w, WM_CLOSE, 0, 0); return TRUE; }
static int byHand(const wstring &prog, const wstring &work) {
  if (!there(work + L"\\old" + EXE)) { MessageBoxW(nullptr, L"There is no earlier version to go back to.", NAME, MB_OK | MB_ICONINFORMATION); return 1; } auto l = running(prog); if (MessageBoxW(nullptr, l.empty() ? L"Go back to the version before the last update?\n\nYour files, settings and extensions stay." : L"Go back to the version before the last update?\n\nOnyx Code is closed for this. Your files, settings and extensions stay.", NAME, MB_YESNO | MB_ICONQUESTION) != IDYES) return 0;
  EnumWindows(ask, (LPARAM)&l); for (int i = 0; i < 40 && !(l = running(prog)).empty(); i++) Sleep(250); for (DWORD p : l) if (HANDLE h = OpenProcess(PROCESS_TERMINATE, FALSE, p)) { TerminateProcess(h, 1); CloseHandle(h); } DeleteFileW((work + L"\\ready").c_str()); put(work + L"\\goback", "1"); put(work + L"\\start", "1"); int r = waiting(0, prog, work); if (r == 3) { for (int i = 0; i < 40 && there(work + L"\\goback"); i++) Sleep(500); r = there(work + L"\\goback"); } if (r) MessageBoxW(nullptr, L"That didn’t work. Something may still be using the files of Onyx Code. Sign out of Windows and in again, then try once more.", NAME, MB_OK | MB_ICONWARNING); return r;
}

/* ---- the trial, on a desktop of its own ---- */
static int trial(int n, wchar_t **a) {
  wstring desk = L"OnyxTrial" + std::to_wstring(GetCurrentProcessId()), line; HDESK d = CreateDesktopW(desk.c_str(), nullptr, nullptr, 0, GENERIC_ALL, nullptr); if (!d) { printf("no desktop %lu\n", GetLastError()); return 2; } for (int i = 0; i < n; i++) line += (i ? L" \"" : L"\"") + wstring(a[i]) + L"\"";
  HANDLE job = CreateJobObjectW(nullptr, nullptr); JOBOBJECT_EXTENDED_LIMIT_INFORMATION j{}; j.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE | JOB_OBJECT_LIMIT_PRIORITY_CLASS; j.BasicLimitInformation.PriorityClass = BELOW_NORMAL_PRIORITY_CLASS; SetInformationJobObject(job, JobObjectExtendedLimitInformation, &j, sizeof j);
  STARTUPINFOW s{sizeof s}; s.lpDesktop = desk.data(); PROCESS_INFORMATION p{}; vector<wchar_t> c(line.begin(), line.end()); c.push_back(0); if (!CreateProcessW(a[0], c.data(), nullptr, nullptr, FALSE, CREATE_SUSPENDED, nullptr, nullptr, &s, &p)) { printf("no start %lu\n", GetLastError()); return 2; }
  if (!AssignProcessToJobObject(job, p.hProcess)) { TerminateProcess(p.hProcess, 1); printf("no job %lu\n", GetLastError()); return 2; } ResumeThread(p.hThread); printf("pid %lu\n", p.dwProcessId); fflush(stdout);
  char b[16]; DWORD r; while (ReadFile(GetStdHandle(STD_INPUT_HANDLE), b, 16, &r, nullptr) && r) { } CloseHandle(job); WaitForSingleObject(p.hProcess, 5000); return 0;
}

int wmain(int n, wchar_t **a) {
  const wstring what = n > 1 ? a[1] : L""; if (what == L"trial" && n > 2) return trial(n - 2, a + 2); if (what != L"wait" && what != L"stay" && what != L"back" && what != L"mend") { puts("trial | wait | back | mend"); return 2; }
  const int at = what == L"wait" || what == L"stay" ? 3 : 2; if (n < at + 2) return 2; const wstring prog = a[at], work = a[at + 1]; logTo = work + L"\\log.txt"; (void)CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED); SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2); SetCurrentDirectoryW(work.c_str());
  if (what == L"wait") return stay(n, a); if (what == L"stay") return waiting(_wtoi(a[2]), prog, work); if (what == L"back") return byHand(prog, work); guard(prog, work, false); return mend(prog, work) ? 0 : 1;
}
