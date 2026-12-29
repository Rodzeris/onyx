/* ---- what is in the air ---- */
float mist(float2 p, float t, float2 uv) { float2 q = p * float2(.75, 1.7); float a = fbm(q + float2(t * .021, t * .004)), b = fbm(q * 1.9 + float2(-t * .013, 4.2 + a * 1.3)); float m = smoothstep(.34, .86, a * .62 + b * .5); return m * smoothstep(.08, 1, uv.y); }

/* every thing in the air is one small picture */
struct P { float4 pos : SV_Position; float2 q : TEXCOORD0; nointerpolation uint i : TEXCOORD1; };
P vs_bit(uint v : SV_VertexID, uint i : SV_InstanceID) { static const float2 k[6] = {{-1, -1}, {1, -1}, {-1, 1}, {-1, 1}, {1, -1}, {1, 1}}; Bit b = bits[i]; P o; o.q = k[v]; o.i = i; float2 d = o.q * b.at.zw; d = float2(d.x * b.how.x - d.y * b.how.y, d.x * b.how.y + d.y * b.how.x); float2 p = (b.at.xy + d) / float2(win.x / win.y, 1); o.pos = float4(p * float2(2, -2) + float2(-1, 1), 0, 1); return o; }
float leafWide(float v, float asp) { float s = pow(saturate(sin(PI * pow(saturate(v), asp > .7 ? .74 : .86))), .82); return s * (asp > .7 ? .92 : .86); }
float4 bitOf(P p) {
  Bit b = bits[p.i]; float2 q = p.q; float d = length(q), k = 0; uint s = (uint)b.how.z; float soft = b.how.w, sd = b.own.x;
  [branch] if (s == 0) { k = exp(-d * d * 3.6) * smoothstep(1, .8, d); return float4(b.ink.rgb * (b.ink.a > 0 ? b.ink.a : 1), b.ink.a) * k; }
  [branch] if (s == 1) { float x = exp(-q.x * q.x * 4.5), y = saturate((q.y + 1) * .5); k = x * pow(y, 1.5) * smoothstep(1, .90 - .3 * soft, y); return float4(b.ink.rgb, 1) * b.ink.a * k; }
  [branch] if (s == 2) { float e = saturate(1 - d); k = e * e * (.10 + .90 * exp(-d * d * 9)); return float4(b.ink.rgb * k, 0); }
  [branch] if (s == 3) {
    /* a leaf: its middle bends, its edge is toothed, one half catches more light than the other */
    float v = (q.y + 1) * .5; float2 r = float2(sd, frac(sd * 17.3)); float mid = (r.x - .5) * .34 * sin(v * 2.8); float x = q.x - mid; float w = leafWide(saturate((v - .10) / .90), b.own.w) * (.80 + .2 * r.y); float ax = abs(x); float tooth = abs(frac(v * (9 + 6 * r.y) + ax * .4) - .5) * .085 * smoothstep(.12, .3, v); float edge = w - tooth - ax; float fw = max(soft * .7, fwidth(edge)); k = smoothstep(-fw, fw, edge) * step(.08, v);
    float stem = smoothstep(.035 + soft * .4, .015, ax * .55) * smoothstep(.0, .04, v) * step(v, .16); k = max(k, stem); if (k < .004) discard;
    float px = max(soft, .02); float rib = smoothstep(.030 + px * .35, .006, ax) * .8, side = abs(frac(v * 6.5 - ax * 1.15 + .3) - .5); float vein = smoothstep(.40 - px, .5, side) * smoothstep(w, w * .3, ax) * .42 * smoothstep(.5, .1, soft); float3 c = b.ink.rgb; float n = noise(float2(q.x * b.own.w * 5, q.y * 6) + sd * 90), n2 = noise(float2(q.x * b.own.w * 14, q.y * 17) + sd * 50); c *= .72 + .42 * n + .16 * n2; c = lerp(c, c * float3(.55, .42, .4), smoothstep(.62, .78, n + .22 * (1 - edge * 4)) * .75); c *= x * b.own.y > 0 ? 1.14 : .80; c *= 1 + .55 * max(rib, vein) * (b.own.y > 0 ? 1 : 1.35); c = lerp(c, c * .62, smoothstep(.10, 0, edge) * .7); if (b.own.y < 0) c = lerp(c, lum(c).xxx * float3(1.12, 1, .8), .30); return float4(c, 1) * (k * b.ink.a);
  }
  [branch] if (s == 4) {
    /* a petal: broad, a small notch at the end, thin enough to let light through */
    float v = (q.y + 1) * .5; float x = q.x - (sd - .5) * .25 * sin(v * 2.6); float w = pow(saturate(v), .62) * pow(saturate(1.02 - v), .36) * 1.42; float notch = .10 * exp(-x * x * 34); float edge = min(w - abs(x), (1 - notch - .06 * x * x - v) * 1.6); float fw = max(soft * .7, fwidth(edge)); k = smoothstep(-fw, fw, edge); if (k < .004) discard; float3 c = b.ink.rgb; c *= .80 + .26 * v; c = lerp(c, c * float3(1, .62, .70), smoothstep(.42, .0, v) * .75); c *= x * b.own.y > 0 ? 1.06 : .88; c *= 1 - .10 * smoothstep(.3, .5, abs(frac(x * 4.2 * (1.2 - v * .4)) - .5)) * smoothstep(.4, .1, soft); c *= .92 + .16 * smoothstep(.0, .16, edge); return float4(c, 1) * (k * b.ink.a * .96);
  }
  [branch] if (s == 5) { k = smoothstep(1, 1 - soft, d); k *= 1 - b.own.y * .55 * (1 - smoothstep(.35, .98 - soft * .4, d)); return float4(b.ink.rgb * (b.ink.a > 0 ? b.ink.a : 1), b.ink.a) * k; }
  [branch] if (s == 6) { k = exp(-d * d * 5.5); return float4(b.ink.rgb * k, 0); }
  [branch] if (s == 7) { float y = (q.y + 1) * .5; k = exp(-q.x * q.x * 9 / (.10 + .9 * y)) * pow(y, 2.4) * smoothstep(1, .97, y); return float4(b.ink.rgb * k, 0); }
  [branch] if (s == 8) { float r = 1 - .16; k = exp(-pow((d - r) / .13, 2)) * (q.y < 0 ? .55 : 1); return float4(b.ink.rgb, 1) * b.ink.a * k; }
  [branch] if (s == 9) {
    /* a drop on the glass: across it lies the whole view, upside down; x y say which part, z is its light */
    float an = atan2(q.x, q.y); float r = 1 - .075 * (1 + sin(an * 2 + sd * 40)) * .5 - .05 * (1 + sin(an * 3 + sd * 71)) * .5; float2 g = q; g.x *= 1 + b.own.y * .28 * saturate(-q.y); float e = length(g) / r; k = smoothstep(1, 1 - max(soft, .05), e); if (k < .004) discard; float2 n = g / max(r, .1) * (.55 + .45 * e * e); float hi = smoothstep(.20, .05, length((g - float2(-.30, -.42)) * float2(1, 1.45))); float low = smoothstep(.25, .8, dot(g, normalize(float2(.35, .9)))) * smoothstep(1, .72, e); return float4(n, (hi * .9 + low * .16) * saturate(b.own.z), 1) * k;
  }
  [branch] if (s == 10) { float y = b.at.y + q.y * b.at.w, e = .74 + .24 * noise(float2(y * 46, b.at.x * 9)) - abs(q.x + .10 * (noise(float2(y * 31, 7 + b.at.x * 5)) - .5)); k = smoothstep(0, .30, e) * b.ink.a; return float4(0, 0, -k, 0) * .34; }
  [branch] if (s == 12) {
    /* a drawn petal: two flat tones, a clean outline, a notch at the end */
    q *= 1 + .62 * soft; float v = (q.y + 1) * .5; float x = q.x - (sd - .5) * .22 * sin(v * 2.6); float w = .90 * pow(saturate(sin(PI * pow(saturate(v * .90 + .02), 1.25))), .72); float notch = .24 * exp(-abs(x) * 7); float edge = min(w - abs(x), (1 - notch - .30 * x * x - v) * 1.1); edge = min(edge, v * 1.2); float fw = max(soft * .7, fwidth(edge)); k = smoothstep(-fw, fw, edge); if (k < .004) discard; float sf = max(fw, .02); float3 lightc = b.ink.rgb, dark_ = lightc * float3(.86, .56, .70), c = lerp(lightc, dark_, smoothstep(-sf, sf, (x * b.own.y + .10 - .30 * (v - .5)) - .16) * .85); c = lerp(c, lerp(lightc, 1, .55), smoothstep(-sf, sf, .10 - length(float2(x * b.own.y + .30, (v - .62) * .55)))); c = lerp(c, dark_ * float3(.95, .60, .78), smoothstep(-sf, sf, .26 - v + .12 * abs(x)) * .8); float rim = min(.075, .9 * fw + .02); c = lerp(c, lightc * float3(.50, .20, .32), smoothstep(rim + fw, rim - fw, edge) * (1 - smoothstep(.3, .7, soft)) * .85); return float4(c, 1) * (k * b.ink.a);
  }
  [branch] if (s == 13) {
    /* a splinter of stone: three faces, lit from below */
    float an = atan2(q.y, q.x) , e = 9; for (int i = 0; i < 6; i++) { float h = hash(float2(sd * 91, i)); float w = i * 1.0472 + (h - .5) * .7; e = min(e, .62 + .30 * frac(h * 7.7) - dot(q, float2(cos(w), sin(w)))); } float fw = max(soft, fwidth(e)); k = smoothstep(-fw, fw, e); if (k < .004) discard; float2 c0 = float2(sd - .5, frac(sd * 7) - .5) * .5; float f = atan2(q.y - c0.y, q.x - c0.x) + sd * 6; float face = floor(frac(f / 6.2832) * 4); float3 c = b.ink.rgb * (.30 + .75 * hash(float2(face, sd * 31))); c += float3(.14, .52, 1.0) * smoothstep(.16, .0, e) * b.own.y * (.35 + .65 * saturate(q.y * b.how.x + q.x * b.how.y + .4)); return float4(c, 1) * (k * b.ink.a);
  }
  [branch] if (s == 16) {
    /* a bird far away: a body and two wings that bend in the middle */
    float x = abs(q.x), y = -q.y, mid = min(x, .40) * b.own.y * .92 + max(x - .40, 0) * b.own.z * 1.05, wide = (.100 - .035 * x) * pow(saturate(1.02 - x), .55), e = wide - abs(y - mid + .02), body = (1 - length(float2((q.x * b.own.w + .02) / .235, (y - .005) / .078))) * .075; e = max(e, body); float fw = max(soft, fwidth(e)); k = smoothstep(-fw, fw, e); if (k < .004) discard; return float4(b.ink.rgb, 1) * (k * b.ink.a);
  }
  [branch] if (s == 14) {
    /* a butterfly of light: both wings, folded by the beat */
    float x = abs(q.x) / max(b.own.y, .05), y = -q.y; float th = atan2(y, x), r = length(float2(x, y)); float up_ = pow(saturate(cos((th - .72) * 1.42)), .62) * (.98 - .018 * cos(th * 14)), lo = pow(saturate(cos((th + .78) * 1.75)), .60) * (.66 + .022 * cos(th * 17)); float R = max(up_, lo); float edge = R - r; float fw = max(max(soft, fwidth(edge)), .012); k = smoothstep(-fw, fw, edge); float vein = pow(saturate(1 - abs(sin(th * 6.5 + .6)) * (3.2 + 4 * r)), 2) * smoothstep(.10, .3, r) * .6; float rim = exp(-max(edge, 0) * 11); float spots = smoothstep(.055 + fw, .055 - fw, abs(r - R + .17) + .6 * abs(frac(th * 2.6) - .5) * .4); float3 c = b.ink.rgb * (.16 + .30 * r * r + .95 * rim + vein * .8) + lerp(b.ink.rgb, 1, .6) * spots * .55; float body = exp(-pow(q.x / .045, 2)) * smoothstep(.42, .36, abs(q.y - .04)); c = c * k * (.78 + .22 * b.own.y) + b.ink.rgb * body * .35; float al = max(k * .62, body * .9); float halo = exp(-d * d * 5) * .06; return float4(c + b.ink.rgb * halo, al) * b.ink.a;
  }
  float2 g = float2(q.x * (1 + .5 * q.y), q.y); d = dot(g, g); k = exp(-d * 4.2) * smoothstep(1, .7, d); return float4(b.ink.rgb * k + b.ink.rrr * float3(.5, .42, .28) * exp(-d * 16) * saturate(b.ink.r * .5), 0);
}
/* what has no edges: fog and light, drawn small */
float4 ps_haze(V v) : SV_Target {
  float t = win.z, a = win.x / win.y; float2 p = float2(v.uv.x * a, v.uv.y); [branch] if (air.x < 5) { float2 q = mul(p - float2(a * .5, .5), turn_(-l3.w)) / l0.y + float2(a * .5, .5); return float4(mist(q, t, v.uv), 0, 0, 0); }
  /* light falling in from beyond the upper corner */
  p = mul(p - float2(a * .5, .5), turn_(-l3.w)) + float2(a * .5, .5); float2 o = float2(.10 * a, -.55), d = p - o; float an = atan2(d.x, d.y), L = length(d); float r = 0, w = 1; for (int i = 0; i < 4; i++) { float k = 5.2 * pow(2.05, i) / l0.y; r += w * noise(float2(an * k + i * 13 + t * (.020 + .008 * i), 3.3 + i * 5 + t * (.031 + .012 * i))) * noise(float2(an * k * 1.6 - t * .017 + i * 7, 9 + i + t * .027)); w *= .74; } r = smoothstep(.42, 1.25, r); r *= smoothstep(1.9, .30, L) * smoothstep(-1.15, .25, -abs(an - .52) + .35); r *= .72 + .5 * fbm(p * float2(1.4, 1.1) + float2(-t * .02, t * .012)); return float4(r, 0, 0, 0);
}

