#include "deck.h"
#include "dolby.h"
#include <mmdeviceapi.h>
#include <audioclient.h>
#include <avrt.h>
#include <complex>
/* The sound: one thread reads and decodes ahead, another hands it to Windows. The time of everything is what has really been heard. */
Ref<IMFMediaSource> openSource(const wstring &path, HRESULT &hr) {
  Ref<IMFSourceResolver> res; Ref<IUnknown> u; Ref<IMFByteStream> bs; MF_OBJECT_TYPE ty = MF_OBJECT_INVALID; wstring as = path; if (FAILED(hr = MFCreateSourceResolver(&res))) return {}; if (auto m = repacked(path, as)) MFCreateMFByteStreamOnStream(m, &bs); if (!bs && FAILED(hr = MFCreateFile(MF_ACCESSMODE_READ, MF_OPENMODE_FAIL_IF_NOT_EXIST, MF_FILEFLAGS_NONE, path.c_str(), &bs))) return {};
  hr = res->CreateObjectFromByteStream(bs, as.c_str(), MF_RESOLUTION_MEDIASOURCE | MF_RESOLUTION_CONTENT_DOES_NOT_HAVE_TO_MATCH_EXTENSION_OR_MIME_TYPE | MF_RESOLUTION_READ, nullptr, &ty, &u); return SUCCEEDED(hr) ? u.as<IMFMediaSource>() : Ref<IMFMediaSource>();
}
double lengthOf(IMFSourceReader *r) { PROPVARIANT v; PropVariantInit(&v); double d = 0; if (SUCCEEDED(r->GetPresentationAttribute((DWORD)MF_SOURCE_READER_MEDIASOURCE, MF_PD_DURATION, &v)) && v.vt == VT_UI8) d = v.uhVal.QuadPart / 1e7; PropVariantClear(&v); return d; }
wstring codecName(const GUID &g) {
  uint32_t f = g.Data1; if (g == MFVideoFormat_H264 || g == MFVideoFormat_H264_ES) return L"H.264"; if (g == MFVideoFormat_HEVC || g == MFVideoFormat_HEVC_ES || f == FCC('hvc1')) return L"HEVC"; if (g == MFVideoFormat_VP80) return L"VP8"; if (g == MFVideoFormat_VP90) return L"VP9"; if (g == MFVideoFormat_AV1) return L"AV1"; if (g == MFVideoFormat_MPEG2) return L"MPEG-2"; if (g == MFVideoFormat_MPG1) return L"MPEG-1"; if (f == FCC('theo')) return L"Theora";
  if (f == 0x1610) return L"AAC"; if (f == 0x55) return L"MP3"; if (f == 0xF1AC) return L"FLAC"; if (f == 0x8D2FD10B) return L"Vorbis"; if (f == 0x6C61 || f == FCC('cala')) return L"ALAC"; if (f == 0x704F) return L"Opus"; if (f == 1 || f == 3) return L"PCM"; if (f == 0x2000 || g == MFAudioFormat_Dolby_AC3) return L"Dolby AC-3"; if (g == MFAudioFormat_Dolby_DDPlus) return L"Dolby E-AC-3"; if (f == 0x2001 || f == 0x0008 || f == 0xA2E58EB7 || f == 0xE06D8033) return L"DTS"; if (f == 0x161 || f == 0x162 || f == 0x163) return L"WMA";
  wchar_t b[24]; bool letters = true; for (int i = 0; i < 4; i++) { int c = (f >> (i * 8)) & 255; if (c < 32 || c > 126) letters = false; } if (letters) swprintf(b, 24, L"%c%c%c%c", f & 255, (f >> 8) & 255, (f >> 16) & 255, f >> 24); else swprintf(b, 24, L"0x%X", f); return b;
}

/* Is there anything in Windows that decodes this kind of picture? */
bool decoderFor(const GUID &kind) { MFT_REGISTER_TYPE_INFO t{MFMediaType_Video, kind}; IMFActivate **a = nullptr; UINT32 n = 0; if (FAILED(MFTEnumEx(MFT_CATEGORY_VIDEO_DECODER, MFT_ENUM_FLAG_SYNCMFT | MFT_ENUM_FLAG_ASYNCMFT | MFT_ENUM_FLAG_HARDWARE | MFT_ENUM_FLAG_LOCALMFT, &t, nullptr, &a, &n))) return true; for (UINT32 i = 0; i < n; i++) a[i]->Release(); CoTaskMemFree(a); return n > 0; }

