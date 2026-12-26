// Coat, face and lighting functions for the Pawtchwork cat shaders (needs Lighting.hlsl + PawCommon.hlsl).
#ifndef PAW_CAT_SHADE_INCLUDED
#define PAW_CAT_SHADE_INCLUDED

int Pat() { return (int)round(_Pattern); }

TEXTURE2D(_FaceTex);
SAMPLER(sampler_FaceTex);

// little four-pointed sparkles scattered over a surface; 1 inside one
float PawSparkles(float2 q, float density, float size)
{
    float2 g = q * density, cell = floor(g);
    float h = PawHash31(float3(cell, 3.7)), h2 = PawHash31(float3(cell, 9.1));
    float2 d = abs(frac(g) - float2(0.3 + 0.4 * h, 0.3 + 0.4 * h2));
    float r = size * (0.45 + 0.75 * PawHash31(float3(cell, 5.3)));
    float v = sqrt(d.x) + sqrt(d.y);
    return PawFill((v * v - r) * 0.5 / density) * step(0.25, h2);
}

// what a cat wears on its body: pyjamas, a starry cape, a raincoat, a jumper
half3 PawCloth(half3 c, float spine, float lateral)
{
    int kind = (int)round(_ClothC.z);
    if (kind == 0) return c;
    float hem = _ClothC.y + 0.018 * sin(lateral * 42.0);
    float in0 = PawFill(max(_ClothC.x - spine, spine - hem));
    if (_ClothC.w > 0.001) in0 *= 1.0 - PawFill(abs(lateral) - _ClothC.w * saturate(0.35 + (spine - _ClothC.x)));
    half3 k = _ClothA.rgb;
    if (kind == 1)
    {
        k = lerp(k, _ClothB.rgb, PawAAStep(0.5, abs(frac(lateral * 7.0 + 0.25) * 2.0 - 1.0)));
        k = lerp(k, _ClothB.rgb, PawFill(abs(spine - hem + 0.03) - 0.018));
        float b = min(length(float2(lateral, spine - 0.62)), min(length(float2(lateral, spine - 0.84)), length(float2(lateral, spine - 1.06))));
        k = lerp(k, _Ink.rgb, PawFill(b - 0.032));
        k = lerp(k, half3(1.0, 0.58, 0.05), PawFill(b - 0.022));
    }
    else if (kind == 2)
    {
        k = lerp(k, k * 0.55, smoothstep(_ClothC.x, hem, spine) * 0.7);
        k = lerp(k, _ClothB.rgb, PawSparkles(float2(lateral, spine), 6.5, 0.3));
        k = lerp(k, _ClothB.rgb, PawFill(abs(spine - hem + 0.03) - 0.012));
    }
    else if (kind == 3)
    {
        k = lerp(k, _ClothB.rgb, PawFill(abs(spine - hem + 0.05) - 0.016));
        k = lerp(k, _ClothB.rgb, PawFill(abs(abs(lateral) - _ClothC.w * saturate(0.35 + (spine - _ClothC.x)) - 0.03) - 0.01));
    }
    else
    {
        k = lerp(k, _ClothB.rgb, PawAAStep(0.5, frac(spine * 5.5)));
        k = lerp(k, k * 0.8, PawFill(abs(spine - hem + 0.03) - 0.02));
    }
    // the hem throws a soft shadow on the fur under it
    c *= lerp(1.0, 0.82, (1.0 - smoothstep(0.0, 0.05, spine - hem)) * step(hem, spine));
    return lerp(c, k, in0);
}