/* ==== magic ==== */
/* a line that is never thinner than the picture can show: paler instead */
float ln(float d, float w, float px) { float e = max(w, px * .62); return smoothstep(e + px * .7, e - px * .7, abs(d)) * min(1, w / e); }
float open_(float t) { float u = fmod(t, 34); return smoothstep(0, 3.4, u) * (1 - smoothstep(25, 28.6, u)); }
/* one letter of no alphabet: a stem and a few strokes between nine points */
float gon(float an, float r, float m, float in_) { float k = 2 * PI / m; float q = an - k * floor(an / k) - k * .5; return in_ - r * cos(q); }
float ringOf(float2 g, float t, int kind, float seed, float px, float pr) {
  float r = length(g), an = atan2(g.y, g.x); float k = 0;
  k += ln(r - 1, .0055, pr) + .7 * ln(r - .965, .0022, pr) + .8 * ln(r - .795, .0026, pr) + .55 * ln(r - .772, .0016, pr);
  [branch] if (r > .795 && r < .965) { float n = kind == 1 ? 24 : 40, w = an + t * (kind == 1 ? -.075 : .045); float c = w / (2 * PI) * n, id = floor(c), f = c - id; id = id - n * floor(id / n); float2 q = float2((f - .5) * 2 * PI * r / n, r - .880); float hold = .055; float glow = .55 + .45 * pow(.5 + .5 * sin(id * 2.4 + t * .55 + seed), 3); k += ln(glyph(q / hold, id + seed * 57) * hold, .0036, px) * glow; }
  float a2 = an - t * .062;
  [branch] if (kind == 0) { k += .85 * ln(gon(a2, r, 3, .386), .0030, px) * step(r, .775) + .85 * ln(gon(a2 + PI / 3, r, 3, .386), .0030, px) * step(r, .775); float f6 = a2 - PI / 3 * floor(a2 / (PI / 3)) ; float2 c6 = r * float2(cos(f6 - PI / 6), sin(f6 - PI / 6)) - float2(.772 * cos(PI / 6), 0); float2 v6 = r * float2(cos(f6), sin(f6)) - float2(.772, 0), v7 = r * float2(cos(f6 - PI / 3), sin(f6 - PI / 3)) - float2(.772, 0); float dv = min(length(v6), length(v7)); k = lerp(k, 0, smoothstep(.086 + px, .086 - px, dv)); k += ln(dv - .086, .0028, px) + .8 * ln(dv - .052, .0016, px) + smoothstep(.018 + px, .018 - px, dv); k += .7 * ln(r - .335, .0020, pr) + .5 * ln(r - .315, .0012, pr); float tk = an * 72 / (2 * PI) + t * .30; k += .55 * ln((frac(tk) - .5) * 2 * PI * r / 72, .0014, px) * smoothstep(.315, .320, r) * smoothstep(.352, .347, r); }
  else if (kind == 1) { k += .8 * ln(gon(a2 * -1, r, 4, .545), .0040, px) * step(r, .775) + .8 * ln(gon(a2 * -1 + PI / 4, r, 4, .545), .0040, px) * step(r, .775) + .8 * ln(r - .50, .0032, pr); float tk = an * 48 / (2 * PI) - t * .2; k += .6 * ln((frac(tk) - .5) * 2 * PI * r / 48, .0025, px) * smoothstep(.50, .505, r) * smoothstep(.545, .54, r); }
  else k += .8 * ln(gon(a2, r, 5, .60), .006, px) * step(r, .775);
  return k;
}
float4 circleOf(float2 s, float t, bool soft) {
  float f = 1.25, sn = .415, cs = .910; float3 rd = float3(s.x, s.y * cs - f * sn, f * cs + s.y * sn); float zc = 1.43, R = .56; float3 c = 0; float breath = .82 + .18 * sin(t * .5); float3 cool = float3(.30, .62, 1.0), white_ = float3(.78, .92, 1.0);
  [loop] for (int i = 0; i < 3; i++) { float H = 1 - .105 * i - .012 * sin(t * .4 + i * 1.9), r = R * (i == 0 ? 1 : i == 1 ? .60 : .29); float k = -H / min(rd.y, -.02); float2 g = (float2(rd.x, rd.z) * k - float2(0, zc)) / r; float dd = length(g); [branch] if (soft) { float halo = exp(-abs(dd - .88) * 7) * .055 + exp(-dd * dd * 1.6) * .045; c += cool * halo * breath * (i == 0 ? 1 : .92); } else { float px = length(fwidth(g)) * .72, pr = max(fwidth(dd), 1e-5); [branch] if (dd < 1.02 && rd.y < -.02) { float v = ringOf(g, t * (i == 1 ? 1.4 : 1), i, i * 13.0, px, pr); c += lerp(cool, white_, saturate(v * .55)) * v * .62 * breath * (i == 0 ? 1 : .92); } } } if (!soft) return float4(c, saturate(lum(c) * .25));
  /* light that stands up from its rim */
  float A = rd.x * rd.x + rd.z * rd.z, B = -rd.z * zc, C = zc * zc - R * R, D = B * B - A * C; [branch] if (D > 0) { float q = sqrt(D); for (int j = 0; j < 2; j++) { float k = (-B + (j ? q : -q)) / A; float h = rd.y * k + 1; if (h > 0) { float2 g = float2(rd.x * k, rd.z * k - zc) / R; float st = noise(float2(atan2(g.y, g.x) * 9 + 40, h * 2 - t * .22)) * noise(float2(atan2(g.y, g.x) * 23 + 90, h * 3 - t * .35)); c += cool * exp(-h * 6.5) * (.05 + .42 * st) * (j ? .8 : 1) * breath; } } }
  return float4(c, saturate(lum(c) * .25));
}
float4 speedOf(float2 s, float a, float t) {
  float2 q = s / float2(a * .5, .5); float r = length(q * float2(.80, .95)), an = atan2(s.y, s.x); float k = 0; float gust = smoothstep(.42, .72, .5 + .5 * sin(t * .72 + 1.1 * sin(t * .29))); [branch] if (gust < .004) return 0;
  for (int i = 0; i < 3; i++) { float n = i == 0 ? 90 : i == 1 ? 170 : 290; float c = (an / (2 * PI) + .5) * n, id = floor(c), f = c - id - .5; float h = hash(float2(id, i * 7.0 + 1)), h2 = hash(float2(id, i * 7.0 + 3)); if (h > .50) continue; float way = t * (1.6 + 1.7 * h2) + h2 * 9, turn = floor(way), u = way - turn; float h3 = hash(float2(id + turn * 13.7, i + 11.0)); if (h3 > .72) continue; float r0 = lerp(.60, .92, h3) - .16 * gust * h2, lead = r0 + u * 1.5, tail = lead - .55 - .5 * h2; float w = .30 * smoothstep(r0, r0 + .85, r) + .02; float px = fwidth(s.x) * n / (2 * PI * max(length(s), .05)); float e = smoothstep(w + px, w - px, abs(f)) * min(1, w / max(px, 1e-4)); k += e * smoothstep(tail, tail + .30, r) * smoothstep(lead, lead - .10, r) * smoothstep(r0, r0 + .10, r) * (.45 + .55 * h2); }
  k = saturate(k) * gust * .64; return float4(float3(.93, .96, 1) * k * .85, k);
}
float4 auraOf(float2 uv, float a, float t) {
  float x = (uv.x - .5) * 2, h = 1 - uv.y, X = uv.x * a; float B = .085 + .50 * pow(abs(x), 2.8) + .05 * sin(t * .43 + x * 3); float w = (noise(float2(X * 2.2, h * 1.5 - t * .42)) - .5) * .42 * saturate(h * 3); float n = noise(float2((X + w) * 7.5 + 3, h * 1.5 - t * .85)) * .56 + noise(float2((X + w) * 17 + 13, h * 3.4 - t * 1.7)) * .34 + noise(float2((X + w) * 37 + 23, h * 7 - t * 2.9)) * .16; float e = n * 1.70 - .34 - h / B * .56; float fw = max(fwidth(e), .012);
  float e2 = e - .30 - .10 * n, e3 = e - .66; float s1 = smoothstep(-fw, fw, e), s2 = smoothstep(-fw, fw, e2), s3 = smoothstep(-fw, fw, e3); float3 mid = float3(.045, .28, .92), top = float3(.50, .82, 1.0); float r1 = s1 * exp(-max(e, 0) * 8.5), r2 = s2 * exp(-max(e2, 0) * 7), r3 = s3 * exp(-max(e3, 0) * 5); float l1 = smoothstep(fw * 1.5 + .010, 0, abs(e - .010)); float al = s1 * .12 + r1 * .18 + r2 * .24 + r3 * .26; float3 c = mid * (r1 * .50 + s1 * .035) + float3(.060, .34, 1.05) * r2 * .46 + float3(.17, .56, 1.15) * r3 * .46 + top * l1 * .36;
  float glow = exp(-max(-e, 0) * 3.4) * (1 - s1); return float4(c + float3(.02, .12, .42) * glow * .26, al);
}
float boltOf(float2 dir, float T, int i) { float2 z = dir * (2.6 + i) + i * 11; return (noise(z * 1.6 + float2(T * .5, 0)) - .5) * .095 + (noise(z * 4.7 + float2(0, T)) - .5) * .046 + (noise(z * 12.0 + float2(T * 1.7, 5)) - .5) * .034 + (noise(z * 27.0 + float2(3, T * 2.6)) - .5) * .012; }
float4 powerOf(float2 uv, float a, float t) {
  float2 s = (uv - .5) * float2(a, 1), hf = float2(a * .5, .5); float2 dd = hf - abs(s); float d = min(dd.x, dd.y); [branch] if (d > .27) return 0; float2 q = s / hf; float an = atan2(q.y, q.x); float2 dir = float2(cos(an), sin(an)); float3 c = 0;
  [loop] for (int i = 0; i < 4; i++) { float sp = (i & 1 ? -1 : 1) * (.21 + .06 * i); float where_ = an - t * sp - i * 1.7; float gate = pow(saturate(.5 + .5 * cos(where_)), 13); [branch] if (gate < .008) continue; float env = gate * (.35 + .65 * smoothstep(.30, .62, noise(float2(t * .8 + i * 9, i + 2.0)))); [branch] if (env < .006) continue; float base = .082 + .020 * i; float T = t * (1.5 + .3 * i); float off = boltOf(dir, T, i), of2 = boltOf(float2(dir.x - dir.y * .004, dir.y + dir.x * .004), T, i); float slope = (of2 - off) / (.004 * length(s)); float e = abs(d - max(base + off, .004)) / sqrt(1 + slope * slope); float px = 1 / win.y; c += (float3(.86, .90, 1) * ln(e, .0011 + .0010 * env, px) * 1.15 + float3(.30, .42, 1.0) * (.0032 / (e + .0045)) * .42 * smoothstep(.14, 0, e)) * env; }
  c += float3(.030, .048, .17) * exp(-d * 13) * (.30 + .12 * sin(t * .9)); return float4(c, saturate(lum(c) * .3));
}
float4 portalOf(float2 uv, float2 su, float a, float t, bool soft) {
  float o = open_(t); [branch] if (o < .003) return 0; float2 s = float2((uv.x - .5) * a, uv.y - .47) * float2(1.06, 1); float r = length(s), R = .345 * o, an = atan2(s.y, s.x); float2 dir = s / max(r, 1e-4); float n1 = noise(dir * 3.2 + float2(t * .9, -t * .7)), n2 = noise(dir * 11 + float2(-t * 2.1, t * 1.7)); float e = r - R - (n1 - .5) * .016 - (n2 - .5) * .010; float3 c = 0; float al = 0;
  [branch] if (soft && e < .06) { /* the other place: a slow deep whirl of night */ float k = saturate(r / max(R, .01)), lr = log(k + .04); float2 q = mul(turn_(lr * 1.9 + t * .10), dir); float2 z = q * 1.4 + lr * 1.5 + t * .10; float m = fbm(z + 3), m2 = fbm(q * 3.1 + lr * 3.4 + t * .22 + 17); float3 in_ = float3(.0035, .0055, .016) + float3(.035, .075, .20) * pow(m, 3) * 1.25 + float3(.20, .30, .62) * pow(saturate(m * m2 * 1.9), 4) * .85; in_ *= .35 + .9 * smoothstep(0, .75, k); in_ += float3(1, .36, .07) * exp((r - R) * 26) * .28; return float4(in_, 1); } if (soft) return 0; float in2 = smoothstep(.004, -.012, e); [branch] if (in2 > 0) { c = tmpT.SampleLevel(lin, su, 0).rgb; float k = saturate(r / max(R, .01)); float lr = log(k + .04); float2 g = mul(turn_(lr * 1.9 + t * .10), dir) * k * 26 + lr * 6; float2 id = floor(g); float2 hh = hash2(id); c += step(hh.x, .10) * smoothstep(.13, 0, length(g - id - .5 - .3 * (hh.yx - .5))) * hh.y * .7 * smoothstep(.12, .4, k); c *= in2; al = in2 * .97; } [branch] if (e > .30) return 0;
  float px = 1 / win.y; float hot = .55 + .9 * n2; c += (float3(1.35, .82, .36) * ln(e, .0032, px * 1.5) * hot + float3(1, .34, .055) * exp(-abs(e) * 75) * .85 * hot + float3(1, .27, .04) * exp(-abs(e) * 15) * .17) * smoothstep(0, .12, o); return float4(c, al * smoothstep(0, .1, o));
}
float arc(float2 q, float R, float w, float a0, float len, float px) { float r = length(q), an = atan2(q.y, q.x) - a0; an -= 2 * PI * floor(an / (2 * PI)); float ends = smoothstep(0, px / R, an) * smoothstep(len, len - px / R, an); return ln(r - R, w, px) * ends; }
static const float3 mark_[6] = {float3(.07, .72, .57), float3(.24, 1.6, .31), float3(.43, 1.1, .82), float3(.59, .84, .18), float3(.78, 1.8, .66), float3(.91, 1.25, .43)};
float4 holoOf(float2 uv, float a, float t) {
  float px = 1 / win.y; float2 p = float2(uv.x * a, uv.y); float k = 0; float2 sway = float2(.004 * sin(t * .31), .005 * sin(t * .23 + 1));
  { float2 q = p - float2(a - .235, .270) - sway; float r = length(q), an = atan2(q.y, q.x); [branch] if (r < .20) { k += arc(q, .150, .0016, t * .10, 4.6, px) + arc(q, .141, .0050, -t * .16, 1.25, px) * .6 + arc(q, .141, .0050, -t * .16 + 2.4, .55, px) * .6 + arc(q, .108, .0010, 0, 6.283, px) * .7 + arc(q, .092, .0034, t * .27, 2.2, px) * .8 + arc(q, .165, .0010, t * .05 + 1, 1.7, px); float tk = an * 60 / (2 * PI); k += ln((frac(tk) - .5) * 2 * PI * r / 60, .0008, px) * step(.114, r) * step(r, fmod(abs(floor(tk)), 5) < .5 ? .128 : .121) * .8; float v = .5 + .5 * sin(t * .37); k += ln(gon(an + t * .12, r, 6, .052), .0011, px) + ln(gon(an - t * .09, r, 3, .024), .0010, px) * .7 + smoothstep(.0065, .0045, r) * (.5 + v * .5); } }
  { /* a slow curve and what it was made of */ float2 q = p - float2(.085, .700) - sway * 1.6; [branch] if (q.x > -.03 && q.x < .37 && q.y > -.06 && q.y < .21) { float w = .34, h = .13; if (q.x > 0 && q.x < w) { float v = h * (.52 + .30 * sin(q.x * 17 + t * .5) * sin(q.x * 7 - t * .21) + .10 * sin(q.x * 41 - t * .8)); float sl = h * (.30 * 17 + .10 * 41) * .35; k += ln((q.y - (h - v)) / 1.25, .0011, px); float bar = floor(q.x / .0105), f = frac(q.x / .0105); float bh = .010 + .045 * noise(float2(bar * .7, t * .35)); k += step(f, .52) * step(h + .058 - bh, q.y) * step(q.y, h + .058) * .34; k += ln(q.y - h - .064, .0007, px) * .8; } float2 b = abs(q - float2(w * .5, .072)) - float2(w * .5 + .016, .100); float ed = max(b.x, b.y); k += ln(ed, .0009, px) * step(-.020, min(b.x, b.y)) * step(ed, .004); } }
  { /* small marks that drift by, near ones larger and softer */ [loop] for (int i = 0; i < 6; i++) { float h = mark_[i].x, z = mark_[i].y; float2 c = float2(frac(h + t * .0042 / z) * (a + .2) - .1, mark_[i].z); float2 q = (p - c) * z; float R = .012; [branch] if (dot(q, q) > .0004) continue; float an = atan2(q.y, q.x) + t * .2 * (h - .5) * 4, r = length(q); float m = i % 3 == 0 ? ln(gon(an, r, 6, R), .0010, px * z) : i % 3 == 1 ? ln(q.x, .0008, px * z) * step(abs(q.y), R) + ln(q.y, .0008, px * z) * step(abs(q.x), R) : ln(gon(an, r, 3, R * .6), .0010, px * z); k += m * (.35 + .45 / z) * (.6 + .4 * sin(t * .9 + i * 2)); } }
  float sweep = frac(t * .055) * 1.5 - .25; float bar_ = exp(-pow((uv.y - sweep) / .045, 2)) * .050 + ln(uv.y - sweep, .0007, px) * .16; k *= .90 + .10 * sin(t * 2.1 + uv.y * 30); float3 c = float3(.22, .74, .92) * (saturate(k) * .62 + bar_); return float4(c, saturate(k) * .22);
}
float2 homeOf(uint k) { return k == 20 ? float2(.5, .47) : float2(.5, .5); }
float2 placed(float2 uv, uint k) { return k == 15 || k == 20 || k == 17 ? (uv - l4.xy) / max(l0.y, .05) + homeOf(k) : k == 18 ? float2(uv.x, 1 - (1 - uv.y) / max(l0.y, .05)) : uv; }
float4 ps_magic(V v) : SV_Target { float a = win.x / win.y, t = win.z; uint k = (uint)(air.x + .5); float2 u = placed(v.uv, k), s = (u - .5) * float2(a, -1); if (k == 18 && u.y < 0) return 0; float4 c = 0; [branch] if (k == 15) { bool soft = para.w > .5; c = circleOf(s, t, soft); if (!soft) c += tmpT.SampleLevel(lin, v.uv, 0); else return c; } else if (k == 17) c = speedOf(s, a, t); else if (k == 18) c = auraOf(u, a, t); else if (k == 19) c = powerOf(v.uv, a, t); else if (k == 20) { bool soft = para.w > .5; c = portalOf(u, v.uv, a, t, soft); if (soft) return c; } else c = holoOf(v.uv, a, t); float k_ = smoothstep(0, .25, air.y) * (.55 + .55 * air.y); return k == 20 ? c * smoothstep(0, .15, air.y) : c * k_; }
/* ==== end of magic ==== */

