/* The sky that lives in the tiles of the clock and the weather. Nothing here is a picture: the light of the air, clouds with a body, hills, the sea,
   rain and snow are worked out for each point anew. Kept are only a small block of noise, the light of the air and the clouds of a moment ago.
   Lengths on the tile are units (1/96 inch before scaling), lengths in the world kilometres; y goes up in the world, down on the tile. */
cbuffer K : register(b0) {
  float2 pic; float s, t;         /* the picture in points; points to a unit; seconds */
  float2 of; float corner, sea;   /* where the tile begins in the picture; its corner */
  float2 box; float2 eye;         /* the tile; where the view goes straight ahead: the middle, the horizon */
  float far_, wet, fog, snow;     /* how narrow the view is, in units */
  float4 orb;                     /* the sun or the moon: where it stands on the tile, how large, how bright its face */
  float3 way; float halo;         /* the way to it */
  float3 beam; float cover;       /* the way its light comes from */
  float3 shine; float thick;      /* its light on the clouds */
  float3 above; float haze;       /* the light from all the sky, and from below */
  float3 below; float dusk;
  float3 night; float stars;
  float4 slab;                    /* the clouds: where they begin and end, how flat, how torn */
  float2 drift; float grow, fresh;
  float2 late; float2 grid;       /* how far they went since their last picture; its size */
  float4 flash;                   /* lightning inside of them: where on the tile, how far, how bright */
  float4 row[4];                  /* the hills, from far to near: where, how high, how wide, which */
  float4 near_;                   /* the colour of the nearest land; how much mist lies between */
  float4 mist_;                   /* the colour of the far air above the ground; the turn of the noise */
  float4 word[6];                 /* where words stand: middle, half of the size */
  float4 dim_;                    /* how bright it may be behind them; how large the trees are; 1: a picture that is only kept, without the edge of the tile */
  float4 moon;                    /* its light side: x, z; how much there is; tilt */
  float4 sunface;                 /* the colour of its face */
  float4 wood;                    /* the colour of the trees; how grey the light is under a closed sky */
  float4 white_;                  /* the colour of the snow on the ground; how much of it */
  float4 warm;                    /* what the low sun adds to the mist under it */
  float4 orb_;                    /* the light around it */
  float4 wave;                    /* the sea: how high the eye is, how rough, its own colour in one number, how deep the night */
};
Texture3D<float4> vol : register(t0); Texture2DArray<float4> lut : register(t1); Texture2D<float4> veil_ : register(t2); Texture2D<float> glow_ : register(t3); Texture2D<float4> beads : register(t4); Texture2D<float4> ground_ : register(t6); Texture2D<float4> soft_ : register(t7); Texture3D<float2> swell : register(t8); Texture2D<float4> kept : register(t9);
struct Mote { float4 a, b; }; StructuredBuffer<Mote> motes : register(t5);
SamplerState wrap : register(s0); SamplerState edge : register(s1); RWTexture3D<unorm float4> cut : register(u0); RWTexture3D<snorm float2> cut2 : register(u1);
static const float PI = 3.14159265;

/* ---- the block of noise: 64 x 64 x 64, without a seam ---- */
uint3 mixed(uint3 v) { v = v * 1664525u + 1013904223u; v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y; v ^= v >> 16; v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y; return v; }
float3 any3(int3 c, int per, uint seed) { c = ((c % per) + per) % per; return float3(mixed(uint3(c) + seed * uint3(131u, 1031u, 8191u)) & 0xffffffu) / 16777215.0; }
float slope(float3 p, int per, uint seed) { /* gradient noise, -1..1 */
  int3 i = (int3)floor(p); float3 f = p - i, u = f * f * f * (f * (f * 6 - 15) + 10); float v[8];
  for (int k = 0; k < 8; k++) { int3 o = int3(k & 1, (k >> 1) & 1, k >> 2); v[k] = dot(any3(i + o, per, seed) * 2 - 1, f - o); }
  return lerp(lerp(lerp(v[0], v[1], u.x), lerp(v[2], v[3], u.x), u.y), lerp(lerp(v[4], v[5], u.x), lerp(v[6], v[7], u.x), u.y), u.z);
}
float cells(float3 p, int per, uint seed) { /* 1 in the middle of a cell, 0 between them */
  int3 i = (int3)floor(p); float3 f = p - i; float m = 9; for (int z = -1; z <= 1; z++) for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { int3 o = int3(x, y, z); float3 d = o + any3(i + o, per, seed) - f; m = min(m, dot(d, d)); } return saturate(1 - sqrt(m));
}
float slopes(float3 p, int per, uint seed, int n) { float v = 0, a = 1, all = 0; for (int i = 0; i < n; i++) { v += a * slope(p * per, per, seed + i); all += a; a *= .5; per *= 2; } return v / all; }
float cells3(float3 p, int per, uint seed) { return cells(p * per, per, seed) * .625 + cells(p * per * 2, per * 2, seed + 1) * .25 + cells(p * per * 4, per * 4, seed + 2) * .125; }
float span_(float v, float a, float b, float c, float d) { return c + (v - a) / (b - a) * (d - c); }
[numthreads(4, 4, 4)] void noise(uint3 at : SV_DispatchThreadID) {
  float3 p = (at + .5) / 64; float w = cells3(p, 4, 11u), g = slopes(p, 4, 23u, 4) * 1.5 + .5;
  float puff = saturate(span_(saturate(g), 0, 1, w * .75, 1)); /* round like cells, joined like smoke */
  float a = slopes(p, 5, 71u, 3); const float e = 1.0 / 64; cut[at] = saturate(float4(puff, cells3(p, 8, 41u), slopes(p, 3, 57u, 4) * 1.35 + .5, a * 1.35 + .5));
  /* and how steep the last of them is: the waves of the sea */ cut2[at] = clamp(float2(slopes(p + float3(e, 0, 0), 5, 71u, 3) - a, slopes(p + float3(0, 0, e), 5, 71u, 3) - a) * (1.35 * 64 / 12), -1, 1);
}

/* ---- the view ---- */
float4 full(uint i : SV_VertexID) : SV_Position { return float4(i & 1 ? 1 : -1, i & 2 ? -1 : 1, 0, 1); }
float3 look(float2 p) { return normalize(float3((p.x - eye.x) / far_, (eye.y - p.y) / far_, 1)); }
float2 onto(float3 d) { return float2(eye.x + d.x / d.z * far_, eye.y - d.y / d.z * far_); }
float round_(float m, float g) { float q = 1 + g * g - 2 * g * m; return (1 - g * g) / (q * sqrt(q)); } /* Henyey and Greenstein, 1 on the average */
float3 air(float3 d) { /* the light of the air; what the haze does around the sun is added where it is drawn */
  float2 a = d.xz / max(length(d.xz), 1e-4), b = way.xz / max(length(way.xz), 1e-4); float2 uv = sqrt(float2(acos(clamp(dot(a, b), -1, 1)) / PI, min(1, asin(saturate(d.y)) * 1.65 / (PI / 2)))); uv = uv * float2(47, 31) / float2(48, 32) + .5 / float2(48, 32);
  float m = dot(d, way); float3 c = lut.SampleLevel(edge, float3(uv, 0), 0).rgb + lut.SampleLevel(edge, float3(uv, 1), 0).rgb * (round_(m, .74) / (4 * PI) * .72); c = lerp(c, dot(c, float3(.2126, .7152, .0722)) * float3(.88, 1, 1.16), wood.w); return c + night * (.42 + .58 * exp(-max(d.y, 0) * 3.2));
}