half3 BodyCoat(float3 p, float spine, float spineN, float belly, float lateral)
{
    int pat = Pat();
    half3 c = _CoatBase.rgb;
    float bellyIn = PawAAStep(0.5, belly);
    if (pat == 1) // tabby
    {
        float n = PawFbm(p * 2.3 + _Seed);
        float s = frac(spine * _Stripes + (n - 0.5) * 0.5 + abs(lateral) * 0.45);
        float stripe = PawAAStep(0.6, s) * (1.0 - PawAAStep(0.9, s));
        c = lerp(c, _CoatMark.rgb, stripe);
        c = lerp(c, _CoatBelly.rgb, PawAAStep(0.62, belly) * 0.9);
    }
    else if (pat == 2 || pat == 6) // patches / calico
    {
        float n1 = PawFbm(p * 1.3 + _Seed * 3.17);
        float a = PawAAStep(0.56, n1);
        c = lerp(c, _CoatMark.rgb, a);
        float n2 = PawFbm(p * 1.55 + _Seed * 5.71 + 11.3);
        c = lerp(c, _CoatMark2.rgb, PawAAStep(0.6, n2) * (1.0 - a));
        if (pat == 6) c = lerp(c, _CoatBelly.rgb, PawAAStep(0.66, belly));
    }
    else if (pat == 3) // tuxedo
    {
        c = lerp(c, _CoatBelly.rgb, PawAAStep(0.38, belly));
    }
    else if (pat == 4) // points
    {
        c = lerp(c, _CoatBelly.rgb, bellyIn * 0.6);
        c = lerp(c, _CoatMark.rgb, smoothstep(0.72, 1.0, spineN) * 0.7);
    }
    else if (pat == 5) // spots
    {
        float cell = PawCellular(p * 3.6 + _Seed);
        c = lerp(c, _CoatMark.rgb, (1.0 - PawAAStep(0.3, cell)) * (1.0 - bellyIn));
        if (_BodyA.z > 2.5) c = lerp(c, lerp(_CoatBase.rgb, _CoatMark.rgb, 0.35), (1.0 - PawAAStep(0.17, cell)) * (1.0 - bellyIn));
        c = lerp(c, _CoatBelly.rgb, bellyIn * 0.85);
    }
    else if (pat == 7) // socks
    {
        c = lerp(c, _CoatBelly.rgb, PawAAStep(0.7, belly));
    }
    else if (pat == 8) // mask (white cat with a coloured cap)
    {
        c = lerp(c, _CoatBelly.rgb, bellyIn * 0.5);
    }
    else // solid
    {
        c = lerp(c, _CoatBelly.rgb, bellyIn * 0.55);
    }
    if (_BodyA.w > 0.5)
    {
        // a broad pale tummy runs down even the longest cat: round at both ends, its edge soft with tufts
        float whole = spine / max(spineN, 0.02);
        float from = 0.49, to = max(whole * 0.96 - 0.16, 0.5);
        float past = max(max(from - spine, spine - to), 0.0);
        float strip = length(float2(lateral, past)) - 0.148 - 0.011 * sin(spine * 15.0) - 0.006 * sin(spine * 41.0 + 1.0);
        float on = PawFill(strip);
        c = lerp(c, _CoatBelly.rgb, on);
        if (_BodyA.z > 1.5 && _BodyA.z < 2.5)
        {
            float2 w = abs(frac(float2(lateral / 0.075 + 0.5, spine / 0.075)) - 0.5) * 0.075;
            c = lerp(c, lerp(_CoatBase.rgb, half3(0.72, 0.33, 0.08), 0.5), PawFill(min(w.x, w.y) - 0.008) * PawFill(strip + 0.012));
        }
    }
    if (_BodyA.z > 0.5 && _BodyA.z < 1.5)
    {
        c = lerp(c, half3(0.08, 0.10, 0.36), 0.45 * smoothstep(0.1, 0.24, abs(lateral)));
        c = lerp(c, half3(1.0, 0.72, 0.18), PawSparkles(float2(lateral, spine) + 7.3, 5.5, 0.24));
    }
    if (_BodyA.x > 0.5)
    {
        // a white locket on the chest
        float spot = length(float2((spine - 0.8) / 0.2, lateral / 0.125)) - 1.0;
        c = lerp(c, half3(0.97, 0.96, 0.93), bellyIn * (1.0 - smoothstep(-0.3, 0.05, spot)));
    }
    return PawCloth(c, spine, lateral);
}

// ---------------------------------------------------------------- the face
// Every cat has its own face: Cast.cs holds the numbers, Look.NewCatMaterial sets the fixed ones and CatView
// moves the lids, pupils, brows, mouth and tongue. q is the face plane: x to the cat's right, y up to the ears.

// the colour for a drawn line (closed eyes, brows, mouth): dark ink, or a pale one where the fur under it is dark,
// so a black cat's sleeping face can still be read
half3 PawLine(half3 under)
{
    half l = dot(under, half3(0.3, 0.59, 0.11));
    return lerp(half3(0.78, 0.74, 0.86), _Ink.rgb, smoothstep(0.1, 0.26, l));
}

