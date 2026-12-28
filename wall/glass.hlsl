// Smoked glass, computed for every pixel: bent at its edge and lit from above.
cbuffer C : register(b0) { float4 win; float4 box; float4 look; float4 tone; float4 music; float4 mouse; float4 from; float4 band[4]; float4 tone2; float4 tone3; float4 beat; float4 age; float4 force_; }
Texture2D soft : register(t0); Texture2D bent : register(t1); SamplerState lin : register(s0);
float4 glass_vs(uint i : SV_VertexID) : SV_Position { float s = win.z, pad = (34 + 34 * look.w) * s; float2 a = max(box.xy - pad, 0), b = min(box.xy + box.zw + pad, win.xy); float2 p = float2(i & 1 ? b.x : a.x, i & 2 ? b.y : a.y); return float4(p.x / win.x * 2 - 1, 1 - p.y / win.y * 2, 0, 1); }
float field(float2 p, float2 half_, float r) { float2 q = abs(p) - half_ + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
/* Behind the edge a large window needs very little, so that comes first and alone; only the rim is bent, lit and shaded. No song and no screen edge here: the glass of the bar has those, and each line of it costs the driver time before the first picture. */
float4 glass_ps(float4 pos : SV_Position) : SV_Target {
  float s = win.z; float2 p = pos.xy, c = box.xy + box.zw / 2, hf = box.zw / 2, at = p - from.xy; float r = min(look.x, min(hf.x, hf.y)), dd = field(p - c, hf, r), dark = look.y, inside = saturate(.5 - dd), shade = 0, more = 0; float2 bend = 0; float e = 0, lens = 0;
  [branch] if (dd > -11 * s) {
    if (inside < 1) { float sd = max(field(p - float2(0, 8 * s) - c, hf, r) + 6 * s, 0) / (14 * s), n = max(dd, 0) / (3 * s); shade = .40 * exp(-sd * sd) + .2 * exp(-n * n); }
    float2 e1 = float2(.5, 0), e2 = float2(0, .5), nrm = float2(field(p + e1 - c, hf, r) - field(p - e1 - c, hf, r), field(p + e2 - c, hf, r) - field(p - e2 - c, hf, r)); nrm /= max(length(nrm), .001);
    e = saturate(1 + dd / (11 * s)); lens = e * e * e; bend = nrm * lens * 26 * s; dark -= .34 * lens;
    float edge = saturate(1 - abs(dd + .75 * s) / (.8 * s)), up = max(0, -nrm.y * .85 - nrm.x * .4), low = max(0, nrm.y * .8 + nrm.x * .5), lit = .12 + .40 * pow(up, 1.4) + .16 * low * low; more += edge * lit + lens * .035;
  }
  float3 col = soft.SampleLevel(lin, at / from.zw, 0).rgb; [branch] if (e > 0) col = lerp(col, bent.SampleLevel(lin, (at - bend) / from.zw, 0).rgb, min(1, e * 1.5) * .75);
  float l = dot(col, float3(.3, .59, .11)); col = min(max(0, l + (col - l) * 1.45), .82) * (1 - dark) + float3(tone2.w, tone3.w, mouse.w) * dark + more;
  float grain = (frac(52.9829189 * frac(dot(pos.xy, float2(.06711056, .00583715)))) - .5) / 255.0;
  return float4(saturate(col + grain) * inside, saturate(inside + (1 - inside) * shade)) * look.z;
}
/* ---- a picture made small and soft, for the glass that lies over it; look.xy = one step ---- */
float4 small_ps(float4 pos : SV_Position) : SV_Target { float2 u = pos.xy / win.xy; float3 c = 0; for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) c += soft.SampleLevel(lin, u + (float2(x, y) - 1.5) * look.xy, 0).rgb; return float4(c / 16, 1); }
float4 blur_ps(float4 pos : SV_Position) : SV_Target { float2 u = pos.xy / win.xy; static const float w[5] = {.227, .1946, .1216, .0541, .0162}; float3 c = soft.SampleLevel(lin, u, 0).rgb * w[0]; for (int i = 1; i < 5; i++) c += (soft.SampleLevel(lin, u + look.xy * i, 0).rgb + soft.SampleLevel(lin, u - look.xy * i, 0).rgb) * w[i]; return float4(c, 1); }
