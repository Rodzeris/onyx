#include "wall.h"
#include <mmdeviceapi.h>
#include <audioclient.h>
#include <mmreg.h>
#include <ksmedia.h>
/* only named in our headers, so described here */
MIDL_INTERFACE("C02216F6-8C67-4B5B-9D00-D008E73E0064") IMeter : public IUnknown { virtual HRESULT STDMETHODCALLTYPE GetPeakValue(float *) = 0; };
__CRT_UUID_DECL(IMeter, 0xC02216F6, 0x8C67, 0x4B5B, 0x9D, 0x00, 0xD0, 0x08, 0xE7, 0x3E, 0x00, 0x64)
/* How the music beats, from the needle of Windows' own mixer: no recording, almost no work. */
std::atomic<float> level{0}; static std::mutex m; static std::condition_variable c; static bool want = false, there = false;
void listen(bool on) {
  std::lock_guard<std::mutex> g(m); want = on; c.notify_all(); if (!on || there) return; there = true; std::thread([] { CoInitializeEx(nullptr, COINIT_MULTITHREADED); Ref<IMMDeviceEnumerator> e; CoCreateInstance(__uuidof(MMDeviceEnumerator), nullptr, CLSCTX_ALL, __uuidof(IMMDeviceEnumerator), (void **)&e); Ref<IMeter> q; double asked = -9; float slow = 0, top = .2f, out = 0; std::unique_lock<std::mutex> l(m); while (want) { l.unlock(); if (e && seconds() - asked > 5) { asked = seconds(); Ref<IMMDevice> d; q.drop(); if (SUCCEEDED(e->GetDefaultAudioEndpoint(eRender, eMultimedia, &d))) d->Activate(__uuidof(IMeter), CLSCTX_ALL, nullptr, (void **)&q); }
      float p = 0; if (q) q->GetPeakValue(&p); slow += (p - slow) * .045f; top = max(max(top * .996f, p), .06f); float v = p < .002f ? 0 : clamp(.30f * p / top + 2.1f * max(0.f, p - slow) / top); out += (v - out) * (v > out ? .75f : .16f); level = out; l.lock(); c.wait_for(l, std::chrono::milliseconds(p < .002f ? 250 : 33)); } there = false; level = 0; l.unlock(); CoUninitialize(); }).detach();
}

