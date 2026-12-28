// The player itself: what is in the queue, what is remembered, what the window shows.
#pragma once
#include "deck.h"
namespace keep { wstring get(const wstring &k, const wstring &d = L""); void set(const wstring &k, const wstring &v); bool on(const wstring &k, bool d); double place(const wstring &path); void place(const wstring &path, double t); }
wstring clockText(double s); wstring fileName(const wstring &p, bool ext = false); wstring folderOf(const wstring &p); vector<wstring> filesNear(const wstring &path, bool music); bool offScreen(); wstring lower(wstring s);

/* ---- words under the film ---- */
struct Line { double from, to; wstring text; bool top = false; };
struct Words { wstring name; wstring path; int track = -1; std::shared_ptr<vector<Line>> lines; };
namespace subs { vector<Words> find(const wstring &film); std::shared_ptr<vector<Line>> read(const wstring &path); const Line *at(const vector<Line> &v, double t, double &nextChange); }

/* ---- the words of a song ---- */
struct Verse { double t; wstring text; }; struct Sung { vector<Verse> v; bool timed = false; };
namespace verse { std::shared_ptr<Sung> find(const wstring &song); std::shared_ptr<Sung> parse(const wstring &text); }
/* ---- the parts of a film ---- */
struct Part_ { double t; wstring name; }; namespace subs { vector<Part_> parts(const wstring &film); }

/* ---- songs ---- */
struct Song { wstring path, title, artist, album, albumArtist; int track = 0, disc = 0, year = 0; double len = 0; uint64_t stamp = 0; };
Song tagsOf(const wstring &path); Song namedSong(const wstring &path); /* only by the name of the file */ inline bool inCloud(DWORD at) { return at != INVALID_FILE_ATTRIBUTES && at & (0x400000 | 0x40000 | FILE_ATTRIBUTE_OFFLINE); } /* to look into it would fetch the whole file */ bool oggTags(const wstring &path, Song &s); bool quickTags(const wstring &path, Song &s); vector<uint8_t> quickCover(const wstring &path); wstring sungInside(const wstring &path); /* the words kept inside the song */ /* the picture inside MP3 and FLAC as it lies there */
namespace shelf { extern vector<Song> songs; extern bool scanning; extern std::function<void()> changed; void start(); void scan(); wstring root(); const Song *find(const wstring &path); }

/* ---- the media keys and the bar ---- */
namespace smtc { void start(HWND h); void song(bool film, const wstring &title, const wstring &artist, const wstring &album, std::shared_ptr<Pixels> cover); void state(bool playing, bool there, bool prev, bool next); void time(double at, double len); extern std::function<void(int)> pressed; extern std::function<void(double)> seeked; enum { Play, Pause, Stop, Next = 6, Prev = 7 }; }

int probe(int n, wchar_t **a); int shots(int n, wchar_t **a); int storm(int n, wchar_t **a); int crowd(int n, wchar_t **a); void pump(double s);
