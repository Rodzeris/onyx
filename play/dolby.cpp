#include "dolby.h"
#include <algorithm>
#include <cmath>
#include <cstring>
/* Written from the standard ATSC A/52 (AC-3) and its annex E (E-AC-3). Every step has the name it has there. */
namespace dolby {
#ifdef DOLBY_MAKE
#define TABLE static
#else
#define TABLE static const
#endif
typedef std::complex<float> Cx; static const double PI = 3.14159265358979323846;
#ifdef DOLBY_MAKE
void Bits::put(uint32_t v, int n) { while (n--) { if (!(at & 7)) made.push_back(0); if (v >> n & 1) made.back() |= 0x80 >> (at & 7); at++; } }
#endif
#ifdef DOLBY_MAKE
static std::vector<int> *seen, *words;
#endif
uint32_t Bits::get(int n, int field) {
#ifdef DOLBY_MAKE
  if (seen) { seen->push_back((int)at); seen->push_back(n); seen->push_back(field); }
  if (pick) { uint32_t v = pick(n, field) & (n >= 32 ? ~0u : (1u << n) - 1); put(v, n); return v; }
#endif
  (void)field; if (!n) return 0; if (at + n > end) { over = true; at = end; return 0; } uint32_t v = 0; size_t i = at >> 3; int have = 8 - (int)(at & 7); v = p[i] & ((1u << have) - 1); while (have < n) { v = v << 8 | p[++i]; have += 8; } at += n; return v >> (have - n);
}
/* ---- tables of the standard ---- */
static const uint16_t RATES[19] = {32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 384, 448, 512, 576, 640};
static const int SLOWDEC[4] = {0x0f, 0x11, 0x13, 0x15}, FASTDEC[4] = {0x3f, 0x53, 0x67, 0x7b}, SLOWGAIN[4] = {0x540, 0x4d8, 0x478, 0x410}, KNEE[4] = {0x000, 0x700, 0x900, 0xb00}, FLOOR_[8] = {0x2f0, 0x2b0, 0x270, 0x230, 0x1f0, 0x170, 0x0f0, -2048};
static const uint8_t BNDTAB[51] = {0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27, 28, 31, 34, 37, 40, 43, 46, 49, 55, 61, 67, 73, 79, 85, 97, 109, 121, 133, 157, 181, 205, 229, 253};
TABLE uint16_t HTH[3][50] = {
  {0x4d0, 0x4d0, 0x440, 0x400, 0x3e0, 0x3c0, 0x3b0, 0x3b0, 0x3a0, 0x3a0, 0x3a0, 0x3a0, 0x3a0, 0x390, 0x390, 0x390, 0x380, 0x380, 0x370, 0x370, 0x360, 0x360, 0x350, 0x350, 0x340, 0x340, 0x330, 0x320, 0x310, 0x300, 0x2f0, 0x2f0, 0x2f0, 0x2f0, 0x300, 0x310, 0x340, 0x390, 0x3e0, 0x420, 0x460, 0x490, 0x4a0, 0x460, 0x440, 0x440, 0x520, 0x800, 0x840, 0x840},
  {0x4f0, 0x4f0, 0x460, 0x410, 0x3e0, 0x3d0, 0x3c0, 0x3b0, 0x3b0, 0x3a0, 0x3a0, 0x3a0, 0x3a0, 0x3a0, 0x390, 0x390, 0x390, 0x380, 0x380, 0x380, 0x370, 0x370, 0x360, 0x360, 0x350, 0x350, 0x340, 0x340, 0x320, 0x310, 0x300, 0x2f0, 0x2f0, 0x2f0, 0x2f0, 0x300, 0x320, 0x350, 0x390, 0x3e0, 0x420, 0x450, 0x4a0, 0x490, 0x460, 0x440, 0x480, 0x630, 0x840, 0x840},
  {0x580, 0x580, 0x4b0, 0x450, 0x420, 0x3f0, 0x3e0, 0x3d0, 0x3c0, 0x3b0, 0x3b0, 0x3b0, 0x3a0, 0x3a0, 0x3a0, 0x3a0, 0x3a0, 0x3a0, 0x3a0, 0x3a0, 0x390, 0x390, 0x390, 0x390, 0x380, 0x380, 0x380, 0x370, 0x360, 0x350, 0x340, 0x330, 0x320, 0x310, 0x300, 0x2f0, 0x2f0, 0x2f0, 0x300, 0x310, 0x330, 0x350, 0x3c0, 0x410, 0x470, 0x4a0, 0x460, 0x440, 0x450, 0x4e0}};
/* how much two equal or unequal loudnesses add up to */
static const uint8_t LATAB[210] = {64, 63, 62, 61, 60, 59, 58, 57, 56, 55, 54, 53, 52, 52, 51, 50, 49, 48, 47, 47, 46, 45, 44, 44, 43, 42, 41, 41, 40, 39, 38, 38, 37, 36, 36, 35, 35, 34, 33, 33, 32, 32, 31, 30, 30, 29, 29, 28, 28, 27, 27, 26, 26, 25, 25, 24, 24, 23, 23, 22, 22, 21, 21, 21, 20, 20, 19, 19, 19, 18, 18, 18, 17, 17, 17, 16, 16, 16, 15, 15, 15, 14, 14, 14, 13, 13, 13, 13, 12, 12, 12, 12, 11, 11, 11, 11, 10, 10, 10, 10, 10, 9, 9, 9, 9, 9, 8, 8, 8, 8, 8, 8, 7, 7, 7, 7, 7, 7, 6, 6, 6, 6, 6, 6, 6, 6, 5, 5, 5, 5, 5, 5, 5, 5, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1};
TABLE uint8_t BAPTAB[64] = {0, 1, 1, 1, 1, 1, 2, 2, 3, 3, 3, 4, 4, 5, 5, 6, 6, 6, 6, 7, 7, 7, 7, 8, 8, 8, 8, 9, 9, 9, 9, 10, 10, 10, 10, 11, 11, 11, 11, 12, 12, 12, 12, 13, 13, 13, 13, 14, 14, 14, 14, 14, 14, 14, 14, 15, 15, 15, 15, 15, 15, 15, 15, 15};
TABLE uint8_t HEBAPTAB[64] = {0, 1, 2, 3, 4, 5, 6, 7, 8, 8, 8, 8, 9, 9, 9, 10, 10, 10, 10, 11, 11, 11, 11, 12, 12, 12, 12, 13, 13, 13, 13, 14, 14, 14, 14, 15, 15, 15, 15, 16, 16, 16, 16, 17, 17, 17, 17, 18, 18, 18, 18, 18, 18, 18, 18, 19, 19, 19, 19, 19, 19, 19, 19, 19};
static const uint8_t HEBITS[20] = {0, 2, 3, 4, 5, 7, 8, 9, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 16}, MBITS[16] = {0, 0, 0, 3, 0, 4, 5, 6, 7, 8, 9, 10, 11, 12, 14, 16};
TABLE uint8_t CPLBS[18] = {0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 1, 1, 0, 1, 1, 1, 1, 1}, SPXBS[18] = {0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0};
static const float LEVEL[8] = {1.4142f, 1.1892f, 1, .8409f, .7071f, .5946f, .5f, 0};
#include "dolby_vq.h"

struct Tables {
  uint8_t la[256], band[256]; float win[256], pow2[25]; Cx pre[2][128], post[2][128], tw[2][64]; uint8_t rev[2][128]; float cos6[6][6];
  Tables() {
    for (int i = 0; i < 256; i++) la[i] = i < 210 ? LATAB[i] : 0; int k = 0; for (int i = 0; i < 253; i++) { if (i >= BNDTAB[k + 1]) k++; band[i] = (uint8_t)k; } band[253] = band[254] = band[255] = 49;
    auto bessel = [](double x) { double s = 1, t = 1; for (int i = 1; i < 60; i++) { t *= (x / 2 / i) * (x / 2 / i); s += t; } return s; }; double sum = 0, all = 0, v[257]; for (int i = 0; i <= 256; i++) { double r = (i - 128) / 128.; v[i] = bessel(PI * 5 * std::sqrt(1 - r * r)); all += v[i]; } for (int i = 0; i < 256; i++) { sum += v[i]; win[i] = (float)std::sqrt(sum / all); }
    for (int i = 0; i < 25; i++) pow2[i] = std::ldexp(1.f, -i); for (int s = 0; s < 2; s++) { int M = s ? 128 : 256, n = M / 2, lg = s ? 6 : 7; for (int i = 0; i < n; i++) { pre[s][i] = std::polar(1., -PI * (i + .25) / M); post[s][i] = std::polar(1., -PI * i / M); int r = 0; for (int q = 0; q < lg; q++) if (i >> q & 1) r |= 1 << (lg - 1 - q); rev[s][i] = (uint8_t)r; } for (int i = 0; i < n / 2; i++) tw[s][i] = std::polar(1., -2 * PI * i / n); }
    for (int m = 0; m < 6; m++) for (int j = 0; j < 6; j++) cos6[m][j] = (float)(j ? std::sqrt(2.) * std::cos(j * (2 * m + 1) * PI / 12) : 1);
  }
};
static const Tables &T() { static const Tables t; return t; }

/* ---- frames ---- */
bool head(const uint8_t *p, size_t n, Head &h) {
  if (n < 6 || p[0] != 0x0B || p[1] != 0x77) return false; h = {}; h.bsid = p[5] >> 3; if (h.bsid > 16) return false; static const int hz[3] = {48000, 44100, 32000};
  if (h.bsid <= 10) { int f = p[4] >> 6, c = p[4] & 63; if (f == 3 || c >= 38) return false; int k = RATES[c >> 1]; h.size = 2 * (f == 0 ? k * 2 : f == 2 ? k * 3 : k * 1000 * 96 / 44100 + (c & 1)); h.rate = hz[f] >> std::max(0, h.bsid - 8); if (n < 8) return true; h.mode = p[6] >> 5; int q = 3; if ((h.mode & 1) && h.mode != 1) q += 2; if (h.mode & 4) q += 2; if (h.mode == 2) q += 2; h.lfe = ((p[6] << 8 | p[7]) >> (15 - q)) & 1; return true; }
  h.plus = true; h.type = p[2] >> 6; h.sub = (p[2] >> 3) & 7; h.size = 2 * (((p[2] & 7) << 8 | p[3]) + 1); int f = p[4] >> 6, g = (p[4] >> 4) & 3; if (f == 3) { if (g == 3) return false; h.rate = hz[g] / 2; } else { h.rate = hz[f]; h.blocks = (int[]){1, 2, 3, 6}[g]; } h.mode = (p[4] >> 1) & 7; h.lfe = p[4] & 1; return h.type != 3 && h.size >= 8;
}
bool whole(const uint8_t *p, const Head &h) { static const auto t = [] { std::vector<uint16_t> v(256); for (int i = 0; i < 256; i++) { uint16_t c = (uint16_t)(i << 8); for (int k = 0; k < 8; k++) c = (uint16_t)(c & 0x8000 ? c << 1 ^ 0x8005 : c << 1); v[i] = c; } return v; }(); uint16_t c = 0; for (int i = 2; i < h.size; i++) c = (uint16_t)(c << 8 ^ t[(c >> 8 ^ p[i]) & 255]); return !c; }

float Decoder::noise() { seed = seed * 1664525u + 1013904223u; return (float)(int32_t)seed * (.7071f / 2147483648.f); }
void Decoder::clear() { memset(delay, 0, sizeof delay); }
void Decoder::lost() { memset(co, 0, sizeof co); memset(sw, 0, sizeof sw); for (blk = 0; blk < h.blocks; blk++) for (int c = 0; c < nf + h.lfe; c++) transform(1, c, 1); blk = 0; samples = h.blocks * 256; }

/* ---- what the frame says about itself ---- */
bool Decoder::bsi() {
  h.plus = false; h.blocks = 6; b.get(16, Zero); fscod = b.get(2, Fscod); b.get(6, FrmSizeCod); h.bsid = b.get(5, Bsid); half = std::max(0, h.bsid - 8); b.get(3); h.mode = b.get(3, Acmod); clev = slev = .7071f; if ((h.mode & 1) && h.mode != 1) clev = (float[]){.7071f, .5946f, .5f, .5946f}[b.get(2)]; if (h.mode & 4) slev = (float[]){.7071f, .5f, 0, .5f}[b.get(2)]; if (h.mode == 2) b.get(2); h.lfe = b.on(LfeOn); dialnorm = b.get(5, Dialnorm); if (b.on()) b.get(8); if (b.on()) b.get(8); if (b.on()) b.get(7);
  if (!h.mode) { b.get(5); if (b.on()) b.get(8); if (b.on()) b.get(8); if (b.on()) b.get(7); } b.get(2); if (b.on()) { int v = b.get(14); if (h.bsid == 6) { clev = LEVEL[(v >> 3) & 7]; slev = std::min(.8409f, LEVEL[v & 7]); } } if (b.on()) b.get(14); if (b.on(ExtraE)) { int n = b.get(6); b.skip((n + 1) * 8); } return fscod < 3;
}
bool Decoder::plusBsi() {
  h.plus = true; h.type = b.get(2, StrmTyp); h.sub = b.get(3, SubId); b.get(11, FrmSiz); fscod = b.get(2, Fscod); half = 0; int nb = 3; if (fscod == 3) { fscod = b.get(2, Zero); half = 1; if (fscod == 3) return false; } else nb = b.get(2, NumBlkCod); h.blocks = (int[]){1, 2, 3, 6}[nb]; h.mode = b.get(3, Acmod); h.lfe = b.on(LfeOn); h.bsid = b.get(5, Bsid); dialnorm = b.get(5, Dialnorm); clev = slev = .7071f;
  if (b.on()) b.get(8); if (!h.mode) { b.get(5); if (b.on()) b.get(8); } if (h.type == 1 && b.on()) b.get(16);
  if (b.on()) { /* how it wants to be mixed */
    if (h.mode > 2) b.get(2); if ((h.mode & 1) && h.mode > 2) { b.get(3); clev = LEVEL[b.get(3)]; } if (h.mode & 4) { b.get(3); slev = std::min(.8409f, LEVEL[b.get(3)]); } if (h.lfe && b.on()) b.get(5);
    if (h.type == 0) { if (b.on()) b.get(6); if (!h.mode && b.on()) b.get(6); if (b.on()) b.get(6); int d = b.get(2, MixDef); if (d == 1) b.get(5); else if (d == 2) b.get(12); else if (d == 3) { int n = b.get(5); b.skip((n + 2) * 8); } if (h.mode < 2) { if (b.on()) b.get(14); if (!h.mode && b.on()) b.get(14); } if (b.on()) { if (!nb) b.get(5); else for (int i = 0; i < h.blocks; i++) if (b.on()) b.get(5); } }
  }
  if (b.on()) { b.get(5); if (h.mode == 2) b.get(4); if (h.mode >= 6) b.get(2); if (b.on()) b.get(8); if (!h.mode && b.on()) b.get(8); if (!half) b.get(1); }
  if (h.type == 0 && nb != 3) b.get(1); if (h.type == 2) { bool id = nb == 3 || b.on(); if (id) b.get(6); } if (b.on(ExtraE)) { int n = b.get(6); b.skip((n + 1) * 8); } return true;
}
/* E-AC-3 says at the beginning of the frame what AC-3 says in every block */
bool Decoder::audfrm() {
  int N = h.blocks; bool each = true, ahte = false; if (N == 6) { each = b.on(ExpStrE); ahte = b.on(AhtE); } snrstr = b.get(2, SnrStr); bool trans = b.on(); sBlk = b.on(); sDith = b.on(Flag0); sBa = b.on(); sFg = b.on(); sDba = b.on(); sSkip = b.on(); sSpxAtt = b.on(); int ncpl = 0;
  if (h.mode > 1) for (blk = 0; blk < N; blk++) { cplstr[blk] = !blk || b.on(CplStrE); cpluse[blk] = cplstr[blk] ? b.on(CplInU) : cpluse[blk - 1]; ncpl += cpluse[blk]; } else for (int i = 0; i < N; i++) cplstr[i] = cpluse[i] = false; blk = 0;
  if (each) { for (blk = 0; blk < N; blk++) { expstr[blk][0] = cpluse[blk] ? b.get(2, CplExpStr) : 0; for (int c = 1; c <= nf; c++) expstr[blk][c] = b.get(2, ExpStr); } blk = 0; }
  else for (int c = ncpl ? 0 : 1; c <= nf; c++) { int v = b.get(5); for (int i = 0; i < 6;) { int k = i + 1; while (k < 6 && !(v >> (5 - k) & 1)) k++; expstr[i][c] = k - i == 1 ? 3 : k - i < 4 ? 2 : 1; while (++i < k) expstr[i][c] = 0; } }
  if (!each && !ncpl) for (int i = 0; i < 6; i++) expstr[i][0] = 0; for (int i = 0; i < 6; i++) expstr[i][6] = 0; if (h.lfe) for (blk = 0; blk < N; blk++) expstr[blk][6] = b.get(1, LfeExpStr); blk = 0;
  if (h.type == 0 && (N == 6 || b.on())) for (int c = 0; c < nf; c++) b.get(5); memset(aht, 0, sizeof aht);
  if (ahte) { int r = 0; for (int i = 0; i < 6; i++) r += cplstr[i] || expstr[i][0]; if (ncpl == 6 && r == 1) aht[0] = b.on(); for (int c = 1; c <= 6; c++) { if (c > nf && !(c == 6 && h.lfe)) continue; r = 0; for (int i = 0; i < 6; i++) r += expstr[i][c] != 0; if (r == 1) aht[c] = b.on(); } }
  if (!snrstr) { csnr = b.get(6, CSnr); int f = b.get(4, FSnr); for (int &x : fsnr) x = f; } if (trans) for (int c = 0; c < nf; c++) if (b.on()) b.get(18); for (int &x : spxatt) x = -1; if (sSpxAtt) for (int c = 1; c <= nf; c++) if (b.on()) spxatt[c] = b.get(5); if (N > 1 && b.on(BlkStart)) { int w = (int)(b.end / 16), lg = 0; while ((1 << lg) < w) lg++; b.skip((N - 1) * (4 + lg)); }
  return true;
}

/* ---- one block of 256 samples ---- */
static void bands(const bool *bs, int from, int to, int *size, int &n) { n = 0; for (int s = from; s < to; s++) { if (s > from && bs[s]) size[n - 1] += 12; else size[n++] = 12; } }
void Decoder::exponents(int c, int str, int groups) {
  int *e = ex[c], step = 1 << (str - 1), at, v; if (c == 0) { v = b.get(4, CplAbsExp) << 1; at = first[0]; } else { v = e[0] = b.get(4, ExpFirst); at = 1; } for (int g = 0; g < groups; g++) { int k = b.get(7, ExpGroup); if (k > 124) b.over = true; int d[3] = {k / 25, k / 5 % 5, k % 5}; for (int q : d) { v += q - 2; if (v < 0 || v > 24) { b.over = true; v = std::clamp(v, 0, 24); } for (int i = 0; i < step; i++) if (at < 256) e[at++] = v; } }
}
void Decoder::allocate(int c, uint8_t *to, const uint8_t *tab) {
  auto &t = T(); int s = first[c], e = last[c]; memset(to, 0, 256); if (e <= s || snrOf(c) == -960) return; int psd[256], bp[51], exc[51], mask[51]; for (int i = s; i < e; i++) psd[i] = 3072 - (ex[c][i] << 7); int b0 = t.band[s], b1 = t.band[e - 1] + 1; for (int k = b0, i = s; k < b1; k++) { int top = std::min<int>(BNDTAB[k + 1], e), v = psd[i++]; for (; i < top; i++) { int d = v - psd[i]; v = std::max(v, psd[i]) + t.la[std::min(255, std::abs(d) >> 1)]; } bp[k] = v; }
  int fd = FASTDEC[fdec] >> half, sd = SLOWDEC[sdec] >> half, fg = (fgain[c] + 1) << 7, sg = SLOWGAIN[sgain], fl = 0, sl = 0, k; auto low = [&](int a, int i) { int x = bp[i], y = bp[i + 1]; if (i < 7) return x + 256 == y ? 384 : x > y ? std::max(0, a - 64) : a; if (i < 20) return x + 256 == y ? 320 : x > y ? std::max(0, a - 64) : a; return std::max(0, a - 128); };
  if (b0 == 0) { int lc = low(0, 0); exc[0] = bp[0] - fg - lc; lc = low(lc, 1); exc[1] = bp[1] - fg - lc; k = 7; bool bass = b1 == 7; for (int i = 2; i < 7; i++) { if (!bass || i != 6) lc = low(lc, i); fl = bp[i] - fg; sl = bp[i] - sg; exc[i] = fl - lc; if ((!bass || i != 6) && bp[i] <= bp[i + 1]) { k = i + 1; break; } } for (; k < std::min(b1, 22); k++) { if (!bass || k != 6) lc = low(lc, k); fl = std::max(fl - fd, bp[k] - fg); sl = std::max(sl - sd, bp[k] - sg); exc[k] = std::max(fl - lc, sl); } k = 22; } else { k = b0; fl = (fleak << 8) + 768; sl = (sleak << 8) + 768; }
  for (; k < b1; k++) { fl = std::max(fl - fd, bp[k] - fg); sl = std::max(sl - sd, bp[k] - sg); exc[k] = std::max(fl, sl); }
  int kn = KNEE[knee], f = FLOOR_[flr], so = snrOf(c); for (k = b0; k < b1; k++) { int x = exc[k]; if (bp[k] < kn) x += (kn - bp[k]) >> 2; mask[k] = std::max<int>(x, HTH[fscod][k >> half]); }
  if (dbae[c] < 2) { int q = b0; for (int i = 0; i < nseg[c]; i++) { q += doff[c][i]; int d = dba[c][i] >= 4 ? (dba[c][i] - 3) << 7 : (dba[c][i] - 4) << 7; for (int n = 0; n < dlen[c][i] && q < 50; n++) { if (q < b1) mask[q] += d; q++; } } }
  for (k = b0; k < b1; k++) { int m = (std::max(0, mask[k] - so - f) & 0x1fe0) + f; for (int i = std::max<int>(s, BNDTAB[k]); i < std::min<int>(e, BNDTAB[k + 1]); i++) to[i] = tab[std::clamp((psd[i] - m) >> 5, 0, 63)]; }
}
void Decoder::mantissas(int c) {
  auto &t = T(); for (int i = first[c]; i < last[c]; i++) { float v = 0; switch (int q = bap[c][i]) {
    case 0: if (c && dith[c]) v = noise(); break;
    case 1: { if (!n3) { g3 = b.get(5, Man3); n3 = 3; if (g3 > 26) b.over = true; } n3--; int k = n3 == 2 ? g3 / 9 : n3 ? g3 / 3 % 3 : g3 % 3; v = (k - 1) * (2 / 3.f); break; }
    case 2: { if (!n5) { g5 = b.get(7, Man5); n5 = 3; if (g5 > 124) b.over = true; } n5--; int k = n5 == 2 ? g5 / 25 : n5 ? g5 / 5 % 5 : g5 % 5; v = (k - 2) * (2 / 5.f); break; }
    case 3: v = ((int)b.get(3, Man7) - 3) * (2 / 7.f); break;
    case 4: { if (!n11) { g11 = b.get(7, Man11); n11 = 2; if (g11 > 120) b.over = true; } n11--; int k = n11 ? g11 / 11 : g11 % 11; v = (k - 5) * (2 / 11.f); break; }
    case 5: v = ((int)b.get(4, Man15) - 7) * (2 / 15.f); break; default: v = b.sget(MBITS[q]) * std::ldexp(1.f, 1 - MBITS[q]); } co[c][i] = v * t.pow2[ex[c][i]]; }
}
/* six blocks at once: the values of one frequency were transformed over time */
void Decoder::ahtRead(int c) {
  auto &t = T(); uint8_t he[256]; allocate(c, he, HEBAPTAB); int mode = b.get(2), top = mode < 2 ? 12 : 17; uint8_t gain[256]; memset(gain, 0, sizeof gain); if (mode) { int left = 0, g = 0; for (int i = first[c]; i < last[c]; i++) if (he[i] > 7 && he[i] < top) { if (mode < 3) gain[i] = b.on() ? mode : 0; else { if (!left) { g = b.get(5, Gain3); left = 3; if (g > 26) b.over = true; } left--; gain[i] = (uint8_t)(left == 2 ? g / 9 : left ? g / 3 % 3 : g % 3); } } }
  for (int i = first[c]; i < last[c]; i++) { float x[6] = {}; int q = he[i]; if (!q) { if (c == 0 || dith[c]) for (float &v : x) v = noise() * .40825f; } else if (q < 8) { int word = (int)b.get(HEBITS[q]); const int16_t *v = VQ[q - 1] + 6 * word;
#ifdef DOLBY_MAKE
      if (words) for (int z : {c, i, q, word, ex[c][i]}) words->push_back(z);
#endif
      for (int k = 0; k < 6; k++) x[k] = v[k] / 32768.f; } else { int m = HEBITS[q], g = gain[i]; for (float &v : x) { int k = b.sget(m - g); if (g && k == -(1 << (m - g - 1))) { /* a big one: finer steps between 1 / gain and 1 */ int n = m - (2 - g), L = 1 << (n - 1); k = b.sget(n); float lo = g == 1 ? .5f : .25f, s = (1 - lo) / (L - .5f); v = k >= 0 ? lo + k * s : -lo + (k + 1) * s; } else v = g ? std::ldexp((float)k, 1 - m) : k * 2.f / ((1 << m) - 1); }
#ifdef DOLBY_MAKE
      if (words) for (int z : {c, i, 100 + q * 10 + g, 0, ex[c][i]}) words->push_back(z);
#endif
     }
    float p = t.pow2[ex[c][i]]; for (int m = 0; m < 6; m++) { float v = 0; for (int j = 0; j < 6; j++) v += t.cos6[m][j] * x[j]; late[c][m][i] = v * p; } }
}
void Decoder::couple() { for (int c = 1; c <= nf; c++) if (incpl[c]) { int i = first[0]; for (int k = 0; k < ncplbnd; k++) { float g = cplco[c][k] * 8; if (c == 2 && phase && phflag[k]) g = -g; for (int e = i + cplsize[k]; i < e; i++) co[c][i] = (!aht[0] && !bap[0][i] ? dith[c] ? noise() * T().pow2[ex[0][i]] : 0 : co[0][i]) * g; } } }
/* the highs are copied from below and mixed with noise */
void Decoder::extend() {
  for (int c = 1; c <= nf; c++) if (inspx[c]) { bool wrap[18] = {true}; int from = spxstart, i = spxbeg; float *x = co[c]; float rms[18]; for (int k = 0; k < nspx; k++) { if (from + spxsize[k] > spxbeg) { from = spxstart; wrap[k] = true; } float e = 0; for (int n = 0; n < spxsize[k]; n++, i++) { if (from == spxbeg) from = spxstart; x[i] = x[from++]; e += x[i] * x[i]; } rms[k] = std::sqrt(e / spxsize[k]); }
    if (spxatt[c] >= 0) { i = spxbeg; for (int k = 0; k < nspx; k++) { if (wrap[k]) for (int n = -2; n <= 2; n++) x[i + n] *= std::exp2(-(3 - std::abs(n)) * (spxatt[c] + 1) / 15.f); i += spxsize[k]; } }
    i = spxbeg; for (int k = 0; k < nspx; k++) { float s = spxco[c][k], n = spxno[c][k] * rms[k]; for (int e = i + spxsize[k]; i < e; i++) x[i] = x[i] * s + noise() * 2.44949f * n; } }
}
/* ---- back to samples ---- */
static void dct4(const float *x, int step, float *y, int s) { auto &t = T(); int M = s ? 128 : 256, n = M / 2; Cx a[128]; for (int i = 0; i < n; i++) a[t.rev[s][i]] = Cx(x[2 * i * step], x[(M - 1 - 2 * i) * step]) * t.pre[s][i]; for (int len = 2, jump = n / 2; len <= n; len <<= 1, jump >>= 1) for (int i = 0; i < n; i += len) for (int j = 0; j < len / 2; j++) { Cx u = a[i + j], v = a[i + j + len / 2], w = t.tw[s][j * jump]; v = Cx(v.real() * w.real() - v.imag() * w.imag(), v.real() * w.imag() + v.imag() * w.real()); a[i + j] = u + v; a[i + j + len / 2] = u - v; } for (int i = 0; i < n; i++) { Cx v = a[i] * t.post[s][i]; y[2 * i] = v.real(); y[M - 1 - 2 * i] = -v.imag(); } }
void Decoder::transform(int c, int out, float gain) {
  auto &t = T(); float d[256], y[512]; if (!sw[c]) { dct4(co[c], 1, d, 0); for (int n = 0; n < 128; n++) y[n] = d[128 + n]; for (int n = 128; n < 384; n++) y[n] = -d[383 - n]; for (int n = 384; n < 512; n++) y[n] = -d[n - 384]; }
  else { dct4(co[c], 2, d, 1); for (int n = 0; n < 128; n++) { y[n] = d[n]; y[255 - n] = -d[n]; } dct4(co[c] + 1, 2, d, 1); for (int n = 0; n < 128; n++) { y[256 + n] = -d[127 - n]; y[384 + n] = -d[n]; } }
  float *o = pcm[out] + blk * 256; gain *= 2; for (int n = 0; n < 256; n++) { o[n] = -(y[n] * t.win[n] * gain + delay[out][n]); delay[out][n] = y[256 + n] * t.win[255 - n] * gain; }
}
bool Decoder::block() {
  bool P = h.plus; for (int c = 1; c <= nf; c++) sw[c] = !P || sBlk ? b.on(BlkSw) : false; sw[6] = false; for (int c = 1; c <= nf; c++) dith[c] = !P || sDith ? b.on(DithFlag) : true; dith[6] = false; for (int i = 0; i < (h.mode ? 1 : 2); i++) { if (b.on()) { int v = b.sget(8); dyn[i] = std::ldexp((float)(32 + (v & 31)), (v >> 5) - 5); } else if (!blk) dyn[i] = 1; }
  if (P && (!blk || b.on(SpxStrE))) { spx = b.on(SpxInU); if (spx) { if (h.mode == 1) inspx[1] = true; else for (int c = 1; c <= nf; c++) inspx[c] = b.on(); spxstart = b.get(2, SpxStart) * 12 + 25; int f = b.get(3, SpxBeg), e = b.get(3, SpxEnd), s0 = f < 6 ? f + 2 : f * 2 - 3, s1 = e < 3 ? e + 5 : e * 2 + 3; if (s0 >= s1) return false; spxbeg = s0 * 12 + 25; spxend = s1 * 12 + 25; if (spxstart >= spxbeg) return false; if (b.on(BandE)) for (int s = s0 + 1; s < s1; s++) spxbs[s] = b.on(); else if (!blk) for (int s = 0; s < 18; s++) spxbs[s] = SPXBS[s]; bands(spxbs, s0, s1, spxsize, nspx); } else for (int c = 1; c <= nf; c++) { inspx[c] = false; firstspx[c] = true; } }
  if (P && spx) for (int c = 1; c <= nf; c++) { if (!inspx[c]) { firstspx[c] = true; continue; } if (firstspx[c] || b.on(SpxCoE)) { firstspx[c] = false; float mix = b.get(5, SpxBlend) / 32.f; int m = b.get(2) * 3, i = spxbeg; for (int k = 0; k < nspx; k++) { int e = b.get(4), v = b.get(2); float g = std::ldexp(e == 15 ? v / 4.f : (v + 4) / 8.f, -(e + m)) * 32, r = std::clamp((i + spxsize[k] / 2) / (float)spxend - mix, 0.f, 1.f); i += spxsize[k]; spxco[c][k] = g * std::sqrt(1 - r); spxno[c][k] = g * std::sqrt(r); } } }
  bool renew = P ? cplstr[blk] : b.on(CplStrE);
#ifdef DOLBY_MAKE
  ev_ = renew;
#endif
  if (renew) { cplin = P ? cpluse[blk] : b.on(CplInU); if (cplin) { if (P && b.on(EcplInU)) return false; for (int c = 1; c <= nf; c++) incpl[c] = P && h.mode == 2 ? true : b.on(ChInCpl); phase = h.mode == 2 && b.on(PhaseU); int f = b.get(4, CplBegF), e; if (P && spx) e = (spxbeg - 37) / 12; else e = b.get(4, CplEndF) + 3; if (e <= f) return false; cplbeg = f; cplend = e; if (!P || b.on(BandE)) for (int s = f + 1; s < e; s++) cplbs[s] = b.on(); else if (!blk) for (int s = 0; s < 18; s++) cplbs[s] = CPLBS[s]; bands(cplbs, f, e, cplsize, ncplbnd); first[0] = f * 12 + 37; last[0] = e * 12 + 37; } else { phase = false; firstleak = true; for (int c = 0; c < 7; c++) { incpl[c] = false; firstcpl[c] = true; } } } else if (!blk && !P) return false;
  if (cplin) { bool any = false; for (int c = 1; c <= nf; c++) { if (!incpl[c]) { firstcpl[c] = true; continue; } if (firstcpl[c] && P ? true : b.on(CplCoE)) { firstcpl[c] = false; if (c < 3) any = true; int m = b.get(2) * 3; for (int k = 0; k < ncplbnd; k++) { int e = b.get(4), v = b.get(4); cplco[c][k] = std::ldexp(e == 15 ? v / 16.f : (v + 16) / 32.f, -(e + m)); } } } if (phase && any) for (int k = 0; k < ncplbnd; k++) phflag[k] = b.on(); }
  if (h.mode == 2) { if ((P && !blk) || b.on(CplStrE)) { nremat = 4; if (cplin) nremat -= cplbeg == 0 ? 2 : cplbeg < 3; else if (P && spx && spxbeg <= 61) nremat = 3; for (int k = 0; k < nremat; k++) remat[k] = b.on(); } }
  if (!P) { expstr[blk][0] = cplin ? b.get(2, CplExpStr) : 0; for (int c = 1; c <= nf; c++) expstr[blk][c] = b.get(2, ExpStr); expstr[blk][6] = h.lfe ? b.get(1, LfeExpStr) : 0; } int *es = expstr[blk]; if (!blk) { for (int c = 1; c <= nf; c++) if (!es[c]) return false; if (cplin && !es[0]) return false; if (h.lfe && !es[6]) return false; }
  for (int c = 1; c <= nf; c++) if (es[c]) { if (incpl[c]) last[c] = first[0]; else if (P && inspx[c]) last[c] = spxbeg; else { int w = b.get(6, ChBwCod); if (w > 60) return false; last[c] = w * 3 + 73; } }
  if (es[0]) exponents(0, es[0], (last[0] - first[0]) / (3 << (es[0] - 1))); for (int c = 1; c <= nf; c++) if (es[c]) { int g = 3 << (es[c] - 1); exponents(c, es[c], (last[c] + g - 4) / g); b.get(2); } if (es[6]) { last[6] = 7; exponents(6, 1, 2); } if (b.over) return false;
  if (P && !sBa) { if (!blk) { sdec = 2; fdec = 1; sgain = 1; knee = 2; flr = 7; } } else if (b.on(BaiE)) { sdec = b.get(2); fdec = b.get(2); sgain = b.get(2); knee = b.get(2); flr = b.get(3); } else if (!blk) return false;
  int c0 = cplin ? 0 : 1; auto each = [&](auto f) { for (int c = c0; c <= nf; c++) f(c); if (h.lfe) f(6); };
  if (!P) { if (b.on(SnrE)) { csnr = b.get(6, CSnr); each([&](int c) { fsnr[c] = b.get(4, FSnr); fgain[c] = b.get(3); }); } else if (!blk) return false; }
  else { if (snrstr && (way ? !blk && b.on(SnrE) : !blk || b.on(SnrE))) { csnr = b.get(6, CSnr); if (snrstr == 1) { int f = b.get(4, FSnr); for (int &x : fsnr) x = f; } else each([&](int c) { fsnr[c] = b.get(4, FSnr); }); } if (!blk) for (int &x : fgain) x = 4; if (sFg && b.on()) each([&](int c) { fgain[c] = b.get(3); }); if (h.type == 0 && b.on()) b.get(10); }
  if (cplin) { if ((P && firstleak) || b.on(LeakE)) { fleak = b.get(3); sleak = b.get(3); } firstleak = false; }
  if (!blk) for (int &x : dbae) x = 2; if ((!P || sDba) && b.on()) { for (int c = c0; c <= nf; c++) { int v = b.get(2, DeltBae); if (v == 3) return false; dbae[c] = v ? v : dbae[c]; if (v == 1) nseg[c] = -1; } for (int c = c0; c <= nf; c++) if (dbae[c] == 1 && nseg[c] < 0) { nseg[c] = b.get(3, DeltSeg) + 1; for (int i = 0; i < nseg[c]; i++) { doff[c][i] = b.get(5, DeltOff); dlen[c][i] = b.get(4, DeltLen); dba[c][i] = b.get(3); } } }
  if ((!P || sSkip) && b.on()) { int n = b.get(9, SkipLen); b.skip(n * 8); }
  /* the values themselves */
  n3 = n5 = n11 = 0; memset(co, 0, sizeof co); bool got = false; auto read = [&](int c) { if (aht[c]) { if (!ahtread[c]) { ahtRead(c); ahtread[c] = true; } memcpy(co[c], late[c][blk], sizeof co[c]); } else { allocate(c, bap[c], BAPTAB); mantissas(c); } }; for (int c = 1; c <= nf; c++) { read(c); if (cplin && incpl[c] && !got) { got = true; read(0); } } if (h.lfe) read(6); if (b.over) return false;
  if (cplin) couple(); if (h.mode == 2) { static const int edge[5] = {13, 25, 37, 61, 253}; int e = std::min(last[1], last[2]); for (int k = 0; k < nremat; k++) if (remat[k]) for (int i = edge[k]; i < std::min(e, edge[k + 1]); i++) { float l = co[1][i], r = co[2][i]; co[1][i] = l + r; co[2][i] = l - r; } } if (P && spx) extend();
  for (int c = 1; c <= nf; c++) transform(c, c - 1, compress ? dyn[!h.mode && c == 2] : 1); if (h.lfe) transform(6, nf, compress ? dyn[0] : 1); return true;
}
bool Decoder::frame(const uint8_t *p, size_t n) {
  float was[6][256]; memcpy(was, delay, sizeof was); int m = h.mode, l = h.lfe, k = nf; if (once(p, n)) return true; if (!h.plus || !snrstr) return false;
  /* some makers write the noise offsets in the first block only: the other reading of the same place */
  way ^= 1; memcpy(delay, was, sizeof was); h.mode = m; h.lfe = l; nf = k; if (once(p, n)) return true; way ^= 1; return false;
}
bool Decoder::once(const uint8_t *p, size_t n) {
  int was = nf + h.lfe, mode = h.mode, bass = h.lfe; b.p = p; b.at = 0; b.end = n * 8; b.over = false; b.get(16, Sync); bool plus = false;
#ifdef DOLBY_MAKE
  plus = b.pick ? h.plus : (p[5] >> 3) > 10;
#else
  if (n < 8) return false; plus = (p[5] >> 3) > 10;
#endif
  bool ok = plus ? plusBsi() : bsi(); nf = h.channels(); if (was != nf + h.lfe || mode != h.mode || bass != h.lfe) clear(); samples = h.blocks * 256; first[1] = first[2] = first[3] = first[4] = first[5] = first[6] = 0; memset(incpl, 0, sizeof incpl); memset(inspx, 0, sizeof inspx); memset(aht, 0, sizeof aht); memset(ahtread, 0, sizeof ahtread); cplin = spx = phase = false; nremat = 0; for (int c = 0; c < 7; c++) firstspx[c] = firstcpl[c] = true; firstleak = true; memset(remat, 0, sizeof remat); memset(last, 0, sizeof last); if (ok && plus) ok = audfrm(); blk = 0; if (ok) for (; blk < h.blocks; blk++) if (!block()) { ok = false; break; }
  /* what is broken fades out instead of cracking */
  if (!ok) { memset(co, 0, sizeof co); memset(sw, 0, sizeof sw); for (; blk < h.blocks; blk++) for (int c = 0; c < nf + h.lfe; c++) transform(1, c, 1); } blk = 0;
#ifdef DOLBY_MAKE
  ok_ = ok;
#endif
  return ok;
}
void Decoder::stereo(float *o) const {
  int m = h.mode; float all = m > 2 ? .6f : 1; /* loud recordings come down to the usual loudness of a film, quiet ones stay */ if (dialnorm && dialnorm < 27) all *= std::pow(10.f, std::max(-9, dialnorm - 27) / 20.f); auto soft = [](float x) { float a = std::fabs(x); return a < .9f ? x : std::copysign(.9f + .1f * std::tanh((a - .9f) / .1f), x); };
  const float *a = pcm[0], *bb = pcm[1], *c = pcm[2], *d = pcm[3], *e = pcm[4]; for (int i = 0; i < samples; i++) { float l, r; switch (m) { case 1: l = r = a[i]; break; case 3: l = a[i] + bb[i] * clev; r = c[i] + bb[i] * clev; break; case 4: { float s = c[i] * slev * .7071f; l = a[i] + s; r = bb[i] + s; break; } case 5: { float s = d[i] * slev * .7071f, k = bb[i] * clev; l = a[i] + k + s; r = c[i] + k + s; break; } case 6: l = a[i] + c[i] * slev; r = bb[i] + d[i] * slev; break; case 7: { float k = bb[i] * clev; l = a[i] + k + d[i] * slev; r = c[i] + k + e[i] * slev; break; } default: l = a[i]; r = bb[i]; } o[i * 2] = soft(l * all); o[i * 2 + 1] = soft(r * all); }
}
}
