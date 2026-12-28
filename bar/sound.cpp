#include "parts.h"
#include <mmdeviceapi.h>
#include <endpointvolume.h>
#include <audiopolicy.h>
#include <audioclient.h>
#include <functiondiscoverykeys_devpkey.h>
#include <complex>
/* Volume, the mixer, and the spectrum of what is heard right now. */
MIDL_INTERFACE("f8679f50-850a-41cf-9c72-430f290290c8") IPolicyConfig : public IUnknown { virtual HRESULT STDMETHODCALLTYPE a() = 0, b() = 0, c() = 0, d() = 0, e() = 0, f() = 0, g() = 0, h() = 0, i() = 0, j() = 0, SetDefaultEndpoint(PCWSTR id, ERole role) = 0, k() = 0; };
__CRT_UUID_DECL(IPolicyConfig, 0xf8679f50, 0x850a, 0x41cf, 0x9c, 0x72, 0x43, 0x0f, 0x29, 0x02, 0x90, 0xc8)
MIDL_INTERFACE("c02216f6-8c67-4b5b-9d00-d008e73e0064") Meter : public IUnknown { virtual HRESULT STDMETHODCALLTYPE GetPeakValue(float *v) = 0; };
__CRT_UUID_DECL(Meter, 0xc02216f6, 0x8c67, 0x4b5b, 0x9d, 0x00, 0xd0, 0x08, 0xe7, 0x3e, 0x00, 0x64)
static const GUID clsPolicy = {0x870af99c, 0x171d, 0x4f9e, {0xaf, 0x0d, 0xe6, 0x3d, 0xf4, 0x0c, 0x2b, 0xc9}};

