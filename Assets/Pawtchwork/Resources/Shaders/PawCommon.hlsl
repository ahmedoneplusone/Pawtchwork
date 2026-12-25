// Shared lighting helpers for every Pawtchwork surface shader.
#ifndef PAW_COMMON_INCLUDED
#define PAW_COMMON_INCLUDED

// globals pushed by the game (Pawtchwork.Look)
half4 _PawShadowTint;
half4 _PawAmbSky;
half4 _PawAmbEquator;
half4 _PawAmbGround;
half4 _PawRimColor;
half _PawAmbStrength;
half _PawVivid;      // how much richer than painted the colours are drawn (1 = as painted)
half _PawShadeHue;   // how far the shade keeps each surface's own hue (0 = plain shadow tint)

// richer colour: push every surface away from its own grey
half3 PawPop(half3 albedo)
{
    half v = _PawVivid > 0.01h ? _PawVivid : 1.0h;
    half l = dot(albedo, half3(0.3h, 0.59h, 0.11h));
    return max(lerp(l.xxx, albedo, v), 0.0h);
}

// the colour of the shaded side: the scene's shadow tint, pulled towards the surface's own hue so that
// orange stays orange and pink stays pink in the shade instead of greying out
half3 PawShade(half3 albedo, half3 tint)
{
    half m = max(max(albedo.r, albedo.g), max(albedo.b, 0.05h));
    return tint * lerp(half3(1.0h, 1.0h, 1.0h), saturate(albedo / m), _PawShadeHue);
}

// Window / sunbeam light mask, projected along the key light onto the ground plane.
TEXTURE2D(_PawLightMask);
SAMPLER(sampler_PawLightMask);
float4 _PawLightMaskST;   // xy = 1 / world size, zw = offset
float4 _PawLightDir;      // xyz = direction towards the light, w = 1 when a mask is active

half PawLightMask(float3 posWS)
{
    if (_PawLightDir.w < 0.5) return 1.0h;
    float t = posWS.y / max(_PawLightDir.y, 0.2);
    float2 p = posWS.xz - _PawLightDir.xz * t;
    float2 uv = p * _PawLightMaskST.xy + _PawLightMaskST.zw;
    return SAMPLE_TEXTURE2D(_PawLightMask, sampler_PawLightMask, uv).r;
}

half3 PawHemi(float3 n)
{
    half up = saturate(n.y);
    half down = saturate(-n.y);
    half3 c = lerp(_PawAmbEquator.rgb, _PawAmbSky.rgb, up);
    return lerp(c, _PawAmbGround.rgb, down);
}

// ---------------------------------------------------------------- procedural helpers
float PawHash31(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float3 PawHash33(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

float PawNoise(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = PawHash31(i), b = PawHash31(i + float3(1, 0, 0));
    float c = PawHash31(i + float3(0, 1, 0)), d = PawHash31(i + float3(1, 1, 0));
    float e = PawHash31(i + float3(0, 0, 1)), g = PawHash31(i + float3(1, 0, 1));
    float h = PawHash31(i + float3(0, 1, 1)), k = PawHash31(i + float3(1, 1, 1));
    return lerp(lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y), lerp(lerp(e, g, f.x), lerp(h, k, f.x), f.y), f.z);
}

float PawFbm(float3 p)
{
    return PawNoise(p) * 0.65 + PawNoise(p * 2.13 + float3(5.2, 1.3, 7.7)) * 0.35;
}

float PawCellular(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    float md = 8.0;
    [unroll] for (int z = -1; z <= 1; z++)
    [unroll] for (int y = -1; y <= 1; y++)
    [unroll] for (int x = -1; x <= 1; x++)
    {
        float3 g = float3(x, y, z);
        float3 r = g + PawHash33(i + g) - f;
        md = min(md, dot(r, r));
    }
    return sqrt(md);
}

// anti-aliased step: 0 below the edge, 1 above
float PawAAStep(float edge, float x)
{
    float w = max(fwidth(x) * 0.8, 1e-4);
    return smoothstep(edge - w, edge + w, x);
}

// 1 inside a 2D signed distance shape, 0 outside, anti-aliased
float PawFill(float d)
{
    float w = max(fwidth(d) * 0.8, 1e-4);
    return 1.0 - smoothstep(-w, w, d);
}

float PawSeg(float2 p, float2 a, float2 b)
{
    float2 pa = p - a, ba = b - a;
    float h = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-6));
    return length(pa - ba * h);
}

float PawTaper2D(float2 p, float2 a, float2 b, float ra, float rb)
{
    float2 pa = p - a, ba = b - a;
    float h = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-6));
    return length(pa - ba * h) - lerp(ra, rb, h);
}

#endif