half3 PawBrow(half3 c, float2 d, float s, float sz, float Ry, float on)
{
    float L = 0.07 * sz;
    float2 bc = float2(0.0, Ry + 0.042 * sz + _BrowA.z);
    float2 a = bc + float2(-s * L, -_BrowA.y * L);     // inner end
    float2 b = bc + float2(s * L, _BrowA.y * L);       // outer end
    float m = PawSeg(d, a, b) - 0.015 * sz * _BrowA.x;
    return lerp(c, lerp(PawLine(c), c, 0.1), PawFill(m) * on * step(0.01, _BrowA.x));
}

half3 PawEye(half3 c, float2 q, float s, float on)
{
    bool left = s < 0.0;
    float sz = _EyeA.z * (left ? _EyeB.x : 1.0);
    float2 d = q - float2(s * _EyeA.x, _EyeA.y);
    float R = 0.09 * sz * _EyeMode.z;
    float Ry = R * _EyeA.w;
    c = PawBrow(c, d, s, sz, Ry, on);
    float mode = left ? _EyeMode.x : _EyeMode.y;
    if (mode > 2.5)
    {
        // heart eyes: the cat sees the friend it is waiting for
        float hs = 0.2 * sz;
        float2 p = d / hs + float2(0.0, 0.56);
        p.x = abs(p.x);
        float hd;
        if (p.y + p.x > 1.0) hd = length(p - float2(0.25, 0.75)) - 0.35355;
        else
        {
            float2 pa = p - float2(0.0, 1.0);
            float2 pb = p - 0.5 * max(p.x + p.y, 0.0);
            hd = sqrt(min(dot(pa, pa), dot(pb, pb))) * sign(p.x - p.y);
        }
        hd *= hs;
        c = lerp(c, _Ink.rgb, PawFill(hd - 0.012) * on);
        half3 hc = lerp(half3(1.0, 0.25, 0.45), half3(1.0, 0.5, 0.65), saturate(d.y / hs + 0.5));
        c = lerp(c, hc, PawFill(hd) * on);
        c = lerp(c, half3(1, 1, 1), PawFill(length(d - float2(-0.3, 0.2) * hs) - 0.06 * hs * 2.0) * on);
    }
    else if (mode > 0.5)
    {
        // happy "^" or asleep "u": one thick arc
        float up = mode < 1.5 ? 1.0 : -1.0;
        float2 dd = d - float2(0.0, -0.03 * sz * up);
        float arc = abs(length(dd * float2(1.0, 1.2)) - 0.066 * sz) - 0.013 * max(sz, 0.85);
        arc = max(arc, -dd.y * up);
        c = lerp(c, PawLine(c), PawFill(arc) * on);
    }
    else
    {
        // an open eye, cut by the lids: the upper lid comes down (and can tilt), the lower lid comes up
        float lid = left ? _Lids.x : _Lids.y;
        float m = min(R, Ry);
        float e = (length(d / float2(R, Ry)) - 1.0) * m;
        float top = lerp(Ry * 1.1, -Ry * 0.84, saturate(lid)) + _Lids.z * s * d.x;
        float bot = lerp(-Ry * 1.1, Ry * 0.45, saturate(_Lids.w));
        float shape = max(e, max(d.y - top, bot - d.y));
        float outer = PawFill(shape);
        float inner = PawFill(shape + 0.016);
        float2 pc = (left ? _Look.xy : _Look.zw) * float2(R, Ry) * 0.4;
        float dil = 1.0 + 0.5 * _EyeMode.w;
        float slit = _EyeB.z * saturate(1.0 - _EyeMode.w);
        // a big glassy eye: the iris runs from deep at the top to bright at the bottom, with fine rays, a glowing
        // crescent and a dark ring; behind it the white of the eye
        float2 ic = d - pc, dn = d / float2(R, Ry);
        float irisR = m * (_EyeStyle > 0.5 ? 0.76 : 0.88);
        float ri = length(ic) / irisR, iy = ic.y / irisR;
        float an = atan2(ic.y, ic.x);
        half3 deep = left ? _EyeColorB.rgb : _EyeColor.rgb, bright = left ? _EyeColorB2.rgb : _EyeColor2.rgb;
        half3 iris = lerp(bright, deep, smoothstep(-0.75, 0.65, iy));
        float rays = (0.5 + 0.5 * sin(an * 24.0 + sin(an * 7.0) * 2.0)) * smoothstep(0.25, 0.6, ri) * smoothstep(1.0, 0.7, ri);
        iris = lerp(iris, half3(1, 1, 1), 0.14 * rays);
        iris = lerp(iris, saturate(bright * 1.2), 0.8 * smoothstep(0.15, 0.0, abs(ri - 0.7)) * smoothstep(0.1, -0.6, iy));
        if (_EyeFx.x > 0.5) iris = lerp(iris, half3(1.0, 0.93, 0.66), 0.85 * smoothstep(-0.1, 0.25, sin(an * 2.0 * s + ri * 17.0)) * smoothstep(1.0, 0.9, ri));
        iris *= 1.0 - 0.6 * smoothstep(0.82, 1.0, ri);
        half3 eye = lerp(half3(1.0, 0.985, 0.94), half3(0.58, 0.66, 0.86), 0.6 * smoothstep(0.2, 1.0, dn.y));
        eye = lerp(eye, iris, PawFill(length(ic) - irisR));
        float pr = irisR * 0.62 * _EyeB.y * dil;
        float2 pd = ic / float2(1.0 - 0.62 * slit, 1.0 + 0.15 * slit);
        float pupil = PawFill(length(pd) - pr);
        eye = lerp(eye, half3(0.012, 0.005, 0.014), pupil);
        eye = lerp(eye, deep * 0.8, 0.75 * pupil * smoothstep(pr * 0.95, pr * 0.3, length(ic + float2(0.0, pr * 0.8))));
        // the upper lid's shadow, then the lights: a big one, a small one, a tiny one and, for the dreamers, a star
        eye *= lerp(1.0, 0.6, smoothstep(top - Ry * 0.75, top, d.y));
        float hk = (1.0 + 0.45 * _EyeB.w) * lerp(0.72, 1.0, saturate(_EyeB.y));
        eye = lerp(eye, half3(1, 1, 1), PawFill(length((d - pc * 0.6 - float2(-0.28, 0.32) * m) / float2(0.92, 1.0)) - m * 0.235 * hk));
        eye = lerp(eye, half3(1, 1, 1), PawFill(length(d - pc * 0.6 - float2(0.27, -0.30) * m) - m * 0.11 * hk) * 0.95);
        eye = lerp(eye, half3(1, 1, 1), PawFill(length(d - pc * 0.6 - float2(0.34, 0.2) * m) - m * 0.055 * hk) * 0.9);
        if (_EyeB.w > 0.85)
        {
            float2 st = abs(d - pc * 0.6 - float2(0.08, -0.5) * m) / m;
            float sv = sqrt(st.x) + sqrt(st.y);
            eye = lerp(eye, half3(1, 1, 1), PawFill((sv * sv - 0.22) * m * 0.5));
        }
        // a soft shadow round the eye sets it into the face
        c = lerp(c, c * 0.84, (1.0 - smoothstep(0.0, 0.03, shape)) * on * step(0.02, 1.0 - saturate(lid)));
        c = lerp(c, _Ink.rgb, outer * on);
        c = lerp(c, eye, inner * on);
        // a lid that is shut, or nearly, leaves a lash line: a blink or a doze still reads as an eye
        float shut = smoothstep(0.72, 0.94, saturate(lid));
        float ly = d.y + Ry * 0.62 - 0.42 * d.x * d.x / R;
        float lidLine = max(abs(ly) - 0.0115 * max(sz, 0.85), abs(d.x) - R * 0.88);
        c = lerp(c, PawLine(c), PawFill(lidLine) * on * shut);
    }
    if (_BrowA.w > 0.5)
    {
        // a lash flick at the outer corner
        float lash = PawSeg(d, float2(s * R * 0.78, Ry * 0.45), float2(s * R * 1.5, Ry * 1.05)) - 0.011 * sz;
        c = lerp(c, PawLine(c), PawFill(lash) * on);
    }
    return c;
}