/* ---- the last pass ---- */
struct Bend { float2 uv; float glint; };
Bend bend(float2 uv) {
  Bend o; o.uv = uv; o.glint = 0; float t = win.z, a = win.x / win.y;
  [branch] if (water.x > 0 && uv.y > water.y) {
    float d = (uv.y - water.y) / (1 - water.y), z = 1 / (d * .85 + .07); float2 q = float2((uv.x - .5) * a * z * .9, z * 1.5); float2 g = 0; float h = 0;
    for (int i = 0; i < 6; i++) { float an = 1.45 + .62 * sin(i * 2.3), k = 3.4 * pow(1.55, i); float2 dir = float2(cos(an), sin(an)); float ph = dot(q, dir) * k + t * (.55 + .28 * i) + i * 1.7 + 5.5 * noise(q * (.55 + .22 * i) + i * 3.1); float am = 1 / pow(1.42, i); g += dir * cos(ph) * am; h += sin(ph) * am; }
    float far = smoothstep(0, .12, d); o.uv += g * float2(.0032, .0062) * water.x * far * (.30 + d); o.glint = pow(saturate(h * .30 + .22), 5) * far * water.x * .42 * smoothstep(.30, .75, noise(q * float2(.7, .5) + float2(t * .05, 8)));
  }
  [branch] if (l6.z > 0) { /* now and then a few strips of the picture slip a little aside */ float k = l6.w * .37, id = floor(k), f = k - id; float on_ = smoothstep(.0, .012, f) * smoothstep(.10, .075, f); [branch] if (on_ > 0) { float y = floor(uv.y * 26 + hash(float2(id, 2)) * 9); float h = hash(float2(y, id)); o.uv.x += on_ * step(.80, h) * (frac(h * 37) - .5) * .020 * l6.z; } }
  return o;
}
float2 place(float2 uv) {
  float2 s = crop.xy + uv * crop.zw; [branch] if (any(para.xy != 0)) { float d = src.w > .5 ? depthMap.SampleLevel(lin, s, 0) : smoothstep(0, 1, uv.y); float2 s0 = s, way = para.xy - s0 * tint.w; /* tint.w: the camera goes in, the near grows faster than the far */ s = s0 + way * (d - .5); if (src.w > .5) { /* what stands before the rest keeps its shape; what lies behind it gives way */ for (int i = 0; i < 2; i++) { float e = depthMap.SampleLevel(lin, s, 0); s = lerp(s, s0 + way * (e - .5), .6); } } } return s;
}
/* what falls through a picture whose depth is known falls behind what is nearer than itself */
float4 ps_bit(P p) : SV_Target {
  float4 c = bitOf(p); float z = frac(bits[p.i].how.z); [branch] if (l5.z > 1.5 && z > .1) { float n = nearT.SampleLevel(lin, place(p.pos.xy / win.xy), 0).r; c *= smoothstep(z + .03, z - .03, n); } return c;
}
/* the whole wall, of which this screen may be a part */
float2 onWall(float2 uv) { return part.xy + uv * part.zw; } float wallAspect() { return win.x / part.z / (win.y / part.w); }
float lampAt(float2 p, float a, out float g2) { float2 q = (p - float2(lamp.y * a, lamp.z)) / lamp.w; float2 q2 = (p - float2((1 - lamp.y) * a * .9, .95 - lamp.z * .6)) / (lamp.w * .7); g2 = exp(-dot(q2, q2) * 1.8); return exp(-dot(q, q) * 1.6); }
/* what stands still for the whole picture is worked out once by the processor: the colour knobs as one matrix, a film's own matrix, one point of the source, the light of the lamp */
cbuffer F : register(b3) { float4 m0, m1, m2; float4 y0_, y1_, y2_; float4 lampC; }
Texture2D<float4> shadeT : register(t24);
/* lamp, beat and dark corners change slowly over the wall: drawn small, spread out by the card */
float4 ps_shade(V v) : SV_Target {
  float a = wallAspect(); float2 g = onWall(v.uv), p = float2(g.x * a, g.y); float g2, glow = lampAt(p, a, g2), k = 1 + beat.x * beat.y * (.25 + .95 * glow); float2 d = (g - .5) * float2(1.05, 1);
  return float4((1 + lamp.x * (1.15 * glow + .4 * g2 - .30)) * k, glow * k, 1 - col.z * smoothstep(.12, .62, dot(d, d) * 1.25) * .92, 0);
}
/* straight to light, without a power: a quarter of one step out at most */
float3 toLinQ(float3 s) { return s * (.0712874091 + s * (.039830546 + s * (3.0246053862 + s * (-5.5083787711 + s * (5.2698155354 - 1.8996342115 * s))))); }
float3 finish(float3 c, float2 uv, float2 pos, float glint, uniform bool GLINT, uniform bool RICH, uniform bool HARD) {
  float3 S = shadeT.SampleLevel(lin, uv, 0).rgb; c *= day.rgb; float l = lum(c); c = c * S.r + lampC.rgb * (S.g * (.4 + l)); if (GLINT) c += glint * (float3(air.zw, water.z) * 1.4 + .05) * (.3 + 2.2 * l);
  /* everything that lies over it, already one */ [branch] if (on.y > 0) c = c * mulT.SampleLevel(lin, uv, 0).rgb + addT.SampleLevel(lin, uv, 0).rgb;
  c = max(float3(dot(m0.xyz, c), dot(m1.xyz, c), dot(m2.xyz, c)), 0) * S.b;
  /* what is brighter than white rolls off softly, but plain pictures stay exactly as they are */
  float m = max(c.r, max(c.g, c.b)); [branch] if (m > 1) { float r = 1 / m; c = lerp(c * r, 1, saturate((m - 1) * .18)); }
  /* the card itself writes it down for the screen; the grain that hides steps is made as large as a step is there */ if (HARD) return c + (sqrt(c) * 1.57 + c * .673 + .03) * (grain(pos, win.w) / 255);
  float3 o = toS(c); [branch] if (RICH && on.z > 0) o = lut.SampleLevel(lin, saturate(o) * (31 / 32.0) + .5 / 32, 0).rgb;
  [branch] if (RICH && on.w > 0) { float k = max(1, win.y / 1080); float2 q = pos / (k * 1.15) + float2(hash(float2(win.w, 1.7)), hash(float2(win.w, 5.1))) * 256; float n = rnd.SampleLevel(wrap, q / 256, 0).r + rnd.SampleLevel(wrap, (q.yx * .53 + 91) / 256, 0).g - 1, y = dot(o, float3(.3, .59, .11)); o += n * on.w * .17 * (.30 + 2.8 * y * (1 - y)); }
  return o + grain(pos, win.w) / 255;
}
float3 sharp(Texture2D<float4> x, float2 uv, float2 size) {
  float2 p = uv * size - .5, i = floor(p), f = p - i, f2 = f * f, f3 = f2 * f; float2 w0 = -.5 * f3 + f2 - .5 * f, w1 = 1.5 * f3 - 2.5 * f2 + 1, w2 = -1.5 * f3 + 2 * f2 + .5 * f, w3 = .5 * f3 - .5 * f2; float2 w12 = w1 + w2, o = w2 / w12; float2 one = float2(m0.w, m1.w), t0 = (i - .5) * one, t3 = (i + 2.5) * one, t12 = (i + .5 + o) * one;
  float4 r = x.SampleLevel(lin, float2(t12.x, t0.y), 0) * w12.x * w0.y + x.SampleLevel(lin, float2(t0.x, t12.y), 0) * w0.x * w12.y + x.SampleLevel(lin, t12, 0) * w12.x * w12.y + x.SampleLevel(lin, float2(t3.x, t12.y), 0) * w3.x * w12.y + x.SampleLevel(lin, float2(t12.x, t3.y), 0) * w12.x * w3.y; float k = w12.x * w0.y + w0.x * w12.y + w12.x * w12.y + w3.x * w12.y + w12.x * w3.y; return max(r.rgb / k, 0);
}
float sharpY(Texture2D<float> x, float2 uv, float2 size) {
  float2 p = uv * size - .5, i = floor(p), f = p - i, f2 = f * f, f3 = f2 * f; float2 w0 = -.5 * f3 + f2 - .5 * f, w1 = 1.5 * f3 - 2.5 * f2 + 1, w2 = -1.5 * f3 + 2 * f2 + .5 * f, w3 = .5 * f3 - .5 * f2; float2 w12 = w1 + w2, o = w2 / w12; float2 one = float2(m0.w, m1.w), t0 = (i - .5) * one, t3 = (i + 2.5) * one, t12 = (i + .5 + o) * one;
  float r = x.SampleLevel(lin, float2(t12.x, t0.y), 0) * w12.x * w0.y + x.SampleLevel(lin, float2(t0.x, t12.y), 0) * w0.x * w12.y + x.SampleLevel(lin, t12, 0) * w12.x * w12.y + x.SampleLevel(lin, float2(t3.x, t12.y), 0) * w3.x * w12.y + x.SampleLevel(lin, float2(t12.x, t3.y), 0) * w12.x * w3.y; float k = w12.x * w0.y + w0.x * w12.y + w12.x * w12.y + w3.x * w12.y + w12.x * w3.y; return r / k;
}