/* ---- another speed with the same pitch: pieces laid over each other where they fit best ---- */
struct Stretch {
  struct Mark { size_t at; double t; int item; }; vector<float> in, out, mid; std::deque<Mark> marks; int rate = 48000; double rest = 0; size_t outAt = 0;
  void clear() { in.clear(); out.clear(); mid.clear(); marks.clear(); rest = 0; outAt = 0; } bool empty() const { return in.empty() && outAt >= out.size(); }
  size_t frames() const { return in.size() / 2; } double timeAt(double f, int &item) const { double t = 0; for (auto &m : marks) { if (m.at > f && &m != &marks.front()) break; t = m.t + (f - m.at) / rate; item = m.item; } return t; }
  void put(const float *p, size_t n, double t, int item) { if (marks.empty() || marks.back().item != item || std::fabs(marks.back().t + (double)(frames() - marks.back().at) / rate - t) > .003) marks.push_back({frames(), t, item}); in.insert(in.end(), p, p + n * 2); }
  void drop(size_t n) { n = min(n, frames()); in.erase(in.begin(), in.begin() + n * 2); while (marks.size() > 1 && marks[1].at <= n) marks.pop_front(); if (!marks.empty()) { auto &m = marks.front(); if (m.at < n) { m.t += (double)(n - m.at) / rate; m.at = 0; } else m.at -= n; for (size_t i = 1; i < marks.size(); i++) marks[i].at -= n; } }
  size_t need() const { return rate * 82 / 1000; }
  /* one piece further; false if there is not enough sound yet */
  bool hop(double speed, bool last) {
    size_t seq = rate * 54 / 1000, seek = rate * 18 / 1000, ov = rate * 9 / 1000; if (frames() < seq + seek) { if (!last || !frames()) return false; out.insert(out.end(), in.begin(), in.end()); drop(frames()); mid.clear(); return true; }
    size_t best = 0; if (!mid.empty()) { float top = -1e30f; auto score = [&](size_t o) { float s = 0, e = 1e-6f; const float *a = &in[o * 2]; for (size_t i = 0; i < ov; i += 3) { float x = a[i * 2] + a[i * 2 + 1], y = mid[i * 2] + mid[i * 2 + 1]; s += x * y; e += x * x; } return s / std::sqrt(e); }; for (size_t o = 0; o < seek; o += 6) if (float v = score(o); v > top) { top = v; best = o; } size_t c = best; for (size_t o = c > 5 ? c - 5 : 0; o < min(seek, c + 6); o++) if (float v = score(o); v > top) { top = v; best = o; } }
    const float *p = &in[best * 2]; size_t from = 0; if (!mid.empty()) { for (size_t i = 0; i < ov; i++) { float k = (float)i / ov; out.push_back(mid[i * 2] * (1 - k) + p[i * 2] * k); out.push_back(mid[i * 2 + 1] * (1 - k) + p[i * 2 + 1] * k); } from = ov; } out.insert(out.end(), p + from * 2, p + (seq - ov) * 2); mid.assign(p + (seq - ov) * 2, p + seq * 2);
    rest += (seq - ov) * speed; size_t go = (size_t)rest; rest -= go; drop(go); return true;
  }
};
/* ---- five bands ---- */
struct Band { float b0 = 1, b1 = 0, b2 = 0, a1 = 0, a2 = 0, z[2][2] = {}; void set(float f, float q, float db, float rate) { float A = std::pow(10.f, db / 40), w = 6.2831853f * f / rate, al = std::sin(w) / (2 * q), a0 = 1 + al / A; b0 = (1 + al * A) / a0; b1 = -2 * std::cos(w) / a0; b2 = (1 - al * A) / a0; a1 = b1; a2 = (1 - al / A) / a0; } float run(float x, int c) { float y = b0 * x + z[c][0]; z[c][0] = b1 * x - a1 * y + z[c][1]; z[c][1] = b2 * x - a2 * y; return y; } };

