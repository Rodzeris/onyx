/* ---- for scenes made of prepared layers. Stands behind the common beginning of wall.hlsl; what begins with a_ may be used by all of them (kit/STAGE.md) ---- */
Texture2D<float4> A1 : register(t4); Texture2D<float4> A2 : register(t5); Texture2D<float4> A3 : register(t6); Texture2D<float4> A4 : register(t7); Texture2D<float4> A5 : register(t8); Texture2D<float4> A6 : register(t9); Texture2D<float4> A7 : register(t10); Texture2D<float4> A8 : register(t11);
/* a value that wanders between 0 and 1 and never comes back the same way; any speed, any seed */
float a_wander(float t, float seed) { return .5 + .25 * sin(t * 1.9 + seed * 5.3) + .16 * sin(t * 3.37 + seed * 9.1 + 1.7 * sin(t * .71 + seed)) + .09 * sin(t * 7.73 + seed * 3.1); }
/* These three are worked out once for the whole picture (Stage::draw), so they cost nothing; seed = 0 to 15, whole numbers; two fires need two seeds.
   Fire: how bright it is now, about .72 to 1.2, 1 in the middle: a large slow breath and a small quick part */
float a_fire(uint seed) { return bands[seed >> 2 & 3][seed & 3]; }
/* where the middle of its light has gone, -1 to 1 each way: a little shift of the lit layer (.002) makes the shadows dance */
float2 a_fireAt(uint seed) { float4 b = bands[4 + (seed >> 1 & 3)]; return seed & 1 ? b.zw : b.xy; }
/* candle or old bulb: nearly still, now and then a small dip; .75 to 1 */
float a_candle(uint seed) { return bands[8 + (seed >> 2 & 3)][seed & 3]; }
/* snow or slow dust: p = v.uv * float2(16/9.0, 1), size = radius of a near flake in heights of the picture (.0035), speed in heights a second, wind the same way sideways. One call is one depth: call it 3 to 5 times, smaller, slower and dimmer the farther. Returns 0 to 1 */
float a_flakes(float2 p, float t, float size, float speed, float wind, float many, float seed) {
  float cell = size * 14; p.x += wind * t + .35 * cell * sin(t * .43 + p.y * 5 + seed); p.y -= speed * t; p += seed * float2(3.71, 1.93); float2 q = p / cell, i = floor(q), f = q - i; float4 r = rnd.Load(int3((int2)i & 255, 0)); float r2 = frac(r.w * 13.7 + r.x);
  if (r2 > many) return 0; float R = 1 / 14.0 * (.55 + .75 * r.z); float2 m = float2(.22 + .56 * r.x + .13 * sin(t * (.5 + r.y) + r.z * 40), .16 + .68 * r.y); float d = length(f - m), e = max(fwidth(q.y), .0001); return smoothstep(R + e, R * .25, d) * (.55 + .45 * r.w);
}
/* rain: p as above, len = length of a streak in heights (.05), slant sideways for each height; 2 or 3 depths. Returns 0 to 1 */
float a_rain(float2 p, float t, float thin, float len, float speed, float slant, float many, float seed) {
  p.x -= p.y * slant; float w = thin * 16; float col = floor(p.x / w + seed * 17.3), fx = frac(p.x / w + seed * 17.3); float4 c = rnd.Load(int3((int)col & 255, (int)(seed * 31) & 255, 0)); float y = (p.y - t * speed * (.85 + .3 * c.x)) / (len * 5) + c.y * 7; float row = floor(y), fy = y - row; float4 r = rnd.Load(int3((int)col & 255, ((int)row + (int)(c.z * 255)) & 255, 0));
  [branch] if (r.x > many) return 0; float m = .15 + .7 * r.y, e = fwidth(p.x) / w; float x = abs(fx - m); float along = fy * 5; return smoothstep(1 / 32.0 + e, 0, x) * min(1, (1 / 16.0) / max(e, 1e-4)) * smoothstep(0, .75, along) * smoothstep(1, .85, along) * (.4 + .6 * r.z);
}
/* steam or smoke: q = where in its own box, x -1..1 across, y 0 at the foot to 1 at the top. Returns how much is there, 0 to 1; add it as light: c += float3(.8,.85,.9) * s * how bright it is there */
float a_steam(float2 q, float t, float seed) {
  float o = 0; [branch] if (q.y > 0 && q.y < 1 && abs(q.x) < 1) { float up = q.y; float2 s = float2(q.x * 1.3 + seed * 5, q.y * 1.9 - t * .23); float b = noise(s * float2(1.1, .9) + float2(0, -t * .05)) - .5; float x = q.x + b * up * 1.1 + .22 * up * sin(up * 4.1 - t * .47 + seed); float n = noise(float2(x * 3.1 + seed * 3, q.y * 2.6 - t * .31)), m = noise(float2(x * 7.3 - seed, q.y * 5.1 - t * .43));
  float wide = .22 + .55 * up, body = saturate(1 - abs(x) / wide); body *= body * (3 - 2 * body); float thread = 1 - abs(2 * n - 1); o = body * (.25 * n + .9 * thread * thread * thread * (.5 + m)) * smoothstep(0, .10, up) * smoothstep(1, .35, up) * smoothstep(1, .7, abs(q.x)); } return o;
}
/* things that move in the wind or on water: how far to look aside. much = a soft mask here (0: it stands still), amp in heights of the picture. The mask has to run out softly over at least 3 * amp: then nothing can tear or fold */
float2 a_wind(float2 uv, float t, float much, float amp, float grain_, float seed) {
  float2 p = uv * float2(16 / 9.0, 1); float gust = .35 + .65 * noise(p * 1.3 + float2(-t * .21, seed)); float2 w = float2(sin(t * 1.13 + dot(p, float2(5.1, 3.7)) + seed) + .5 * sin(t * 2.17 + dot(p, float2(-7.3, 9.1))), .45 * sin(t * 1.41 + dot(p, float2(6.7, -4.3)) + seed * 2)); w += (noise2(p * grain_ + float2(t * .35, -t * .22)) - .5) * 1.4; return w * gust * much * amp * float2(9 / 16.0, 1) * .6;
}
/* reflections on water: d = 0 at the far shore to 1 at the lower edge */
float2 a_water(float2 uv, float t, float d, float amp) { float z = 1 / (d + .07); float2 q = float2((uv.x - .5) * z * 4, z * 5); float a = noise(q * float2(1, 2.3) + float2(0, t * .35)) - .5, b = noise(q * float2(2.7, 5.1) + float2(3, -t * .47)) - .5; return float2(.35 * a + .2 * b, a + .6 * b) * amp * (.25 + d); }
/* parallax: near = a depth map, white near; the place to read all the layers from when the eye has moved by eye (parts of the picture, keep it under .006). Soften the depth map and let near things grow over their edge by a few points, or a rim is seen */
float2 a_depth(Texture2D<float4> near, float2 uv, float2 eye) { float d = near.SampleLevel(lin, uv, 0).r; float2 q = uv - eye * (d - .5); d = near.SampleLevel(lin, q, 0).r; return uv - eye * (d - .5); }
/* the eye breathes very slowly by itself */
float2 a_eye(float t, float much) { return float2(sin(t * .173), .6 * sin(t * .119 + 1.3)) * much; }