half3 PawMouth(half3 c, float2 q, float top)
{
    int style = (int)round(_MouthA.x);
    int teeth = (int)round(_MouthA.w);
    float open = _MouthA.y, tongue = _MouthA.z;
    half3 pink = half3(1.0, 0.5, 0.6), dark = half3(0.42, 0.13, 0.19);
    if (open > 0.08)
    {
        // an open mouth that grows into a yawn, with the tongue inside
        float2 rad = float2(0.028 + 0.032 * open, 0.012 + 0.05 * open);
        float2 mq = q - float2(0.0, -0.112 - rad.y * 0.55);
        float mo = (length(mq / rad) - 1.0) * min(rad.x, rad.y);
        c = lerp(c, _Ink.rgb, PawFill(mo - 0.008) * top);
        c = lerp(c, dark, PawFill(mo) * top);
        float2 tq = (mq - float2(_MouthB.x * rad.x * 0.4, -rad.y * 0.5)) / float2(rad.x * 0.68, rad.y * 0.56);
        float tg = (length(tq) - 1.0) * rad.y * 0.5;
        c = lerp(c, pink, PawFill(max(tg, mo)) * top);
    }
    else
    {
        if (tongue > 0.02)
        {
            // the tongue tip hanging out of a closed mouth
            // big enough to read on a phone; a cat with a goofy blep hangs it out further and off to one side
            float len = 0.006 + 0.058 * tongue, w = 0.017 + 0.008 * tongue;
            float2 ta = float2(_MouthB.x * 0.012, -0.108), tb = float2(_MouthB.x * 0.04, -0.108 - len);
            float tip = max(PawSeg(q, ta, tb) - w, q.y + 0.104);
            c = lerp(c, _Ink.rgb, PawFill(tip - 0.007) * top);
            c = lerp(c, pink, PawFill(tip) * top);
        }
        float stem = PawSeg(q, float2(0, -0.088), float2(0, -0.104)) - 0.008;
        float line0 = stem;
        if (style == 2)        // smirk: one side curls up
        {
            float s1 = max(abs(length(q - float2(-0.026, -0.103)) - 0.026) - 0.0085, q.y + 0.103);
            float s2 = max(abs(length(q - float2(0.034, -0.1)) - 0.034) - 0.0085, q.y + 0.098);
            float tick = PawSeg(q, float2(0.068, -0.1), float2(0.082, -0.082)) - 0.008;
            line0 = min(min(s1, s2), min(stem, tick));
        }
        else if (style == 3)   // frown
        {
            float arch = max(abs(length(q - float2(0, -0.152)) - 0.046) - 0.0085, -0.134 - q.y);
            line0 = min(arch, stem);
        }
        else if (style == 4)   // tiny "o"
        {
            line0 = min(abs(length(q - float2(0, -0.119)) - 0.013) - 0.007, stem);
        }
        else if (style == 5)   // crooked grin
        {
            float grin = max(abs(length(q - float2(0.012, -0.052)) - 0.075) - 0.0085, q.y + 0.108);
            float tick2 = PawSeg(q, float2(0.066, -0.104), float2(0.08, -0.088)) - 0.008;
            line0 = min(min(grin, tick2), stem);
        }
        else if (style == 6)   // hanging a little open
        {
            float2 gq = q - float2(0, -0.116);
            float gap = max((length(gq / float2(0.034, 0.024)) - 1.0) * 0.024, gq.y - 0.004);
            c = lerp(c, _Ink.rgb, PawFill(gap - 0.008) * top);
            c = lerp(c, dark, PawFill(gap) * top);
        }
        else                   // the cat "w"
        {
            float w1 = max(abs(length(q - float2(-0.028, -0.103)) - 0.028) - 0.0085, q.y + 0.103);
            float w2 = max(abs(length(q - float2(0.028, -0.103)) - 0.028) - 0.0085, q.y + 0.103);
            line0 = min(min(w1, w2), stem);
        }
        c = lerp(c, PawLine(c), PawFill(line0) * top);
    }
    if (teeth == 1 || teeth == 2)
    {
        // two little fangs, or one crooked snaggle tooth
        [unroll] for (int f = 0; f < 2; f++)
        {
            float fs = f == 0 ? -1.0 : 1.0;
            float show = (teeth == 2 && fs > 0.0) ? 0.0 : 1.0;
            float k = teeth == 2 ? 1.35 : 1.0;
            float2 fq = (q - float2(fs * 0.03, -0.112)) / k;
            float ft = saturate((fq.y + 0.028) / 0.04);
            float fang = max(abs(fq.x) - 0.014 * ft, max(fq.y - 0.012, -fq.y - 0.028)) * k;
            c = lerp(c, _Ink.rgb, PawFill(fang - 0.006) * top * show);
            c = lerp(c, half3(1, 1, 1), PawFill(fang) * top * show);
        }
    }
    else if (teeth == 3)
    {
        // buck teeth
        [unroll] for (int bt = 0; bt < 2; bt++)
        {
            float bs = bt == 0 ? -1.0 : 1.0;
            float2 bq = abs(q - float2(bs * 0.0135, -0.121)) - float2(0.0105, 0.015);
            float tooth = length(max(bq, 0.0)) + min(max(bq.x, bq.y), 0.0) - 0.004;
            c = lerp(c, _Ink.rgb, PawFill(tooth - 0.006) * top);
            c = lerp(c, half3(1, 1, 1), PawFill(tooth) * top);
        }
    }
    if (_MouthB.y > 0.5)
    {
        // a drop of drool
        float2 dq = q - float2(0.046, -0.15);
        float drop = (length(dq / float2(0.011, 0.016)) - 1.0) * 0.011;
        c = lerp(c, half3(0.62, 0.86, 1.0), PawFill(drop) * top * 0.9);
        c = lerp(c, half3(1, 1, 1), PawFill(length(dq - float2(-0.003, 0.004)) - 0.004) * top);
    }
    return c;
}