/* ---- films ---- */
float3 rgb(float y, float2 c) {
  float4 q = float4(y, c, 1); float3 o = saturate(float3(dot(y0_, q), dot(y1_, q), dot(y2_, q)));
  [branch] if (yuv.z < .5) return toLinQ(o);
  if (yuv.z < 1.5) { float3 e = pow(o, 1 / 78.84375); o = pow(max(e - .8359375, 0) / (18.8515625 - 18.6875 * e), 1 / .1593017578) * 10000 / 203; } else { o = o <= .5 ? o * o / 3 : (exp((o - .55991073) / .17883277) + .28466892) / 12; o *= pow(max(dot(o, float3(.2627, .678, .0593)), 1e-5), .2) * 1000 / 203; }
  o = max(mul(float3x3(1.6605, -.5876, -.0728, -.1246, 1.1329, -.0083, -.0182, -.1006, 1.1187), o), 0); float l = lum(o), k = l <= .7 ? 1 : (.7 + .3 * (1 - exp(-(l - .7) / .6))) / l; return o * k;
}
float2 inFilm(float2 s) { s = saturate(s); if (yuv.w > 2.5) s = float2(1 - s.y, s.x); else if (yuv.w > 1.5) s = 1 - s; else if (yuv.w > .5) s = float2(s.y, 1 - s.x); return area.xy + s * area.zw; }
float lightOf(Texture2D<float> x, float2 q) { [branch] if (src.z > .5) return sharpY(x, q, src.xy); return x.SampleLevel(lin, q, 0); }
float3 film(float2 s) {
  float2 q = inFilm(s); uint n = (uint)join.w; float3 a = rgb(lightOf(ya0, q), ca0.SampleLevel(lin, q, 0));
  [branch] if (n & 1) a = lerp(a, rgb(ya1.SampleLevel(lin, q, 0), ca1.SampleLevel(lin, q, 0)), join.y);
  [branch] if (n & 2) { float3 b = rgb(lightOf(yb0, q), cb0_.SampleLevel(lin, q, 0)); [branch] if (n & 4) b = lerp(b, rgb(yb1.SampleLevel(lin, q, 0), cb1_.SampleLevel(lin, q, 0)), join.z); a = lerp(a, b, join.x); }
  return a;
}
/* branches, not ?: -- that one works out all three ways and throws two away */
float3 photo(float2 s) { [branch] if (src.z > 1.5) return round_(pic, s, src.xy); [branch] if (src.z > .5) return sharp(pic, s, src.xy); return pic.SampleLevel(lin, s, 0).rgb; }

/* ---- the picture itself moves ----
   fieldT: shift x y, how much of a mirror, where the mirror looks (times how much); flowT: two shifts that take turns; turnT: whose turn it is (times how much), how much, glitter */
