// Smoked glass, computed for every pixel: bent at its edge, lit from above, coloured by the song.
cbuffer C : register(b0) { float4 win; float4 box; float4 look; float4 tone; float4 music; float4 mouse; float4 from; float4 band[4]; float4 tone2; float4 tone3; float4 beat; float4 age; float4 force_; float4 ground; float4 d1; float4 d2; } /* d1: saturation, reach, thickness, glow of the light; d2: outside, edge line, black, waves; tone2.w: spread, tone3.w: light from above */
Texture2D soft : register(t0); Texture2D bent : register(t1); SamplerState lin : register(s0);
float4 vs(uint i : SV_VertexID) : SV_Position { float s = win.z, pad = (34 + 34 * look.w) * s; float2 a = max(box.xy - pad, 0), b = min(box.xy + box.zw + pad, win.xy); float2 p = float2(i & 1 ? b.x : a.x, i & 2 ? b.y : a.y); return float4(p.x / win.x * 2 - 1, 1 - p.y / win.y * 2, 0, 1); }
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
float4 ps(float4 pos : SV_Position) : SV_Target {
  float s = win.z; float2 p = pos.xy, c = box.xy + box.zw / 2, q = p - c, hf = box.zw / 2; float r = min(look.x, min(hf.x, hf.y));
  float cut = look.w, dd = shape(p, c, hf, r), inside = saturate(.5 - dd), shade = 0;
  float2 org = float2(beat.z, beat.w); float4 fl = flow(p, org, s); float wv = waves(length(p - org), s) * music.w * d2.w; fl.rgb = max(0, lerp(dot(fl.rgb, float3(.3, .59, .11)), fl.rgb, d1.x));
  if (inside < 1) { float sd = max(shape(p - float2(0, 8 * s * (1 - cut)), c, hf, r) + 6 * s, 0) / (14 * s), n = max(dd, 0) / (3 * s); shade = .40 * exp(-sd * sd) + .2 * exp(-n * n); }
  float2 e1 = float2(.5, 0), e2 = float2(0, .5); float2 nrm = float2(shape(p + e1, c, hf, r) - shape(p - e1, c, hf, r), shape(p + e2, c, hf, r) - shape(p - e2, c, hf, r)); nrm /= max(length(nrm), .001);
  float3 col = 0, spill = 0; float mid = (music.x + music.y) / 2, reach = ((music.y - music.x) / 2 + 40 * s) * tone2.w, v_ = (p.x - mid) / reach, u = abs(v_), near_ = exp(-u * u * 2.4) * music.w;
  float lv = level(v_ * .58) * music.w * smoothstep(1.75, .5, u), top = saturate(-nrm.y * 1.6), bot = saturate(nrm.y * 1.6); lv = lv * 1.9 / (1 + .95 * lv); /* quiet music is seen too, loud music does not turn white */
  /* on the edge the song has its own full colour, not a pale one */
  float3 pure = lerp(fl.rgb, tone.rgb, .7); float pl = dot(pure, float3(.3, .59, .11)); pure = saturate(pl + (pure - pl) * 1.75 * d1.x); pure *= min(1.35, .95 / max(max(pure.r, max(pure.g, pure.b)), .2));
  if (inside < 1 && d2.x > 0) { float o = max(dd, 0) / s; spill = pure * lv * d2.x * exp(-o / 9) * smoothstep(33, 14, o) * (1 - inside) * .8; }
  if (inside > 0) {
    float rim = 11 * s, e = saturate(1 + dd / rim), lens = e * e * e; float2 at = p - from.xy;
    col = soft.SampleLevel(lin, at / from.zw, 0).rgb; float3 f = bent.SampleLevel(lin, (at - nrm * lens * 26 * s) / from.zw, 0).rgb; col = lerp(col, f, min(1, e * 1.5) * .75 * (1 - cut));
    float l = dot(col, float3(.3, .59, .11)); col = max(0, l + (col - l) * ground.a); col = min(col, .82);
    float dark = look.y - .34 * lens * (1 - cut); float3 ink = ground.rgb;
    /* the song colours the glass around its cover, and fades out to both sides */
    float dye = near_ * tone.w * 1.25 * (.50 + .36 * fl.w); if (dye > .30) dye = .30 + .08 * (1 - exp((.30 - dye) / .08)); ink += fl.rgb * dye;  /* a steady tint: the beat stays out of the glass and on its edge */
    col = col * (1 - dark) + ink * dark;
    float edge = saturate(1 - abs(dd + .75 * s) / (.8 * s)) * (1 - cut * smoothstep(c.y - hf.y * .75, c.y + hf.y * .55, p.y)), up = max(0, -nrm.y * .85 - nrm.x * .4), low = max(0, nrm.y * .8 + nrm.x * .5); float lit = .12 + .40 * pow(up, 1.4) + .16 * low * low; lit *= d2.y;
    float bend = 1 - cut * smoothstep(c.y - hf.y * .75, c.y + hf.y * .55, p.y), thin = saturate(1 - abs(dd + .9375 * d1.z * s) / (d1.z * s)) * bend; float hue = near_ * saturate(tone.w * 3.4);
    col += edge * lit * lerp(1, pure * 1.25, hue * .85) + lens * .035; float3 lc = lerp(pure, 1, .02 + .08 * lv); float body = lv * exp(dd / (d1.y * s)) * lerp(top * .24 + bot * .10, lerp(.24, .10, smoothstep(-1, 1, q.y / hf.y)), smoothstep(2 * s, 13 * s, -dd)) * d1.w; if (body > .28) body = .28 + .08 * (1 - exp((.28 - body) / .08)); /* however strong, the words stay readable */ col += lc * (lv * thin * (top * 1.4 + bot * .7) + body); col += lerp(pure, 1, .06) * wv * exp(-u * u * 1.5) * thin * .5; col += tone3.w * exp(-max(p.y - box.y, 0) / (150 * s));
  }
  float grain = (frac(52.9829189 * frac(dot(pos.xy, float2(.06711056, .00583715)))) - .5) / 255.0;
  shade *= (1 - .6 * cut) * (1 - cut * smoothstep(c.y - hf.y * .5, win.y - 6 * s, p.y)) * (1 - cut * smoothstep(10 * s, 50 * s, abs(q.x) - hf.x)); float a = inside + (1 - inside) * shade; /* into the black frame of the monitor */ float black = 1 - cut * d2.z * smoothstep(c.y - hf.y * .55, win.y - 5 * s, p.y); float3 o = saturate((col + grain) * black) * inside + spill; a = max(a, max(spill.r, max(spill.g, spill.b)) * .5);
  return float4(o, saturate(a)) * look.z;
}

/* the same glass for a large window that stands still: no song, no hand, no bent edge; each line costs time here, at eight million places */
float4 calm(float4 pos : SV_Position) : SV_Target {
  float2 p = pos.xy, hf = box.zw / 2; float inside = saturate(.5 - field(p - box.xy - hf, hf, min(look.x, min(hf.x, hf.y)))); float3 col = soft.SampleLevel(lin, (p - from.xy) / from.zw, 0).rgb; float l = dot(col, float3(.3, .59, .11));
  col = min(max(0, l + (col - l) * ground.a), .82) * (1 - look.y) + ground.rgb * look.y + tone3.w * exp(-max(p.y - box.y, 0) / (150 * win.z)) + (frac(52.9829189 * frac(dot(p, float2(.06711056, .00583715)))) - .5) / 255.0;
  return float4(saturate(col) * inside, inside) * look.z;
}

