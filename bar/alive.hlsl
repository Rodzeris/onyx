/* What lives in the other tiles: the metres and the timer, the song, the photo, the drives. Everything lies in the same light, which comes from above; nothing shines by itself.
   Painted in the numbers of the screen, colour times cover; lengths in units, y downwards. */
cbuffer L : register(b0) {
  float2 pic; float s, t;         /* the picture in points, points in a unit, the time */
  float2 of; float corner, hand;  /* where the tile begins in it; its corner; the hand over it: 0 to 1 */
  float2 box; float veil, fade_;  /* the tile; how white its glass is; how much of the new words is there */
  float4 tone;                    /* its colour */
  float4 arc;                     /* the ring: its middle, radius, width */
  float4 run;                     /* how far it goes: 0 to 1; -; where it begins and how much of a circle it is, in turns */
  float4 flow_;                   /* the song and the photo only */
  float4 ticks;                   /* the strokes inside it: how many, up to which radius, how long, every so many a longer one */
  float4 field;                   /* the last two minutes: where they are drawn */
  float4 line_;                   /* how far they have slid; the width of the line; the tint under it; more than 0: with three fine lines behind, on which it can be read */
  float4 roll;                    /* the number: from y to y; how far it has rolled, and which way */
  float4 cols[2];                 /* its digits that change: from x to x */
  float4 more;                    /* the timer: -; where its hand is; -; it runs */
  float4 ground;                  /* carried by the hand: it is not seen through */
  float4 old[15];
};
Texture2DArray<float4> words : register(t0); SamplerState edge : register(s0);
static const float PI = 3.14159265;
float4 sheet(uint i : SV_VertexID) : SV_Position { return float4((i & 1) * 2.0 - 1, 1 - (i >> 1) * 2.0, 0, 1); }

