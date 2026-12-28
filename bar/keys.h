#pragma once
#include "ox.h"
/* One ear on the keyboard for all of Onyx: it hears a key before Windows does. Whoever wants a key says so once, on the thread that draws:
     static int k = keys::on(keys::Win | keys::Shift, 'S', [] { ... });   // the function runs on the thread that draws
     keys::live(k, keep::on(L"snip", true));                              // the switch of the settings; off: Windows gets the key as ever
   The key is then taken away from Windows and from the program in front, its rise too. If our program does not answer for a moment, the key goes to Windows. */
namespace keys {
enum : int { Ctrl = 1, Alt = 2, Shift = 4, Win = 8, Free = 16 /* the same whatever else is held */, Again = 32 /* also said again and again while the key stays down */, Only = 64 /* only heard: the key goes on its way as if we were not there */ };
int on(int held, DWORD vk, std::function<void()> run, bool live = true); void live(int k, bool yes);
/* ---- for main.cpp ---- */
bool take(const KBDLLHOOKSTRUCT &k, bool up); /* in the hook: true when the key is ours */ bool said(UINT m, WPARAM w, LPARAM l); /* in the window of the bar */
/* ---- for the switcher ---- */
int held(); extern int (*feel)(); /* a test says itself which are down */ /* which of the four are down */ void mask(); /* an empty key, so that Win or Alt let go afterwards opens no menu */ bool awake(); /* does our thread that draws answer? */ bool idle(); /* every word sent has been dealt with to its end */ bool send(int what, LPARAM l = 0); /* to the thread that draws; false: it does not answer */
extern std::atomic<int (*)(const KBDLLHOOKSTRUCT &, bool up)> first; /* asked before all others: 1 taken, 0 not mine */ extern std::function<void(int, LPARAM)> other; /* what was sent with a number of 1000 and more */
}
