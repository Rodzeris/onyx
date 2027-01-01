// Smoked glass, computed for every pixel: bent at its edge, lit from above, coloured by the song.
cbuffer C : register(b0) { float4 win; float4 box; float4 look; float4 tone; float4 music; float4 flat_; float4 from; float4 band[4]; float4 tone2; float4 tone3; float4 beat; float4 age; float4 force_; float4 ground; float4 d1; float4 d2; float4 shift; } /* d1: saturation, reach, thickness, glow of the light; d2: outside, edge line, black, waves; tone2.w: spread, tone3.w: light from above; flat_.x: it stands on the edge of the screen, flat_.y: without the wallpaper in it, flat_.z: how far it melts into the wallpaper, flat_.w: how much of the room above it is free where a window stands, shift.zw: from where to where windows stand there */
Texture2D soft : register(t0); Texture2D bent : register(t1); SamplerState lin : register(s0);
float4 vs(uint i : SV_VertexID) : SV_Position { float s = win.z, pad = max(34 + 34 * look.w, 72 * flat_.x * flat_.z * (shift.z <= 0 && shift.w >= win.x ? flat_.w : 1)) * s; float2 a = max(box.xy - pad, 0), b = min(box.xy + box.zw + pad, win.xy); float2 p = float2(i & 1 ? b.x : a.x, i & 2 ? b.y : a.y); return float4(p.x / win.x * 2 - 1, 1 - p.y / win.y * 2, 0, 1); }
float field(float2 p, float2 half_, float r) { float2 q = abs(p) - half_ + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
/* 0..7 run from the middle to the left, 8..15 from the middle to the right */
float side(float u) { int o = u < 0 ? 0 : 8; u = saturate(abs(u)) * 6.999; int i = (int)u + o; float a = band[i >> 2][i & 3], b = band[(i + 1) >> 2][(i + 1) & 3]; float f = frac(u); f = f * f * (3 - 2 * f); return lerp(a, b, f); }
/* both sides meet in the middle without a step */
float level(float u) { float a = side(u), b = side(-u); return lerp((a + b) / 2, a, smoothstep(0, .16, abs(u))); }
/* the colours of the cover drift through the glass like ink in water; w = how much light is here */
float4 flow(float2 p, float2 o, float s) {
  float2 q = (p - o) / (118 * s); float t = beat.y; float a = sin(q.x * 1.15 + t * .61 + 1.35 * sin(q.x * .55 - t * .37 + q.y * 1.7)), b = sin(q.x * .83 - t * .47 + 1.1 * sin(q.x * 1.3 + t * .29 - q.y * 2.1) + 2.1), c = sin(q.x * 1.9 + q.y * 1.5 + t * .83 + 1.6 * a);
  float3 w = max(float3(.62 + .5 * a, .42 + .58 * b, .34 + .5 * c), .02); w *= w; float3 col = (tone.rgb * w.x + tone2.rgb * w.y + tone3.rgb * w.z) / (w.x + w.y + w.z); return float4(col, .62 + .38 * sin(q.x * .9 + a * 1.2 - t * .33));
}
/* every beat sends a wave of light out from the cover */
float waves(float d, float s) { float v = 0; for (int i = 0; i < 4; i++) { float r = age[i] * 430 * s, w = (26 + age[i] * 95) * s, k = (d - r) / w; v += force_[i] * exp(-k * k) * exp(-age[i] * 2.9); } return v; }
/* over a window (look.w) the glass flows down to the edge of the screen: shoulders and feet are one long curve, the bar itself stays where it is */
float shape(float2 p, float2 c, float2 hf, float r) {
  float cut = look.w; if (cut < .0005) return field(p - c, hf, r); float s = win.z, low = win.y - (c.y + hf.y);
  /* first the underside sinks to the edge while its corners straighten, then the feet run out; the two overlap, so nothing starts or stops on its own */
  float sink = smoothstep(0, .56, cut), dn = (low + 1.5 * s) * sink, all = max(hf.y * 2 + dn, 2 * s), R = min(31 * s, all * .52) * smoothstep(.34, 1, cut); float2 q = p - c - float2(0, dn / 2); float rr = q.y > 0 ? r * (1 - sink) : lerp(r, min(27 * s, all * .46), smoothstep(0, 1, cut));
  float d = field(q, hf + float2(0, dn / 2), rr); if (R < .01) return d; float b = win.y - p.y; return max(R, min(d, b)) - length(max(R - float2(d, b), 0));
}
/* the melted glass at the edge of the screen: one calm tone, taken from far to both sides so that no patches lie side by side. Held down only as far as white words need it, and its shadows turn cool as real ones do, so rose becomes plum and not brown. deep: 0 where it begins, 1 behind the words */
float3 tone_(float2 p, float deep, float s) {
  float2 at = p - from.xy; float3 near_ = soft.SampleLevel(lin, at / from.zw, 0).rgb, wide = 0; float y = lerp(at.y, box.y + (win.y - box.y) * .3 - from.y, .6), all = 0;
  for (int i = 0; i < 8; i++) { float d = (i < 4 ? -1 : 1) * (50 + 105 * (i & 3)) * s, w = 1 - (i & 3) * .19; wide += soft.SampleLevel(lin, float2(clamp(at.x + d, 0, from.z - 1), y) / from.zw, 0).rgb * w; all += w; } wide /= all;
  float3 col = lerp(near_, wide, .35 + .4 * deep); float lu = dot(col, float3(.3, .59, .11)), cap = lerp(.62, .31, deep) * clamp(1.7 - look.y, .4, 1.7), to = cap * (1 - exp(-lu / cap)), held = 1 - to / max(lu, .001);
  col = max(0, lu + (col - lu) * (ground.a / 1.1) * (1 + .35 * held)) * (1 - held); return col * lerp(1, float3(.90, .97, 1.17), saturate(held * 1.5));
}
/* how much of the room above the bar is free here: beside a window all of it, and the way from one to the other is long and soft */
float room(float x) { return lerp(flat_.w, 1, smoothstep(0, 1, max(shift.z - x, x - shift.w) / (110 * win.z))); }
/* it comes up like mist: the fade begins far above the bar and has neither a beginning nor an end that could be seen */
float mist(float2 p, float s) { float a = box.y - 66 * s * room(p.x), b = box.y + (win.y - box.y) * .62, t = saturate((p.y - a) / max(b - a, 1)); return t * t * t * (t * (6 * t - 15) + 10); }
/* What the song does not touch, and how much of the song each point takes. For a bar that stands still it is worked out once and kept; every beat then needs only the song itself.
   still: the picture without the song; a: how much of its colour the glass takes, how much of it the edge, the light around, the fine line; b: the line, the light below it, how much stays towards the black frame, inside or not */
struct Stand { float4 still : SV_Target0; float4 a : SV_Target1; float4 b : SV_Target2; };
Stand stand(float2 p) {
  Stand o = (Stand)0; float s = win.z, melt = flat_.z * (1 - look.w), full_ = flat_.x > .5 ? smoothstep(0, .8, melt) : melt, veil = 1; float2 c = box.xy + box.zw / 2, q = p - c, hf = box.zw / 2; float r = min(look.x, min(hf.x, hf.y));
  float cut = look.w, dd = shape(p, c, hf, r), inside = saturate(.5 - dd), shade = 0;
  if (inside < 1) { float sd = max(shape(p - float2(0, 8 * s * (1 - cut)), c, hf, r) + 6 * s, 0) / (14 * s), n = max(dd, 0) / (3 * s); shade = .40 * exp(-sd * sd) + .2 * exp(-n * n); }
  float3 col = 0;
  if (inside < 1 && d2.x > 0) { float e = max(dd, 0) / s; o.a.z = d2.x * exp(-e / 9) * smoothstep(33, 14, e) * (1 - inside) * .8; }
  if (inside > 0) {
    float2 e1 = float2(.5, 0), e2 = float2(0, .5); float2 nrm = float2(shape(p + e1, c, hf, r) - shape(p - e1, c, hf, r), shape(p + e2, c, hf, r) - shape(p - e2, c, hf, r)); nrm /= max(length(nrm), .001); float top = saturate(-nrm.y * 1.6), bot = saturate(nrm.y * 1.6);
    float rim = 11 * s, e = saturate(1 + dd / rim), lens = e * e * e; float2 at = p - from.xy;
    col = soft.SampleLevel(lin, at / from.zw, 0).rgb; float3 f = bent.SampleLevel(lin, (at - nrm * lens * 26 * s) / from.zw, 0).rgb; col = lerp(col, f, min(1, e * 1.5) * .75 * (1 - cut));
    float l = dot(col, float3(.3, .59, .11)); col = max(0, l + (col - l) * ground.a); col = min(col, .82);
    float dark = look.y - .34 * lens * (1 - cut) * (1 - flat_.y);
    /* melted: the wallpaper keeps its own colours and is only held down as far as white words need it; the upper edge is no edge any more */ float depth = flat_.x > .5 ? saturate((p.y - box.y) / (win.y - box.y)) : saturate(-dd / (15 * s));
    float3 own = 0; if (melt > 0) { /* bright places are held down softly, dark ones stay as they are; what is held down keeps its colour */ float lu = dot(col, float3(.3, .59, .11)), cap = lerp(.46, .285, depth) * clamp(1.7 - look.y, .4, 1.7); own = max(0, lu + (col - lu) * 1.45) * (cap * (1 - exp(-lu / cap)) / max(lu, .001)); if (flat_.x > .5) { /* under a window there is nothing to melt into: there the glass is whole up to its edge, or the wallpaper would stand in it sharp and clear */ float m_ = mist(p, s), open_ = smoothstep(0, .4, room(p.x)); veil = lerp(1, m_, smoothstep(0, .5, melt) * open_); own = tone_(p, lerp(lerp(.8, 1, m_), m_, open_), s); } else own = lerp(tone_(p, lerp(.6, 1, depth), s), own, .3); /* the floating bar keeps its clean outline */ }
    col = lerp(col * (1 - dark) + ground.rgb * dark, own, full_); o.a.x = lerp(dark, .7, full_) * veil;
    float edge = saturate(1 - abs(dd + .75 * s) / (.8 * s)) * (1 - cut * smoothstep(c.y - hf.y * .75, c.y + hf.y * .55, p.y)), up = max(0, -nrm.y * .85 - nrm.x * .4), low = max(0, nrm.y * .8 + nrm.x * .5); float lit = .12 + .40 * pow(up, 1.4) + .16 * low * low; lit *= d2.y * (1 - .5 * flat_.x) * (1 - full_ * (flat_.x > .5 ? 1 : .42));
    float bend = 1 - cut * smoothstep(c.y - hf.y * .75, c.y + hf.y * .55, p.y); o.a.y = edge * lit * veil; o.a.w = saturate(saturate(1 - abs(dd + .9375 * d1.z * s) / (d1.z * s)) * bend); /* the song keeps its bright line, however far the glass melts */
    o.b.x = o.a.w * (top * 1.4 + bot * .7); o.b.y = exp(dd / (d1.y * s)) * lerp(top * .24 + bot * .10, lerp(.24, .10, smoothstep(-1, 1, q.y / hf.y)), smoothstep(2 * s, 13 * s, -dd)) * d1.w;
    col = (col + edge * lit + lens * .035 * (1 - full_) + tone3.w * (1 - full_) * exp(-max(p.y - box.y, 0) / (150 * s))) * veil;
  }
  float grain = (frac(52.9829189 * frac(dot(p, float2(.06711056, .00583715)))) - .5) / 255.0;
  shade *= (1 - .35 * melt) * (1 - flat_.x) * (1 - .6 * cut) * (1 - cut * smoothstep(c.y - hf.y * .5, win.y - 6 * s, p.y)) * (1 - cut * smoothstep(10 * s, 50 * s, abs(q.x) - hf.x)); float a = inside * veil + (1 - inside) * shade;
  /* into the black frame of the monitor */ o.b.z = 1 - cut * d2.z * smoothstep(c.y - hf.y * .55, win.y - 5 * s, p.y) - flat_.x * d2.z * .72 * (1 - .9 * melt) * smoothstep(box.y + 8 * s, win.y, p.y); o.b.w = inside;
  col = saturate((col + grain) * o.b.z) * inside; if (inside < 1 && flat_.x * melt * room(p.x) > 0) { float m_ = mist(p, s), v = m_ * smoothstep(0, .5, melt) * (1 - inside); col += (tone_(p, m_, s) + grain) * v; a = max(a, inside * a + v); }
  o.still = float4(col, a); return o;
}
/* the song: it colours the glass around its cover and fades out to both sides, and its beat runs along the edge */
float4 sung(Stand o, float2 p) {
  float s = win.z, mid = (music.x + music.y) / 2, reach = ((music.y - music.x) / 2 + 40 * s) * tone2.w, u = abs(p.x - mid) / reach; [branch] if (u > 1.9) return o.still; float near_ = exp(-u * u * 2.4) * music.w;
  float2 org = float2(beat.z, beat.w); float4 fl = flow(p, org, s); fl.rgb = max(0, lerp(dot(fl.rgb, float3(.3, .59, .11)), fl.rgb, d1.x));
  float lv = level((p.x - mid) / reach * .58) * music.w * smoothstep(1.75, .5, u); lv = lv * 1.9 / (1 + .95 * lv); /* quiet music is seen too, loud music does not turn white */
  /* on the edge the song has its own full colour, not a pale one */
  float3 pure = lerp(fl.rgb, tone.rgb, .7); float pl = dot(pure, float3(.3, .59, .11)); pure = saturate(pl + (pure - pl) * 1.75 * d1.x); pure *= min(1.35, .95 / max(max(pure.r, max(pure.g, pure.b)), .2));
  float dye = near_ * tone.w * 1.25 * (.50 + .36 * fl.w); if (dye > .30) dye = .30 + .08 * (1 - exp((.30 - dye) / .08));  /* a steady tint: the beat stays out of the glass and on its edge */
  float body = lv * o.b.y; if (body > .28) body = .28 + .08 * (1 - exp((.28 - body) / .08)); /* however strong, the words stay readable */
  float3 li = lerp(pure, 1, .02 + .08 * lv) * (lv * o.b.x + body); [branch] if (o.a.w > 0) li += lerp(pure, 1, .06) * waves(length(p - org), s) * music.w * d2.w * exp(-u * u * 1.5) * o.a.w * .5;
  float3 spill = pure * lv * o.a.z, col = saturate(o.still.rgb + (fl.rgb * dye * o.a.x + (pure * 1.25 - 1) * near_ * saturate(tone.w * 3.4) * .85 * o.a.y + li) * o.b.z * o.b.w) + spill;
  float a = max(max(o.still.a, saturate(max(li.r, max(li.g, li.b)) * lerp(.5, 1, o.a.w)) * o.b.w), max(spill.r, max(spill.g, spill.b)) * .5); return float4(col, saturate(a));
}
float4 ps(float4 pos : SV_Position) : SV_Target { return sung(stand(pos.xy), pos.xy) * look.z; }
/* the two halves of it: kept from pos on, and the song laid over what is kept */
Stand keep(float4 pos : SV_Position) { return stand(pos.xy + shift.xy); }
Texture2D kept0 : register(t2); Texture2D kept1 : register(t3); Texture2D kept2 : register(t4);
float4 song(float4 pos : SV_Position) : SV_Target { Stand o; int3 at = int3(pos.xy - shift.xy, 0); o.still = kept0.Load(at); o.a = kept1.Load(at); o.b = kept2.Load(at); return sung(o, pos.xy) * look.z; }

/* the same glass for a large window that stands still: no song, no hand, no bent edge; each line costs time here, at eight million places */
float4 calm(float4 pos : SV_Position) : SV_Target {
  float2 p = pos.xy, hf = box.zw / 2; float inside = saturate(.5 - field(p - box.xy - hf, hf, min(look.x, min(hf.x, hf.y)))); float3 col = soft.SampleLevel(lin, (p - from.xy) / from.zw, 0).rgb; float l = dot(col, float3(.3, .59, .11));
  col = min(max(0, l + (col - l) * ground.a), .82) * (1 - look.y) + ground.rgb * look.y + tone3.w * exp(-max(p.y - box.y, 0) / (150 * win.z)) + (frac(52.9829189 * frac(dot(p, float2(.06711056, .00583715)))) - .5) / 255.0;
  return float4(saturate(col) * inside, inside) * look.z;
}