float4 over(float4 o, float4 c) { return c + o * (1 - c.a); }
float4 ink(float3 c, float a) { return float4(c * a, a); }
float cover(float d) { return saturate(.5 - d * s); }
float sq(float v) { return v * v; }
float rounded(float2 p, float4 b, float r) { const float2 h = b.zw * .5, q = abs(p - b.xy - h) - h + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
float grain(float2 p) { return frac(52.9829189 * frac(dot(p, float2(.06711056, .00583715)))) - .5; }
float2 on(float at) { return arc.xy + arc.z * float2(sin(at * 2 * PI), -cos(at * 2 * PI)); }

/* the glass of a tile: more light above, a little shade at its foot */
float4 body(float2 p) {
  const float y = saturate(p.y / box.y); const float2 q = (p - float2(box.x * .26, -8)) / float2(box.x * .62, box.y * .75);
  return over(over(ink(ground.rgb, ground.a), ink(1, veil * (lerp(1.55, .70, y) + .60 * exp(-dot(q, q) * 2)) + .022 * hand)), ink(0, .075 * smoothstep(.5, 1, y)));
}
/* the end: inside its corners, and finer steps than the screen has */
float4 done(float4 o, float2 p, float2 at) { o = float4(max(o.rgb + grain(at) / 255 * step(.002, o.a), 0), o.a); return o * cover(rounded(p, float4(0, 0, box), corner)); }
/* the words: the digits that change roll, the rest gives way softly */
float4 written(float4 o, float2 at, float2 p) {
  const int2 n = int2(at); float4 w = lerp(words.Load(int4(n, 0, 0)), words.Load(int4(n, 1, 0)), fade_);
  [branch] if (roll.z < 1 && p.y > roll.x && p.y < roll.y) for (int i = 0; i < 4; i++) { const float2 c = i & 1 ? cols[i >> 1].zw : cols[i >> 1].xy; if (p.x < c.x || p.x >= c.y) continue; const float H = roll.y - roll.x, e = roll.z; float2 u = at / pic, d = float2(0, H * s / pic.y * roll.w), m = float2((p.y - roll.x) / H, 0); const float edge_ = smoothstep(0, .18, m.x) * smoothstep(1, .82, m.x), a = m.x + roll.w * (1 - e), b = m.x - roll.w * e; /* from its own place only: the name below it stays where it is */
      w = (words.SampleLevel(edge, float3(u + d * (1 - e), 1), 0) * smoothstep(0, .7, e) * (a > 0 && a < 1) + words.SampleLevel(edge, float3(u - d * e, 0), 0) * smoothstep(.75, .1, e) * (b > 0 && b < 1)) * edge_; }
  return over(o, w);
}

/* where a point lies beside the ring: how far along it, how far from its groove and from what fills it */
struct Way { float r, raw, d, d1; };
Way way(float2 p) {
  Way o; const float2 q = p - arc.xy; o.r = length(q); const float at = frac(atan2(q.x, -q.y) / (2 * PI) + 2 - run.z), end = run.x * run.w; o.raw = (at > (1 + run.w) * .5 ? at - 1 : at) / run.w;
  const float a = length(p - on(run.z)), b = length(p - on(run.z + run.w)), c = length(p - on(run.z + end)), m = abs(o.r - arc.z); o.d = at <= run.w ? m : min(a, b); o.d1 = at <= end ? m : min(a, c); return o;
}
/* a shallow groove in the glass: shade under its upper wall, a fine light on its lower lip. up: 1 at the upper wall, -1 at the lower one */
float4 groove(float4 o, float d, float up) { const float k = cover(d); return over(over(o, ink(0, k * (.25 + .13 * saturate(up)))), ink(1, .16 * saturate(-up) * cover(abs(d - .5) - .3))); }
/* what lies in it: one matt colour from its beginning to its end, only a breath lighter above */
float4 inlay(float4 o, float d, float y) { return over(o, ink(tone.rgb * (1.05 - .11 * saturate(y)), cover(d))); }
float inner(float wide) { return wide * .5 - max(.6, wide * .10); }
/* a fine scale inside the ring */
float4 strokes(float4 o, Way w) {
  if (ticks.x < 1 || w.r > ticks.y + 1 || w.r < ticks.y - ticks.z * 2 - 1) return o; const float n = w.raw * ticks.x, k = round(n); if (k < 0 || k > ticks.x) return o;
  const bool big = fmod(k + .5, ticks.w) < 1; const float len = big ? ticks.z * 1.7 : ticks.z, d = max(abs(n - k) / ticks.x * run.w * 2 * PI * w.r - (big ? .50 : .38), abs(w.r - ticks.y + len * .5) - len * .5);
  return over(o, ink(1, cover(d) * (k <= run.x * ticks.x + .02 ? .50 : .17) * (big ? 1.25 : 1)));
}

/* the last two minutes as one smooth line; what is older is fainter */
float at_(int i) { i = clamp(i, 0, 59); return old[i >> 2][i & 3]; }
float2 curve(float x) { const float f = 13 + line_.x + x * 44; const int i = (int)floor(f); const float u = f - i, m = 1 - u, a = at_(i - 1), b = at_(i), c = at_(i + 1), d = at_(i + 2); return float2(m * m * m * a + (3 * u * u * u - 6 * u * u + 4) * b + (-3 * u * u * u + 3 * u * u + 3 * u + 1) * c + u * u * u * d, 3 * (-m * m * a + (3 * u * u - 4 * u) * b + (-3 * u * u + 2 * u + 1) * c + u * u * d)) / 6; }
float4 past(float4 o, float2 p) {
  const float foot = field.y + field.w, x = (p.x - field.x) / field.z; if (line_.w > 0 && x >= 0 && x <= 1) { const float g = (p.y - field.y) / field.w * 2; if (g > -.1 && g < 2.1) o = over(o, ink(1, (round(g) == 2 ? .16 : .075) * cover(abs(g - round(g)) * field.w * .5 - .3))); }
  [branch] if (x < 0 || p.y < field.y - 5 || p.y > foot + 5 || p.x > field.x + field.z + 5) return o; const float2 c = curve(min(x, 1)); const float Y = field.y + field.w * (1 - c.x), k = c.y * 44 * field.w / field.z, seen = smoothstep(0, .45, x);
  if (x <= 1) { o = over(o, ink(tone.rgb, seen * line_.z * smoothstep(-.4, .4, (p.y - Y) * s) * saturate((foot - p.y) / field.w))); o = over(o, ink(tone.rgb, seen * .85 * cover(abs(p.y - Y) / sqrt(1 + k * k) - line_.y * .5))); }
  /* now */ return over(o, ink(tone.rgb, cover(length(p - float2(field.x + field.z, field.y + field.w * (1 - curve(1).x))) - line_.y * 1.6)));
}

float4 metre(float4 at : SV_Position) : SV_Target {
  const float2 p = (at.xy - of) / s, q = p - arc.xy; float4 o = body(p); [branch] if (field.w > 0) o = past(o, p);
  [branch] if (dot(q, q) < sq(arc.z + arc.w * .5 + 2)) { const Way w = way(p); o = strokes(o, w); o = groove(o, w.d - arc.w * .5, clamp((arc.z - w.r) / (arc.w * .5), -1, 1) * q.y / max(w.r, .001)); if (run.x > 0) o = inlay(o, w.d1 - inner(arc.w), q.y / (2 * arc.z) + .5); }
  return done(written(o, at.xy, p), p, at.xy);
}

/* the timer: sixty strokes show how much is left, and the hand goes round once in a minute, a stroke each second */
float4 timer(float4 at : SV_Position) : SV_Target {
  const float2 p = (at.xy - of) / s, q = p - arc.xy; float4 o = body(p); const float r = length(q), W = arc.z + arc.w * .5;
  [branch] if (r < W + 6) {
    /* the dial: a shallow bowl with a lip */ const float in_ = cover(r - W - 4), ny = q.y / max(r, .001); o = over(o, ink(0, in_ * (.16 + .10 * smoothstep(.55, 1, r / (W + 4)) * saturate(-ny)))); o = over(o, ink(1, cover(abs(r - W - 4) - .35) * (.06 + .14 * saturate(ny))));
    const float a = frac(atan2(q.x, -q.y) / (2 * PI) + 1), n = a * 60, k = round(n), k_ = fmod(k, 60); const bool big = fmod(k + .5, 5) < 1; const float len = big ? arc.w : arc.w * .66, d = length(float2(max(abs(n - k) / 60 * 2 * PI * r - .30, 0), max(abs(r - W + len * .5) - len * .5 + .8, 0))) - (big ? .95 : .72);
    const float left_ = saturate(run.x * 60 - k_ + .5); o = over(o, ink(lerp(1, tone.rgb, left_), cover(d) * lerp(.15, 1, left_)));
    /* the hand: the stroke of this second is white */ const float f = (frac(a - more.y + .5) - .5) * 2 * PI * r, e = length(float2(max(abs(f) - .4, 0), max(abs(r - W + arc.w * .5) - arc.w * .5, 0))); o = over(o, ink(1, more.w * cover(e - 1.0)));
  }
  return done(written(o, at.xy, p), p, at.xy);
}

/* ---- the song: its cover, and its colours as a slow field behind the words ----
   arc: where the cover lies; ticks: its corner, 0, how dark it is, where the words begin when the cover is the tile; run: how far the song is, how much of this cover is there already, 1 while it plays, 1 when the cover is the tile;
   field: where the time is shown; flow_: how long it has been drifting; roll: the part of the pictures that is seen */
Texture2D<float4> full1 : register(t1); Texture2D<float4> full0 : register(t2); Texture2D<float4> soft1 : register(t3); Texture2D<float4> soft0 : register(t4); /* 1: this one, 0: the one before */
float2 mirror(float2 u) { return 1 - abs(1 - frac(u * .5) * 2); }
float2 turned(float2 u, float a) { const float c = cos(a), d = sin(a); return float2(u.x * c - u.y * d, u.x * d + u.y * c); }
float3 wash(float2 u) { u = mirror(u); return lerp(soft0.SampleLevel(edge, u, 0).rgb, soft1.SampleLevel(edge, u, 0).rgb, run.y); }
float3 art(float2 u) { u -= .5; return lerp(full0.SampleBias(edge, .5 + u * roll.zw * (1 - .05 * run.y), -.6).rgb, full1.SampleBias(edge, .5 + u * roll.xy * (.94 + .06 * run.y), -.6).rgb, run.y); }
float luma(float3 c) { return dot(c, float3(.30, .59, .11)); }
/* more colour, the pale ones most of all */ float3 rich(float3 c, float by) { const float a = max(c.r, max(c.g, c.b)), b = min(c.r, min(c.g, c.b)), l = luma(c); return max(lerp(l, c, 1 + by * (1.6 - saturate((a - b) / max(a, .02)))), 0); }
float4 song(float4 at : SV_Position) : SV_Target {
  const float2 p = (at.xy - of) / s, u0 = p / box; float3 c;
  if (run.w > .5) { const float y = u0.y, h = flow_.x * 1.9; const float3 q = lerp(wash(u0 * .8 + .1 + float2(.16 * sin(h * .13 + u0.y * 2), .10 * sin(h * .10 + u0.x * 2.4))), wash(float2(u0.x * .7 + .15 + .2 * sin(h * .08), .93)), .45); const float k = smoothstep(ticks.w - .22, ticks.w + .16, y); c = lerp(art(u0), rich(q, .55), .82 * k); c *= lerp(1, min(1, .27 / max(luma(q), .02)), k * .94) * (1 - .10 * y) * (1 - .30 * smoothstep(.62, 1.05, y)); c += .05 * exp(-p.y / 9); }
  else {
    const float2 u = (u0 - .5) * float2(box.x / box.y, 1); const float h = flow_.x * 1.9; const float2 a = turned(u * .52, .3 * sin(h * .11) + h * .034) + .08 * float2(sin(h * .17 + u.y * 2.2), cos(h * .13 + u.x * 1.9)) + .5, b = turned(u * .38, 2.2 - h * .043) + .09 * float2(cos(h * .12 + u.y * 1.6), sin(h * .15 + u.x * 2.4)) + .5;
    c = lerp(wash(a), wash(b), smoothstep(.15, .85, .5 + .5 * sin(h * .09 + u.x * 1.3 - u.y * 1.9))); c = rich(c, .34); c *= min(1, .62 / max(luma(c), .01)) * (.50 + .14 * exp(-sq(u0.y * 1.5)) * (1 - .5 * u0.x)) * (.90 + .10 * run.z); c += .014;
    /* the cover lies above it, and its colours shine on what is around it */ const float d = rounded(p, arc, ticks.x), k = cover(d); const float2 v = (p - arc.xy) / arc.zw; c *= 1 - .46 * exp(-max(rounded(p - float2(0, 5), arc, ticks.x), 0) / 8); c += wash(saturate(v)) * .34 * exp(-max(d, 0) / 12) * (.5 + .5 * run.z);
    float3 q = art(v) * (1 - ticks.z); q += .10 * smoothstep(.75, 0, v.y + v.x * .30) * (1 - ticks.z); c = lerp(c, q, k); c += cover(abs(d + .55) - .3) * lerp(.30, .06, saturate(v.y * 1.6));
  }
  [branch] if (field.w > 0 && p.y > field.y - 14 && p.y < field.y + 18) { /* the time: a groove with light in it */
    const float r = field.w * .5, d = rounded(p, field, r), e = rounded(p, float4(field.xy, max(field.w, field.z * run.x), field.w), r), dt = length(p - float2(field.x + max(r, field.z * run.x - r), field.y + r)), k = cover(d); c = lerp(c, c * .55 + .07, k * (.65 + .35 * saturate((field.y + field.w - p.y) / field.w))); c += .15 * cover(abs(d - .5) - .3) * saturate((p.y - field.y - r) / r);
    c += lerp(tone.rgb, 1, .4) * .20 * exp(-max(e, 0) / 3.2) * (.35 + .65 * run.z) * (1 - cover(e)); c = lerp(c, lerp(.86, .98, saturate((p.x - field.x) / max(1, field.z * run.x))), cover(e)); c += lerp(tone.rgb, 1, .3) * .42 * exp(-dt / 3.6) * run.z; c = lerp(c, 1, cover(dt - r - .9)); }
  return done(float4(saturate(c + .025 * hand), 1), p, at.xy);
}
/* a photo: on the board it is looked at slowly from one side to the other; another one comes softly. flow_: where the eye is, how much nearer it is */
float4 photo(float4 at : SV_Position) : SV_Target {
  const float2 p = (at.xy - of) / s, u = p / box - .5, d = flow_.xy * flow_.z * .5; const float z = 1 - flow_.z, e = run.y; float3 c = lerp(full0.SampleBias(edge, .5 + (u * z + d) * roll.zw, -.6).rgb, full1.SampleBias(edge, .5 + (u * z * (.95 + .05 * e) + d) * roll.xy, -.6).rgb, e);
  const float v = dot(u, u) * 2; c *= 1 - .22 * v * v; c *= 1 - .22 * hand * smoothstep(.1, .5, u.y); c += .05 * exp(-p.y / 7); return done(float4(saturate(c), 1), p, at.xy);
}

/* ---- how full the drives are: the same groove and the same colours as in the rings, laid out straight ----
   ticks.x: how many; old: the grooves; their colour and how far it goes */
float4 straight(float4 o, float2 p, float4 b, float4 c) {
  const float h = b.w * .5, y = p.y - b.y - h, x0 = b.x + h, L_ = b.z - b.w, x = p.x - x0; o = groove(o, rounded(p, b, h), clamp(-y / h, -1, 1));
  /* a fine scale below it, a stroke at every tenth */ { const float n = x / L_ * 10, m = round(n); if (m >= 0 && m <= 10) { const bool big = fmod(m + .5, 5) < 1; const float len = big ? 3.4 : 2; o = over(o, ink(1, cover(max(abs(n - m) * L_ * .1 - (big ? .50 : .38), abs(p.y - b.y - b.w - 4 - len * .5) - len * .5)) * (m <= c.a * 10 + .02 ? .50 : .17) * (big ? 1.25 : 1))); } }
  const float d = length(float2(x - clamp(x, 0, L_ * c.a), y)) - inner(b.w); return over(o, ink(c.rgb * (1.05 - .11 * saturate(y / b.w + .5)), cover(d)));
}
float4 tubes(float4 at : SV_Position) : SV_Target {
  const float2 p = (at.xy - of) / s; float4 o = body(p); for (int i = 0; i < (int)ticks.x; i++) { const float4 b = old[i]; [branch] if (p.y > b.y - 2 && p.y < b.y + b.w + 10) o = straight(o, p, b, old[3 + i]); } return done(o, p, at.xy);
}
