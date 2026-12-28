// The photo and the glass above it. Everything is computed in whole pixels of the screen.
cbuffer Photo : register(b0) {
  float4 map;    // x, y of the photo's corner on the screen, zoom, edge of the intermediate picture (x)
  float4 size;   // width and height as seen, width and height of the level as stored
  float4 lev;    // level pixels per photo pixel, stretch of the kernel, level, tile
  float4 turn;   // swap, flip x, flip y, columns of tiles
  float4 rows;   // first row of the intermediate, number of rows, alpha of the photo, clip left
  float4 flag;   // lut, tones, has alpha, unused
  float4 stage;  // colour behind transparent places
  float4 spin;   // cos, sin, centre x, y
}
Texture2DArray photo : register(t0); Texture2D half_ : register(t1); Texture3D lut : register(t2); SamplerState lin : register(s0);

float4 vs(uint i : SV_VertexID) : SV_Position { return float4(i & 1 ? 1 : -1, i & 2 ? -1 : 1, 0, 1); }
float4 fetch(int i, int j) { /* i goes across the screen, j down */
  int2 m = int2(size.zw) - 1; int2 p = turn.x > .5 ? int2(j, i) : int2(i, j); p = clamp(p, 0, m); int L = (int)lev.z, T = (int)lev.w >> L; if (T <= 0) return photo.Load(int4(p, 0, L)); int2 t = p / T; return photo.Load(int4(p - t * T, t.y * (int)turn.w + t.x, L));
}
float cubic(float x) { x = abs(x); return x < 1 ? (1.5 * x - 2.5) * x * x + 1 : x < 2 ? ((-.5 * x + 2.5) * x - 4) * x + 2 : 0; }
float across(float sx) { float p = (sx - map.x) / map.z; if (turn.y > .5) p = size.x - p; return p * lev.x; }
float down(float sy) { float p = (sy - map.y) / map.z; if (turn.z > .5) p = size.y - p; return p * lev.x; }
/* first across, then down: the kernel widens as the photo gets smaller, so nothing flickers */
float4 ps_across(float4 pos : SV_Position) : SV_Target {
  float u = across(pos.x + rows.w); int j = (int)pos.y + (int)rows.x; float r = lev.y; int a = (int)ceil(u - 2 * r - .5), b = (int)floor(u + 2 * r - .5); float4 c = 0; float w = 0;
  [loop] for (int i = a; i <= b; i++) { float k = cubic((i + .5 - u) / r); c += k * fetch(i, j); w += k; } return saturate(c / w);
}
float4 finish(float4 c, float2 s) {
  if (flag.z > .5) c.rgb = c.a > .002 ? saturate(c.rgb / c.a) : 0; else c.a = 1;
  if (flag.y > .5) { float g = dot(c.rgb, float3(.2126, .7152, .0722)); c.rgb = g; }
  if (flag.x > .5) c.rgb = lut.SampleLevel(lin, c.rgb * (32.0 / 33) + .5 / 33, 0).rgb;
  if (flag.z > .5) { int2 q = (int2)floor((s - map.xy) / 12); float d = (q.x + q.y) & 1 ? .045 : 0; float l = dot(stage.rgb, .3333); c.rgb = c.rgb * c.a + (1 - c.a) * saturate(stage.rgb + (l > .5 ? -d : d)); }
  float2 e = saturate(s - map.xy + .5) * saturate(map.xy + size.xy * map.z - s + .5); float a = e.x * e.y * rows.z; return float4(c.rgb * a, a);
}
float4 ps_down(float4 pos : SV_Position) : SV_Target {
  float v = down(pos.y); float r = lev.y; int a = (int)ceil(v - 2 * r - .5), b = (int)floor(v + 2 * r - .5), x = (int)(pos.x - rows.w), top = (int)rows.x, last = (int)rows.y - 1; float4 c = 0; float w = 0;
  [loop] for (int j = a; j <= b; j++) { float k = cubic((j + .5 - v) / r); c += k * half_.Load(int3(x, clamp(j - top, 0, last), 0)); w += k; } return finish(saturate(c / w), pos.xy);
}
float4 ps_exact(float4 pos : SV_Position) : SV_Target { return finish(fetch((int)floor(across(pos.x)), (int)floor(down(pos.y))), pos.xy); }
/* while it is being turned */
float4 ps_spin(float4 pos : SV_Position) : SV_Target {
  float2 d = pos.xy - spin.zw, s = spin.zw + float2(d.x * spin.x + d.y * spin.y, d.y * spin.x - d.x * spin.y); float4 c = 0; /* four places of every point: nothing shimmers while it turns */
  [unroll] for (int k = 0; k < 4; k++) { float2 o = float2(k & 1 ? .375 : -.125, k & 2 ? .125 : -.375); if (k & 1) o.y += .25; if (k & 2) o.x -= .25; float u = across(s.x + o.x) - .5, v = down(s.y + o.y) - .5; int i = (int)floor(u), j = (int)floor(v); float2 f = float2(u - i, v - j); c += .25 * lerp(lerp(fetch(i, j), fetch(i + 1, j), f.x), lerp(fetch(i, j + 1), fetch(i + 1, j + 1), f.x), f.y); } return finish(c, s);
}

