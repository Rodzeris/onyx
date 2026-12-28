// What plays: the sound, the film and the time they share.
#pragma once
#include "ox.h"
#include <mfapi.h>
#include <mfidl.h>
#include <mfreadwrite.h>
#include <mferror.h>
extern "C" HRESULT WINAPI MFCreateMFByteStreamOnStream(IStream *s, IMFByteStream **b);

inline bool isMusic(const wstring &p) { static const wchar_t *e[] = {L".mp3", L".m4a", L".flac", L".wav", L".ogg", L".oga", L".opus", L".wma", L".aac", L".aif", L".aiff", L".mka", L".ac3", L".eac3", L".ec3", L".amr", L".m4b", L".mp2"}; auto x = PathFindExtensionW(p.c_str()); for (auto q : e) if (!_wcsicmp(x, q)) return true; return false; }
inline bool isFilm(const wstring &p) { static const wchar_t *e[] = {L".mp4", L".m4v", L".mkv", L".mov", L".webm", L".avi", L".wmv", L".asf", L".3gp", L".3g2", L".mpg", L".mpeg", L".ts", L".m2ts", L".mts", L".vob", L".ogv", L".divx", L".flv", L".qt", L".mp4v"}; auto x = PathFindExtensionW(p.c_str()); for (auto q : e) if (!_wcsicmp(x, q)) return true; return false; }

/// What is known about the file once it has been opened.
struct FilmInfo { bool there = false; int w = 0, h = 0; double fps = 0, len = 0; wstring codec, trouble; bool hdr = false, hard = false; };
struct SoundInfo { bool there = false; double len = 0; wstring codec, trouble; vector<wstring> voices; int voice = 0; };

Ref<IStream> repacked(const wstring &path, wstring &as);  // kinds of files Windows can decode but not take apart
bool decoderFor(const GUID &kind); Ref<IMFMediaSource> openSource(const wstring &path, HRESULT &hr); wstring codecName(const GUID &g); double lengthOf(IMFSourceReader *r); wstring langName(wstring l);

namespace audio {
void start(); extern bool silentTest; extern std::atomic<bool> deaf; /* Windows has nothing to play the sound on */
void open(int ep, const wstring &path, double at, bool play, bool film);  // film: the clock waits for the first picture
void seek(int ep, double at); void play(bool on); bool running(); void rate(double r); void volume(float v); void voice(int ep, int i, double at); void next(const wstring &path); void hold(double t); void equal(const float *db10); void curve(const float *db10, const float *hz, float *out, int n); inline float eqAt(int i) { return 31.25f * (float)(1 << i); } /* ten of them, an octave apart */ void kick(); int dump(const wstring &path, const wstring &to, double at, int voice, int rate);
double now(int *item = nullptr); int underruns(); bool spectrum(float *out16, float &energy, float &bass, int &beats, float &strength);
}
namespace video {
void start(Pane *on); void open(int ep, const wstring &path, double at); void close(); void seek(int ep, double at, bool exact); int step(int dir); void resize(int w, int h); void moving(bool on); /* an edge is being dragged */ void hide(bool on); /* the window is down in the bar: nothing is drawn */ void wake(); bool ready(int ep); bool done(int ep); bool showing(); extern std::atomic<bool> hard;
struct Count { int shown = 0, dropped = 0, late = 0; double worst = 0; }; Count count(bool reset = false); Pixels still_(); /* the present picture, full size */ Pixels canvas(); /* off the screen: what the window would show */
void glass(Pane *p, bool on);  // the island wants to see the film through itself
void preview(const wstring &path, double t, std::function<void(double, Pixels)> got); void previewStop();
}
namespace deck {
int fresh(); /* a number for every new place or file, never used twice */ extern FilmInfo film; extern SoundInfo sound; extern wstring path; extern int epoch; extern std::function<void()> changed, ended; extern std::function<void(const wstring &)> moved;  // moved: the next song has begun by itself
void start(Pane *on); void open(const wstring &p, double at, bool play); void close(); void play(bool on); bool playing(); void seek(double t, bool exact = true); double at(); double length(); void rate(double r); double rate(); void step(int dir); void voice(int i); void next(const wstring &p); bool over(); bool busy(); void finished();
}