float2 backTo(float2 s) { return (s - crop.xy) / crop.zw; }
/* sparks of light on water: small and sharp, each has its own moment, most where the water is bright */
float sparks(float2 s, float much, float d) {
  float2 p = float2(s.x * src.x / src.y, s.y); float o = 0; for (int i = 0; i < 2; i++) { float2 g = i ? float2(118, 300) : float2(64, 170), c = p * g + i * 7.3, id = floor(c), f = c - id - .5; float h = hash(id + i * 17), h2 = hash(id + 91), q = saturate(sin(win.z * (1.2 + 2.6 * h2) + h * 43)); q *= q; q *= q; q *= q; float2 e = (f - (float2(h2, hash(id + 33)) - .5) * .55) / (float2(.20, .16) * (.75 + .9 * d)); o += q * exp(-dot(e, e)) * (h > .35 ? 1 : 0); }
  float l = lum(small_.SampleLevel(lin, s, 0).rgb); return o * much * (.12 + 1.5 * saturate(l * 1.5 - .12)) * 5.5;
}
/* what flows is taken plainly: it is on its way, and two of it are laid over each other anyhow */
float3 photoQ(float2 s) { return pic.SampleLevel(lin, s, 0).rgb; }
#define MOVED(name, FROM, QUICK) float3 name(float2 s, out float glint) { \
  glint = 0; [branch] if (on.x < .5) return FROM(s); float2 f = backTo(s); float4 F = fieldT.SampleLevel(lin, f, 0), G = turnT.SampleLevel(lin, f, 0); s += F.xy; float3 c; \
  [branch] if (G.y > .003) { float4 D = flowT.SampleLevel(lin, f, 0); float w0 = saturate(G.x / G.y), w1 = 1 - w0; float3 a = 0, b = 0, m = small_.SampleLevel(lin, s, 0).rgb; [branch] if (w0 > .004) a = QUICK(s + D.xy); else a = m; [branch] if (w1 > .004) b = QUICK(s + D.zw); else b = m; /* two pictures laid over each other lose life where they differ in small things: it is given back there, and nowhere else */ float da = lum(abs(a - b)), dm = lum(abs(a - m)) + lum(abs(b - m)); float k_ = lerp(1, 1 / sqrt(w0 * w0 + w1 * w1), saturate(da / (dm + .004)) * smoothstep(.16, .03, da)); c = max(m + ((a - m) * w0 + (b - m) * w1) * k_, 0); } else c = FROM(s); \
  [branch] if (F.z > .003) { float y = F.w / F.z; float3 r = small_.SampleLevel(lin, float2(s.x + F.x * 5, y), 0).rgb * .35 + QUICK(float2(s.x + F.x * 3, y)) * .65; c = lerp(c, r * .92, saturate(F.z)); } \
  [branch] if (G.z > .004) glint = sparks(s - F.xy, G.z, saturate(G.w / G.z)); return c; }
MOVED(movedPhoto, photo, photoQ)
MOVED(movedFilm, film, film)
/* what is painted, shown over the picture while it is worked on */
float3 marked(float3 c, float2 s, float2 pos) {
  float4 q = sheetT.SampleLevel(lin, s, 0); float k = q.r; c = lerp(c, lerp(c * .62, acc_(), .34), saturate(k * 1.25)); float e = fwidth(k); [branch] if (e > 1e-5) c = lerp(c, acc_(), saturate(1.6 - abs(k - .5) / e) * .85);
  [branch] if (l7.x > 1.5) { /* small strokes that run the way it flows */ float px = max(1, win.y / 1080), cell = 26 * px; float2 id = floor(pos / cell), m = (id + .5) * cell; float2 sm = s + (m - pos) / win.xy * crop.zw; float4 z = sheetT.SampleLevel(lin, sm, 0); float2 d = (z.gb * 255 - 128) / 127; float L = length(d); [branch] if (L > .12 && z.r > .12) { d /= L; float2 r = pos - m; float u = dot(r, d) / px, w = abs(dot(r, float2(-d.y, d.x))) / px; float run = frac(l7.y * .55 + hash(id) * .7) * 30 - 15; float t = u - run; float b = smoothstep(1.5, .6, w) * smoothstep(-13, 0, t) * smoothstep(1.2, 0, t) * smoothstep(13, 9, abs(u)); c = lerp(c, 1, b * .95); } }
  return c;
}
/* what is not wanted is not even compiled in. The names that end in h leave the last step to the card: a third of the work */
#define LAST(name, FROM, MOVE, BENDS, MOVES, RICH, HARD) float4 name(V v) : SV_Target { Bend b; b.uv = v.uv; b.glint = 0; if (BENDS) b = bend(v.uv); float gl = 0; float2 s = BENDS ? place(b.uv) : crop.xy + b.uv * crop.zw; float3 c = finish(MOVES ? MOVE(s, gl) : FROM(s), v.uv, v.pos.xy, b.glint + gl, BENDS || MOVES, RICH, HARD); [branch] if (RICH && l7.x > .5) c = marked(c, s, v.pos.xy); return float4(c, 1); }
LAST(ps_photo, photo, movedPhoto, true, true, true, false)
LAST(ps_photo0, photo, movedPhoto, false, false, false, false) LAST(ps_photo0h, photo, movedPhoto, false, false, false, true)
LAST(ps_photo1, photo, movedPhoto, true, false, false, false) LAST(ps_photo1h, photo, movedPhoto, true, false, false, true)
LAST(ps_photo2, photo, movedPhoto, false, true, false, false) LAST(ps_photo2h, photo, movedPhoto, false, true, false, true)
LAST(ps_photo3, photo, movedPhoto, false, false, true, false)
/* the camera moves through the picture: how far each point is shifted by its depth is smooth, so it is worked out at half the size (ps_where) and only looked up here */
float2 ps_where(V v) : SV_Target { return place(v.uv) - (crop.xy + v.uv * crop.zw); }
float4 rideOf(V v, uniform bool MOVES, uniform bool RICH, uniform bool HARD) { float gl = 0; float2 s = crop.xy + v.uv * crop.zw + tmpT.SampleLevel(lin, v.uv, 0).xy; float3 c = finish(MOVES ? movedPhoto(s, gl) : photo(s), v.uv, v.pos.xy, gl, MOVES, RICH, HARD); return float4(c, 1); }
#define RIDE(name, M, R, H) float4 name(V v) : SV_Target { return rideOf(v, M, R, H); }
RIDE(ps_ride0, false, false, false) RIDE(ps_ride1, true, false, false) RIDE(ps_ride2, false, false, true) RIDE(ps_ride3, true, false, true) RIDE(ps_ride4, false, true, false) RIDE(ps_ride5, true, true, false)
LAST(ps_film, film, movedFilm, true, true, true, false)
LAST(ps_film0, film, movedFilm, false, false, false, false) LAST(ps_film0h, film, movedFilm, false, false, false, true)
/* the bare film, small, to be made soft */
float4 ps_bare(V v) : SV_Target { float2 d = 2 / win.xy; float3 c = 0; for (int i = 0; i < 4; i++) c += film(v.uv + (float2(i & 1, i >> 1) - .5) * d); return float4(c * .25, 1); }
float4 ps_less(V v) : SV_Target { float2 d = 1 / win.xy; float3 c = 0; for (int i = 0; i < 16; i++) c += pic.SampleLevel(lin, v.uv + (float2(i & 3, i >> 2) - 1.5) * d, 0).rgb; return float4(c / 16, 1); }
float4 ps_soft(V v) : SV_Target { float2 d = src.xy; float3 c = pic.SampleLevel(lin, v.uv, 0).rgb * .1964826; const float o[3] = {1.4117647, 3.2941176, 5.1764706}, w[3] = {.2969069, .0944704, .0103814}; for (int i = 0; i < 3; i++) c += (pic.SampleLevel(lin, v.uv + d * o[i], 0).rgb + pic.SampleLevel(lin, v.uv - d * o[i], 0).rgb) * w[i]; return float4(c, 1); }

/* how the painted places move, worked out small: drawn once for each such layer, added up */
struct Three { float4 f : SV_Target0; float4 d : SV_Target1; float4 g : SV_Target2; };
Three ps_field(V v) {
  Three o; o.f = o.d = o.g = 0; float2 s = crop.xy + v.uv * crop.zw; float a = src.x / src.y, t = l4.w, much = l0.x, size = l0.y; uint kind = (uint)(l5.x + .5); float4 P = prepT.SampleLevel(lin, s, 0); float2 p = float2(s.x * a, s.y), one = float2(1 / a, 1);
  [branch] if (kind == 40) {
    float4 q = sheetT.SampleLevel(lin, s, 0); float mu = q.r; [branch] if (mu < .004) return o; float2 dir = (q.gb * 255 - 128) / 127; float L = length(dir); dir = L > .05 ? dir / max(L, 1) : float2(0, 0); float len = (.012 + .016 * much) * sqrt(size), v_ = .005 + .030 * much; float2 D = dir * len * mu * one; float ph = t * v_ / len + noise(p * 5) * .9 + noise(p * 13 + 7) * .25, p0 = frac(ph), p1 = frac(ph + .5), w0 = 1 - abs(2 * p0 - 1), k = smoothstep(0, .20, mu);
    o.d = float4(-D * (p0 - .5), -D * (p1 - .5)); o.g = float4(w0 * k, k, 0, 0); return o;
  }
  [branch] if (kind == 41) {
    /* held at its foot: the farther from it the more it gives; the wind comes in long gusts that run along */ float am = P.g; [branch] if (am < .004) return o; uint side = (uint)(l4.z + .5); bool lying = side > 1; float along = lying ? p.y : p.x, up = P.r; float k = 11 / size; float w = noise(float2(along * 1.6 / size - t * .42, 3.1)), gust = lerp(1, .25 + 1.5 * w * w * 1.6, l0.z); float turn = noise(p * 3.3) * 1.6, lag = up * 1.1;
    float x = .62 * sin(along * k - t * 1.55 + turn - lag) + .27 * sin(along * k * 2.17 - t * 2.63 + turn * 2.3 - lag * 1.6 + 1.7) + .13 * sin(along * k * 4.7 - t * 4.1 + turn * 4 - lag * 2 + .6); float lean = l0.z * (w - .42) * 1.1; float bend_ = pow(saturate(up), 1.55); float dx = am * bend_ * much * .030 * (x * gust + lean); float dy = -abs(dx) * abs(dx) * 4; o.f.xy = -(lying ? float2(dy, dx) : float2(dx, dy)) * one; return o;
  }
  float mu = P.g;
  [branch] if (kind == 42) {
    float H = max(l6.y - l6.x, .02), d = saturate((s.y - l6.x) / H); float z = 1 / (d * .85 + .10); float2 q = float2((p.x - .5 * a) * z * .9, z * 1.55) / (size * max(H, .12) * 1.6); float2 g = 0; float h = 0; float far = smoothstep(0, .10, d);
    [branch] if (mu > .003 || l0.w > 0) { for (int i = 0; i < 6; i++) { float an = 1.45 + .62 * sin(i * 2.3), k = 2.1 * pow(1.55, i); float2 dir = float2(cos(an), sin(an)); float ph = dot(q, dir) * k + t * (.55 + .28 * i) + i * 1.7 + 5.5 * noise(q * (.55 + .22 * i) + i * 3.1); float am = 1 / pow(1.42, i); g += dir * cos(ph) * am; h += sin(ph) * am; } }
    o.f.xy = g * float2(.0034, .0060) * one * much * 2 * mu * far * (.25 + d) * size; float re = mu * l0.w * lerp(.95, .45, d); float my = l6.x - (s.y - l6.x) * .92 + g.y * .012 * d * much * 2; o.f.zw = float2(re, re * max(my, .002)); float gl = mu * l0.z * far * (.30 + .70 * smoothstep(-.6, 1.2, h)) * smoothstep(.22, .62, noise(q * float2(.55, .40) + float2(t * .05, 8))); o.g.zw = float2(gl, gl * d); return o;
  }
  [branch] if (kind == 44) { [branch] if (mu < .004) return o; float2 q = p * float2(15, 8.5) / size; float2 n = float2(noise(q + float2(0, t * 1.25)) - .5, noise(q * 1.1 + float2(31, t * 1.45)) - .5), n2 = float2(noise(q * 2.3 + float2(9, t * 2.6)) - .5, noise(q * 2.4 + float2(51, t * 2.9)) - .5); o.f.xy = (n * float2(.0062, .0034) + n2 * float2(.0026, .0015)) * one * much * 1.7 * mu * size; return o; }
  return o;
}