/* ---- glass ---- */
cbuffer Glass : register(b1) { float4 win; float4 box; float4 look; float4 mouse; float4 ground; /* w: light from above */ }
Texture2D soft : register(t3); Texture2D bent : register(t4); Texture2D scene : register(t5);
cbuffer Blur : register(b2) { float4 step_; }
float4 ps_small(float4 pos : SV_Position) : SV_Target { /* a quarter of the size */ float2 k = step_.xy, p = pos.xy * step_.zw; return .25 * (scene.SampleLevel(lin, p + k * float2(-1, -1), 0) + scene.SampleLevel(lin, p + k * float2(1, -1), 0) + scene.SampleLevel(lin, p + k * float2(-1, 1), 0) + scene.SampleLevel(lin, p + k, 0)); }
float4 ps_blur(float4 pos : SV_Position) : SV_Target { float2 uv = pos.xy * step_.zw; float4 c = 0; float w = 0; [unroll] for (int i = -9; i <= 9; i++) { float o = i * 2 + .5, k = exp(-o * o / (2 * 8.0 * 8.0)); c += k * scene.SampleLevel(lin, uv + step_.xy * o, 0); w += k; } return c / w; }
float4 ps_copy(float4 pos : SV_Position) : SV_Target { return float4(scene.Load(int3(pos.xy, 0)).rgb, 1); }

