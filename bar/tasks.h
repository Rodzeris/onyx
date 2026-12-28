// Our own Task Manager: what this computer does now, and who does it.
#pragma once
#include "ui.h"
namespace tasks {
/* ---- for the others ---- */
void open(); /* ours, or Windows' own when ours is switched off or cannot come up */ void start(); void again(); /* after the switch `tasks` was turned */ bool on(); void theirs(); /* the one of Windows */
void ground(); void settle(); /* the colours or the screen have changed */ int endHere(const wchar_t *list); /* `--end-tasks pid:born,...`: begun with the rights of an administrator */ int shot(const wstring &scene, const wchar_t *out); bool isOurs(HWND h);
/* ---- what is read (tasks-read.cpp) ---- */
enum Kind { Cpu, Mem, Disk, Net, Gpu, Kinds };
struct Part { DWORD pid = 0, parent = 0; uint64_t born = 0; wstring exe, path, what; float v[Kinds] = {}; int prio = 8; bool reach = true, asleep = false; }; /* one process; reach: this person may touch it */
struct Window { HWND h = nullptr; DWORD pid = 0; wstring title; bool hung = false; };
struct Group { wstring key, name, path, aumid; float v[Kinds] = {}; vector<Part> parts; vector<Window> wins; bool system = false, ours = false, hung = false, asleep = false; };
struct Look { double t = 0; bool first = false; /* nothing to compare with yet */ vector<Group> groups; float total[Kinds] = {}; vector<float> cores; double ram = 0; float in = 0, out = 0, read = 0, write = 0, busy = 0; wstring card, line; };
void readOn(); void readOff(); bool reads(); void seen(); /* the last look has been drawn: the next one may come */ extern std::function<void(std::shared_ptr<Look>)> came; extern std::atomic<const char *> front; const char *reading(); /* where the window and the reading are, for the log */ extern std::atomic<bool> calmly; /* nobody works in the window: every other second is enough */
/* ---- what is done (tasks-do.cpp) ---- */
struct Who { DWORD pid; uint64_t born; }; enum Done { Ended, Refused, Partly };
void shut(const vector<Window> &w); /* asked to close, as with their cross */ void end(vector<Who> w, std::function<void(Done, vector<Who> rest)> f); void endAsAdmin(const vector<Who> &w); vector<Who> below(const Look &l, const vector<Part> &of); /* everything they started */ bool vital(const wstring &exe, DWORD pid); /* Windows goes down with it */
void rank(const vector<Who> &w, DWORD cls); DWORD rank(DWORD pid); bool thrifty(DWORD pid); wstring serviceOf(DWORD pid); wstring roleOf(DWORD pid);
}