half3 HeadCoat(float3 p, float3 n)
{
    int pat = Pat();
    float2 q = p.xz;
    half3 c = _CoatBase.rgb;
    float top = saturate((n.y - 0.15) / 0.25);
    // the features can be bunched towards the middle of a big head
    float fsc = max(_MouthB.w, 0.4);
    float2 fq = (q - float2(0, -0.045)) / fsc + float2(0, -0.045);

    bool painted = _FaceMap.w > 0.5;
    if (painted) c = SAMPLE_TEXTURE2D(_FaceTex, sampler_FaceTex, (q - _FaceMap.xy) * _FaceMap.z).rgb;

    // coat markings
    if (painted) {}
    else if (pat == 1)
    {
        float m = PawSeg(q, float2(-0.075, 0.15), float2(-0.088, 0.29));
        m = min(m, PawSeg(q, float2(0.0, 0.16), float2(0.0, 0.31)));
        m = min(m, PawSeg(q, float2(0.075, 0.15), float2(0.088, 0.29)));
        m = min(m, PawSeg(q, float2(0.3, -0.02), float2(0.41, 0.0)));
        m = min(m, PawSeg(q, float2(-0.3, -0.02), float2(-0.41, 0.0)));
        m = min(m, PawSeg(q, float2(0.3, -0.095), float2(0.4, -0.11)));
        m = min(m, PawSeg(q, float2(-0.3, -0.095), float2(-0.4, -0.11)));
        c = lerp(c, _CoatMark.rgb, PawFill(m - 0.022));
    }
    else if (pat == 2 || pat == 6)
    {
        float n1 = PawFbm(p * 1.7 + _Seed * 3.17 + 20.0);
        float a = PawAAStep(0.56, n1);
        c = lerp(c, _CoatMark.rgb, a);
        float n2 = PawFbm(p * 1.9 + _Seed * 5.71 + 31.3);
        c = lerp(c, _CoatMark2.rgb, PawAAStep(0.6, n2) * (1.0 - a));
    }
    else if (pat == 4)
    {
        float e = length((fq - float2(0, -0.055)) / float2(0.27, 0.22));
        c = lerp(c, _CoatMark.rgb, 1.0 - smoothstep(0.72, 1.05, e));
    }
    else if (pat == 8)
    {
        float cap = q.y - 0.11 + 0.035 * sin(q.x * 17.0);
        c = lerp(c, _CoatMark.rgb, PawAAStep(0.0, cap));
    }

    // muzzle
    if (!painted && pat != 4 && pat != 8 && pat != 5)
    {
        float mz = length((fq - float2(0, -0.118)) / float2(0.165, 0.11)) - 1.0;
        float amt = (pat == 3 || pat == 7) ? 1.0 : 0.8;
        c = lerp(c, _CoatBelly.rgb, PawFill(mz * 0.11) * amt * top);
        if (pat == 3)
        {
            float bl = PawSeg(fq, float2(0, -0.06), float2(0, 0.13)) - lerp(0.055, 0.012, saturate((fq.y + 0.06) / 0.19));
            c = lerp(c, _CoatBelly.rgb, PawFill(bl) * top);
        }
    }

    // face marks
    int mark = painted ? 0 : (int)round(_MouthB.z);
    if (mark == 1)
    {
        // a moustache: two dark blobs under the nose, lifted at the ends
        [unroll] for (int mk = 0; mk < 2; mk++)
        {
            float ms = mk == 0 ? -1.0 : 1.0;
            float2 mq = fq - float2(ms * 0.06, -0.1);
            mq = float2(mq.x * 0.94 + mq.y * 0.34 * ms, -mq.x * 0.34 * ms + mq.y * 0.94);
            float blob = (length(mq / float2(0.062, 0.03)) - 1.0) * 0.03;
            c = lerp(c, _CoatBase.rgb, PawFill(blob) * top);
        }
    }
    else if (mark == 2)
    {
        float spot = (length((fq - float2(0.055, -0.185)) / float2(0.06, 0.045)) - 1.0) * 0.045;
        c = lerp(c, _CoatMark.rgb, PawFill(spot) * top);
    }

    // inner ears
    if (!painted) [unroll] for (int k = 0; k < 2; k++)
    {
        float4 g = k == 0 ? _EarInL : _EarInR;
        float ear = PawTaper2D(q, g.xy, g.zw, _HeadA.x, 0.012);
        float onEar = saturate((q.y - (_HeadA.y + 0.02)) / 0.03) * saturate((n.y + 0.2) / 0.3);
        c = lerp(c, _InnerEar.rgb, PawFill(ear) * onEar);
    }

    // blush
    if (!painted) [unroll] for (int b = 0; b < 2; b++)
    {
        float s = b == 0 ? -1.0 : 1.0;
        float bl2 = length((fq - float2(s * 0.25, -0.075)) / float2(0.06, 0.035)) - 1.0;
        c = lerp(c, lerp(c, _NoseColor.rgb, saturate(0.45 * _BodyA.y)), (1.0 - smoothstep(-0.6, 0.2, bl2)) * top);
    }

    // eyes
    c = PawEye(c, fq, -1.0, top);
    c = PawEye(c, fq, 1.0, top);

    // nose
    float2 nq = fq - float2(0, -0.075);
    float tri = max(abs(nq.x) * 1.15 - nq.y * 0.75 - 0.026, nq.y - 0.016);
    float nose = tri - 0.007;
    c = lerp(c, _Ink.rgb, PawFill(nose - 0.007) * top);
    c = lerp(c, _NoseColor.rgb, PawFill(nose) * top);

    // mouth, tongue, teeth
    c = PawMouth(c, fq, top);
    return c;
}