/* a film made for bright screens (step_.x: 1 HLG, 2 PQ), here in linear light, brought to an ordinary one without burning out; the same in film.cpp */
float4 ps_tone(float4 pos : SV_Position) : SV_Target {
  float3 l = scene.Load(int3(pos.xy, 0)).rgb; if (step_.x < 1.5) { float y = max(dot(l, float3(.2126, .7152, .0722)) / 1.04, 1e-6); l *= pow(y, .0885) * 4.737; } else l *= .394;
  float y = max(dot(l, float3(.2126, .7152, .0722)), 1e-5), k = .72, t = y <= k ? y : k + (1 - k) * (1 - exp(-(y - k) / (1 - k))); float3 o = max(l * t / y, 0); float m = max(o.r, max(o.g, o.b)); if (m > 1) o = lerp(o, t, saturate((m - 1) / max(m - t, 1e-4))); return float4(pow(saturate(o), 1 / 2.2), 1);
}
float4 vs_glass(uint i : SV_VertexID) : SV_Position { float pad = 34 * win.z; float2 a = max(box.xy - pad, 0), b = min(box.xy + box.zw + pad, win.xy); float2 p = float2(i & 1 ? b.x : a.x, i & 2 ? b.y : a.y); return float4(p.x / win.x * 2 - 1, 1 - p.y / win.y * 2, 0, 1); }
float field(float2 p, float2 h, float r) { float2 q = abs(p) - h + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
float4 ps_glass(float4 pos : SV_Position) : SV_Target {
  float s = win.z; float2 p = pos.xy, q = p - box.xy - box.zw / 2, hf = box.zw / 2; float r = min(look.x, min(hf.x, hf.y)), dd = field(q, hf, r), inside = saturate(.5 - dd), shade = 0;
  if (inside < 1) { float sd = max(field(q - float2(0, 8 * s), hf, r) + 6 * s, 0) / (14 * s), n = max(dd, 0) / (3 * s); shade = (.36 * exp(-sd * sd) + .2 * exp(-n * n)) * look.w; }
  float2 e1 = float2(.5, 0), e2 = float2(0, .5); float2 nrm = float2(field(q + e1, hf, r) - field(q - e1, hf, r), field(q + e2, hf, r) - field(q - e2, hf, r)); nrm /= max(length(nrm), .001); float3 col = 0;
  if (inside > 0) {
    float e = saturate(1 + dd / (11 * s)), lens = e * e * e; col = soft.SampleLevel(lin, p / win.xy, 0).rgb; float3 f = bent.SampleLevel(lin, (p - nrm * lens * 26 * s) / win.xy, 0).rgb; col = lerp(col, f, min(1, e * 1.5) * .75);
    float l = dot(col, float3(.3, .59, .11)); col = max(0, l + (col - l) * 1.3); col = min(col, .82); float dark = look.y - .30 * lens; float up_ = saturate(1 - (p.y - box.y) / (260 * s)); col = col * (1 - dark) + ground.rgb * dark + ground.w * up_ * up_;
    float edge = saturate(1 - abs(dd + .75 * s) / (.8 * s)), up = max(0, -nrm.y * .85 - nrm.x * .4), low = max(0, nrm.y * .8 + nrm.x * .5); col += edge * (.10 + .26 * pow(up, 1.4) + .10 * low * low) + lens * .03;
  }
  float grain = (frac(52.9829189 * frac(dot(pos.xy, float2(.06711056, .00583715)))) - .5) / 255.0; float a = inside + (1 - inside) * shade; return float4(saturate(col + grain) * inside, saturate(a)) * look.z;
}

/* ---- the light the photo throws into the room ---- */
cbuffer Room : register(b3) { float4 frame; /* where the photo lies */ float4 floor_; /* the colour of the ground, and how strong the light is */ float4 wins; /* window, shadow, scale */ }
float4 ps_room(float4 pos : SV_Position) : SV_Target { /* first very small and very soft */
  float2 uv = (pos.xy * step_.xy - .5) * step_.zw + .5; if (turn.y > .5) uv.x = 1 - uv.x; if (turn.z > .5) uv.y = 1 - uv.y; float2 lv = turn.x > .5 ? size.wz : size.zw; float4 c = 0; float w = 0;
  [loop] for (int j = -6; j <= 6; j++) [loop] for (int i = -6; i <= 6; i++) { float2 o = float2(i, j) / 6; float k = exp(-dot(o, o) * 2.4); float2 q = saturate(uv + o * .34) * lv; c += k * fetch((int)q.x, (int)q.y); w += k; } c /= w; if (flag.z > .5) c.rgb = c.a > .002 ? c.rgb / c.a : 0;
  if (flag.x > .5) c.rgb = lut.SampleLevel(lin, saturate(c.rgb) * (32.0 / 33) + .5 / 33, 0).rgb; return float4(c.rgb, 1);
}
float4 soft4(float2 uv, float2 n) { float2 p = uv * n - .5, i = floor(p), f = p - i, g = 1 - f; float2 w0 = g * g * g / 6, w1 = (4 - 6 * f * f + 3 * f * f * f) / 6, w3 = f * f * f / 6, w2 = 1 - w0 - w1 - w3, a = w0 + w1, b = w2 + w3, pa = (i - .5 + w1 / a) / n, pb = (i + 1.5 + w3 / b) / n; return a.y * (a.x * scene.SampleLevel(lin, float2(pa.x, pa.y), 0) + b.x * scene.SampleLevel(lin, float2(pb.x, pa.y), 0)) + b.y * (a.x * scene.SampleLevel(lin, float2(pa.x, pb.y), 0) + b.x * scene.SampleLevel(lin, float2(pb.x, pb.y), 0)); }
float4 ps_back(float4 pos : SV_Position) : SV_Target {
  float2 uv = pos.xy / wins.xy, n; scene.GetDimensions(n.x, n.y); float3 c = soft4(uv, n).rgb; float l = dot(c, float3(.2126, .7152, .0722)); c = max(0, l + (c - l) * 1.12) * floor_.w / (1 + 1.3 * l); c += floor_.rgb;
  float d = max(field(pos.xy - frame.xy - frame.zw / 2, frame.zw / 2, 0), 0) / (12 * wins.w), d2 = max(field(pos.xy - frame.xy - frame.zw / 2 - float2(0, 10 * wins.w), frame.zw / 2, 0), 0) / (44 * wins.w); c *= 1 - wins.z * (.26 * exp(-d * d) + .2 * exp(-d2 * d2));
  float grain = (frac(52.9829189 * frac(dot(pos.xy, float2(.06711056, .00583715)))) - .5) / 255.0; return float4(saturate(c + grain), 1);
}
