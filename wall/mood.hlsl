/* ---- the weather outside, laid over any wallpaper: all of it in one pass, small ----
   bands: 0 fog, clouds, shafts, rain | 1 drops on the glass, snow, lightning now, where it is | 2 how far the clouds have gone, the fog, seconds, how the rain slants
          3 the light: x y, gold, night | 4 its colour, stars | 5 the sky: 0 unknown 1 a sheet 2 a line; that line; bloom; what falls is: 0 rain .. 1 snow
   t12 the picture small, t19 the same very soft, t18 where the sky is, t3 what sits on the glass, t22 what is in the air */
float skyOf(float2 s, bool soft) { float4 z = bands[5]; [branch] if (z.x < .5) return 0; [branch] if (z.x < 1.5) { float2 k = sheetT.SampleLevel(lin, s, 0).rg; return soft ? k.y : k.x; } return smoothstep(z.y + .02, z.y - .07, s.y); }
/* 0 right before us .. 1 as far as it goes */
float farOf(float2 uv, float2 s, float sky) {
  float f; [branch] if (l5.z > 2.5) f = 1 - nearT.SampleLevel(lin, s, 0).r; else if (bands[5].x > 1.5) { float d = saturate((s.y - bands[5].y) / max(1 - bands[5].y, .05)); f = lerp(.96, .08, sqrt(d)); }
  else if (l5.z > .5) { f = lerp(.24, 1 - smoothstep(.15, .85, depthMap.SampleLevel(lin, s, 0)), .72); [branch] if (l5.z > 1.5) f *= 1 - .55 * nearT.SampleLevel(lin, s, 0).r; } else f = lerp(.80, .30, uv.y);
  return max(f, sky);
}
float three(float2 p) { float a = noise(p) * .54; p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 7.3; a += noise(p) * .29; p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 3.1; return a + noise(p) * .17; }
Two ps_mood(V v) {
  Two o; float2 uv = v.uv, s = place(uv), g = onWall(uv); float wa = wallAspect(), a = win.x / win.y, t = bands[2].z, up = .25 + .75 * day.w; float2 p = float2(g.x * wa, g.y); float4 z0 = bands[0], z1 = bands[1], z5 = bands[5]; float3 mean = float3(air.zw, water.z);
  float3 b = small_.SampleLevel(lin, s, 0).rgb, W = round_(prepT, s, l6.xy); float l = lum(b), L = lum(W), sky = skyOf(s, bands[4].w < .003), far = farOf(uv, s, sky); float3 m = 1, c = 0, lit = lerp(1, saturate(mean / max(max(mean.r, max(mean.g, mean.b)), .02)), .45);
  /* shadows of clouds wander over the land, the light between them is a little warmer; the sky itself hardly takes part */
  [branch] if (z0.y > .003) { float2 q = float2(p.x * .62, p.y * 1.05) + float2(bands[2].x, bands[2].x * .13); float n = noise(q * 1.25) * .60 + noise(q * 2.7 + 11) * .28 + noise(q * 6.1 + 5) * .12, k = smoothstep(.38, .60, n) * z0.y * (1 - .70 * sky); m *= lerp(1, float3(.30, .38, .52), k) * (1 + float3(.16, .12, .05) * z0.y * smoothstep(.44, .24, n) * (1 - sky)); }
  /* light that comes in slantwise, broken by something far above */
  [branch] if (z0.z > .003) { float2 e = p - float2(bands[3].x * wa, bands[3].y); float an = atan2(e.x, e.y), D = length(e), r = 0, w = 1; for (int i = 0; i < 3; i++) { float k = 4.1 * pow(2.1, i); r += w * noise(float2(an * k + i * 13 + t * (.016 + .007 * i), 3.3 + i * 5 + t * (.024 + .009 * i))); w *= .62; } r = smoothstep(.62, 1.62, r) * smoothstep(2.1, .5, D) * smoothstep(.25, .95, D); float k = r * z0.z * (.30 + .70 * far); c += bands[4].rgb * k * (.016 + .10 * up + .50 * L); m *= 1 + .10 * k; }
  /* what is bright shines a little beyond itself, as through moist air */
  [branch] if (z5.z > .003) { m *= 1 - .10 * z5.z; c += W * z5.z * (.10 + .26 * smoothstep(0, .7, L)); }
  /* the moon stands beyond the corner */
  [branch] if (bands[3].w > .003) { float2 e = p - float2(bands[3].x * wa, bands[3].y); c += float3(.50, .68, 1) * bands[3].w * exp(-dot(e, e) * 1.15) * (.0020 + .030 * up * L + .006 * up) * (.45 + .55 * far); }
  /* fog lies in banks: the far ones slow and thick, the near ones thin, and never before what stands right in front */
  [branch] if (z0.x > .003) {
    float x = bands[2].y; float2 q = float2(p.x, p.y * 2.3); float n1 = three(q * .95 + float2(x, x * .06)), n2 = three(q * 1.9 + float2(x * 2.1 + 31, 4 + (n1 - .5) * 1.5)), low = smoothstep(.40, 1.02, g.y) * (1 - sky);
    float d = z0.x * (.10 + 2.35 * far * far * (1 - .40 * sky)) * (.34 + 1.40 * smoothstep(.30, .70, n1)) + z0.x * (.14 + 1.05 * low) * smoothstep(.40, .74, n2) * (.25 + .75 * far); float k = 1 - exp(-1.35 * d);
    float3 h = (lerp(W, L, .55) * .62 + lum(mean) * (.34 + .28 * day.w) + .006 * up) * float3(.965, 1, 1.045); { /* it takes on a little of the colour of the light in it */ float3 q = W + mean * .6 + .004; h *= lerp(1, q / max(lum(q), .004), .38); } h *= 1 + .34 * (n1 - .5) + .10 * smoothstep(.5, -.2, g.y); m *= 1 - k; c = c * (1 - .5 * k) + h * k;
  }
  /* far rain is no drops but veils that the wind carries by */
  [branch] if (z0.w > .003) { float x = p.x + p.y * bands[2].w; float n = noise(float2(x * 74, p.y * 5.5 - t * 9)) * .55 + noise(float2(x * 131 + 9, p.y * 9 - t * 13)) * .45, gust = smoothstep(.25, .85, noise(float2(x * 1.9 - t * .30, p.y * .55 - t * .22))); float k = smoothstep(.42, .98, n) * (.22 + .95 * gust) * far * z0.w; float haze_ = z0.w * far * (.17 + .28 * gust); m *= 1 - haze_; c += (lerp(W, L, .5) * .80 + lum(mean) * .22) * haze_ * float3(.95, 1, 1.05) + lit * k * (.004 + .016 * up + .032 * L); }
  /* air full of snow is paler far away; plain, for this is drawn fine and often */
  [branch] if (z1.y > .003) { float k = z1.y * far * far * .30; m *= 1 - k; c = c * (1 - k) + (lerp(W, L, .5) * .72 + lum(mean) * .34) * k * float3(.97, 1, 1.04); }
  /* a light behind the clouds, slow to come and slower to go */
  [branch] if (z1.z > .002) { float2 e = float2((g.x - z1.w) * wa * .60, g.y * 1.05 + .06); float glow = exp(-dot(e, e) * 1.55), top = z5.x > .5 ? .25 + .75 * sky : smoothstep(1.0, .05, g.y); m *= 1 + z1.z * (.10 + .62 * glow * (.35 + .65 * top)); c += float3(.58, .70, 1) * z1.z * glow * top * (.004 + .060 * smoothstep(.28, .80, three(p * 1.5 + 30))) * (.35 + up); }
  /* what is in the air */
  [branch] if (z0.w + z1.y + bands[4].w > .003) {
    float4 A = tmpT.SampleLevel(lin, uv, 0); float st = bands[4].w; [branch] if (st > .003) { c += A.rgb * st * sky * smoothstep(.20, .015, l); A *= saturate((z0.w + z1.y) * 4); }
    float3 r = lerp(A.rgb, A.a * l * .56, smoothstep(.16, .46, l)), f = max(A.rgb, A.a * saturate(l * 1.30 + .09)); float al = saturate(A.a), k = .74 + .5 * saturate(l * 1.6) + .9 * z1.z; m *= 1 - al; c = c * (1 - al) + lerp(r, f, z5.w) * k;
  }
  /* and last the window itself: hardly misted, clear where water ran, and in each drop the whole view upside down */
  [branch] if (z1.x > .003) {
    float4 A = airT.SampleLevel(lin, uv, 0); float in_ = smoothstep(0, .16, z1.x), cover = saturate(A.w) * in_, wet = saturate(-A.z * 3), mist_ = z1.x * .26 * (1 - .55 * wet) * (.80 + .4 * noise(p * 2.3 + 60)); m *= 1 - mist_; c = c * (1 - mist_) + (W * .96 + mean * .05) * mist_; c += (W * .030) * wet * in_ * (1 - cover);
    [branch] if (cover > .004) { float2 n = A.xy / max(saturate(A.w), .02); float r = length(n); float2 q = saturate(uv - n * float2(.17 / a * 1.5, .215) + float2(0, -.02)); float3 d = small_.SampleLevel(lin, crop.xy + q * crop.zw, 0).rgb * 1.06; d *= (1 - .74 * smoothstep(.58, 1.02, r)) * (1.03 + .46 * n.y); d += W * .16 * smoothstep(.15, .95, n.y); m *= 1 - cover; c = c * (1 - cover) + d * cover; }
    c += lit * max(A.z, 0) * in_ * (.045 + .17 * up + .55 * L);
  }
  o.m = float4(m, 1); o.a = float4(c, lum(m)); return o;
}