half3 PawCoat(float3 p, float3 n, bool hind)
{
    int pat = Pat();
    half3 c = _CoatBase.rgb;
    if (pat == 3 || pat == 7) c = _CoatBelly.rgb;
    else if (pat == 4) c = _CoatMark.rgb;
    else if (pat == 6 || pat == 8) c = _CoatBelly.rgb;
    float top = saturate((n.y - 0.2) / 0.3);
    float2 q = p.xz;
    // the toes and the pink beans are real shapes now (CatFactory.PawMesh, part 6); the front paws keep a soft
    // ink crease between each pair of toes
    if (!hind)
    {
        float t = PawSeg(q, float2(-0.056, 0.078), float2(-0.06, 0.118));
        t = min(t, PawSeg(q, float2(0.0, 0.1), float2(0.0, 0.145)));
        t = min(t, PawSeg(q, float2(0.056, 0.078), float2(0.06, 0.118)));
        half3 ink = lerp(_Ink.rgb, _CoatBase.rgb, 0.45);
        if (pat == 0 && dot(_CoatBase.rgb, half3(0.33, 0.33, 0.33)) < 0.2) ink = half3(0.42, 0.4, 0.46);
        c = lerp(c, ink, PawFill(t - 0.006) * top);
    }
    return c;
}