namespace sound {
float volume = 0; bool mute = false; std::function<void()> changed; static Ref<IMMDeviceEnumerator> all; static Ref<IAudioEndpointVolume> level; static std::atomic<int> device{0};
struct Heard : IAudioEndpointVolumeCallback, IMMNotificationClient {
  HRESULT STDMETHODCALLTYPE QueryInterface(REFIID i, void **o) override { if (i == __uuidof(IAudioEndpointVolumeCallback) || i == __uuidof(IUnknown)) *o = static_cast<IAudioEndpointVolumeCallback *>(this); else if (i == __uuidof(IMMNotificationClient)) *o = static_cast<IMMNotificationClient *>(this); else { *o = nullptr; return E_NOINTERFACE; } return S_OK; } ULONG STDMETHODCALLTYPE AddRef() override { return 2; } ULONG STDMETHODCALLTYPE Release() override { return 1; }
  HRESULT STDMETHODCALLTYPE OnNotify(PAUDIO_VOLUME_NOTIFICATION_DATA d) override { float v = d->fMasterVolume; bool m = d->bMuted; ui([=] { volume = v; mute = m; if (changed) changed(); }); return S_OK; }
  HRESULT STDMETHODCALLTYPE OnDefaultDeviceChanged(EDataFlow f, ERole r, LPCWSTR) override; HRESULT STDMETHODCALLTYPE OnDeviceStateChanged(LPCWSTR, DWORD) override { return S_OK; } HRESULT STDMETHODCALLTYPE OnDeviceAdded(LPCWSTR) override { return S_OK; } HRESULT STDMETHODCALLTYPE OnDeviceRemoved(LPCWSTR) override { return S_OK; } HRESULT STDMETHODCALLTYPE OnPropertyValueChanged(LPCWSTR, const PROPERTYKEY) override { return S_OK; }
} static heard;
static void take() { if (level) level->UnregisterControlChangeNotify(&heard); level.drop(); Ref<IMMDevice> d; if (SUCCEEDED(all->GetDefaultAudioEndpoint(eRender, eMultimedia, &d))) d->Activate(__uuidof(IAudioEndpointVolume), CLSCTX_ALL, nullptr, (void **)&level); if (level) { BOOL m = FALSE; level->GetMasterVolumeLevelScalar(&volume); level->GetMute(&m); mute = m; level->RegisterControlChangeNotify(&heard); } }
HRESULT STDMETHODCALLTYPE Heard::OnDefaultDeviceChanged(EDataFlow f, ERole r, LPCWSTR) { if (f == eRender && r == eMultimedia) { device++; ui([] { take(); if (changed) changed(); }); } return S_OK; }
void start() { if (FAILED(CoCreateInstance(__uuidof(MMDeviceEnumerator), nullptr, CLSCTX_ALL, __uuidof(IMMDeviceEnumerator), (void **)&all))) { note("no sound"); return; } all->RegisterEndpointNotificationCallback(&heard); take(); }
void set(float v) { v = clamp(v); volume = v; if (level) { level->SetMasterVolumeLevelScalar(v, nullptr); if (mute && v > 0) level->SetMute(FALSE, nullptr); } }
void setMute(bool m) { mute = m; if (level) level->SetMute(m, nullptr); }

/* ---- the mixer ---- */
static void each(std::function<void(IAudioSessionControl2 *, DWORD)> f) { if (!all) return; Ref<IMMDevice> d; Ref<IAudioSessionManager2> m; Ref<IAudioSessionEnumerator> e; if (FAILED(all->GetDefaultAudioEndpoint(eRender, eMultimedia, &d)) || FAILED(d->Activate(__uuidof(IAudioSessionManager2), CLSCTX_ALL, nullptr, (void **)&m)) || FAILED(m->GetSessionEnumerator(&e))) return; int n = 0; e->GetCount(&n); for (int i = 0; i < n; i++) { Ref<IAudioSessionControl> c; if (FAILED(e->GetSession(i, &c))) continue; auto c2 = c.as<IAudioSessionControl2>(); DWORD pid = 0; if (!c2) continue; c2->GetProcessId(&pid); f(c2, pid); } }
vector<Voice> voices() { vector<Voice> v; each([&](IAudioSessionControl2 *c, DWORD pid) { AudioSessionState st; c->GetState(&st); if (!pid || c->IsSystemSoundsSession() == S_OK || st == AudioSessionStateExpired) return; Ref<IAudioSessionControl2> r(c); auto sv = r.as<ISimpleAudioVolume>(); auto mt = r.as<Meter>(); if (!sv) return; Voice q{}; q.pid = pid; q.path = apps::processPath(pid); if (q.path.empty()) return; BOOL m = FALSE; sv->GetMasterVolume(&q.volume); sv->GetMute(&m); q.mute = m; if (mt) mt->GetPeakValue(&q.peak); for (auto &o : v) if (o.path == q.path) { o.peak = max(o.peak, q.peak); if (st == AudioSessionStateActive) { o.volume = q.volume; o.mute = q.mute; o.pid = pid; } return; } q.name = apps::niceName(q.path); v.push_back(q); }); return v; }
static void same(DWORD pid, std::function<void(ISimpleAudioVolume *)> f) { auto path = apps::processPath(pid); each([&](IAudioSessionControl2 *c, DWORD p) { if (p != pid && apps::processPath(p) != path) return; Ref<IAudioSessionControl2> r(c); auto sv = r.as<ISimpleAudioVolume>(); if (sv) f(sv); }); }
void setVoice(DWORD pid, float v) { same(pid, [=](ISimpleAudioVolume *s) { s->SetMasterVolume(clamp(v), nullptr); }); }
void muteVoice(DWORD pid, bool m) { same(pid, [=](ISimpleAudioVolume *s) { s->SetMute(m, nullptr); }); }
bool audible(DWORD pid) { bool yes = false; each([&](IAudioSessionControl2 *c, DWORD p) { if (p != pid) return; AudioSessionState st; c->GetState(&st); if (st == AudioSessionStateActive) yes = true; }); return yes; }
vector<Speaker> outs() { vector<Speaker> v; Ref<IMMDeviceCollection> c; Ref<IMMDevice> d; if (!all || FAILED(all->EnumAudioEndpoints(eRender, DEVICE_STATE_ACTIVE, &c))) return v; LPWSTR def = nullptr; if (SUCCEEDED(all->GetDefaultAudioEndpoint(eRender, eMultimedia, &d))) d->GetId(&def); UINT n = 0; c->GetCount(&n); for (UINT i = 0; i < n; i++) { Ref<IMMDevice> q; c->Item(i, &q); LPWSTR id = nullptr; q->GetId(&id); Ref<IPropertyStore> ps; PROPVARIANT pv; PropVariantInit(&pv); q->OpenPropertyStore(STGM_READ, &ps); if (ps) ps->GetValue(PKEY_Device_DeviceDesc, &pv); v.push_back({id ? id : L"", pv.vt == VT_LPWSTR ? pv.pwszVal : L"?", def && id && !wcscmp(def, id)}); PropVariantClear(&pv); CoTaskMemFree(id); } CoTaskMemFree(def); return v; }
void choose(const wstring &id) { Ref<IPolicyConfig> p; if (SUCCEEDED(CoCreateInstance(clsPolicy, nullptr, CLSCTX_ALL, __uuidof(IPolicyConfig), (void **)&p))) for (int r = 0; r < 3; r++) p->SetDefaultEndpoint(id.c_str(), (ERole)r); }

/* ---- what hears us ---- */
vector<Speaker> ins() { vector<Speaker> v; Ref<IMMDeviceCollection> c; Ref<IMMDevice> d; if (!all || FAILED(all->EnumAudioEndpoints(eCapture, DEVICE_STATE_ACTIVE, &c))) return v; LPWSTR def = nullptr; if (SUCCEEDED(all->GetDefaultAudioEndpoint(eCapture, eCommunications, &d))) d->GetId(&def); UINT n = 0; c->GetCount(&n); for (UINT i = 0; i < n; i++) { Ref<IMMDevice> q; c->Item(i, &q); LPWSTR id = nullptr; q->GetId(&id); Ref<IPropertyStore> ps; PROPVARIANT pv; PropVariantInit(&pv); q->OpenPropertyStore(STGM_READ, &ps); if (ps) ps->GetValue(PKEY_Device_FriendlyName, &pv); v.push_back({id ? id : L"", pv.vt == VT_LPWSTR ? pv.pwszVal : L"", def && id && !wcscmp(def, id)}); PropVariantClear(&pv); CoTaskMemFree(id); } CoTaskMemFree(def); return v; }
static Ref<IAudioEndpointVolume> ear_() { Ref<IMMDevice> d; Ref<IAudioEndpointVolume> l; if (all && SUCCEEDED(all->GetDefaultAudioEndpoint(eCapture, eCommunications, &d))) d->Activate(__uuidof(IAudioEndpointVolume), CLSCTX_ALL, nullptr, (void **)&l); return l; }
float hears(bool *m) { auto l = ear_(); if (!l) return -1; float v = 0; BOOL b = FALSE; l->GetMasterVolumeLevelScalar(&v); l->GetMute(&b); if (m) *m = b; return v; } void hears(float v, bool m) { if (auto l = ear_()) { l->SetMasterVolumeLevelScalar(clamp(v), nullptr); l->SetMute(m, nullptr); } }

/* ---- the spectrum ---- */
static std::atomic<bool> on{false}; static HANDLE go; static std::mutex lock; static float heardBands[16], heardEnergy, heardBass, heardForce; static int heardBeats;
static void fft(std::complex<float> *a, int n) { for (int i = 1, j = 0; i < n; i++) { int b = n >> 1; for (; j & b; b >>= 1) j ^= b; j ^= b; if (i < j) std::swap(a[i], a[j]); } for (int len = 2; len <= n; len <<= 1) { std::complex<float> w = std::polar(1.f, -6.2831853f / len); for (int i = 0; i < n; i += len) { std::complex<float> k(1); for (int j = 0; j < len / 2; j++) { auto u = a[i + j], v = a[i + j + len / 2] * k; a[i + j] = u + v; a[i + j + len / 2] = u - v; k *= w; } } } }
static void ear() {
  CoInitializeEx(nullptr, COINIT_MULTITHREADED); const int N = 2048; vector<float> ringBuf(N); int head = 0; float window[N]; for (int i = 0; i < N; i++) window[i] = .5f - .5f * std::cos(6.2831853f * i / N); float gain = .02f;
  for (;;) {
    WaitForSingleObject(go, INFINITE); int dev = device; Ref<IMMDevice> d; Ref<IAudioClient> c; Ref<IAudioCaptureClient> cap; WAVEFORMATEX *wf = nullptr;
    if (!on || !all || FAILED(all->GetDefaultAudioEndpoint(eRender, eMultimedia, &d)) || FAILED(d->Activate(__uuidof(IAudioClient), CLSCTX_ALL, nullptr, (void **)&c)) || FAILED(c->GetMixFormat(&wf)) || FAILED(c->Initialize(AUDCLNT_SHAREMODE_SHARED, AUDCLNT_STREAMFLAGS_LOOPBACK, 2000000, 0, wf, nullptr)) || FAILED(c->GetService(__uuidof(IAudioCaptureClient), (void **)&cap))) { if (wf) CoTaskMemFree(wf); Sleep(500); continue; }
    int ch = wf->nChannels, rate = wf->nSamplesPerSec; bool flt = wf->wBitsPerSample == 32; CoTaskMemFree(wf); if (!flt) { Sleep(2000); continue; } c->Start(); std::fill(ringBuf.begin(), ringBuf.end(), 0.f);
    while (on && dev == device) {
      Sleep(16); UINT32 n = 0; bool got = false, bad = false; while (true) { if (FAILED(cap->GetNextPacketSize(&n))) { bad = true; break; } if (!n) break; BYTE *p; DWORD fl; if (FAILED(cap->GetBuffer(&p, &n, &fl, nullptr, nullptr))) { bad = true; break; } auto f = (float *)p; for (UINT32 i = 0; i < n; i++) { float s = 0; if (!(fl & AUDCLNT_BUFFERFLAGS_SILENT)) for (int k = 0; k < min(ch, 2); k++) s += f[i * ch + k]; ringBuf[head] = s; head = (head + 1) & (N - 1); } got = true; cap->ReleaseBuffer(n); } if (bad) break;
      float out[16] = {}, e = 0; if (got) { static std::complex<float> a[N]; for (int i = 0; i < N; i++) a[i] = ringBuf[(head + i) & (N - 1)] * window[i]; fft(a, N); float top = 0; for (int b = 0; b < 16; b++) { float lo = 45 * std::pow(9000 / 45.f, b / 16.f), hi = 45 * std::pow(9000 / 45.f, (b + 1) / 16.f); int i0 = max(1, (int)(lo * N / rate)), i1 = max(i0 + 1, (int)(hi * N / rate)); float m = 0; for (int i = i0; i < i1 && i < N / 2; i++) m = max(m, std::abs(a[i])); out[b] = m / N * (1 + b * .28f); top = max(top, out[b]); }
        /* quiet and loud songs move the light alike */ gain = top > gain ? mix(gain, top, .3f) : mix(gain, top, .004f); gain = max(gain, .0025f); for (int b = 0; b < 16; b++) { out[b] = std::pow(clamp(out[b] / gain), 1.35f); e += out[b] / 16; } }
      /* a beat: the low notes rise well above what they were a moment ago */
      static float slow = 0, last = 0; static double when = 0; float low = (out[0] + out[1] + out[2] + out[3]) / 4, rise = low - last; double t = seconds(); bool hit = rise > .10f && low > slow * 1.22f + .06f && t - when > .20; if (hit) when = t; slow = mix(slow, low, .045f); last = mix(last, low, .55f);
      { std::lock_guard<std::mutex> g(lock); memcpy(heardBands, out, sizeof out); heardEnergy = e; heardBass = low; if (hit) { heardBeats++; heardForce = clamp(.35f + rise * 1.4f, .4f, 1); } }
    }
    c->Stop(); { std::lock_guard<std::mutex> g(lock); memset(heardBands, 0, sizeof heardBands); heardEnergy = heardBass = 0; } if (on) Sleep(200);
  }
}
void listen(bool v) { static bool begun = false; if (on == v) return; on = v; if (!begun) { begun = true; go = CreateEventW(nullptr, TRUE, FALSE, nullptr); std::thread(ear).detach(); } if (v) SetEvent(go); else ResetEvent(go); }
bool bands(float *o, float &e, float &b, int &n, float &f) { static const bool made = testing() && _wgetenv(L"ONYX_SONG"); if (made) { float z = (float)seconds(); static float was = 0; static int beat = 0; for (int k = 0; k < 16; k++) o[k] = k < 5 ? .35f + .6f * std::pow(.5f + .5f * std::sin(z * 9.f), 3.f) : .3f + .3f * std::sin(z * (2.1f + k * .37f) + k); e = b = o[0]; if (z - was > .7f) { was = z; beat++; } n = beat; f = .8f; return on; } std::lock_guard<std::mutex> g(lock); memcpy(o, heardBands, sizeof heardBands); e = heardEnergy; b = heardBass; n = heardBeats; f = heardForce; return on; }
}