/* ---- the clouds ---- */
float wide(float3 q) { return vol.SampleLevel(wrap, float3(q.x * (2 / 36.0), grow * .31, q.z * (2 / 36.0)), 0).b; } /* where they gather */
/* how much cloud a number of the noise makes. h: 0 at their foot, 1 at their head; c: how covered the sky is just there */
float shape(float n, float h, float c) { const float form = saturate(h / .09) * saturate((1 - h) / lerp(.85, .35, slab.z)); return c > .01 ? saturate((n * form - (1 - c)) / c) * c : 0; }
float3 tint() { return shine / max(max(shine.r, max(shine.g, shine.b)), 1e-4); }
/* where the clouds of this place stood when their picture was made. v: the way there, not of length one */
float2 blown(float3 v) { float H = slab.x + .3 * (slab.y - slab.x), z = H / max(v.y / v.z, .012); float2 q = float2(v.x / v.z * z + late.x, z + late.y); return float2(eye.x + far_ * q.x / q.y, eye.y - far_ * H / q.y) / box; }
float4 clouds(float2 u) { /* smooth between the points of the small picture */
  float2 q = u * grid - .5, f = frac(q); q -= f; float2 w0 = f * (-.5 + f * (1 - .5 * f)), w1 = 1 + f * f * (-2.5 + 1.5 * f), w2 = f * (.5 + f * (2 - 1.5 * f)), w3 = f * f * (-.5 + .5 * f), w12 = w1 + w2, p0 = (q - .5) / grid, p1 = (q + .5 + w2 / w12) / grid, p3 = (q + 2.5) / grid;
  float a = w12.x * w0.y, b = w0.x * w12.y, c = w12.x * w12.y, d = w3.x * w12.y, e = w12.x * w3.y; return max((veil_.SampleLevel(edge, float2(p1.x, p0.y), 0) * a + veil_.SampleLevel(edge, float2(p0.x, p1.y), 0) * b + veil_.SampleLevel(edge, p1, 0) * c + veil_.SampleLevel(edge, float2(p3.x, p1.y), 0) * d + veil_.SampleLevel(edge, float2(p1.x, p3.y), 0) * e) / (a + b + c + d + e), 0);
}
struct Veil { float4 c : SV_Target0; float g : SV_Target1; };
Veil veil(float4 pos : SV_Position) {
  Veil o; float2 p = pos.xy / grid * box; float3 d = look(float2(p.x, min(p.y, eye.y - 1.9))); float2 u = blown(d); bool had = fresh < 1 && u.x > 0 && u.x < 1 && u.y > 0 && u.y < 1; float4 c0 = 0; float g0 = 0; [branch] if (had) { c0 = clouds(u); g0 = glow_.SampleLevel(edge, u, 0); /* every other field of points is worked out anew, the rest only goes along */ if (wave.z > 0 && ((((uint)pos.x >> 4) + ((uint)pos.y >> 4) + (uint)mist_.w) & 1)) { o.c = c0; o.g = g0; return o; } }
  float3 light0 = air(d), C = 0; float T = 1, fl = 0, m = dot(d, way);
  /* the highest ones are ice: thin, drawn out, always bright */ { float2 w = d.xz * (9 / max(d.y, .05)) * .021 + drift * .012; float f = vol.SampleLevel(wrap, float3(w.x * .55, .17 + grow * .08, w.y * 2.1 + w.x * .5), 0).a, f2 = vol.SampleLevel(wrap, float3(w.x * 3.2 + f * .5, .57, w.y * 9 + w.x * 2), 0).a; light0 += (shine * (.16 + .10 * round_(m, .6)) + above * .35) * (smoothstep(.50, .80, f) * (.35 + .65 * f2) * smoothstep(.05, .22, d.y) * .42 * (1 - wood.w)); }
  float2 far0 = p - orb.xy; const float gap = .34 * (1 - wood.w) * exp(-dot(far0, far0) / (orb.z * orb.z * 7)); /* they leave the sun and the moon a little room */
  float t0 = slab.x / d.y, t1 = min(slab.y / d.y, t0 + 9); [branch] if (cover > .01 && t0 < 34) {
    const int N = 14; float st = (t1 - t0) / N, x = t0 + st * frac(52.9829189 * frac(dot(pos.xy + 5.588238 * mist_.w, float2(.06711056, .00583715)))), seen = 0, where = 0; const float sigma = thick; float3 ph = float3(.62 * round_(m, .62) + .38 * round_(m, -.22), .65 * round_(m, .36) + .35 * round_(m, -.12), 1); ph /= 1 + ph * .13;
    /* the card waits long for each thing it reads from the noise: whatever does not depend on another is asked for at once */
    [loop] for (int i = 0; i < N && T > .02; i++, x += st) {
      float3 q = d * x; const float h = saturate((q.y - slab.x) / (slab.y - slab.x)); q.xz += drift; const float gather = wide(q), n = vol.SampleLevel(wrap, float3(q.x, q.y * 1.15 + grow, q.z) * (10 / 36.0), 0).r, c = saturate(cover - gap + (gather - .5) * .9 * (1 - slab.z * .55)), a0 = shape(n, h, c);
      [branch] if (a0 > 0) {
        const float near = saturate(1.6 - x * .45); const float3 bent = float3(q.x + q.z * .23, q.y + grow * 2, q.z - q.x * .23) * (50 / 36.0) + n * float3(.35, .2, .27), z0 = q + beam * .03, z1 = q + beam * .10, z2 = q + beam * .282, up = float3(z0.y, z1.y, z2.y), hs = (up - slab.x) / (slab.y - slab.x);
        float e = vol.SampleLevel(wrap, bent, 0).g; const float3 ns = float3(vol.SampleLevel(wrap, float3(z0.x, z0.y * 1.15 + grow, z0.z) * (10 / 36.0), 1).r, vol.SampleLevel(wrap, float3(z1.x, z1.y * 1.15 + grow, z1.z) * (10 / 36.0), 1).r, vol.SampleLevel(wrap, float3(z2.x, z2.y * 1.15 + grow, z2.z) * (10 / 36.0), 1).r);
        [branch] if (near > 0) e = lerp(e, vol.SampleLevel(wrap, bent.zxy * 2.3 + e * .16, 0).g, near * .42); const float fine = e; e = lerp(e, 1 - e, saturate(h * 6)) * slab.w * smoothstep(0, .16, a0); const float a = saturate((a0 - e) / (1 - e));
        [flatten] if (a > .001) { const float tau = sigma * dot(float3(shape(ns.x, hs.x, c), shape(ns.y, hs.y, c), shape(ns.z, hs.z, c)), float3(.05, .13, .338));
          float3 light = shine * (exp(-tau) * ph.x + .42 * exp(-tau * .30) * ph.y + .17 * exp(-tau * .08) * ph.z) + lerp(below, above, .25 + .75 * h) * ((.55 + .45 * h) * lerp(.68, 1, wood.w)); /* the small billows have a light and a dark side of their own */ light *= lerp(.66, 1.34, smoothstep(.12, .78, fine));
          const float k_ = exp(-a * sigma * st), w = T * (1 - k_); C += w * light; where += w * x; seen += w; const float3 far1 = d * x - flash.xyz; fl += w * exp(-dot(far1, far1) * .5) / (.20 + dot(far1, far1)); T *= k_; }
      }
    }
    if (seen > 0) { float k = exp(-pow(where / seen * haze, 1.5)); C = C * k + light0 * (1 - T) * (1 - k); fl *= k; }
  }
  o.c = float4(light0 * T + C, T); o.g = fl;
  /* rain that falls far away, in curtains */ [branch] if (wet > 0) { float r = vol.SampleLevel(wrap, float3(d.x / d.z * .34 + d.y * .16 + drift.x * .05, .3 + t * .003, .2), 0).b; o.c.rgb = lerp(o.c.rgb, light0 * float3(.62, .66, .72), wet * .62 * smoothstep(.40, .66, r) * smoothstep(.46, .04, d.y)); }
  /* the night: the Milky Way, and behind the hills the light of a town */ [branch] if (stars > 0) { float b = dot(d, normalize(float3(.62, .58, -.40))) + .10, n1 = vol.SampleLevel(wrap, d * .9 + .2, 0).a, n2 = vol.SampleLevel(wrap, d * 2.3 + .5, 0).a; o.c.rgb += float3(.80, .86, 1) * (.030 * stars * T * exp(-b * b * 26) * smoothstep(.30, .80, n1 * .6 + n2 * .4) * smoothstep(.02, .3, d.y)); if (sea < .5) o.c.rgb += float3(1, .60, .30) * (.050 * stars * (.35 + .65 * cover) * exp(-abs(p.x - box.x * .72) / 62) * exp(-(eye.y - p.y) / 24)); }
  /* shafts of light: how free the way to the sun is */ [branch] if (halo > .02 && moon.z < 1 && had) { float2 q0 = p / box, q1 = orb.xy / box; float g = 0, r = length(p - orb.xy) / orb.z, n = frac(52.9829189 * frac(dot(pos.yx + 7.13 * mist_.w, float2(.06711056, .00583715)))); [unroll] for (int j = 0; j < 5; j++) g += veil_.SampleLevel(edge, lerp(q0, q1, (j + n) / 5.5), 0).a; o.c.rgb += tint() * halo * .10 * (g / 5) * smoothstep(34, 2, r); }
  /* most of it is what was here a moment ago, moved with the wind */ if (had) { o.c = lerp(c0, o.c, fresh); o.g = lerp(g0, o.g, fresh); } return o;
}