half3 TailCoat(float t)
{
    int pat = Pat();
    half3 c = _CoatBase.rgb;
    if (pat == 1) c = lerp(c, _CoatMark.rgb, PawAAStep(0.5, frac(t * 6.5)));
    else if (pat == 4 || pat == 8) c = lerp(c, _CoatMark.rgb, smoothstep(0.1, 0.4, t));
    else if (pat == 6) c = t < 0.45 ? _CoatMark.rgb : (t < 0.8 ? _CoatMark2.rgb : _CoatMark.rgb);
    else if (pat == 2) c = lerp(c, _CoatMark.rgb, PawAAStep(0.55, t));
    else if (pat == 3 || pat == 7) c = lerp(c, _CoatBelly.rgb, PawAAStep(0.86, t));
    return c;
}

half3 PawCatLight(half3 albedo, float3 positionWS, float3 normalWS, half ao)
{
    float3 n = normalize(normalWS);
    float3 v = normalize(GetWorldSpaceViewDir(positionWS));
    float4 shadowCoord = TransformWorldToShadowCoord(positionWS);
    Light light = GetMainLight(shadowCoord);
    // the window-light pattern falls only half as strongly on a cat: at full strength its bright panes read as
    // reflections on a shiny surface
    half mask = lerp(1.0h, PawLightMask(positionWS), 0.5h);
    half ndl = dot(n, light.direction);
    half wrapped = saturate((ndl + 0.55h) / 1.55h);
    half band = smoothstep(0.12h, 0.88h, wrapped);
    half lit = band * light.shadowAttenuation * mask;
    // cats keep their real coat colours in the shade: the scene's shadow tint is half desaturated for them
    half3 shadowT = _PawShadowTint.rgb;
    half shadowL = dot(shadowT, half3(0.3h, 0.55h, 0.15h));
    shadowT = lerp(shadowT, shadowL.xxx * 1.1h, 0.5h);
    half3 lightTerm = lerp(PawShade(albedo, shadowT), light.color, lit);
    half3 col = albedo * (lightTerm + PawHemi(n) * _PawAmbStrength) * ao;

    // a bright edge light all round the plush
    half rim = pow(1.0h - saturate(dot(n, v)), 2.4h) * 0.24h;
    col += _PawRimColor.rgb * rim * (0.45h + 0.55h * lit);

    // sheen: a soft glossy band along the shoulder that faces the light, with a small glint inside it
    float3 h = normalize(light.direction + v);
    half ndh = saturate(dot(n, h));
    // fur is matte: only a very soft, wide sheen and no glint (a sharp highlight made the cats look like balloons)
    half sheen = smoothstep(0.55h, 1.0h, ndh) * (0.04h + 0.07h * _Gloss);
    half spec = 0.0h;
    col += light.color * (sheen + spec) * lit * ao;
    return col;
}