/* 3: measured; then it is chosen how deep the thing stands: half is where the near things begin */
float nearAt(float2 s) { [branch] if (l5.z > 2.5) { float c = l2.x > 3.5 && l2.x < 5.5 ? l2.y : .5; return smoothstep(c - .055, c + .055, nearT.SampleLevel(lin, s, 0).r + .0001); } return l5.z > 1.5 ? nearT.SampleLevel(lin, s, 0).r : l5.z > .5 ? smoothstep(.40, .62, depthMap.SampleLevel(lin, s, 0)) : smoothstep(.45, .75, backTo(s).y); }
float areaOf(float2 uv, float2 s) {
  uint k = (uint)(l2.x + .5); float w = 1, soft = max(l2.z, .004); [branch] if (k == 1) w = smoothstep(l2.y + soft * .5, l2.y - soft * .5, uv.y); else if (k == 2) w = smoothstep(l2.y - soft * .5, l2.y + soft * .5, uv.y); else if (k == 3) { float2 d = (uv - l3.xy) * float2(win.x / win.y, 1); w = smoothstep(l2.y, l2.y * (1 - min(soft, .99)), length(d)); } else if (k == 4) w = nearAt(s); else if (k == 5) w = 1 - nearAt(s); else if (k == 6) w = l5.y > .5 ? sheetT.SampleLevel(lin, s, 0).r : 0; return l2.w > .5 ? 1 - w : w;
}

/* ---- rings on water: height and speed on a small grid, stepped 120 times a second ----
   l0: much, size, rain, how flat the water lies; bands: up to six things that fell or were drawn through it, from x y to x y, how hard, how wide */
float2 flat_(float y) { float p = l0.w, s = lerp(1, .40 + .60 * y, p); return float2(s, s * lerp(1, .38, p)); }
float4 ps_pond(V v) : SV_Target {
  float2 d = 1 / win.xy, uv = v.uv; float2 c = pic.SampleLevel(lin, uv, 0).rg; float e = pic.SampleLevel(lin, uv + float2(d.x, 0), 0).r, w = pic.SampleLevel(lin, uv - float2(d.x, 0), 0).r, n = pic.SampleLevel(lin, uv - float2(0, d.y), 0).r, s = pic.SampleLevel(lin, uv + float2(0, d.y), 0).r;
  float2 f = flat_(uv.y), k = .34 * f * f; float V_ = c.g + k.x * (e + w - 2 * c.r) + k.y * (n + s - 2 * c.r); float2 rim = min(uv, 1 - uv) * win.xy; V_ *= .9940 * lerp(.82, 1, saturate(min(rim.x, rim.y) / 9)); float h = c.r + V_; h = lerp(h, (e + w + n + s) * .25, .030) * .9990;
  float2 p = uv * win.xy; for (int i = 0; i < 6; i++) { float4 q = bands[i * 2], z = bands[i * 2 + 1]; [branch] if (z.x == 0) continue; float2 a = q.xy * win.xy, b = q.zw * win.xy, ab = b - a, ap = p - a; float2 D = (ap - ab * saturate(dot(ap, ab) / max(dot(ab, ab), 1e-4))) / max(flat_(q.y) * z.y, 1.35); float r2 = dot(D, D); h -= z.x * (1 - r2) * exp(-r2) * (z.z > .5 && dot(ap, ab) < 0 ? 0 : 1); /* a stroke goes on where the last one ended */ }
  return float4(h, V_, 0, 0);
}
float2 slopes(float2 uv) { float2 z = l6.zw, d = 1 / z; return 11 * float2(round_(tmpT, uv + float2(d.x, 0), z).r - round_(tmpT, uv - float2(d.x, 0), z).r, round_(tmpT, uv + float2(0, d.y), z).r - round_(tmpT, uv - float2(0, d.y), z).r); }
Three ps_touch(V v) { Three o; o.f = o.d = o.g = 0; float2 s = crop.xy + v.uv * crop.zw; float w = areaOf(v.uv, s); [branch] if (w < .003) return o; float2 g = slopes(v.uv); g /= 1 + length(g) * 1.2; o.f.xy = -g * w * l0.x * .024 * float2(src.y / src.x, 1); return o; }
/* ---- every layer that lies over the picture becomes: what is under it times m, plus a. So any number of them is one ---- */
struct Two { float4 m : SV_Target0; float4 a : SV_Target1; };
/* through a wet window: misted glass, clear where water ran, and in each drop the view upside down */
void pane(float4 A, float2 uv, float much, float3 mean, inout float3 m, inout float3 add) {
  float a = win.x / win.y, cover = saturate(A.w), wet = saturate(-A.z * 3); float2 n = A.xy / max(cover, .02); float3 fog = round_(small_, crop.xy + uv * crop.zw, para.zw); float hazy = saturate(.35 + .75 * much), k = 1 - hazy * (1 - wet * .92); m = k; add = lerp(fog, fog * .86 + mean * .10 + .004, .7) * (1 - k);
  [branch] if (cover > .004) { float r = length(n); float2 look_ = saturate(uv - n * float2(.17 / a * 1.5, .21) + float2(0, -.02)); float3 in_ = small_.SampleLevel(lin, crop.xy + look_ * crop.zw, 0).rgb * 1.10; in_ *= (1 - .80 * smoothstep(.60, 1.02, r)) * (1.02 + .42 * n.y); in_ += mean * .05 * smoothstep(.2, .9, n.y); m *= 1 - cover; add = add * (1 - cover) + in_ * cover; }
}
/* K: which kind, when it is known beforehand: then only that one is compiled in. 0: any */
Two layOf(V v, uniform uint K, uniform bool REST /* as it is where nothing flies just now */) {
  Two o; o.m = 1; o.a = float4(0, 0, 0, 1); float2 uv = v.uv, s = place(uv); float w = areaOf(uv, s); uint kind = K ? K : (uint)(l5.x + .5); [branch] if (w < .003) return o;
  float t = l4.w, a = win.x / win.y, much = l0.x; float3 mean = float3(air.zw, water.z), b = small_.SampleLevel(lin, s, 0).rgb * day.rgb; float l = lum(b); float3 m = 1, c = 0, lit = lerp(1, saturate(mean / max(max(mean.r, max(mean.g, mean.b)), .02)), .45); float up = .25 + .75 * day.w;
  [branch] if (kind == 46) { /* the side of a ring that looks at the light shines, the other one is dark */ float2 g = slopes(uv); g /= 1 + length(g) * 1.1; float q = dot(g, float2(-.42, -.90)); m = 1 + clamp(q, -.8, 1.2) * .62 * much; c = lit * (.03 + .55 * l + .10 * up) * pow(saturate(q * 1.15 - .10), 2) * much * 1.6; }
  else if (kind == 43) {
    /* a light that lives: it breathes, flickers like a flame, stutters like a tube, or is a town of windows */ float4 P = prepT.SampleLevel(lin, s, 0); float k = P.g, f; uint face = (uint)(l4.z + .5); float2 p = float2(s.x * src.x / src.y, s.y);
    [branch] if (face == 0) f = .5 + .5 * sin(t * 1.15 + .35 * sin(t * .43)); else if (face == 1) { float n = noise(float2(t * 3.1, 2)) * .55 + noise(float2(t * 8.3, 7)) * .30 + noise(float2(t * 19, 13)) * .15; f = saturate(.30 + 1.05 * n + .10 * (noise(p * 6 + float2(0, t * 1.7)) - .5)); } else if (face == 2) { float q = floor(t / 7.0), u = frac(t / 7.0) * 7, h = hash(float2(q, 3)), z = u - 5 * h; float st = z > 0 && z < .9 ? step(.45, hash(float2(floor(z * 17), q))) : 1; f = .86 * st + .10 * sin(t * 90) * .3 + .10; } else { float2 id = floor(p * float2(74, 58)); float h = hash(id), T = 9 + 26 * hash(id + 5), u = frac(t / T + h); f = h < .30 ? 1 : smoothstep(0, .02, u) * smoothstep(.62 + .3 * h, .60 + .3 * h, u); }
    float low_ = face == 3 ? .10 : lerp(lerp(1, face == 0 ? .74 : face == 1 ? .60 : .34, much), 1, (face == 2 ? .3 : .8) * smoothstep(.40, 1.0, l)), top = face == 3 ? 1.12 : 1 + 1.15 * much; m = lerp(1, lerp(low_, top, f), k * (face == 3 ? saturate(much * 1.6) : 1)); float3 own = lerp(b / max(lum(b), .02) * min(lum(b), .8), .55, .15); c = own * P.b * f * l0.z * much * (face == 3 ? .35 : 1.1); }
  else if (kind == 45) {
    float4 P = prepT.SampleLevel(lin, s, 0); float k = P.a; float2 p = float2(s.x * src.x / src.y, s.y); float2x2 R = turn_(l3.w * .5); p = mul(p, R); float2 q = p * float2(8.5, 3.0) / l0.y; float w1 = noise(q * .55 + float2(3, t * .16)); float2 q2 = q + float2((w1 - .5) * 2.4, t * .40); float n = fbm(q2), n2 = fbm(q2 * float2(1.7, 1.35) + float2((n - .5) * 2.6 + 9, t * .27)); float thread = pow(saturate(1 - abs(2 * n - 1) * 1.15), 2.6); float d = saturate(thread * smoothstep(.22, .70, n2) * 1.1 + .30 * smoothstep(.42, .85, n2)) * k * (1 - .60 * P.g) * (.45 + 1.35 * much); d = saturate(d) * .85; float3 tone = lerp(mean, .34 + .5 * l, .55) * (.55 + .9 * up); m = 1 - d * .85; c = tone * d; }
  else {
    float4 A = (REST ? 0 : airT.SampleLevel(lin, uv, 0)); float g2 = 0, glow = 0; [branch] if (kind == 1 && lamp.x > 0) { float wa = wallAspect(); float2 g = onWall(uv); glow = lampAt(float2(g.x * wa, g.y), wa, g2); }
    [branch] if (kind == 5) { pane(A, uv, much, mean, m, c); c += lit * max(A.z, 0) * (.05 + .55 * up); }
    else if (kind == 4) { float3 mc = lit * (mean * 1.5 + .035); float k = A.x * much * .85; [branch] if (l5.z > 2.5) k *= lerp(.30, 1.22, sqrt(1 - depthMap.SampleLevel(lin, s, 0))); /* it thickens with distance */ float3 veil_ = b * .55 + mc * .5; float3 z = step(mc, veil_); m = lerp(1, z * .55, k); c = lerp(mc, mc * .5, z) * k; }
    else if (kind == 48) { m *= 1 - saturate(A.a); c = A.rgb; }
    else if (kind == 1 || kind == 61) c = A.rgb * (.22 + 1.05 * saturate(l * 2 + glow * .6));
    else if (kind == 12) { float up_ = smoothstep(.80, .22, uv.y), dark = smoothstep(.30, .02, l), far = l5.z > 1.5 ? 1 - nearAt(s) : src.w > .5 ? smoothstep(.52, .26, depthMap.SampleLevel(lin, crop.xy + uv * crop.zw, 0)) : 1; c = A.rgb * up_ * dark * far; }
    else if (kind == 11) { float k = tmpT.SampleLevel(lin, uv, 0).r; c = lit * float3(1.06, 1, .90) * k * (.040 + .13 * up + .55 * l) * much * 1.35 + A.rgb * (.10 + 1.6 * k); }
    else if (kind == 8) { c = A.rgb; float2 e = float2((uv.x - .5) * 1.1, 1 - uv.y); c += float3(1, .27, .05) * exp(-e.y * 5.2 - e.x * e.x * 2.2) * (.05 + .30 * l) * much * (.92 + .08 * sin(t * 2.7) * sin(t * 1.9 + 1)); }
    else if (kind == 7 || kind == 13) c = A.rgb;
    else if (kind == 24) { /* the lights end where the ground begins; a bright sky outshines them */ float hz = max(l0.z, .05); c = airT.SampleLevel(lin, float2(uv.x, saturate(uv.y / hz)), 0).rgb * smoothstep(hz + .01, hz - .16, uv.y) * smoothstep(0, .25, much) * (.35 + 1.45 * much) * lerp(1, .50, smoothstep(.10, .60, l * col.x * col.x)) / clamp(col.x, .3, 1); }
    else if (kind == 25) { m = 1 - saturate(A.a); c = A.rgb + b * A.a * .05; }
    else if (kind >= 14) {
      /* what glows also lights the picture round it */ float3 g = 0; float2 u = placed(uv, kind), q = float2((u.x - .5) * a, u.y);
      if (kind == 15) { q.y -= .74; g = float3(.35, .70, 1.15) * exp(-dot(q * float2(1.5, 2.7), q * float2(1.5, 2.7))) * .75; } else if (kind == 18) g = float3(.18, .55, 1.25) * exp(-(1 - u.y) / (.14 + .9 * pow(abs(u.x - .5) * 2, 2.4)) * 1.1) * .95; else if (kind == 19) { float2 e = min(uv, 1 - uv) * float2(a, 1); g = float3(.45, .60, 1.3) * exp(-min(e.x, e.y) * 7) * .45; } else if (kind == 20) { q.y -= .47; g = float3(1.25, .48, .12) * exp(-abs(length(q) - .345 * beat.z) * 5.5) * 1.25 * beat.z; } else if (kind == 23) { q = float2((uv.x - beat.w) * a, uv.y - .28); g = float3(1.1, .85, .62) * beat.z * exp(-dot(q, q) * 1.5) * 1.1; }
      g = lerp(g, lum(g) * l1.rgb, l1.w); m = 1; [branch] if (kind == 21) { float px = max(2, round(win.y * l7.z / 540)); float row = frac(v.pos.y * l7.z / (px * 2)); m *= 1 - .13 * much * smoothstep(.42, .58, row) * smoothstep(1.0, .92, row); m *= lerp(1, clamp(l * float3(.62, 1.08, 1.16) / max(b, .015), 0, 2.5), .30 * much); }
      m *= (1 + g * (.35 + .65 * much)) * (1 - saturate(A.a)); c = A.rgb; }
    else {
      [branch] if (kind == 3) m *= 1 - .14 * much; [branch] if (kind == 6) { float top = smoothstep(1.05, -.1, uv.y); m *= 1 - much * (.30 + .16 * top); m *= lerp(1, clamp(l * float3(.80, .92, 1.12) / max(b, .015), 0, 2.5), .28 * much); float2 e = float2((uv.x - beat.w) * a * .62, uv.y * .9 + .1); float f = beat.z * much; float2 p = float2(uv.x * a, uv.y); m *= 1 + f * (.55 + 1.5 * exp(-dot(e, e) * 1.7)); c += float3(.62, .74, 1) * f * (.010 + .085 * exp(-dot(e, e) * 2.6) * (.6 + .8 * noise(p * 1.7 + 30))) * (.35 + up); l *= lum(m); }
      [branch] if (kind == 3 || kind == 6) A.rgb = lerp(A.rgb, A.a * l * .52, smoothstep(.16, .46, l)); else if (kind == 2) A.rgb = max(A.rgb, A.a * saturate(l * 1.12 + .07));
      float lk = .72 + .55 * saturate(l * 1.6) + (kind == 6 ? 1.3 * beat.z : 0); m *= 1 - saturate(A.a); c = c * (1 - saturate(A.a)) + A.rgb * lk; }
  }
  [branch] if (l1.w > 0) c = lerp(c, lum(c) * l1.rgb, l1.w);
  uint bl = (uint)(l3.z + .5); float cover_ = 1 - saturate(lum(m)); [branch] if (bl == 1) m = max(m, 1); else if (bl == 2) { m = 1 - saturate(c) * .85; c *= .85; } else if (bl == 3) { m = min(m, 1) * (1 - saturate(lum(c) * 1.6 + cover_) * .75); c = 0; }
  m = lerp(1, m, w); c *= w; o.m = float4(m, 1); o.a = float4(c, lum(m)); return o;
}
Two ps_lay(V v) { return layOf(v, 0, false); }