/* ---- the sky with all that is in it ---- */
/* the face of the moon as everybody knows it: where its seas lie, x to the right, y up; the bright crater in the south with its rays */
float skin(float2 e) {
  static const float3 seas[14] = {{-.24, .52, .29}, {-.62, .30, .21}, {-.68, .04, .19}, {-.42, .00, .17}, {.27, .47, .18}, {.46, .16, .21}, {.80, .29, .095}, {.72, -.10, .14}, {.54, -.27, .085}, {-.26, -.33, .17}, {-.57, -.40, .11}, {.05, .22, .07}, {-.16, .86, .06}, {.14, .86, .06}};
  const float z = sqrt(saturate(1 - dot(e, e))); const float3 at = float3(e, z) * .31 + float3(.37, .61, .13); const float n = vol.SampleLevel(wrap, at, 0).g, k = vol.SampleLevel(wrap, at * 3.7, 0).g; float d = 9; [unroll] for (int i = 0; i < 14; i++) d = min(d, length(e - seas[i].xy) - seas[i].z); const float sea_ = smoothstep(.05, -.09, d + (n - .5) * .34 + (k - .5) * .10);
  const float2 t = e - float2(-.14, -.68); const float far_ = length(t), a = atan2(t.y, t.x), rays = pow(.5 + .5 * sin(a * 7 + 1.3), 5) * exp(-far_ * 2.1) * smoothstep(.05, .16, far_) * .17 + .20 * exp(-far_ * far_ * 260); const float2 c = e - float2(-.33, .17), c2 = e - float2(-.66, .40); return lerp(.92, .50, sea_) * (.90 + .20 * k) + rays + .22 * exp(-dot(c, c) * 420) + .18 * exp(-dot(c2, c2) * 700);
}
float3 face(float2 o, float r) { /* the moon: a ball lit from the side */
  float2 q = o / orb.z; float z = sqrt(saturate(1 - dot(q, q))); float2 e = float2(q.x * moon.w - q.y * sqrt(1 - moon.w * moon.w), q.x * sqrt(1 - moon.w * moon.w) + q.y * moon.w); float lit = smoothstep(-.10, .42, e.x * moon.x + z * moon.y); float a = skin(float2(e.x, -e.y)); return float3(1, .97, .90) * a * lit * (.72 + .28 * z) + float3(.030, .040, .062) * (.4 + .6 * a);
}
float3 sky(float2 p, float free, float shade_) {
  float2 u = blown(float3((p.x - eye.x) / far_, (eye.y - p.y) / far_, 1)); float4 v = clouds(u); float3 c = v.rgb; float2 o = p - orb.xy; float r = length(o), q = r / orb.z;
  [branch] if (orb.w > 0 && q < 1.6) { float low = saturate(dusk * 1.6), w = moon.z > 0 ? 1 / s : lerp(orb.z * .5, 1 / s, low), k = smoothstep(w, -w, r - orb.z * (moon.z > 0 ? 1 : lerp(.85, 1, low))) * lerp(.34 * (1 - wood.w), 1, smoothstep(.03, .60, v.a)) * orb_.w; if (moon.z > 0) c = lerp(c, c * .6 + face(o, r) * orb.w, k); else c = lerp(c, orb.w * lerp(sunface.rgb, float3(1, .96, .88), .55 * exp(-q * q * 2.2)) * (.45 + .55 * sqrt(saturate(1 - q * q))), k); }
  [branch] if (flash.w > 0) c += flash.w * float3(.72, .76, 1) * glow_.SampleLevel(edge, u, 0); /* the light that spreads in the eye */ return c + orb_.rgb * (free * (1 - .75 * shade_)) * (moon.z > 0 ? 1.5 * exp(-q * 1.15) + .42 / (1 + q * q * .42) + .09 * exp(-q * .20) : 3.2 * exp(-q * .95) + .52 / (1 + q * q * .19) + .10 * exp(-q * .13));
}

