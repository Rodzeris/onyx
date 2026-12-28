// A film among the photos: its first picture, what is known of it, and the playing.
#pragma once
#include "photo.h"
#include <mfapi.h>
#include <mfidl.h>
#include <mfreadwrite.h>
#include <mfmediaengine.h>
struct Photo; struct FilmFacts { double len = 0, fps = 0; wstring codec; int hdr = 0; /* 1 HLG, 2 PQ */ };
bool isFilm(const wstring &path); const vector<wstring> &filmKinds(); double filmLength(const wstring &path);
bool decoderFor(const GUID &kind); bool filmBright(const wstring &path); bool filmPoster(const wstring &path, Head &h, Raster &r, FilmFacts &f); wstring clockText(double t);

/// Windows takes the file apart, decodes on the card and keeps sound and picture together; every picture is put into a texture of ours.
struct Movie {
  std::shared_ptr<Photo> p; Ref<IMFMediaEngineEx> e; uint32_t gen = 0, no = 0; bool on = false, begun = false, ended = false, broken = false, loop = false, silent = false, muted = false, soundless = false; float volume = .8f; double len = 0, from = 0, pollUntil = 0, wantAt = -1, openedAt = 0, firstAt = 0, asked = -1; LONGLONG seen[9] = {}; int seenN = 0; Tex tex;
  void open(std::shared_ptr<Photo> q, bool go, bool again, double at = 0); void close(bool wait = false); void play(bool go); void again(bool l) { loop = l; if (e) e->SetLoop(l); } void seek(double t, bool rough); void step(int by); double at() const; void sound(float v, bool m);
  bool live() const { return e && (on || pollUntil > seconds()); } bool tick(); void draw(int w, int h); bool still(Raster &r); void event(DWORD what);
 private: Ref<ID3D11Texture2D> x, deep; Ref<ID3D11ShaderResourceView> deepV; Ref<ID3D11RenderTargetView> xT;
};