namespace audio {
bool silentTest = false;
static std::mutex M; static std::condition_variable C; static HANDLE ev;
struct Chunk { vector<float> pcm; double t; int item; }; static std::deque<Chunk> q; static size_t qAt = 0; static double qSec = 0;
/* what is wanted */
static int epoch = 0; static wstring path, nextPath; static double startAt = 0; static int voice_ = 0; static bool filmed = false, want = false; static double speed = 1; static float vol = 1; static float db[10] = {}; static bool eqOn = false, eqNew = false;
/* what is */
static int rate_ = 48000, itemNo = 0, itemHeard = 0; struct Item { int id; wstring path; SoundInfo info; }; static std::deque<Item> items; static bool flush = false, opened = false, has = false, eof = true, started = false, quiet = false; static double held = 0, quietAt = 0; static int under_ = 0; static bool told = false;
struct Seg { uint64_t dev; double t, rate; int item; }; static std::deque<Seg> segs; static uint64_t written = 0; static Ref<IAudioClient> client; static Ref<IAudioRenderClient> out; static Ref<IAudioClock> clock_; static Ref<IAudioStreamVolume> level; static UINT64 clockFreq = 1; static UINT32 room = 0; static std::atomic<bool> deviceNew{false};
static const int TAP = 1 << 17; static vector<float> tap(TAP);

/* another number of samples in a second, piece by piece without seams */
struct Resample {
  static const int H = 16, F = 256; vector<float> in, tab; double pos = 0, cut = 0; int from = 0, to = 0, half = 0;
  void clear() { in.assign((size_t)half * 2, 0.f); pos = half; }
  void set(int a, int b) { if (a == from && b == to) return; from = a; to = b; cut = min(1., (double)b / a) * .96; half = (int)std::ceil(H / cut); tab.resize((size_t)(half + 1) * F + 2); for (size_t i = 0; i < tab.size(); i++) { double x = (double)i / F, w = x < half ? .42 + .5 * std::cos(3.14159265358979 * x / half) + .08 * std::cos(6.28318530717959 * x / half) : 0, z = 3.14159265358979 * x * cut; tab[i] = (float)((i ? std::sin(z) / z : 1) * cut * w); } clear(); }
  double behind() const { return (double)in.size() / 2 - pos; }  // samples that wait inside
  void run(vector<float> &io) { in.insert(in.end(), io.begin(), io.end()); io.clear(); double step = (double)from / to; size_t n = in.size() / 2; while (pos + half < n) { int c = (int)pos; double f = pos - c; float l = 0, r = 0; for (int i = c - half + 1; i <= c + half; i++) { double d = std::fabs(i - pos) * F; int k = (int)d; float g = (float)(d - k), w = tab[k] * (1 - g) + tab[k + 1] * g; l += in[i * 2] * w; r += in[i * 2 + 1] * w; } (void)f; io.push_back(l); io.push_back(r); pos += step; } int old = (int)pos - half; if (old > 0) { in.erase(in.begin(), in.begin() + (size_t)old * 2); pos -= old; } }
};
/* Windows takes the Dolby packets out of the file but cannot open them; that is done here */
struct Dolby {
  dolby::Decoder d; vector<uint8_t> in; size_t at = 0; struct Mark { size_t at; double t; }; std::deque<Mark> marks; double clock = -1; int good = 0, bad = 0, rate = 48000; Resample rs;
  void clear() { in.clear(); at = 0; marks.clear(); clock = -1; d.clear(); rs.clear(); }
  void put(const uint8_t *p, size_t n, double t) { if (at > 1 << 16) { in.erase(in.begin(), in.begin() + at); for (auto &m : marks) m.at -= min(m.at, at); at = 0; } marks.push_back({in.size(), t}); in.insert(in.end(), p, p + n); }
  /* everything that lies ready, up to a break in time; t: the time of the first sample */
  void take(vector<float> &o, double &t, double &skipTo, int want) {
    o.clear(); t = clock; while (at + 8 <= in.size()) {
      dolby::Head h; if (!dolby::head(&in[at], in.size() - at, h)) { at++; continue; } if (at + h.size > in.size()) break; if (at + h.size + 2 <= in.size() && (in[at + h.size] != 0x0B || in[at + h.size + 1] != 0x77) && !dolby::whole(&in[at], h)) { at++; continue; }
      if (!marks.empty() && marks.front().at <= at) { double m = marks.front().t; while (marks.size() > 1 && marks[1].at <= at) { marks.pop_front(); m = marks.front().t; } if (clock < 0 || std::fabs(m - clock) > .012) { if (!o.empty()) break; clock = t = m; d.clear(); rs.clear(); } marks.pop_front(); }
      const uint8_t *p = &in[at]; at += h.size; if (!h.ours()) continue; if (h.rate != rate) { if (!o.empty()) { at -= h.size; break; } rate = h.rate; } bool fine = dolby::whole(p, h); if (fine) good++; else bad++; if (fine || !good) d.frame(p, h.size); else d.lost(); if (!d.samples) continue;
      int n = d.samples, skip = 0; if (skipTo >= 0) { skip = std::clamp((int)((skipTo - clock) * rate + .5), 0, n); if (skip < n) skipTo = -1; } static thread_local float b[1536 * 2]; d.stereo(b); if (o.empty()) t = clock + (double)skip / rate; o.insert(o.end(), b + skip * 2, b + n * 2); clock += (double)n / rate;
    }
    if (rate != want && !o.empty()) { rs.set(rate, want); t -= rs.behind() / rate; rs.run(o); }
  }
};
static bool isDolby(const GUID &g) { return g.Data1 == 0x2000 || g == MFAudioFormat_Dolby_AC3 || g == MFAudioFormat_Dolby_DDPlus; }

struct Source {
  Ref<IMFSourceReader> r; DWORD stream = 0; int ch = 2, rate = 48000; SoundInfo info; double skipTo = -1; std::unique_ptr<Dolby> dol;
  bool open(const wstring &p, int voice, int want) {
    r.drop(); dol.reset(); info = {}; skipTo = -1; HRESULT hr; auto src = openSource(p, hr); if (!src) { info.trouble = hr == MF_E_UNSUPPORTED_BYTESTREAM_TYPE ? L"format" : hr == HRESULT_FROM_WIN32(ERROR_FILE_NOT_FOUND) || hr == HRESULT_FROM_WIN32(ERROR_PATH_NOT_FOUND) ? L"gone" : L"open"; return false; }
    if (FAILED(MFCreateSourceReaderFromMediaSource(src, nullptr, &r))) return false; r->SetStreamSelection((DWORD)MF_SOURCE_READER_ALL_STREAMS, FALSE); vector<DWORD> found; Ref<IMFPresentationDescriptor> pd; src->CreatePresentationDescriptor(&pd);
    for (DWORD i = 0; i < 64; i++) { Ref<IMFMediaType> t; if (hr = r->GetNativeMediaType(i, 0, &t); hr == MF_E_INVALIDSTREAMNUMBER) break; if (!t) continue; GUID m{}; t->GetMajorType(&m); if (m != MFMediaType_Audio) continue; found.push_back(i); wstring name, lang; BOOL sel; Ref<IMFStreamDescriptor> sd; if (pd && SUCCEEDED(pd->GetStreamDescriptorByIndex(i, &sel, &sd))) { wchar_t b[128]; UINT32 n; if (SUCCEEDED(sd->GetString(MF_SD_STREAM_NAME, b, 128, &n))) name = b; if (SUCCEEDED(sd->GetString(MF_SD_LANGUAGE, b, 128, &n))) lang = b; } lang = langName(lang); if (name.empty()) name = lang; else if (!lang.empty() && name != lang) name = lang + L" · " + name; if (name.empty()) name = trf(L"Takelis {0}", (int)found.size()); info.voices.push_back(name); }
    if (found.empty()) return false; info.len = lengthOf(r); auto kind = [&](DWORD i) { Ref<IMFMediaType> t; GUID s{}; r->GetNativeMediaType(i, 0, &t); if (t) t->GetGUID(MF_MT_SUBTYPE, &s); return s; };
    auto ask = [&](int rate, int chn) { Ref<IMFMediaType> t; MFCreateMediaType(&t); t->SetGUID(MF_MT_MAJOR_TYPE, MFMediaType_Audio); t->SetGUID(MF_MT_SUBTYPE, MFAudioFormat_Float); if (chn) t->SetUINT32(MF_MT_AUDIO_NUM_CHANNELS, chn); if (rate) t->SetUINT32(MF_MT_AUDIO_SAMPLES_PER_SECOND, rate); if (chn && rate) { t->SetUINT32(MF_MT_AUDIO_BITS_PER_SAMPLE, 32); t->SetUINT32(MF_MT_AUDIO_BLOCK_ALIGNMENT, chn * 4); t->SetUINT32(MF_MT_AUDIO_AVG_BYTES_PER_SECOND, chn * 4 * rate); } return r->SetCurrentMediaType(stream, nullptr, t); };
    /* nobody has chosen: the first track that can be heard */
    if (voice < 0) { voice = 0; for (int i = 0; i < (int)found.size() && found.size() > 1; i++) { stream = found[i]; if (isDolby(kind(stream)) || SUCCEEDED(ask(0, 0))) { voice = i; break; } } }
    voice = std::clamp(voice, 0, (int)found.size() - 1); stream = found[voice]; info.voice = voice; r->SetStreamSelection(stream, TRUE); GUID what = kind(stream); info.codec = codecName(what);
    if (isDolby(what)) { dol = std::make_unique<Dolby>(); rate = want; ch = 2; info.there = true; return true; }
    UINT32 c0 = 2; { Ref<IMFMediaType> t; r->GetNativeMediaType(stream, 0, &t); if (t) t->GetUINT32(MF_MT_AUDIO_NUM_CHANNELS, &c0); } if (!c0) c0 = 2; if (FAILED(ask(want, c0)) && FAILED(ask(want, 0)) && FAILED(ask(0, 0))) { info.trouble = L"codec"; return false; }
    if (getenv("ONYX_PTS")) { DWORD fl; LONGLONG ts = -1; Ref<IMFSample> s; r->ReadSample(stream, 0, nullptr, &fl, &ts, &s); note("sound begins at %.4f", ts / 1e7); seek(0); }
    if (!shape()) return false; if (rate != want) note("sound at %d, not %d", rate, want); info.there = true; return true;
  }
  bool shape() { Ref<IMFMediaType> t; if (FAILED(r->GetCurrentMediaType(stream, &t))) return false; UINT32 a = 2, b = 48000; t->GetUINT32(MF_MT_AUDIO_NUM_CHANNELS, &a); t->GetUINT32(MF_MT_AUDIO_SAMPLES_PER_SECOND, &b); ch = max(1u, a); rate = b; return true; }
  void seek(double t) { aim = max(0., t); back = 0; go(t); } double aim = -1; int back = 0;
  void go(double t) { PROPVARIANT v; PropVariantInit(&v); v.vt = VT_I8; v.hVal.QuadPart = (LONGLONG)(max(0., t) * 1e7); r->SetCurrentPosition(GUID_NULL, v); skipTo = aim; if (dol) dol->clear(); }
  /* 1: sound, 0: nothing this time, -1: the end */
  int read(vector<float> &o, double &t, int want) {
    int k = piece(o, t, want); if (k > 0 && aim >= 0) { /* transport streams land later than asked: once more from further back */ if (t > aim + .06 && aim > .06 && back < 3) { go(max(0., aim - (++back) * .9)); return 0; } aim = -1; } return k;
  }
  int piece(vector<float> &o, double &t, int want) {
    if (dol) { dol->take(o, t, skipTo, want); if (!o.empty()) return 1; DWORD fl = 0; LONGLONG ts = 0; Ref<IMFSample> s; if (FAILED(r->ReadSample(stream, 0, nullptr, &fl, &ts, &s))) return -1; if (s) { Ref<IMFMediaBuffer> b; BYTE *p; DWORD n; if (SUCCEEDED(s->ConvertToContiguousBuffer(&b)) && SUCCEEDED(b->Lock(&p, nullptr, &n))) { dol->put(p, n, ts / 1e7); b->Unlock(); } dol->take(o, t, skipTo, want); } return !o.empty() ? 1 : fl & (MF_SOURCE_READERF_ENDOFSTREAM | MF_SOURCE_READERF_ERROR) ? -1 : 0; }
    DWORD fl = 0; LONGLONG ts = 0; Ref<IMFSample> s; HRESULT hr = r->ReadSample(stream, 0, nullptr, &fl, &ts, &s); if (FAILED(hr)) return -1; if (fl & MF_SOURCE_READERF_CURRENTMEDIATYPECHANGED) shape(); if (!s) return fl & (MF_SOURCE_READERF_ENDOFSTREAM | MF_SOURCE_READERF_ERROR) ? -1 : 0;
    Ref<IMFMediaBuffer> b; BYTE *p; DWORD n; if (FAILED(s->ConvertToContiguousBuffer(&b)) || FAILED(b->Lock(&p, nullptr, &n))) return 0; int fr = n / 4 / ch; auto f = (const float *)p; t = ts / 1e7; int skip = 0; if (skipTo >= 0) { skip = std::clamp((int)((skipTo - t) * rate), 0, fr); t += (double)skip / rate; if (skip < fr) skipTo = -1; } int m = fr - skip; f += skip * ch; o.resize(m * 2);
    if (ch == 1) for (int i = 0; i < m; i++) o[i * 2] = o[i * 2 + 1] = f[i]; else if (ch == 2) memcpy(o.data(), f, m * 8); else for (int i = 0; i < m; i++) { auto a = f + i * ch; float c = a[2] * .707f, l = a[0] + c, r_ = a[1] + c; if (ch >= 6) { l += a[4] * .707f; r_ += a[5] * .707f; } if (ch >= 8) { l += a[6] * .707f; r_ += a[7] * .707f; } o[i * 2] = l * .6f; o[i * 2 + 1] = r_ * .6f; }
    b->Unlock(); if (rate != want && m > 1) { /* rarely needed: Windows does this itself */ int k = (int)((double)m * want / rate); vector<float> z(k * 2); for (int i = 0; i < k; i++) { double x = (double)i * rate / want; int a = min((int)x, m - 2); float g = (float)(x - a); for (int c = 0; c < 2; c++) z[i * 2 + c] = o[a * 2 + c] * (1 - g) + o[a * 2 + 2 + c] * g; } o.swap(z); } return o.empty() ? 0 : 1;
  }
};

/* ---- reading ahead ---- */
/* Now and then a reading by Windows never comes back. Then that thread is left to itself and another one takes over (see player). */
static int shift_ = 0, inHand = 0, twice = 0; static double busy = 0; /* since when it waits for Windows */
static void reader(int self) {
  CoInitializeEx(nullptr, COINIT_MULTITHREADED); int mine = 0; Source src; wstring of; int ofVoice = -2; int item = 0; double due = 0; Chunk later; bool waits = false; /* what comes after a long silence */ auto tries = [](auto f, auto bad) { try { return f(); } catch (...) { note("the sound was not read"); return bad; } };
  for (;;) {
    std::unique_lock<std::mutex> l(M); C.wait(l, [&] { return epoch != mine || (has && !eof && qSec < 2.5); });
    if (epoch != mine) {
      waits = false; later = Chunk(); mine = epoch; auto p = path; int v = voice_; double at = startAt; int rt = rate_; busy = seconds(); inHand = mine; l.unlock(); bool ok = false; if (p.empty()) { src.r.drop(); of.clear(); } else { bool fresh = p != of || v != ofVoice; ok = tries([&] { bool good = fresh ? src.open(p, v, rt) : src.info.there; if (good && (at > 0 || !fresh)) src.seek(at); return good; }, false); if (!ok) src.info.there = false; of = p; ofVoice = v; } l.lock(); if (self != shift_) return; busy = 0; if (epoch != mine) continue;
      item = ++itemNo; items.clear(); items.push_back({item, p, src.info}); itemHeard = item; opened = true; has = ok; eof = !ok; due = at; auto inf = p.empty() ? SoundInfo() : src.info; int ep = mine; l.unlock(); ui([ep, inf] { if (ep == deck::epoch) { deck::sound = inf; if (deck::changed) deck::changed(); } }); SetEvent(ev); continue;
    }
    int rt = rate_; Chunk c; int k = 1; if (waits) { c = std::move(later); waits = false; } else { busy = seconds(); inHand = mine; l.unlock(); k = tries([&] { return src.read(c.pcm, c.t, rt); }, -1); l.lock(); if (self != shift_) return; busy = 0; if (epoch != mine) continue; }
    if (k > 0) { c.item = item; if (filmed && c.t > due + .03 && c.t < due + 900) { /* the sound begins later than the film, or pauses */ double g = c.t - due; while (g > 0 && qSec < 2.5) { double p = min(g, .5); Chunk z; z.item = item; z.t = due; z.pcm.assign((size_t)(p * rt) * 2, 0.f); if (z.pcm.empty()) break; q.push_back(std::move(z)); qSec += p; due += p; g -= p; } if (g > .03) { later = std::move(c); waits = true; if (!started) SetEvent(ev); continue; } } due = c.t + c.pcm.size() / 2. / rt; qSec += c.pcm.size() / 2. / rt; q.push_back(std::move(c)); if (!started) SetEvent(ev); }
    else if (k < 0) { if (!nextPath.empty()) { auto p = nextPath; nextPath.clear(); busy = seconds(); inHand = mine; l.unlock(); Source n; bool ok = tries([&] { return n.open(p, -1, rt); }, false); l.lock(); if (self != shift_) return; busy = 0; if (epoch != mine) continue; if (ok) { src = std::move(n); of = p; ofVoice = -1; item = ++itemNo; items.push_back({item, p, src.info}); continue; } } eof = true; SetEvent(ev); }
  }
}

/* ---- handing it over ---- */
static double nowLocked(int *item) {
  if (item) *item = itemHeard; if (flush || !opened) return held; if (quiet || !has) { return want && quietAt > 0 ? held + (seconds() - quietAt) * speed : held; } if (segs.empty() || !clock_) return held;
  UINT64 p = 0, qpc = 0; if (FAILED(clock_->GetPosition(&p, &qpc))) return held; double f = (double)p / clockFreq * rate_; if (started) { static LARGE_INTEGER fr{}; if (!fr.QuadPart) QueryPerformanceFrequency(&fr); LARGE_INTEGER n; QueryPerformanceCounter(&n); double ago = (double)n.QuadPart / fr.QuadPart - qpc / 1e7; if (ago > 0 && ago < 1) f += ago * rate_; } f = min(f, (double)written); const Seg *s = &segs.front(); for (auto &x : segs) if (x.dev <= f) s = &x; else break; if (item) *item = s->item; return s->t + max(0., f - s->dev) / rate_ * s->rate;
}
double now(int *item) { std::lock_guard<std::mutex> g(M); return nowLocked(item); }
bool running() { std::lock_guard<std::mutex> g(M); return want && !flush && (quiet || !has ? quietAt > 0 : started); }
int underruns() { return under_; }
std::atomic<bool> deaf{false};
static void setLevel() { if (!level) return; UINT32 n = 0; level->GetChannelCount(&n); float v[8]; for (auto &x : v) x = silentTest ? 0 : clamp(vol * vol); level->SetAllVolumes(min(n, 8u), v); }
static bool device(IMMDeviceEnumerator *all) {
  { std::lock_guard<std::mutex> g(M); /* others read the clock while it plays */ client.drop(); out.drop(); clock_.drop(); level.drop(); started = false; } if (getenv("ONYX_DEAF")) return false; Ref<IAudioClient> client_; Ref<IAudioRenderClient> out_; Ref<IAudioClock> clk; Ref<IAudioStreamVolume> lev; UINT32 room_ = 0; UINT64 fq = 0; Ref<IMMDevice> d; WAVEFORMATEX *mix = nullptr; if (FAILED(all->GetDefaultAudioEndpoint(eRender, eMultimedia, &d)) || FAILED(d->Activate(__uuidof(IAudioClient), CLSCTX_ALL, nullptr, (void **)&client_)) || FAILED(client_->GetMixFormat(&mix))) return false;
  int rt = mix->nSamplesPerSec; CoTaskMemFree(mix); WAVEFORMATEX f{WAVE_FORMAT_IEEE_FLOAT, 2, (DWORD)rt, (DWORD)rt * 8, 8, 32, 0}; if (FAILED(client_->Initialize(AUDCLNT_SHAREMODE_SHARED, AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM | AUDCLNT_STREAMFLAGS_SRC_DEFAULT_QUALITY, 4000000, 0, &f, nullptr))) return false;
  client_->GetBufferSize(&room_); client_->GetService(__uuidof(IAudioRenderClient), (void **)&out_); client_->GetService(__uuidof(IAudioClock), (void **)&clk); client_->GetService(__uuidof(IAudioStreamVolume), (void **)&lev); if (!out_ || !clk || !room_ || FAILED(clk->GetFrequency(&fq)) || !fq) return false; { std::lock_guard<std::mutex> g(M); client = client_; out = out_; clock_ = clk; level = lev; room = room_; clockFreq = fq; rate_ = rt; setLevel(); } return true;
}
static Stretch st; static Band eq[10];
static size_t produce(float *o, size_t n) {  // the lock is held
  size_t done = 0; double sp = speed; auto mark = [&](double t, int item, double r) { static bool tell = getenv("ONYX_GAPS"); if (tell && !segs.empty() && segs.back().item != item) note("song %d follows at sample %llu, the last one ended at %.4f s, new begins at %.4f, underruns %d", item, (unsigned long long)(written + done), segs.back().t + (double)(written + done - segs.back().dev) / rate_ * segs.back().rate, t, under_); double p = segs.empty() ? -1e9 : segs.back().t + (double)(written + done - segs.back().dev) / rate_ * segs.back().rate; if (segs.empty() || segs.back().item != item || segs.back().rate != r || std::fabs(p - t) > .004) segs.push_back({written + done, t, r, item}); };
  auto took = [&](size_t f) { qAt += f; qSec -= (double)f / rate_; if (qAt * 2 >= q.front().pcm.size()) { q.pop_front(); qAt = 0; } }; st.rate = rate_;
  while (done < n) {
    if (std::fabs(sp - 1) < .001 && st.empty()) { st.mid.clear(); if (q.empty()) break; auto &c = q.front(); size_t f = min(n - done, c.pcm.size() / 2 - qAt); mark(c.t + (double)qAt / rate_, c.item, 1); memcpy(o + done * 2, &c.pcm[qAt * 2], f * 8); took(f); done += f; continue; }
    if (st.outAt < st.out.size()) { size_t f = min(n - done, (st.out.size() - st.outAt) / 2); memcpy(o + done * 2, &st.out[st.outAt], f * 8); st.outAt += f * 2; done += f; continue; } st.out.clear(); st.outAt = 0;
    while (st.frames() < st.need() && !q.empty()) { auto &c = q.front(); size_t f = c.pcm.size() / 2 - qAt; st.put(&c.pcm[qAt * 2], f, c.t + (double)qAt / rate_, c.item); took(f); }
    int item = itemHeard; double t = st.timeAt(0, item); if (!st.hop(sp, eof && q.empty())) break; mark(t, item, sp);
  }
  if (eqNew) { eqNew = false; eqOn = false; for (int i = 0; i < 10; i++) { eq[i].set(eqAt(i), 1.1f, db[i], (float)rate_); if (std::fabs(db[i]) > .05f) eqOn = true; } }
  if (eqOn) { float top = 0; for (float d : db) top = max(top, d); float pre = std::pow(10.f, -top * .7f / 20); for (size_t i = 0; i < done; i++) for (int c = 0; c < 2; c++) { float x = o[i * 2 + c] * pre; for (auto &b : eq) x = b.run(x, c); o[i * 2 + c] = std::fabs(x) < .85f ? x : std::copysign(.85f + .15f * std::tanh((std::fabs(x) - .85f) / .15f), x); } }
  for (size_t i = 0; i < done; i++) tap[(written + i) & (TAP - 1)] = o[i * 2] + o[i * 2 + 1]; written += done; while (segs.size() > 64) segs.pop_front(); return done;
}
static void player() {
  CoInitializeEx(nullptr, COINIT_MULTITHREADED); DWORD task = 0; AvSetMmThreadCharacteristicsW(L"Playback", &task); Ref<IMMDeviceEnumerator> all; CoCreateInstance(__uuidof(MMDeviceEnumerator), nullptr, CLSCTX_ALL, __uuidof(IMMDeviceEnumerator), (void **)&all);
  struct Ear : IMMNotificationClient { HRESULT STDMETHODCALLTYPE QueryInterface(REFIID, void **o) override { *o = this; return S_OK; } ULONG STDMETHODCALLTYPE AddRef() override { return 2; } ULONG STDMETHODCALLTYPE Release() override { return 1; } HRESULT STDMETHODCALLTYPE OnDefaultDeviceChanged(EDataFlow f, ERole r, LPCWSTR) override { if (f == eRender && r == eMultimedia) { deviceNew = true; SetEvent(ev); } return S_OK; } HRESULT STDMETHODCALLTYPE OnDeviceStateChanged(LPCWSTR, DWORD) override { return S_OK; } HRESULT STDMETHODCALLTYPE OnDeviceAdded(LPCWSTR) override { return S_OK; } HRESULT STDMETHODCALLTYPE OnDeviceRemoved(LPCWSTR) override { return S_OK; } HRESULT STDMETHODCALLTYPE OnPropertyValueChanged(LPCWSTR, const PROPERTYKEY) override { return S_OK; } } static ear;
  if (all) all->RegisterEndpointNotificationCallback(&ear); bool noDevice = !all || !device(all); deaf = noDevice; double retry = 0; int heard = 0;
  for (;;) {
    DWORD ms = INFINITE; bool lost = false;
    { std::unique_lock<std::mutex> l(M);
      if (deviceNew.exchange(false) || (noDevice && want && has && seconds() > retry)) { double t = nowLocked(nullptr); bool none = noDevice; if (quietAt > 0) quietAt = seconds(); held = t; l.unlock(); noDevice = !all || !device(all); deaf = noDevice; retry = seconds() + 1; l.lock(); if (!(none && noDevice)) { /* still none: the ordinary clock goes on */ segs.clear(); written = 0; started = false; eqNew = true; if (!flush && opened && has) { held = t; startAt = t; epoch = deck::fresh(); ui([e = epoch] { deck::epoch = max(deck::epoch, e); }); flush = true; q.clear(); qAt = 0; qSec = 0; opened = false; C.notify_all(); if (filmed) { int e = epoch; l.unlock(); video::seek(e, t, true); l.lock(); } } } }
      if (flush) { if (client) { client->Stop(); client->Reset(); } started = false; segs.clear(); written = 0; st.clear(); quiet = false; quietAt = 0; flush = false; told = false; }
      if (busy > 0 && epoch) { double d = seconds() - busy; bool other = inHand != epoch; if (other ? d > 1.2 : d > 2.5 && q.empty() && st.empty() && twice != epoch) { note("the reading of the sound hangs, another one takes over"); if (!other) { twice = epoch; if (opened) { double t = nowLocked(nullptr); held = startAt = t; if (client) { client->Stop(); client->Reset(); } started = false; segs.clear(); written = 0; opened = false; } } busy = 0; std::thread(reader, ++shift_).detach(); } }
      bool gateOpen = !filmed || video::ready(epoch);
      if (opened && gateOpen && !told) {
        if (!has || quiet || noDevice) { /* no sound: an ordinary clock */
          if (noDevice && has && !quiet) quiet = true; if (want && quietAt <= 0) quietAt = seconds(); if (want) { ms = 25; double t = held + (seconds() - quietAt) * speed; if ((video::done(epoch) && !(has && !filmed)) || (filmed && deck::length() > 1 && t > deck::length() + 1.5) || (noDevice && deck::length() > 0 && t >= deck::length())) { held = t; quietAt = 0; told = true; want = false; int e = epoch; ui([e] { if (e == deck::epoch) deck::finished(); }); } } }
        else if (client) {
          UINT32 pad = 0; if (FAILED(client->GetCurrentPadding(&pad))) lost = true;
          else if (want) {
            if (started && pad == 0 && !eof && q.empty()) under_++; UINT32 most = filmed ? min(room, (UINT32)rate_ / 5) : room, n = pad < most ? most - pad : 0; if (n > (UINT32)rate_ / 50 && !(q.empty() && st.empty())) { BYTE *p; if (SUCCEEDED(out->GetBuffer(n, &p))) { size_t k = produce((float *)p, n); out->ReleaseBuffer((UINT32)k, 0); pad += (UINT32)k; } else lost = true; C.notify_all(); }
            if (!started && (pad > (UINT32)rate_ / 12 || (eof && pad))) { client->Start(); started = true; if (filmed) video::wake(); } bool dry = eof && q.empty() && st.empty(); if (dry && !started && pad == 0) { /* past the end of the sound */ quiet = filmed && !video::done(epoch); if (quiet) quietAt = 0; else { told = true; want = false; int e = epoch; ui([e] { if (e == deck::epoch) deck::finished(); }); } SetEvent(ev); }
            if (dry && started && !segs.empty() && nowLocked(nullptr) >= segs.back().t + (written - segs.back().dev) / (double)rate_ * segs.back().rate - .004) { double t = nowLocked(nullptr); held = t; client->Stop(); started = false; if (filmed && !video::done(epoch)) { quiet = true; quietAt = seconds(); ms = 20; } else { told = true; want = false; int e = epoch; ui([e] { if (e == deck::epoch) deck::finished(); }); } } else ms = dry ? 15 : started ? (filmed ? 70 : 150) : 10;
          } else if (started) { client->Stop(); started = false; }
        }
        if (!want && quietAt > 0) { held += (seconds() - quietAt) * speed; quietAt = 0; }
      } else if (opened && !gateOpen) ms = 15;
      int it; nowLocked(&it); if (it != itemHeard && !items.empty()) { itemHeard = it; while (items.size() > 1 && items.front().id != it) items.pop_front(); if (items.front().id == it) { auto x = items.front(); ui([x] { deck::path = x.path; deck::sound = x.info; if (deck::moved) deck::moved(x.path); }); } } if (items.size() > 1 && started) ms = min(ms, (DWORD)40); heard = it; (void)heard;
    }
    if (lost) { deviceNew = true; Sleep(60); continue; } { std::lock_guard<std::mutex> l(M); if (busy > 0 || (!opened && epoch)) ms = min(ms, (DWORD)400); } WaitForSingleObject(ev, ms);
  }
}
void tell() { std::unique_lock<std::mutex> l(M, std::try_to_lock); printf("  sound: locked %d, shift %d, busy %.1f with %d, epoch %d of %d, opened %d has %d eof %d flush %d want %d started %d quiet %d queue %.1f held %.2f\n", !l.owns_lock(), shift_, busy > 0 ? seconds() - busy : 0., inHand, epoch, deck::epoch, opened, has, eof, flush, want, started, quiet, qSec, held); }
int hung() { std::lock_guard<std::mutex> g(M); return shift_; }
void start() { ev = CreateEventW(nullptr, FALSE, FALSE, nullptr); std::thread(reader, 0).detach(); std::thread(player).detach(); }
static void again(int ep, double at) { if (ep <= epoch) return; epoch = ep; startAt = held = at; flush = true; opened = false; told = false; q.clear(); qAt = 0; qSec = 0; C.notify_all(); SetEvent(ev); }
void open(int ep, const wstring &p, double at, bool play_, bool film) { std::lock_guard<std::mutex> g(M); path = p; nextPath.clear(); voice_ = -1; filmed = film; want = play_; has = false; eof = true; again(ep, at); }
void seek(int ep, double at) { std::lock_guard<std::mutex> g(M); nextPath.clear(); if (!items.empty()) { for (auto &i : items) if (i.id == itemHeard) path = i.path; } again(ep, at); }
void voice(int ep, int i, double at) { std::lock_guard<std::mutex> g(M); voice_ = i; again(ep, at); }
void play(bool on) { { std::lock_guard<std::mutex> g(M); if (want == on) return; if (!on && !flush && (quiet || !has) && quietAt > 0) { held += (seconds() - quietAt) * speed; quietAt = 0; } want = on; } SetEvent(ev); }
void kick() { SetEvent(ev); }
void rate(double r) { std::lock_guard<std::mutex> g(M); if (quietAt > 0) { held += (seconds() - quietAt) * speed; quietAt = seconds(); } speed = r; }
void volume(float v) { std::lock_guard<std::mutex> g(M); vol = v; setLevel(); }
void next(const wstring &p) { std::lock_guard<std::mutex> g(M); if (nextPath == p) return; nextPath = p; }
void hold(double t) { std::lock_guard<std::mutex> g(M); held = t; segs.clear(); }
/* what the ten together do to a tone of so many hertz, in decibels */
void curve(const float *d, const float *hz, float *out, int n) { Band b[10]; for (int i = 0; i < 10; i++) b[i].set(eqAt(i), 1.1f, d[i], 48000); for (int k = 0; k < n; k++) { float s = 0; std::complex<float> z = std::polar(1.f, -6.2831853f * hz[k] / 48000), z2 = z * z; for (int i = 0; i < 10; i++) if (std::fabs(d[i]) > .01f) s += 20 * std::log10(max(1e-5f, std::abs((b[i].b0 + b[i].b1 * z + b[i].b2 * z2) / (1.f + b[i].a1 * z + b[i].a2 * z2)))); out[k] = s; } }
void equal(const float *d) { std::lock_guard<std::mutex> g(M); memcpy(db, d, sizeof db); eqNew = true; }

/* ---- for checks: the sound of a file laid out by its time, stereo floats ---- */
int dump(const wstring &p, const wstring &to, double at, int voice, int rt) {
  Source s; bool ok = s.open(p, voice, rt); printf("%ls: %ls, track %d of %d, length %.3f, trouble '%ls'\n", PathFindFileNameW(p.c_str()), s.info.codec.c_str(), s.info.voice + 1, (int)s.info.voices.size(), s.info.len, s.info.trouble.c_str()); if (!ok) return 1; if (at > 0) s.seek(at); vector<float> all, o; double t, first = -1, gap = 0, end = -1; int k; while ((k = s.read(o, t, rt)) >= 0) if (k) { if (first < 0) first = t; if (end >= 0) gap = max(gap, std::fabs(t - end)); end = t + o.size() / 2. / rt; size_t i = (size_t)max(0., std::floor(t * rt + .5)) * 2; if (all.size() < i + o.size()) all.resize(i + o.size()); memcpy(&all[i], o.data(), o.size() * 4); }
  printf("  begins %.4f ends %.4f, largest break %.1f ms, bad frames %d\n", first, end, gap * 1000, s.dol ? s.dol->bad : 0); if (!to.empty()) { FILE *f = _wfopen(to.c_str(), L"wb"); if (!f) return 1; fwrite(all.data(), 4, all.size(), f); fclose(f); } return 0;
}

/* ---- the spectrum of what is heard right now ---- */
static void fft(std::complex<float> *a, int n) { for (int i = 1, j = 0; i < n; i++) { int b = n >> 1; for (; j & b; b >>= 1) j ^= b; j ^= b; if (i < j) std::swap(a[i], a[j]); } for (int len = 2; len <= n; len <<= 1) { std::complex<float> w = std::polar(1.f, -6.2831853f / len); for (int i = 0; i < n; i += len) { std::complex<float> k(1); for (int j = 0; j < len / 2; j++) { auto u = a[i + j], v = a[i + j + len / 2] * k; a[i + j] = u + v; a[i + j + len / 2] = u - v; k *= w; } } } }
bool spectrum(float *o, float &e, float &bass, int &beats, float &force) {
  const int N = 2048; static std::complex<float> a[N]; static float win[N], gain = .02f, slow = 0, lastLow = 0; static double when = 0; static int count = 0; static float strength = 0; if (!win[N / 2]) for (int i = 0; i < N; i++) win[i] = .5f - .5f * std::cos(6.2831853f * i / N); int rt;
  { std::lock_guard<std::mutex> g(M); rt = rate_; if (!started || !clock_) { memset(o, 0, 64); e = bass = 0; beats = count; return false; } UINT64 p = 0; clock_->GetPosition(&p, nullptr); uint64_t f = (uint64_t)((double)p / clockFreq * rate_); if (f < (uint64_t)N || f + 64 < written - min<uint64_t>(written, TAP - N)) f = min<uint64_t>(written, max<uint64_t>(f, N)); if (f < (uint64_t)N) f = N; for (int i = 0; i < N; i++) a[i] = tap[(f - N + i) & (TAP - 1)] * win[i]; }
  fft(a, N); float top = 0; e = 0; for (int b = 0; b < 16; b++) { float lo = 45 * std::pow(9000 / 45.f, b / 16.f), hi = 45 * std::pow(9000 / 45.f, (b + 1) / 16.f); int i0 = max(1, (int)(lo * N / rt)), i1 = max(i0 + 1, (int)(hi * N / rt)); float m = 0; for (int i = i0; i < i1 && i < N / 2; i++) m = max(m, std::abs(a[i])); o[b] = m / N * (1 + b * .28f); top = max(top, o[b]); }
  gain = max(.0025f, top > gain ? mix(gain, top, .3f) : mix(gain, top, .006f)); for (int b = 0; b < 16; b++) { o[b] = std::pow(clamp(o[b] / gain), 1.35f); e += o[b] / 16; } float low = (o[0] + o[1] + o[2] + o[3]) / 4, rise = low - lastLow; double t = seconds(); if (rise > .10f && low > slow * 1.22f + .06f && t - when > .20) { when = t; count++; strength = clamp(.35f + rise * 1.4f, .4f, 1); } slow = mix(slow, low, .06f); lastLow = mix(lastLow, low, .55f); bass = low; beats = count; force = strength; return true;
}
}