/* ---- the land ---- */
float crest(float x, float4 a) { x = x * a.z + a.w; return a.x - a.y * (.52 * sin(x) + .28 * sin(x * 2.13 + 1.7) + .14 * sin(x * 4.37 + .6) + .06 * sin(x * 9.1 + 2.2)); }
/* a chain of mountains or hills: broad shapes and on them always smaller ones */ float ridge(float x, float4 a, float rough) { float n = 0, k = 1, f = a.z; for (int i = 0; i < 5; i++) { n += (vol.SampleLevel(wrap, float3(x * f + a.w, .13 + i * .21, a.w * 3.1), 0).a - .5) * k; f *= 2.13; k *= rough; } return a.x - a.y * n * 2.2; }
/* how sharp the land is: behind wet glass not quite */ float edge_() { return s * lerp(1, .42, saturate(wet * 4)); }
float2 dice(float n) { return frac(sin(float2(n * 127.1, n * 311.7) + 3.1) * 43758.5453); }
float firs(float2 p, float4 a, float rough, float wide, float tall, float seed) { /* a wood on the ridge: how much of this point it fills */
  float f = 0, c0 = floor(p.x / wide); const float s_ = edge_(); for (int k = -2; k <= 2; k++) { float c = c0 + k; float2 h = dice(c + seed); float mid = (c + .5 + (h.x - .5) * .9) * wide, x = p.x - mid, up = tall * (.42 + .58 * h.y) * (.62 + .38 * dice(floor((c + seed) / 7) + 5).x), z = p.y - (ridge(mid, a, rough) + .6 - up); if (z < 0) continue; float tier = z / (tall * .16); float w = up * .25 * (z / max(up, .01)) * (.62 + .38 * frac(tier)) + .08 * tall * .1; f = max(f, saturate((w - abs(x)) * s_ + .5)); } return f;
}
float words(float2 p) { float m = 0; for (int i = 0; i < 6; i++) { float2 q = (p - word[i].xy) / max(word[i].zw, .1); m = 1 - (1 - m) * (1 - step(.1, word[i].z) * saturate(.25 + word[i].w / 46) * exp(-dot(q, q) * 1.9)); } return m; }
/* the mist has the light of the sky low down on this side */ float3 low_(float x) { return (mist_.rgb + warm.rgb * exp(-abs(x - orb.x) / 60)) * wave.w; }
/* what stands still is painted once and kept: hills, woods, islands; how much mist can lie there, and where the words stand */
struct Still { float4 c : SV_Target0; float4 g : SV_Target1; };
Still still_(float4 pos : SV_Position) {
  Still o; float2 p = (pos.xy - of) / s; float3 c = 0; float A = 0, M = 0, D = 0; if (sea > 0) { float y = crest(p.x, row[0]), k = saturate((p.y - y) * s + .5) * step(p.y, eye.y); c = lerp(mist_.rgb + warm.rgb * exp(-abs(p.x - orb.x) / 60), near_.rgb, .5); o.c = float4(sqrt(saturate(c)), k * .8); o.g = float4(0, words(p), 0, 0); return o; }
  const float u = dim_.y; float3 far1 = low_(p.x); for (int i = 0; i < 4; i++) { const float rough = i < 2 ? .56 : .42, z = i / 3.0; float4 a = row[i]; float y = ridge(p.x, a, rough), k = saturate((p.y - y) * edge_() + .5), f = i == 3 ? max(firs(p, a, rough, 2.7 * u, 10 * u, 31), firs(p, a, rough, 1.9 * u, 6.5 * u, 77)) : i == 2 ? firs(p, a, rough, 1.25 * u, 4.4 * u, 7) : 0; k = max(k, f); if (k <= 0) continue; float down = max(p.y - y, 0);
    /* far away it has the colour of the air; near at hand it is a dark wood, on which the light catches the tops */ float3 q = lerp(lerp(far1, above, .30), near_.rgb, i == 0 ? .30 : i == 1 ? .58 : i == 2 ? .86 : 1);
    if (i < 2) { float n = vol.SampleLevel(wrap, float3(p.x * .012 + i * .3, .4 + i * .21, p.y * .035 - p.x * .006), 0).a; q *= 1 + (n - .5) * .55; q = lerp(q, white_.rgb * (.55 + .9 * n), white_.w * .75); } else { float n = vol.SampleLevel(wrap, float3(p.x * .11, .2 + i * .3, p.y * .15), 0).g, n2 = vol.SampleLevel(wrap, float3(p.x * .010, .6, p.y * .03), 0).b; q *= lerp(1, (.62 + .85 * n) * (.70 + .6 * n2), .8); q = lerp(q, white_.rgb * (.35 + .65 * n), white_.w * (.30 + .45 * smoothstep(.35, .75, n))); }
    q += shine * (.018 * (.5 + 1.8 * exp(-abs(p.x - orb.x) / 55)) * exp(-down * .6) * z * (1 - white_.w)); /* below the wood the slope loses itself in the valley */ float m = i < 2 ? .30 + .5 * smoothstep(0, 16 * u, down) : i == 2 ? .10 + .55 * smoothstep(1, 12 * u, down) : .62 * smoothstep(6 * u, 26 * u, down) * smoothstep(74 * u, 34 * u, down); if (i == 3) q *= lerp(1, .72, smoothstep(10 * u, 60 * u, down)); c = lerp(c, q, A > 0 || k >= 1 ? k : 1); M = lerp(M, m, k); D = lerp(D, i == 0 ? .84 : i == 1 ? .70 : i == 2 ? .52 : .34 * smoothstep(60 * u, 0, down), k); A = 1 - (1 - A) * (1 - k); }
  o.c = float4(sqrt(saturate(c)), A); o.g = float4(M, words(p), D, 0); return o;
}

/* ---- the sea ---- */
float2 ripple(float2 w, float size, float sp, float lod) { return swell.SampleLevel(wrap, float3(w.x / size, t * sp, w.y / size), lod) * (12 / size); }
float3 water(float2 p, float free) {
  float3 d = look(float2(p.x, max(p.y, eye.y + .25))); float x = wave.x / -d.y; float2 w = d.xz * x; float step_ = x * x / (wave.x * far_ * s); /* so much of the sea is one point here */
  float2 g = 0; float left = 0; float sz[3] = {46, 17, 5.5}, am[3] = {1.5, .62, .24}; for (int i = 0; i < 3; i++) { float lod = max(0, log2(step_ * 64 / sz[i])); float k = saturate(1 - lod / 4.5); g += ripple(w * float2(.62, 1) + i * 7.3, sz[i], .05 + .045 * i, lod) * am[i] * k; left += (1 - k) * am[i]; }
  g *= wave.y; float3 n = normalize(float3(-g.x, 1, -g.y)), r = reflect(d, n); r.y = abs(r.y) + .004; r = normalize(r); float fr = .02 + .98 * pow(1 - saturate(dot(-d, n)), 5); /* the sky in it is the one above */ float3 c = veil_.SampleLevel(edge, blown(float3(r.xy, max(r.z, .15))), 0).rgb;
  float3 deep = above * float3(.03, .10, .14) + shine * float3(.004, .012, .016); c = lerp(deep, c * wave.w, saturate(fr * 1.15 + .04)); /* the way of light on the water */ float m = saturate(dot(r, way)), k = lerp(900, 130, saturate(left * .8)); float2 at = float2(p.x * .055, log(x) * 2.1); float line_ = vol.SampleLevel(wrap, float3(at.x, at.y, t * .06), 0).a * .6 + vol.SampleLevel(wrap, float3(at.x * 2.7 + .4, at.y * 2.3, t * .11), 0).a * .4; line_ = smoothstep(.40, .68, line_); return c + orb_.rgb * (free * lerp(.42, 1, dusk)) * (pow(m, k) * 7 + (pow(m, 70) * .62 + pow(m, 11) * .05) * (.12 + 1.5 * line_));
}