half3 PawInvalidStripes(half3 albedo, float4 positionCS)
{
    if (_Invalid > 0.001)
    {
        float2 sp = positionCS.xy / _ScreenParams.y;
        float s = frac((sp.x + sp.y) * 26.0 - _Time.y * 1.3);
        half3 st = lerp(half3(0.9, 0.2, 0.24), half3(0.2, 0.07, 0.1), PawAAStep(0.5, s));
        albedo = lerp(albedo, st, _Invalid * 0.88);
    }
    return albedo;
}

// coat colour of any cat part at an object-space point
half3 PawCatPaint(int part, float3 posOS, float3 nOS, float2 uv0, float4 uv1, half3 vcol)
{
    half3 c;
    if (part == 1) c = HeadCoat(posOS, nOS);
    else if (part == 2) c = TailCoat(uv0.x);
    else if (part == 3) c = PawCoat(posOS, nOS, false);
    else if (part == 4) c = PawCoat(posOS, nOS, true);
    else if (part == 5) c = vcol;
    else if (part == 6) c = _PadColor.rgb;
    else c = BodyCoat(posOS, uv0.x, uv0.y, uv1.x, uv1.z);
    return c;
}

half3 PawCatAlbedo(int part, float3 posOS, float3 nOS, float2 uv0, float4 uv1, half3 vcol)
{
    return PawPop(PawCatPaint(part, posOS, nOS, uv0, uv1, vcol));
}

#endif