/* ---- things that stand in the picture: drawn last, only where they are, at the full sharpness of the screen ---- */
struct Q { float4 pos : SV_Position; float2 uv : TEXCOORD0; float2 q : TEXCOORD1; };
Q vs_quad(uint i : SV_VertexID) { static const float2 k[6] = {{0, 0}, {1, 0}, {0, 1}, {0, 1}, {1, 0}, {1, 1}}; Q o; o.q = k[i]; o.uv = l6.xy + k[i] * l6.zw; [branch] if (l3.w != 0) { float2 m = l6.xy + l6.zw * .5, d = (k[i] - .5) * l6.zw * float2(win.x / win.y, 1); float si, co; sincos(l3.w, si, co); o.uv = m + float2(d.x * co - d.y * si, d.x * si + d.y * co) / float2(win.x / win.y, 1); } o.pos = float4(o.uv * float2(2, -2) + float2(-1, 1), 0, 1); return o; }
/* the same weather lies over it as over the picture */
float4 ink_(float3 c, float k, float2 uv, float shade) { [branch] if (on.y > 0) c = c * mulT.SampleLevel(lin, uv, 0).rgb + addT.SampleLevel(lin, uv, 0).rgb * .5; c *= min(col.x, 1.15); float al = k + shade * (1 - k); return float4(saturate(toS(c)) * k, al); }
float4 ps_text(Q v) : SV_Target { float2 z = thingT.SampleLevel(lin, v.q, 0).rg; float w = areaOf(v.uv, place(v.uv)) * l0.x; float3 c = lerp(float3(.93, .94, .96), l1.rgb * .8 + .1, l1.w); return ink_(c, z.r * w, v.uv, z.g * w * .55); }
/* a picture with holes, already multiplied by what is there; its smaller ones make its shadow and its glow */
Texture2D pictT : register(t23);
float4 pictSoft(float2 q, float level, float2 size) { float2 e = exp2(level) / size * .8; float4 s = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) s += pictT.SampleLevel(lin, q + float2(i, j) * e, level) * (2 - abs(i)) * (2 - abs(j)); return s / 16; }
float4 ps_pict(Q v) : SV_Target {
  float2 q = v.q, size; pictT.GetDimensions(size.x, size.y); float4 z = pictT.Sample(lin, q); float w = areaOf(v.uv, place(v.uv)) * l0.x, shade = 0; float4 g = 0; float lv = log2(max(size.x, size.y) * .013); [branch] if (l0.z > .004) shade = pictSoft(q - float2(0, .018), lv, size).a * .55 + pictSoft(q - float2(0, .030), lv + 1.2, size).a * .45; [branch] if (l0.w > .004) g = pictSoft(q, lv, size) * .55 + pictSoft(q, lv + 1, size) * .55 + pictSoft(q, lv + 2, size) * .6; float2 e = min(q, 1 - q); g *= smoothstep(0, .06, min(e.x, e.y));
  float3 c = z.a > .003 ? z.rgb / z.a : 0; c = lerp(c, lum(c) * l1.rgb, l1.w); g.rgb = lerp(g.rgb, (g.a * .25 + lum(g.rgb)) * l1.rgb, l1.w); float4 o = ink_(c, z.a * w, v.uv, shade * w * l0.z * .75); float k = saturate(g.a * .62) * l0.w * w * (1 - z.a); float3 lit = g.rgb / max(g.a, .001); lit = lit / max(max(lit.r, max(lit.g, lit.b)), .05); o.rgb = o.rgb * (1 - k * .5) + toS(lerp(lit, 1, .15)) * k; o.a = 1 - (1 - o.a) * (1 - k * .62); return o;
}
float bandAt(float x) { x = saturate(x) * 47; uint i = (uint)x, j = min(i + 1, 47); float f = x - i; f = f * f * (3 - 2 * f); return lerp(bands[i >> 2][i & 3], bands[j >> 2][j & 3], f); }
float round2(float2 p, float2 b, float r) { float2 d = abs(p) - b + r; return length(max(d, 0)) + min(max(d.x, d.y), 0) - r; }
float4 ps_music(Q v) : SV_Target {
  /* q: heights of the screen from the middle; what is loud grows, what is quiet nearly lies down */
  float px = 1 / win.y, R = l0.y, t = l4.w; float2 q = (v.uv - l4.xy) * float2(win.x / win.y, 1); uint face = (uint)(l4.z + .5); float k = 0, soft = 0; float3 c = lerp(float3(.93, .94, .96), l1.rgb * .85 + .08, l1.w);
  [branch] if (face == 0) { float n = 61, st = .0098 * R, x = q.x / st, id = clamp(round(x), -(n - 1) / 2, (n - 1) / 2), u = abs(id) / ((n - 1) / 2); float h = bandAt(u * .92) * (1 - .55 * u * u), hw = st * .27; float d = round2(float2(q.x - id * st, q.y), float2(hw, max(hw, h * .085 * R)), hw); k = smoothstep(px * .7, -px * .7, d) * (1 - .75 * u * u) * (.40 + .60 * saturate(h * 1.6)); soft = exp(-max(d, 0) * 90 / R) * h * .10; }
  else if (face == 1) { float r = length(q), an = atan2(q.x, -q.y), n = 120, r0 = .115 * R * (1 + .05 * bandAt(.03)); float st = 2 * PI / n, id = round(an / st), u = abs(id) / (n / 2); float h = bandAt(.04 + u * .86) * (1 - .25 * u); float aa = an - id * st; float2 e = float2(r * sin(aa), r * cos(aa) - r0 - .010 * R); float hw = r0 * st * .24; float H = max(hw, h * .055 * R); float d = round2(e - float2(0, H), float2(hw, H), hw); k = smoothstep(px * .7, -px * .7, d) * (.45 + .55 * saturate(h * 1.6)); float ring_ = ln(r - r0, .0010 * R, px); k = max(k, ring_ * .55); soft = exp(-abs(r - r0) * 26 / R) * bandAt(.03) * .10; }
  else { float W = .52 * R, x = q.x / W; [branch] if (abs(x) < 1) { float env = pow(saturate(1 - x * x), 2); for (int i = 0; i < 3; i++) { float b = bandAt(.06 + i * .22) * .8 + bandAt(.14 + i * .22) * .5; float y = (sin(x * (5.1 + i * 2.3) + t * (1.1 + .35 * i) + i * 2) * .6 + sin(x * (9.7 + i * 3.1) - t * (1.7 + .3 * i) + i) * .4) * env * b * .120 * R; float y2 = (sin((x + .004) * (5.1 + i * 2.3) + t * (1.1 + .35 * i) + i * 2) * .6 + sin((x + .004) * (9.7 + i * 3.1) - t * (1.7 + .3 * i) + i) * .4) * env * b * .120 * R; float sl = (y2 - y) / (.004 * W); float d = abs(q.y - y) / sqrt(1 + sl * sl); float line_ = ln(d, .00105, px); k = 1 - (1 - k) * (1 - line_ * env * (i == 0 ? .95 : i == 1 ? .55 : .34)); soft += exp(-d * 60 / R) * env * b * .05; } } }
  float w = areaOf(v.uv, place(v.uv)) * l0.x; k = saturate(k); float4 o = ink_(c, k * w, v.uv, 0); o.rgb += c * soft * w * (1 - k); return o;
}