/* ---- what the eye sees of it; the card itself turns it into the numbers of the screen ---- */
float3 film(float3 c) { c = 1 - exp(-c * 1.35); float y = dot(c, float3(.2126, .7152, .0722)); c = max(0, y + (c - y) * (1.12 + .30 * saturate((c.b - c.r) * 3.5))); return c * c * (3 - 2 * c) * .35 + c * .65; }
float3 quiet(float3 c, float m) { /* behind the words it is a little darker, and what is very bright there more so; so wide and soft that nobody sees where it begins */ float y = dot(c, float3(.2126, .7152, .0722)); return c * lerp(1, lerp(float3(.54, .60, .69), float3(.71, .51, .50), saturate((c.r - c.b) * 2.2)), m) / (1 + m * max(0, y - dim_.x) * 3.8); }
/* only the sun and the moon themselves are not darkened */ float calm(float2 p, float m) { float2 o = p - orb.xy; return m * (1 - .94 * orb_.w * exp(-dot(o, o) / (orb.z * orb.z * 6))); }
float tile(float2 p) { float2 h = box / 2, q = abs(p - h) - h + corner; return saturate(.5 - (length(max(q, 0)) + min(max(q.x, q.y), 0) - corner) * s + dim_.z * 1e4); }
float4 done(float3 c, float2 at, float a) { c = saturate(c + (frac(52.9829189 * frac(dot(at + float2(0, 17), float2(.06711056, .00583715)))) - .5) / 255 * (2 * sqrt(c) + .08)); return float4(c * a * a, a); }
struct Full { float4 pos : SV_Position; nointerpolation float free : FREE; };
Full whole(uint i : SV_VertexID) { Full o; o.pos = float4(i & 1 ? 1 : -1, i & 2 ? -1 : 1, 0, 1); float a = 0; for (int k = 0; k < 9; k++) a += veil_.SampleLevel(edge, blown(look(orb.xy + float2(k % 3 - 1, k / 3 - 1) * orb.z * .7)), 0).a; o.free = a / 9; return o; }
/* drops on the glass: each is a small lens that shows all of the picture upside down */
struct Lens { float2 p, n; float in_; };
Lens lens(float2 p, float4 b, float wide) { Lens l; l.in_ = saturate((b.w - .40) / max(wide, .02) + .5); l.n = b.xy / max(b.w, .08); l.p = clamp(lerp(p + b.xy * 1.5, p - l.n * float2(44, 58), l.in_), 1, box - 1); return l; }
float3 lit(float3 c, Lens l) { /* upside down in it: bright below, dark above; a thin dark rim, a small light on its shoulder, a soft one across */ float r = length(l.n); float2 h = l.n - float2(-.34, -.46), g = l.n - float2(.12, .66); float3 d = c * (.74 + .62 * saturate(.5 + .60 * l.n.y)) * (1 - .62 * smoothstep(.70, 1.06, r)) + film(above * 3.6 + .02) * (smoothstep(.24, .05, length(h)) + .22 * smoothstep(.50, 0, length(g * float2(.55, 1.2)))); return lerp(c, d, l.in_); }
/* the weather: the sky over hills */
float4 view(Full i) : SV_Target {
  float2 p = (i.pos.xy - of) / s; float a = tile(p); if (a <= 0) return 0; const float2 u = i.pos.xy / pic; const float4 w = soft_.SampleLevel(edge, u, 0); float4 g = ground_.SampleLevel(edge, u, 0); float3 c = 0; g.rgb *= g.rgb;
  [branch] if (g.a < 1) c = sky(p, i.free, w.y); c = lerp(c, g.rgb, g.a);
  /* mist goes between the hills; when it is foggy it comes in banks and swallows them */ [branch] if (w.x > .004 || fog > 0) { float n = .5, n2 = .5; float3 far1 = low_(p.x); [branch] if (w.x > .004 || fog > .4) { n = vol.SampleLevel(wrap, float3(p.x * .0046 + t * .0021, .4 + p.y * .0016, p.y * .012 + t * .0008), 0).b; n2 = vol.SampleLevel(wrap, float3(p.x * .0083 - t * .0032, .7, p.y * .021 - t * .0011), 0).b; } c = lerp(c, far1, saturate(near_.w * (.1 + 1.1 * n + .5 * n2) * w.x));
  [branch] if (fog > 0) { /* the farther away, the more of it lies between; around the sun it glows */ float b = smoothstep(.32, .68, n * .62 + n2 * .38), up = p.y - row[2].x, deep = lerp(.95, w.z, g.a), k = deep * (.80 + .55 * b) * lerp(.74, 1, exp(min(up, 0) / 60)); c = lerp(c, far1 * lerp(1.12, 1.62, b) + orb_.rgb * (.30 * i.free + .10) * exp(-length(p - orb.xy) / 46), saturate(fog * k)); } }
  return done(quiet(film(c), calm(p, w.y)), i.pos.xy, a);
}
/* over it, more often than the clouds need it: the glass with its drops. Each of them shows all of the picture behind it */
float4 viewWet(float4 pos : SV_Position) : SV_Target {
  float2 p = (pos.xy - of) / s, u = pos.xy / pic; const float a = tile(p); const float4 b0 = beads.SampleLevel(edge, p / box, 0); const float wide = length(float2(ddx(b0.w), ddy(b0.w))); if (a <= 0) return 0; float3 c;
  [branch] if (abs(b0.x) + abs(b0.y) + b0.w > .006) { const Lens l = lens(p, b0, wide); c = lit(kept.SampleLevel(edge, (l.p * s + of) / pic, 0).rgb, l); } else c = kept.SampleLevel(edge, u, 0).rgb; return float4(c * a * a, a);
}
/* the clock: the sky over the sea */
float4 viewSea(Full i) : SV_Target {
  float2 p = (i.pos.xy - of) / s; float a = tile(p); if (a <= 0) return 0; float2 u = i.pos.xy / pic; float w = soft_.SampleLevel(edge, u, 0).y; float3 c;
  [branch] if (p.y < eye.y) { float4 g = ground_.SampleLevel(edge, u, 0); c = lerp(sky(p, i.free, w), g.rgb * g.rgb, g.a); } else { c = water(p, i.free); float k = saturate(1 - (p.y - eye.y) / 1.5); [branch] if (k > 0) c = lerp(c, sky(float2(p.x, eye.y - .3), i.free, w), k * .35); }
  return done(quiet(film(c), calm(p, w)), i.pos.xy, a);
}

/* ---- the drops themselves: a little field, round for one, flowing together for two ---- */
struct Bead { float4 pos : SV_Position; float2 uv : UV; nointerpolation float2 k : KIND; };
Bead bead(uint v : SV_VertexID, uint n : SV_InstanceID) { Mote m = motes[n]; Bead o; float2 q = float2(v & 1 ? 1 : -1, v & 2 ? 1 : -1); float2 p = m.a.xy + q * float2(m.a.z, m.a.z * m.b.y) * 1.7; o.uv = q; o.k = m.b.xw; p = p / box; o.pos = float4(p.x * 2 - 1, 1 - p.y * 2, 0, 1); return o; }
float4 round__(Bead i) : SV_Target { float r = length(i.uv); if (r >= 1) discard; if (i.k.x > .5) { float w = (r - .8) * 5; return float4(i.uv / max(r, .01) * exp(-w * w * 3) * i.k.y, 0, 0); } float w = 1 - r * r; w *= w; return float4(i.uv * 1.7 * w, 0, w); }