/* ---- what sounds, low to high: heard from what goes to the loudspeakers, kept nowhere, only while a picture asks for it ---- */
static std::mutex hm; static float bands_[48]; static std::atomic<double> askedAt{-99}; static std::atomic<bool> ears{false};
static void turnOver_(vector<float> &re, vector<float> &im) { const int N = (int)re.size(); for (int i = 1, j = 0; i < N; i++) { int b = N >> 1; for (; j & b; b >>= 1) j ^= b; j ^= b; if (i < j) std::swap(re[i], re[j]), std::swap(im[i], im[j]); } for (int n = 2; n <= N; n <<= 1) { double a = -6.283185307179586 / n; float cr = (float)std::cos(a), ci = (float)std::sin(a); for (int i = 0; i < N; i += n) { float wr = 1, wi = 0; for (int k = 0; k < n / 2; k++) { int p = i + k, q = p + n / 2; float tr = re[q] * wr - im[q] * wi, ti = re[q] * wi + im[q] * wr; re[q] = re[p] - tr; im[q] = im[p] - ti; re[p] += tr; im[p] += ti; float x = wr * cr - wi * ci; wi = wr * ci + wi * cr; wr = x; } } } }
static void ear() {
  CoInitializeEx(nullptr, COINIT_MULTITHREADED); { Ref<IMMDeviceEnumerator> all; CoCreateInstance(__uuidof(MMDeviceEnumerator), nullptr, CLSCTX_ALL, __uuidof(IMMDeviceEnumerator), (void **)&all); const int N = 2048; vector<float> past(N, 0.f), re(N), im(N); float top = .05f, out[48] = {}; auto wanted = [] { return seconds() - askedAt < 3; };
    while (wanted()) {
      Ref<IMMDevice> d; Ref<IAudioClient> c; Ref<IAudioCaptureClient> cap; WAVEFORMATEX *wf = nullptr; if (!all || FAILED(all->GetDefaultAudioEndpoint(eRender, eMultimedia, &d)) || FAILED(d->Activate(__uuidof(IAudioClient), CLSCTX_ALL, nullptr, (void **)&c)) || FAILED(c->GetMixFormat(&wf)) || FAILED(c->Initialize(AUDCLNT_SHAREMODE_SHARED, AUDCLNT_STREAMFLAGS_LOOPBACK, 2000000, 0, wf, nullptr)) || FAILED(c->GetService(__uuidof(IAudioCaptureClient), (void **)&cap)) || FAILED(c->Start())) { if (wf) CoTaskMemFree(wf); { std::lock_guard<std::mutex> g(hm); memset(bands_, 0, sizeof bands_); } for (int i = 0; i < 20 && wanted(); i++) Sleep(100); continue; }
      int ch = wf->nChannels, rate = (int)wf->nSamplesPerSec, bytes = wf->nBlockAlign; bool real = wf->wFormatTag == WAVE_FORMAT_IEEE_FLOAT || (wf->wFormatTag == WAVE_FORMAT_EXTENSIBLE && ((WAVEFORMATEXTENSIBLE *)wf)->SubFormat.Data1 == WAVE_FORMAT_IEEE_FLOAT), sixteen = !real && wf->wBitsPerSample == 16; CoTaskMemFree(wf); double lookAt = seconds() + 4, heardAt = seconds(); wstring mine; { LPWSTR id = nullptr; if (SUCCEEDED(d->GetId(&id)) && id) mine = id; CoTaskMemFree(id); }
      while (wanted()) {
        UINT32 n = 0; HRESULT hr = S_OK; bool any = false; while (SUCCEEDED(hr = cap->GetNextPacketSize(&n)) && n) { BYTE *p = nullptr; DWORD f = 0; UINT32 k = 0; if (FAILED(hr = cap->GetBuffer(&p, &k, &f, nullptr, nullptr))) break; if (k && p && !(f & AUDCLNT_BUFFERFLAGS_SILENT) && (real || sixteen)) { int m = min((int)k, N), from = (int)k - m; memmove(past.data(), past.data() + m, (N - m) * sizeof(float)); for (int i = 0; i < m; i++) { float s = 0; const BYTE *q = p + (size_t)(from + i) * bytes; for (int j = 0; j < min(ch, 2); j++) s += real ? ((const float *)q)[j] : ((const int16_t *)q)[j] / 32768.f; past[N - m + i] = s / min(ch, 2); } any = true; } cap->ReleaseBuffer(k); }
        if (FAILED(hr)) break; if (any) heardAt = seconds(); bool quiet = seconds() - heardAt > .12; float now_[48] = {}; if (!quiet) { for (int i = 0; i < N; i++) { float w = .5f - .5f * (float)std::cos(6.283185307179586 * i / (N - 1)); re[i] = past[i] * w; im[i] = 0; } turnOver_(re, im); float peak = 0; for (int b = 0; b < 48; b++) { double f0 = 38 * std::pow(13500. / 38, b / 48.), f1 = 38 * std::pow(13500. / 38, (b + 1) / 48.); double i0 = f0 * N / rate, i1 = max(i0 + 1, f1 * N / rate); double s = 0; for (int i = (int)i0; i < min(N / 2, (int)std::ceil(i1)); i++) { double part_ = min(i1, i + 1.) - max(i0, (double)i); if (part_ > 0) s += part_ * (re[i] * re[i] + im[i] * im[i]); } /* high tones carry less but are heard as well */ now_[b] = (float)(std::sqrt(s) / N * 4 * std::pow(1.055, b)); peak = max(peak, now_[b]); } top = max(max(top * .9985f, peak), .010f); for (float &v : now_) { v = clamp(std::pow(v / top, .62f) * 1.08f - .06f); } }
        for (int b = 0; b < 48; b++) out[b] += (now_[b] - out[b]) * (now_[b] > out[b] ? .65f : .22f); { std::lock_guard<std::mutex> g(hm); memcpy(bands_, out, sizeof out); }
        if (seconds() > lookAt) { /* other loudspeakers were chosen */ lookAt = seconds() + 4; Ref<IMMDevice> e; LPWSTR id = nullptr; if (SUCCEEDED(all->GetDefaultAudioEndpoint(eRender, eMultimedia, &e)) && SUCCEEDED(e->GetId(&id)) && id) { bool other = mine != id; CoTaskMemFree(id); if (other) break; } } Sleep(seconds() - heardAt > 2 ? 110 : 26);
      }
      c->Stop();
    } }
  { std::lock_guard<std::mutex> g(hm); memset(bands_, 0, sizeof bands_); } CoUninitialize(); ears = false;
}
void hear(float out[48]) { askedAt = seconds(); { std::lock_guard<std::mutex> g(hm); memcpy(out, bands_, sizeof bands_); } if (!shotMode() && !ears.exchange(true)) std::thread(ear).detach(); }