/* ---- from one wallpaper to the next: pic is the old one, small_ the new one, both as they stand on the screen ---- */
float4 ps_copy(V v) : SV_Target { return float4(pic.SampleLevel(lin, v.uv, 0).rgb, 1); }
float4 ps_turn(V v) : SV_Target {
  float k = l0.x, a = win.x / win.y, seed = l0.z; float2 uv = v.uv, p = float2(uv.x * a, uv.y); uint how = (uint)(l5.x + .5); float e = k * k * (3 - 2 * k);
  [branch] if (how == 1) { /* a long light walks across; behind it lies the new one */ float2 d = normalize(float2(1, .32)); float x = dot(p, d) / (a * d.x + d.y) , w = .22; float f = e * (1 + 2 * w) - w; float n = (noise(p * 2.1 + seed) - .5) * .05; float z = (x + n - f) / w; float m = smoothstep(.5, -.5, z); float2 sh = d * float2(1 / a, 1) * .012 * exp(-z * z * 5); float3 c = lerp(toLin(pic.SampleLevel(lin, uv + sh, 0).rgb), toLin(small_.SampleLevel(lin, uv - sh, 0).rgb), m); float g = exp(-z * z * 9) * smoothstep(0, .12, k) * smoothstep(1, .88, k); c = c * (1 + g * .9) + g * .035; float q = max(c.r, max(c.g, c.b)); if (q > 1) c = lerp(c / q, 1, saturate((q - 1) * .18)); return float4(toS(c) + grain(v.pos.xy, seed) / 255, 1); }
  [branch] if (how == 2) { /* the new one spreads like ink in water */ float2 c0 = float2(a * (.32 + .36 * frac(seed * .37)), .36 + .28 * frac(seed * .61)); float2 q = p - c0; float n = fbm(p * 2.3 + seed), n2 = fbm(p * 5.7 + n * 1.7 + seed * 2); float r = length(q) + (n - .5) * .62 + (n2 - .5) * .20; float R = e * (length(float2(a, 1)) * .66 + .42) - .20; float z = (r - R) / .12; float m = smoothstep(1, -.55, z); float edge = exp(-z * z * 3) * .5 * smoothstep(1, .8, k); float2 sh = normalize(q + 1e-4) * float2(1 / a, 1) * edge * .022; float3 o = pic.SampleLevel(lin, uv + sh, 0).rgb; o *= 1 - edge * .35; float3 w = small_.SampleLevel(lin, uv - sh * .7, 0).rgb; return float4(lerp(o, w, m) + grain(v.pos.xy, seed) / 255, 1); }
  [branch] if (how == 3) { /* we go through the old one into the new one */ float2 q = uv - .5; float z0 = 1 + .34 * e, z1 = 1 + .10 * (1 - e) * (1 - e); float3 o = 0, w = 0; float j = ign_(v.pos.xy); float bl = .030 * sin(PI * k); [loop] for (int i = 0; i < 5; i++) { float r = 1 - bl * (i + j) / 5; o += pic.SampleLevel(lin, .5 + q / z0 * r, 0).rgb; w += small_.SampleLevel(lin, .5 + q / z1 * r, 0).rgb; } float d = dot(q, q); float m = smoothstep(0, 1, saturate(e * 1.5 - .25 - (d - .15) * .5)); return float4(lerp(o, w, m) / 5 + grain(v.pos.xy, seed) / 255, 1); }
  /* one melts into the other, the light places first */ float3 o = pic.SampleLevel(lin, uv, 0).rgb, w = small_.SampleLevel(lin, uv, 0).rgb; float l = dot(w, float3(.3, .59, .11)); float m = smoothstep(0, 1, saturate(e * 1.35 - .35 * (1 - l) + (.175 * (1 - l)) * 0)); m = lerp(m, e, .5); m = k >= 1 ? 1 : m; return float4(toS(lerp(toLin(o), toLin(w), m)) + grain(v.pos.xy, seed) / 255, 1);
}
/* ---- a soft scene, with or without drops on the glass. The scene is small and blurred, so its colours are worked out once at its own size (ps_ground); on the display only the points under a drop or a wet trail need all of it again (ps_glass), the others are one look into that small picture ---- */
float3 seen(float4 A, float2 uv, uniform bool WET) {
  float3 S = shadeT.SampleLevel(lin, uv, 0).rgb, c = pic.SampleLevel(lin, place(uv), 0).rgb * day.rgb; c = c * S.r + lampC.rgb * (S.g * (.4 + lum(c)));
  [branch] if (l5.x > 4.5) { float3 mean = float3(air.zw, water.z), m = 1, a = 0; pane(A, uv, l0.x, mean, m, a); if (WET) a += lerp(1, saturate(mean / max(max(mean.r, max(mean.g, mean.b)), .02)), .45) * max(A.z, 0) * (.05 + .55 * (.25 + .75 * day.w)); c = c * m + a; }
  c = max(float3(dot(m0.xyz, c), dot(m1.xyz, c), dot(m2.xyz, c)), 0) * S.b; float h = max(c.r, max(c.g, c.b)); [branch] if (h > 1) { float r = 1 / h; c = lerp(c * r, 1, saturate((h - 1) * .18)); }
  float3 o = toS(c); [branch] if (on.z > 0) o = lut.SampleLevel(lin, saturate(o) * (31 / 32.0) + .5 / 32, 0).rgb; return o;
}
float4 ps_ground(V v) : SV_Target { return float4(seen(0, v.uv, false), 1); }
float4 ps_glass(V v) : SV_Target { float4 A = airT.SampleLevel(lin, v.uv, 0); float3 o; [branch] if (max(A.w, abs(A.z)) < .001) o = tmpT.SampleLevel(lin, v.uv, 0).rgb; else o = seen(A, v.uv, true); return float4(o + grain(v.pos.xy, win.w) / 255, 1); }
/* ---- two sheets: the picture stands on one, drawn once and as fine as the display; what moves over it stands on this one, clear everywhere else. The compositor lays them together as they are written for the screen (it knows nothing of light), so for every point it is worked out what the picture there says now (B) and what it shall say (T): B * (1 - a) + c = T ---- */
Texture2D<float4> shade0T : register(t25); /* lamp and corners as they are on the lower sheet */
float3 told(float3 c, float3 S, float glint, float3 m, float3 a) {
  c *= day.rgb; float l = lum(c); c = c * S.r + lampC.rgb * (S.g * (.4 + l)); c += glint * (float3(air.zw, water.z) * 1.4 + .05) * (.3 + 2.2 * l); c = c * m + a; c = max(float3(dot(m0.xyz, c), dot(m1.xyz, c), dot(m2.xyz, c)), 0) * S.b;
  float h = max(c.r, max(c.g, c.b)); [branch] if (h > 1) { float r = 1 / h; c = lerp(c * r, 1, saturate((h - 1) * .18)); } float3 o = toS(c); [branch] if (on.z > 0) o = lut.SampleLevel(lin, saturate(o) * (31 / 32.0) + .5 / 32, 0).rgb; return saturate(o);
}
float4 liveOf(V v, uniform int K /* a single layer is worked out right here, K as above; -1: they are in two surfaces already, or there is none */) {
  float2 uv = v.uv, s = crop.xy + uv * crop.zw; float3 S = shadeT.SampleLevel(lin, uv, 0).rgb, S0 = shade0T.SampleLevel(lin, uv, 0).rgb, m = 1, a = 0, n = 1, b = 0; if (K >= 0) { /* what of it stands still is on the lower sheet: where nothing flies there is nothing to do */ const bool still = K == 1 || K == 2 || K == 3 || K == 5 || K == 7 || K == 9 || K == 10 || K == 12 || K == 13; [branch] if (still && on.x < .5) { float4 A = abs(airT.SampleLevel(lin, uv, 0)); float3 g = abs(S - S0); if (max(max(max(A.r, A.g), max(A.b, A.a)), max(g.r, max(g.g, g.b)) * .5) < .0008) return 0; } Two z = layOf(v, (uint)K, false); m = z.m.rgb; a = z.a.rgb; if (still) { Two y = layOf(v, (uint)K, true); n = y.m.rgb; b = y.a.rgb; } } else [branch] if (on.y > 0) { m = mulT.SampleLevel(lin, uv, 0).rgb; a = addT.SampleLevel(lin, uv, 0).rgb; }
  float w = 0, glint = 0; [branch] if (on.x > .5) { float4 F = fieldT.SampleLevel(lin, uv, 0), G = turnT.SampleLevel(lin, uv, 0); w = saturate(max(length(F.xy * win.xy) * 1.5, max(max(F.z, G.y), G.z) * 24)); }
  float3 d = max(abs(n - m), abs(a - b)), e = abs(S - S0); [branch] if (max(max(d.r, max(d.g, d.b)), max(e.r, max(e.g, e.b))) < .0012 && w < .002) return 0;
  float3 P = pic.SampleLevel(lin, s, log2(max(1, src.y * crop.w / win.y))).rgb, C = P; [branch] if (w >= .002) { float3 q = movedPhoto(s, glint); C = lerp(P, q, saturate(w * 4)); }
  float3 T = told(C, S, glint, m, a), B = told(P, S0, 0, n, b); float3 r = (T + .004) / (B + .004); float k = saturate(lum(m) * S.r / max(lum(n) * S0.r, .05)) * pow(max(lum(T) + .01, 1e-4) / (lum(B) + .01), -1.4); k = saturate(min(k, min(r.r, min(r.g, r.b)))) * (1 - w);
  float3 c = T - B * k; return float4(max(c + grain(v.pos.xy, win.w) / 255 * saturate((1 - k) * 60 + lum(c) * 200), 0), 1 - k);
}
float4 ps_live(V v) : SV_Target { return liveOf(v, -1); }
#define OVER(name, K) float4 name(V v) : SV_Target { return liveOf(v, K); }
OVER(ps_over0, 0) OVER(ps_over1, 1) OVER(ps_over2, 2) OVER(ps_over3, 3) OVER(ps_over4, 4) OVER(ps_over5, 5) OVER(ps_over6, 6) OVER(ps_over7, 7) OVER(ps_over8, 8) OVER(ps_over9, 9) OVER(ps_over10, 10) OVER(ps_over11, 11) OVER(ps_over12, 12) OVER(ps_over13, 13)
#define LAY(name, K) Two name(V v) { return layOf(v, K, false); }
/* the same for what goes into two surfaces */ LAY(ps_lay1, 1) LAY(ps_lay2, 2) LAY(ps_lay3, 3) LAY(ps_lay4, 4) LAY(ps_lay5, 5) LAY(ps_lay7, 7) LAY(ps_lay8, 8) LAY(ps_lay9, 9) LAY(ps_lay10, 10) LAY(ps_lay12, 12) LAY(ps_lay13, 13) LAY(ps_lay43, 43) LAY(ps_lay45, 45) LAY(ps_lay46, 46)