/* ---- small things: stars, rain, snow, lightning ---- */
struct Bit { float4 pos : SV_Position; float2 uv : UV; float2 p : AT; nointerpolation float4 c : LIGHT; nointerpolation float kind : KIND; };
Bit mote(uint v : SV_VertexID, uint n : SV_InstanceID) {
  Mote m = motes[n + (uint)wave.z]; Bit o; float2 q = float2(v & 1 ? 1 : -1, v & 2 ? 1 : -1), at = 0, X = float2(1, 0), Y = float2(0, 1); float kind = m.b.x; o.c = 0;
  if (kind < .5) { at = m.a.xy; float tw = 1 + .38 * sin(t * (2.1 + 3.1 * frac(m.a.w * 7.7)) + m.a.w * 40) * sin(t * (.9 + 1.7 * frac(m.a.w * 3.3)) + m.a.w * 90); float r = m.a.z * 2.2 + .5 / s; X *= r; Y *= r; o.c = float4(m.b.yzw * tw * stars, 0); }
  else if (kind < 1.5) { float z = m.a.z, L = lerp(7, 34, z * z), v_ = lerp(190, 620, z), H = box.y + L * 2, turns = m.a.y + t * v_ / H, k = floor(turns), sl = m.b.y; float y = (turns - k) * H - L, x = frac(m.a.x + k * .618034) * (box.x + 40) - 20; at = float2(x - sl * (y - box.y * .5), y); Y = normalize(float2(-sl, 1)); X = float2(Y.y, -Y.x) * (lerp(.30, .78, z) + .3 / s); Y *= L * .5; o.c = float4(above * 4.6 + .05, 1) * m.b.z; }
  else if (kind < 2.5) { float z = m.a.z, H = box.y + 16, v_ = lerp(9, 44, z * z), turns = m.a.y + t * v_ / H, k = floor(turns), y = (turns - k) * H - 8, x = frac(m.a.x + k * .618034 - t * m.b.y * v_ / box.x) * (box.x + 20) - 10; x += sin(t * (.5 + z) + m.a.w * 6.28) * lerp(1.5, 6, z) + sin(t * 1.7 * (.6 + z) + m.a.w * 17) * lerp(.4, 1.6, z); at = float2(x, y); float r = m.b.w + .5 / s; X *= r; Y *= r; o.c = float4(above * 6 + shine * .3 + .05, 1) * m.b.z; }
  else if (kind > 3.5) { /* a lamp in the hills */ at = m.a.xy; float tw = 1 + .16 * sin(t * 1.7 + m.a.w * 40) * sin(t * .7 + m.a.w * 11); X *= m.a.z * 9; Y *= m.a.z * 9; o.c = float4(m.b.yzw * tw * stars, 0); }
  else { float2 a = m.a.xy, b = m.b.yz, e = b - a; float L = length(e); at = (a + b) / 2; Y = e / max(L, .001); X = float2(Y.y, -Y.x) * m.a.z * 6; Y *= L / 2 + m.a.z * .5; o.c = float4(float3(.86, .88, 1) * m.a.w * flash.w, m.b.w); }
  o.p = at + X * q.x + Y * q.y; o.uv = q; o.kind = kind; float2 g = (o.p * s + of) / pic; o.pos = float4(g.x * 2 - 1, 1 - g.y * 2, 0, 1); return o;
}
float4 spark(Bit i) : SV_Target {
  float a = tile(i.p), r = length(i.uv); if (a <= 0) return 0; float3 c = i.c.rgb; float k = 1;
  if (i.kind < .5) { k = exp(-r * r * 11) + .05 * saturate(1 - r) * saturate(1 - r); float3 d = look(i.p); k *= pow(saturate(veil_.SampleLevel(edge, blown(d), 0).a), 2) * smoothstep(.0, .16, d.y); return float4(film(c * k) * a, 0); }
  if (i.kind < 1.5) { k = exp(-i.uv.x * i.uv.x * 3.5) * smoothstep(-1, .55, i.uv.y) * smoothstep(1, .8, i.uv.y); } else if (i.kind < 2.5) k = smoothstep(1, .15, r); else if (i.kind > 3.5) { float x = r * 9; k = exp(-x * x * .9) + .10 * exp(-x * .75) * saturate(1 - r); return float4(film(c * k) * a, 0); } else { float x = abs(i.uv.x) * 6; k = (exp(-x * x * 1.4) + .16 * exp(-x * .9)) * lerp(1, pow(saturate(i.uv.y * .5 + .5), 2.4), i.c.a); return float4(film(c * k) * a, 0); }
  k *= 1 - .55 * soft_.SampleLevel(edge, i.pos.xy / pic, 0).y; c = film(c / max(i.c.a, 1e-3)); return float4(c, 1) * (k * i.c.a * a);
}

/* ---- the signs of the forecast ----
   Small real clouds: each is worked out once, four times as large, with the same noise as those in the sky, and from then on only laid down.
   The sign of now moves: only its clouds are laid down, the rest is painted anew each time.
   Lengths are halves of a sign; x to the right, y up, z away from the eye. The colours are those of the screen. */
