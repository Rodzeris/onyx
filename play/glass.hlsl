// Smoked glass, computed for every pixel: bent at its edge, lit from above, coloured by the song.  The same glass as the bar has.
cbuffer C : register(b0) { float4 win; float4 box; float4 look; float4 tone; float4 music; float4 mouse; float4 from; float4 band[4]; float4 tone2; float4 tone3; float4 beat; float4 age; float4 force_; }
Texture2D soft : register(t0); Texture2D bent : register(t1); SamplerState lin : register(s0);
float4 vs(uint i : SV_VertexID) : SV_Position { float s = win.z, pad = 34 * s; float2 a = max(box.xy - pad, 0), b = min(box.xy + box.zw + pad, win.xy); float2 p = float2(i & 1 ? b.x : a.x, i & 2 ? b.y : a.y); return float4(p.x / win.x * 2 - 1, 1 - p.y / win.y * 2, 0, 1); }
float field(float2 p, float2 half_, float r) { float2 q = abs(p) - half_ + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
/* 0..7 run from the middle to the left, 8..15 from the middle to the right */
float level(float u) { int o = u < 0 ? 0 : 8; u = saturate(abs(u)) * 6.999; int i = (int)u + o; float a = band[i >> 2][i & 3], b = band[(i + 1) >> 2][(i + 1) & 3]; float f = frac(u); f = f * f * (3 - 2 * f); return lerp(a, b, f); }
/* the colours of the cover drift through the glass like ink in water; w = how much light is here */
float4 flow(float2 p, float2 o, float s) {
  float2 q = (p - o) / (118 * s); float t = beat.y; float a = sin(q.x * 1.15 + t * .61 + 1.35 * sin(q.x * .55 - t * .37 + q.y * 1.7)), b = sin(q.x * .83 - t * .47 + 1.1 * sin(q.x * 1.3 + t * .29 - q.y * 2.1) + 2.1), c = sin(q.x * 1.9 + q.y * 1.5 + t * .83 + 1.6 * a);
  float3 w = max(float3(.62 + .5 * a, .42 + .58 * b, .34 + .5 * c), .02); w *= w; float3 col = (tone.rgb * w.x + tone2.rgb * w.y + tone3.rgb * w.z) / (w.x + w.y + w.z); return float4(col, .62 + .38 * sin(q.x * .9 + a * 1.2 - t * .33));
}
/* every beat sends a wave of light out from the cover */
float waves(float d, float s) { float v = 0; for (int i = 0; i < 4; i++) { float r = age[i] * 430 * s, w = (26 + age[i] * 95) * s, k = (d - r) / w; v += force_[i] * exp(-k * k) * exp(-age[i] * 2.9); } return v; }
float4 ps(float4 pos : SV_Position) : SV_Target {
  float s = win.z; float2 p = pos.xy, c = box.xy + box.zw / 2, q = p - c, hf = box.zw / 2; float r = min(look.x, min(hf.x, hf.y));
  float dd = field(q, hf, r), inside = saturate(.5 - dd), shade = 0;
  float2 org = float2(beat.z, beat.w); float4 fl = flow(p, org, s); float wv = waves(length(p - org), s) * music.w;
  if (inside < 1) { float sd = max(field(q - float2(0, 8 * s), hf, r) + 6 * s, 0) / (14 * s), n = max(dd, 0) / (3 * s); shade = .40 * exp(-sd * sd) + .2 * exp(-n * n); }
  float2 e1 = float2(.5, 0), e2 = float2(0, .5); float2 nrm = float2(field(q + e1, hf, r) - field(q - e1, hf, r), field(q + e2, hf, r) - field(q - e2, hf, r)); nrm /= max(length(nrm), .001);
  float3 col = 0;
  if (inside > 0) {
    float rim = 11 * s, e = saturate(1 + dd / rim), lens = e * e * e; float2 at = p - from.xy;
    col = soft.SampleLevel(lin, at / from.zw, 0).rgb; float3 f = bent.SampleLevel(lin, (at - nrm * lens * 26 * s) / from.zw, 0).rgb; col = lerp(col, f, min(1, e * 1.5) * .75);
    float l = dot(col, float3(.3, .59, .11)); col = max(0, l + (col - l) * 1.45); col = min(col, .82);
    float dark = look.y - .34 * lens; float3 ink = float3(look.w, mouse.w, tone2.w); /* the ground colour of the theme */
    /* the song colours the glass around its cover, and fades out to both sides */
    float mid = (music.x + music.y) / 2, reach = (music.y - music.x) / 2 + 40 * s, v_ = (p.x - mid) / reach, u = abs(v_), near_ = exp(-u * u * 2.4) * music.w; ink += fl.rgb * near_ * tone.w * (.40 + .30 * fl.w);  /* a steady tint: the beat stays out of the glass and on its edge */
    col = col * (1 - dark) + ink * dark; float up_ = saturate(1 - (p.y - box.y) / (260 * s)); col += tone3.w * up_ * up_;
    float edge = saturate(1 - abs(dd + .75 * s) / (.8 * s)), up = max(0, -nrm.y * .85 - nrm.x * .4), low = max(0, nrm.y * .8 + nrm.x * .5); float lit = .12 + .40 * pow(up, 1.4) + .16 * low * low;
    float lv = level(v_ * .74) * music.w * smoothstep(1.35, .45, u), top = saturate(-nrm.y * 1.6), bot = saturate(nrm.y * 1.6);
    /* on the edge the song has its own full colour, not a pale one */
    float3 pure = lerp(fl.rgb, tone.rgb, .45); float pl = dot(pure, float3(.3, .59, .11)); pure = saturate(pl + (pure - pl) * 1.75); pure *= min(1.35, .95 / max(max(pure.r, max(pure.g, pure.b)), .2)); float hue = near_ * saturate(tone.w * 3.4);
    col += edge * lit * lerp(1, pure * 1.25, hue * .85) + lens * .035; float3 lc = lerp(pure, 1, .02 + .08 * lv); col += lc * lv * (edge * (top * 1.05 + bot * .5) + exp(dd / (4 * s)) * (top * .15 + bot * .06)); col += lerp(pure, 1, .06) * wv * exp(-u * u * 1.5) * edge * .5;
  }
  float grain = (frac(52.9829189 * frac(dot(pos.xy, float2(.06711056, .00583715)))) - .5) / 255.0;
  float a = inside + (1 - inside) * shade; float3 o = saturate(col + grain) * inside;
  return float4(o, saturate(a)) * look.z;
}
/* ---- pictures passed from texture to texture; win = whatever the pass needs ---- */
struct Q { float4 p : SV_Position; float2 uv : TEXCOORD0; };
Q quad(uint i : SV_VertexID) { Q o; o.uv = float2(i & 1, i >> 1); o.p = float4(o.uv.x * 2 - 1, 1 - o.uv.y * 2, 0, 1); return o; }
float4 soften(Q i) : SV_Target { float3 c = soft.SampleLevel(lin, i.uv, 0).rgb * .1165; static const float o[4] = {1.476, 3.443, 5.412, 7.38}, w[4] = {.2168, .1361, .0632, .0217}; for (int k = 0; k < 4; k++) c += (soft.SampleLevel(lin, i.uv + win.xy * o[k], 0).rgb + soft.SampleLevel(lin, i.uv - win.xy * o[k], 0).rgb) * w[k]; return float4(c / .9921, 1); }
/* a film made for bright screens (PQ or HLG, wide colours), brought to an ordinary one without burning out */
float4 tone_map(Q i) : SV_Target {
  float2 u = i.uv; int turn = (int)look.x; if (turn == 1) u = float2(u.y, 1 - u.x); else if (turn == 2) u = 1 - u; else if (turn == 3) u = float2(1 - u.y, u.x); u = box.xy + u * box.zw;
  float Y = (soft.SampleLevel(lin, u, 0).r * 65535 / 64 - 64) / 876; float2 C = (bent.SampleLevel(lin, u, 0).rg * 65535 / 64 - 512) / 896; float3 c = saturate(float3(Y + 1.4746 * C.y, Y - .16455 * C.x - .57135 * C.y, Y + 1.8814 * C.x)), l;
  if (win.x < .5) { float3 q = pow(max(c, 0), 1 / 78.84375); l = pow(max(q - .8359375, 0) / (18.8515625 - 18.6875 * q), 1 / .1593017578125) * 10000; }
  else { float3 e = c <= .5 ? c * c / 3 : (exp((c - .55991073) / .17883277) + .28466892) / 12; float y = dot(e, float3(.2627, .678, .0593)); l = e * pow(max(y, 1e-5), .2) * 1000; }
  l /= 203; l = float3(dot(l, float3(1.6605, -.5876, -.0728)), dot(l, float3(-.1246, 1.1329, -.0083)), dot(l, float3(-.0182, -.1006, 1.1187)));
  float y = max(dot(l, float3(.2126, .7152, .0722)), 1e-5), W = 4.9, k = .72, t = y <= k ? y : k + (1 - k) * (1 - exp(-(y - k) / (1 - k) * 1.0)); float3 o = l * t / y; float m = max(o.r, max(o.g, o.b)); if (m > 1) o = lerp(o, t, saturate((m - 1) / max(m - t, 1e-4)));
  return float4(pow(saturate(o), 1 / 2.2), 1);
}
/* a picture whose colours the card will not work out by itself (no video part on the card, or no card at all) */
float4 plain(Q i) : SV_Target {
  float2 u = i.uv; int turn = (int)look.x; if (turn == 1) u = float2(u.y, 1 - u.x); else if (turn == 2) u = 1 - u; else if (turn == 3) u = float2(1 - u.y, u.x); float2 px; soft.GetDimensions(px.x, px.y); u = clamp(box.xy + u * box.zw, box.xy + .5 / px, box.xy + box.zw - .5 / px);
  if (win.x > .5) return float4(soft.SampleLevel(lin, u, 0).rgb, 1);
  float2 d = fwidth(u) * .25; float Y = 0; float2 C = 0; for (int k = 0; k < 4; k++) { float2 o = u + d * float2(k & 1 ? 1 : -1, k & 2 ? 1 : -1); Y += soft.SampleLevel(lin, o, 0).r * .25; C += bent.SampleLevel(lin, o, 0).rg * .25; }
  C -= 128 / 255.0; if (win.w < .5) { Y = (Y - 16 / 255.0) * 255 / 219; C *= 255 / 224.0; } float R = Y + 2 * (1 - win.y) * C.y, B = Y + 2 * (1 - win.z) * C.x; return float4(saturate(float3(R, (Y - win.y * R - win.z * B) / (1 - win.y - win.z), B)), 1);
}
/* ---- the ground of the window: the cover as very soft light, and the sound as low hills of light in its colours ---- */
float bands16(float u) { float x = u * 15, s = 0, n = 0; for (int i = 0; i < 16; i++) { float d = x - i, w = exp(-d * d * .62); s += band[i >> 2][i & 3] * w; n += w; } return s / n; }
float bands8(float u) { float x = u * 7, s = 0, n = 0; for (int i = 0; i < 8; i++) { float d = x - i, w = exp(-d * d * .8); s += (i < 4 ? music[i & 3] : mouse[i & 3]) * w; n += w; } return s / n; }
float hillLight(float d, float h, float crest) { float up = saturate(h * 22); float z = .009 + look.z, c = .0042 + look.z * .6; float in_ = smoothstep(-z, z, d); return up * (.12 * exp(-abs(d) / (d < 0 ? .026 : .05)) + in_ * .21 * exp(-max(d, 0) / .22)) + up * crest * (.0042 / c) * exp(-d * d / (c * c)); }
float4 lamp(Q i) : SV_Target {
  float2 uv = i.uv, c = (uv - .5) * (win.w > 1 ? float2(1, 1 / win.w) : float2(win.w, 1)) * .88 + .5; float3 p = lerp(bent.SampleLevel(lin, c, 0).rgb, soft.SampleLevel(lin, c, 0).rgb, win.x);
  float l = dot(p, float3(.3, .59, .11)); p = max(0, l + (p - l) * 1.35); p *= min(1, .52 / max(l, .01)); float2 q = (uv - float2(.30, .40)) * float2(1, .85); float v = (1 - .55 * smoothstep(.15, .95, length(q))) * lerp(1, .70, smoothstep(.35, 1, uv.y));
  float3 o = box.rgb * (1 - .45 * win.y) + p * .50 * win.y * v;
  if (box.w > .002) { float u = uv.x, side = .35 + .65 * smoothstep(0, .10, u) * smoothstep(1, .90, u), h1 = bands16(u) * look.y * box.w * side, h2 = bands8(u) * look.y * box.w * side * 1.12; float3 c1 = lerp(lerp(tone2.rgb, tone.rgb, smoothstep(.05, .5, u)), tone3.rgb, smoothstep(.5, .95, u)), c2 = lerp(tone.rgb, tone2.rgb, smoothstep(.1, .9, u)); o += (c2 * hillLight(uv.y - look.x + h2, h2, 0) * .55 + c1 * hillLight(uv.y - look.x + h1, h1, .15) * .85) * box.w; }
  o = lerp(o, 1, look.w); float grain = (frac(52.9829189 * frac(dot(i.p.xy, float2(.06711056, .00583715)))) - .5) / 255.0 * step(look.z, .001); return float4(saturate(o + grain) * win.z, win.z);
}
