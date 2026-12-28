// The newer half of Windows, called by hand: slot 6 is the first method after IInspectable.
#pragma once
#include <roapi.h>
#include <winstring.h>
#include <inspectable.h>
#include <asyncinfo.h>
#include "ox.h"
template <class... A> inline HRESULT call(IUnknown *o, int slot, A... a) { if (!o) return E_POINTER; return reinterpret_cast<HRESULT(STDMETHODCALLTYPE *)(void *, A...)>((*(void ***)o)[slot])(o, a...); }  // slot 6 is the first after IInspectable
/* The result of an asynchronous call, waited for here: this thread has nothing else to do. */
inline bool wait(IUnknown *op, void **out, int ms = 3000) {
  if (!op) return false; Ref<IUnknown> o(op); auto info = o.as<IAsyncInfo>(); if (!info) return false; AsyncStatus st = AsyncStatus::Started; for (int i = 0; i < ms / 4; i++) { info->get_Status(&st); if (st != AsyncStatus::Started) break; Sleep(4); }
  if (st != AsyncStatus::Completed) { info->Cancel(); return false; } return SUCCEEDED(call(op, 8, out));
}
inline wstring words(HSTRING h) { UINT32 n = 0; auto p = WindowsGetStringRawBuffer(h, &n); wstring s(p ? p : L"", n); WindowsDeleteString(h); return s; }
inline wstring ask(IUnknown *o, int slot) { HSTRING h = nullptr; return FAILED(call(o, slot, &h)) ? L"" : words(h); }

inline HRESULT factory(const wchar_t *n, REFIID i, void **o) { HSTRING c; WindowsCreateString(n, (UINT32)wcslen(n), &c); auto h = RoGetActivationFactory(c, i, o); WindowsDeleteString(c); return h; }
/* Something Windows can call back, for any kind of event. */
struct Heard : IAgileObject { std::atomic<ULONG> n{1}; GUID g; std::function<void(IUnknown *)> f; Heard(const GUID &i, std::function<void(IUnknown *)> k) : g(i), f(k) {} virtual ~Heard() {}
  HRESULT STDMETHODCALLTYPE QueryInterface(REFIID i, void **o) override { if (i == __uuidof(IUnknown) || i == g) *o = (IUnknown *)&table; else if (i == __uuidof(IAgileObject)) *o = static_cast<IAgileObject *>(this); else { *o = nullptr; return E_NOINTERFACE; } AddRef(); return S_OK; }
  ULONG STDMETHODCALLTYPE AddRef() override { return ++n; } ULONG STDMETHODCALLTYPE Release() override { auto k = --n; if (!k) delete this; return k; }
  /* the delegate itself: IUnknown followed by Invoke */
  struct Face { void **v; Heard *me; } table{slots(), this};
  static void **slots() { static void *v[4] = {(void *)+[](Face *f, REFIID i, void **o) -> HRESULT { return f->me->QueryInterface(i, o); }, (void *)+[](Face *f) -> ULONG { return f->me->AddRef(); }, (void *)+[](Face *f) -> ULONG { return f->me->Release(); }, (void *)+[](Face *f, void *, void *a) -> HRESULT { f->me->f((IUnknown *)a); return S_OK; }}; return v; }
};