cbuffer S : register(b1) { float4 what; /* clouds: 0, 1, 2; what falls: 0, 1 drizzle, 2 rain, 3 much of it, 4 snow, 5 much snow; fog; a bolt */ float4 disc; /* the sun or the moon: where, how large, 1 sun, 2 moon */ float4 hour; /* 0 day, 1 night; how dark the clouds are; the side of the moon that is lit: x, z */ float4 sheet; /* how large the picture is; how much of it one half is; how low the sun stands: 0 high, 1 at the horizon; the moment, in seconds: 0 stands still */ float4 live_; /* how many points of the picture are one of the screen; 1: the clouds are there already; where the picture begins */ };
Texture2D<float4> made : register(t10); /* the clouds: the first one on the left, the one behind it on the right */
float smin(float a, float b, float k) { float h = max(k - abs(a - b), 0) / k; return min(a, b) - h * h * k * .25; }
/* a heap of balls with a flat foot, joined softly */
static const float4 heap[8] = {{-.56, -.17, 0, .28}, {-.21, .11, .04, .42}, {.25, .02, -.02, .36}, {.60, -.18, .02, .26}, {.03, -.14, -.16, .37}, {-.36, -.18, -.16, .28}, {.37, -.20, -.16, .26}, {-.02, .29, .06, .25}};
float heap_(float3 p, bool fine) {
  float d = 9; for (int i = 0; i < 8; i++) d = smin(d, length(p - heap[i].xyz) - heap[i].w, .08); d = -smin(-d, p.y + .43, .16);
  const float3 q = p * .34 + float3(.13, .37, .71); d += (.52 - vol.SampleLevel(wrap, q, 0).g) * .24; if (fine) d += (.5 - vol.SampleLevel(wrap, q * 2.6 + .4, 0).g) * .085; return d;
}
float heapAt(float3 p, bool fine) { return smoothstep(.02, -.10, heap_(p, fine)); }
/* one cloud: colour and how much of it. size: against the first; dark: 0 fair, 1 heavy with rain; sun_: where the light comes from; back: light through it from behind; spark_: lightning in it */
float4 puff(float2 p, float size, float dark, float3 sun_, float back, float spark_) {
  p /= size; if (abs(p.x) > 1.15 || p.y > .85 || p.y < -.72) return 0; const int N = 40; const float st = 1.7 / N, night_ = hour.x, low = sheet.z; float T = 1; float3 C = 0;
  const float3 key = lerp(lerp(float3(1.62, 1.55, 1.44), float3(1.95, 1.28, .84), low), float3(.56, .68, .98), night_) * lerp(1, .22, dark), up = lerp(lerp(float3(.46, .62, .90), float3(.44, .48, .84), low), float3(.15, .21, .38), night_) * lerp(1, .42, dark), down = lerp(lerp(float3(.20, .27, .41), float3(.19, .20, .38), low), float3(.045, .066, .14), night_) * lerp(1, .46, dark); const float3 behind_ = normalize(float3(disc.xy / size - p, .55));
  for (int i = 0; i < N && T > .01; i++) { const float3 q = float3(p, -.85 + (i + .5) * st); const float a = heapAt(q, true); if (a <= .003) continue; float t0 = 0, t1 = 0, l = .045; for (int k = 0; k < 6; k++) { t0 += heapAt(q + sun_ * l * (k + .5), false) * l; l *= 1.24; } if (back > 0) { for (int j = 0; j < 4; j++) t1 += heapAt(q + behind_ * (.05 + j * .10), false) * .10; }
    const float h = saturate((q.y + .42) / .9); float3 c = key * (exp(-t0 * 7.5) + .20 * exp(-t0 * 1.6)) + lerp(down, up, h) * (.45 + .55 * exp(-t0 * 3)); c += lerp(lerp(float3(1.7, 1.25, .66), float3(1.9, .92, .36), low), float3(.75, .88, 1.2) * .8, night_) * back * exp(-t1 * 6); const float3 e = q - float3(-.02, -.30, -.1); c += float3(.95, .92, 1.6) * spark_ * exp(-dot(e, e) * 9); const float k_ = 1 - exp(-a * 15 * st); C += T * k_ * c; T *= 1 - k_; }
  const float A = 1 - T; C = 1 - exp(-C / max(A, .001) * 1.28); const float a_ = smoothstep(.02, .92, A); return float4(pow(saturate(C), 1 / 2.2) * a_, a_);
}
/* how far the foot of the cloud reaches: for the soft shade around it */ float round2(float2 p, float size) { p /= size; float d = 9; for (int i = 0; i < 8; i++) d = min(d, length(p - heap[i].xy) - heap[i].w); return max(d, -.45 - p.y) * size; }
float4 lay(float4 o, float3 c, float a) { return float4(o.rgb * (1 - a) + c * a, 1 - (1 - o.a) * (1 - a)); } /* numbers of the screen, colour times cover */
float4 over_(float4 o, float4 c) { return float4(o.rgb * (1 - c.a) + c.rgb, 1 - (1 - o.a) * (1 - c.a)); }
float4 ready(float2 p, float side) { float4 c = 0; const float e = .5 * sheet.y / sheet.x; [unroll] for (int i = 0; i < 4; i++) { const float2 q = p + float2(i & 1 ? e : -e, i & 2 ? e : -e); c += .25 * made.SampleLevel(edge, float2((clamp(q.x / sheet.y * .5 + .5, .01, .99) + side) * .5, .5 - q.y / sheet.y * .5), 1); } return c; }
float stroke(float2 p, float2 a, float2 b, float w0, float w1) { const float2 e = b - a, d = p - a; const float k = saturate(dot(d, e) / dot(e, e)); return length(d - e * k) - lerp(w0, w1, k); }
float2 dice(float i, float k) { return frac(sin(float2(i * 12.98 + k, i * 78.23 + k * 1.7)) * 43758.5); }
float4 sign_(float4 pos : SV_Position) : SV_Target {
  const float2 at0 = pos.xy - live_.zw, p = float2(at0.x / sheet.x * 2 - 1, 1 - at0.y / sheet.x * 2) * sheet.y; const float px_ = live_.x * sheet.y / sheet.x; /* half a point of the screen */ const float2 far_ = abs(p) / sheet.y; const float inside_ = smoothstep(1, .72, max(far_.x, far_.y)); float4 o = 0; const float night_ = hour.x, sec = sheet.w, wave_ = sin(sec * .75);
  const bool low_ = what.y > 0 || what.z > 0 || what.w > 0; const float lift = low_ ? .34 : 0; const float2 main_ = float2(what.x > 1.5 ? -.11 : disc.w > 0 ? -.15 : 0, lift + (what.x > 1.5 ? -.11 : disc.w > 0 ? -.17 : 0)) + float2(.022 * wave_, 0); const float size1 = what.x > 1.5 ? 1.06 : 1.04; const float2 other = main_ + float2(.41 - .05 * wave_, .33); const float size2 = .74;
  /* the sun or the moon */ if (disc.w > 0) { const float2 q = p - disc.xy, side_ = sheet.y - abs(disc.xy); const float r = length(q), R_ = disc.z, room_ = smoothstep(min(side_.x, side_.y), R_, r), k = smoothstep(px_, -px_, r - R_), e = max(r - R_, 0) / R_;
    if (disc.w < 1.5) { const float a = atan2(q.y, q.x), rays = .5 + .5 * sin(a * 12 + sec * .55); /* a wide warm light with a hint of rays, gone before the picture ends */ o = lay(o, lerp(float3(1, .72, .24), float3(1, .50, .18), sheet.z), (.62 * exp(-e * 2.6) + (.18 + .12 * rays) * exp(-e * .9)) * room_ * (1 + .10 * wave_)); const float u = saturate(r / R_); o = lay(o, lerp(lerp(float3(1, .99, .88), float3(1, .73, .17), u * u * u * u), lerp(float3(1, .90, .62), float3(1, .47, .16), u * u * u), sheet.z) * lerp(1, float3(1, .96, .88), saturate(-q.y / R_)), k); }
    else { o = lay(o, float3(.62, .76, 1), .46 * exp(-e * 2.4) * room_); const float2 u = q / R_; const float z = sqrt(saturate(1 - dot(u, u))), light = smoothstep(-.05, .30, u.x * hour.z + u.y * .05 + z * hour.w); const float3 c = lerp(float3(.44, .53, .72), float3(1, 1, 1), saturate(skin(u) * 1.55 - .50)) * (.84 + .16 * z); o = lay(o, lerp(float3(.14, .19, .33), c, light), k * lerp(.50, 1, light)); } }
  /* a clear night has a few stars */ if (what.x < .5 && night_ > .5) { static const float3 st_[3] = {{-.84, .66, .23}, {.90, .38, .16}, {-.70, -.70, .14}}; for (int i = 0; i < 3; i++) { const float2 q = abs(p - st_[i].xy) / st_[i].z; const float d = sqrt(q.x + .02) + sqrt(q.y + .02); o = lay(o, float3(.93, .96, 1), saturate(smoothstep(1.06, .70, d) + .35 * exp(-dot(q, q) * 3)) * (i ? .8 : 1) * (.76 + .24 * cos(sec * 1.9 + i * 2.3)) * inside_); } }
  /* what falls lies behind the foot of the cloud, each on its own way down */ if (what.y > 0) { const bool snow = what.y > 3.5; const int n = snow ? (what.y < 4.5 ? 5 : 7) : what.y < 1.5 ? 5 : what.y < 2.5 ? 5 : 7; for (int i = 0; i < n; i++) { const float2 h = dice(i, snow ? 4.3 : 1.3); const float x = lerp(-.62, .62, (i + .5) / n), at = frac(i * .618 + (snow ? .075 : .30) + sec / (snow ? 5.5 : what.y < 1.5 ? 1.5 : 1.05)), seen = smoothstep(0, .06, at) * smoothstep(1, .92, at);
      if (!snow) { const float len = what.y < 1.5 ? .15 : .30 + .08 * what.y * h.x; const float2 a = float2(x + .10 - at * .13, lift - .46 - at * (what.y < 1.5 ? .62 : .46)), b = a + float2(-.25, -1) * len; const float d = stroke(p, a, b, .016, what.y < 1.5 ? .050 : .042), k = saturate(dot(p - a, b - a) / dot(b - a, b - a)); o = lay(o, lerp(float3(.50, .73, 1), float3(.93, .975, 1), k), smoothstep(px_, -px_, d) * lerp(.35, 1, k) * seen); }
      else { const float2 c = float2(x + .05 * sin(sec * 1.3 + h.x * 2 * PI), lift - .56 - at * .66), q = p - c; const float R_ = (i % 2 ? .145 : .185) * (.88 + .24 * h.y); /* six arms, each with two small twigs */ float a = atan2(q.y, q.x) + h.x * 2 + sec * (i % 2 ? .5 : -.4); a = abs(frac(a / (PI / 3) + .5) - .5) * (PI / 3); const float2 u = length(q) * float2(cos(a), sin(a)); const float d = min(stroke(u, 0, float2(R_, 0), .019, .017), stroke(u, float2(R_ * .52, 0), float2(R_ * .80, R_ * .30), .014, .012)); o = lay(o, float3(.80, .89, 1), .34 * exp(-dot(q, q) / (R_ * R_) * 1.4) * seen); o = lay(o, float3(1, 1, 1), smoothstep(px_ * 1.1, -px_ * .9, d) * seen); } } }
  /* the bolt: white in the middle, warm at the edge, with a light around it */ const float u_ = frac(sec / 4.6 + .5), strike = sec <= 0 ? 1 : .45 + .55 * max(smoothstep(.50, .52, u_) * smoothstep(.57, .53, u_), smoothstep(.58, .60, u_) * smoothstep(.90, .62, u_)); if (what.w > 0) { static const float2 v[7] = {{.13, -.10}, {-.29, -.74}, {-.05, -.72}, {-.21, -1.24}, {.33, -.55}, {.07, -.57}, {.38, -.10}}; const float2 q = p - float2(-.05, lift - .06); float d = dot(q - v[0], q - v[0]), sg = 1; for (int i = 0, j = 6; i < 7; j = i, i++) { const float2 e = v[j] - v[i], w = q - v[i], b = w - e * saturate(dot(w, e) / dot(e, e)); d = min(d, dot(b, b)); const bool3 c = bool3(q.y >= v[i].y, q.y < v[j].y, e.x * w.y > e.y * w.x); if (all(c) || !any(c)) sg = -sg; } d = sqrt(d) * sg - .012; o = lay(o, float3(1, .80, .34), .55 * exp(-max(d, 0) * 8) * inside_ * strike); o = lay(o, lerp(float3(1, .74, .16), float3(1, .98, .84), smoothstep(-.01, -.085, d)), smoothstep(px_, -px_, d) * lerp(.72, 1, strike)); }
  /* the clouds, with a soft shade around them, so that they stand out from any sky */ if (what.x > .5) { const float3 sun_ = normalize(float3(-.52, lerp(.80, .42, sheet.z), -.34)); float d = round2(p - main_, size1); if (what.x > 1.5) d = min(d, round2(p - other, size2)); o = lay(o, float3(.02, .04, .10), .24 * exp(-max(d, 0) * 12) * smoothstep(-.9, .3, p.y - lift + .6) * inside_); const float dark = hour.y;
    if (what.x > 1.5) o = over_(o, live_.y > 0 ? ready(p - other, 1) : puff(p - other, size2, min(1, dark + .35), sun_, 0, 0)); float4 a = live_.y > 0 ? ready(p - main_, 0) : puff(p - main_, size1, dark, sun_, disc.w > 0 ? 1 : 0, what.w); if (live_.y > 0 && what.w > 0) { const float2 e = p - main_ + float2(.02, .30); a.rgb *= lerp(.80, 1, strike); a.rgb += (a.a - a.rgb) * .30 * strike * exp(-dot(e, e) * 7); } o = over_(o, a); }
  /* fog: banks that lie before the foot of the cloud */ if (what.z > 0) for (int i = 0; i < 3; i++) { const float y = lift - .49 - i * .29, half_ = i == 0 ? 1.08 : i == 1 ? .88 : .62, x0 = (i == 1 ? .14 : i == 2 ? -.10 : 0) + .09 * sin(sec * .62 + i * 2.1); const float2 q = p - float2(x0, y); const float n = vol.SampleLevel(wrap, float3(p.x * .22 + i * .37, i * .29, .3), 0).b, thick = .092 * (.75 + .6 * n), d = length(float2(max(abs(q.x) - half_ + .1, 0), q.y + (n - .5) * .10)) - thick; const float k = smoothstep(px_ * 1.6, -px_ * 1.6, d) * smoothstep(half_ + .12, half_ * .35, abs(q.x)); o = lay(o, lerp(float3(.66, .74, .84), float3(.98, .99, 1), saturate(.55 + q.y / thick * .5)) * lerp(1, float3(.62, .71, .92), night_), k * (.95 - i * .15)); }
  return o;
}
/* the clouds of a sign, each for itself */
float4 puffs(float4 pos : SV_Position) : SV_Target {
  const float side = pos.x < sheet.x ? 0 : 1; const float2 p = float2((pos.x - side * sheet.x) / sheet.x * 2 - 1, 1 - pos.y / sheet.x * 2) * sheet.y; const float3 sun_ = normalize(float3(-.52, lerp(.80, .42, sheet.z), -.34)); const bool low_ = what.y > 0 || what.z > 0 || what.w > 0;
  /* the sun shines through the first one from behind: it stands where it stands beside the whole sign */ if (side < .5) return puff(p, what.x > 1.5 ? 1.06 : 1.04, hour.y, sun_, disc.w > 0 ? 1 : 0, 0); return what.x > 1.5 ? puff(p, .74, min(1, hour.y + .35), sun_, 0, 0) : 0;
}
