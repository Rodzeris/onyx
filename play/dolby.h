// Dolby Digital (AC-3) and Dolby Digital Plus (E-AC-3), written from the published standard ATSC A/52. No Windows and no other library needed.
#pragma once
#include <complex>
#include <cstdint>
#include <vector>
namespace dolby {
/* Names of the fields that a maker of test streams wants to choose itself; for the player they mean nothing. */
enum Field { Any, Sync, Fscod, FrmSizeCod, Bsid, Acmod, LfeOn, Dialnorm, Flag0, StrmTyp, SubId, FrmSiz, NumBlkCod, Zero, BlkSw, DithFlag, DynRng, CplStrE, CplInU, ChInCpl, CplBegF, CplEndF, CplCoE, ExpStr, CplExpStr, LfeExpStr, ChBwCod, ExpGroup, ExpFirst, CplAbsExp, BaiE, SnrE, CSnr, FSnr, LeakE, DeltBae, DeltSeg, DeltOff, DeltLen, SkipLen, Man3, Man5, Man7, Man11, Man15, Gain3, SpxInU, SpxBeg, SpxEnd, SpxStart, SpxCoE, SpxBlend, EcplInU, ExpStrE, AhtE, SnrStr, Transient, BlkStart, MixDef, ExtraE, PhaseU, SpxStrE, BandE };
struct Bits {
  const uint8_t *p = nullptr; size_t at = 0, end = 0; bool over = false;
#ifdef DOLBY_MAKE
  uint32_t (*pick)(int n, int field) = nullptr; std::vector<uint8_t> made; void put(uint32_t v, int n);
#endif
  uint32_t get(int n, int field = Any); int sget(int n) { if (!n) return 0; int v = (int)get(n); return v << (32 - n) >> (32 - n); } void skip(size_t n) { while (n > 24) { get(24); n -= 24; } if (n) get((int)n); } bool on(int field = Any) { return get(1, field); }
};
struct Head { int size = 0, rate = 0, blocks = 6, mode = 2, lfe = 0, type = 0, sub = 0, bsid = 8; bool plus = false; int channels() const { static const int n[8] = {2, 1, 2, 3, 3, 4, 4, 5}; return n[mode]; } bool ours() const { return type != 1 && type != 3 && sub == 0; } };
bool head(const uint8_t *p, size_t n, Head &h);  // is this the beginning of a frame?
bool whole(const uint8_t *p, const Head &h);     // its checksum is right

class Decoder {
 public:
  Head h; int samples = 0; float pcm[6][1536];  // left, centre, right ... in the order of the stream, the bass channel last
  bool frame(const uint8_t *p, size_t n);        // false: damaged, what could be saved is in pcm
  void stereo(float *out) const;                 // samples pairs, mixed as the stream asks
  void clear(); void lost(); /* a frame that cannot be trusted: the sound fades out */ int level() const { return dialnorm; } bool compress = true;
#ifdef DOLBY_MAKE
 public: bool ok_ = false, ev_ = false;
#else
 private:
#endif
  Bits b; int fscod = 0, half = 0, dialnorm = 31; float clev = .707f, slev = .707f; std::vector<uint8_t> turned; uint32_t seed = 1;
  /* channel 0 is the coupling channel, 1..5 the ordinary ones, 6 the bass */
  int nf = 2, blk = 0; float co[7][256], delay[6][256]; int ex[7][256]; uint8_t bap[7][256]; int first[7], last[7]; int expstr[6][7];
  bool cplin = false, incpl[7], phase = false, cplstr[6], cpluse[6]; int cplbeg = 0, cplend = 0, ncplbnd = 0, cplsize[18]; bool cplbs[18]; float cplco[7][18]; bool phflag[18]; bool firstcpl[7], firstleak = true; int fleak = 0, sleak = 0;
  int nremat = 0; bool remat[4]; float dyn[2]; int sdec = 0, fdec = 0, sgain = 0, knee = 0, flr = 0, csnr = 0, fsnr[7], fgain[7]; int dbae[7], nseg[7], doff[7][8], dlen[7][8], dba[7][8]; bool sw[7], dith[7];
  bool spx = false, inspx[7], firstspx[7], spxbs[18]; int spxstart = 0, spxbeg = 0, spxend = 0, nspx = 0, spxsize[18]; float spxco[7][18], spxno[7][18]; int spxatt[7];
  bool aht[7]; float late[7][6][256]; bool ahtread[7]; int g3 = 0, g5 = 0, g11 = 0, n3 = 0, n5 = 0, n11 = 0;
  int snrstr = 0; bool sBlk, sDith, sBa, sFg, sDba, sSkip, sSpxAtt;
  int way = 0; bool once(const uint8_t *p, size_t n); bool bsi(); bool plusBsi(); bool audfrm(); bool block(); void exponents(int c, int str, int groups); void allocate(int c, uint8_t *to, const uint8_t *tab); void mantissas(int c); void ahtRead(int c); float noise(); void couple(); void extend(); void transform(int c, int out, float gain); int snrOf(int c) const { return ((((csnr - 15) << 4) + fsnr[c]) << 2); }
};
}
