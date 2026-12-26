// Shared material layout, ear pose and jelly deformation for the Pawtchwork cat shaders.
#ifndef PAW_CAT_CORE_INCLUDED
#define PAW_CAT_CORE_INCLUDED

CBUFFER_START(UnityPerMaterial)
    half4 _CoatBase, _CoatBelly, _CoatMark, _CoatMark2;
    float _Pattern, _Seed, _Stripes;
    half4 _EyeColor;
    float _EyeStyle;
    half4 _NoseColor, _InnerEar, _PadColor, _Ink;
    // ---- the face rig: static numbers come from the cat's character, the rest is animated by CatView
    float4 _Look;       // pupil offsets: left eye xy, right eye zw (-1..1)
    float4 _EyeA;       // gap, height, size, tallness
    float4 _EyeB;       // left-eye size ratio, pupil size, slit (0 round .. 1 slit), sparkle
    float4 _EyeMode;    // left / right eye mode (0 open, 1 happy arc, 2 asleep arc), widen, pupil dilate (-1..1)
    float4 _Lids;       // upper lid left / right (0 open .. 1 shut), tilt (+ sharp, - worried), lower lid
    float4 _BrowA;      // strength, slope (+ cross, - worried), raise, lashes
    float4 _MouthA;     // style, open (0..1), tongue (0..1), teeth
    float4 _MouthB;     // tongue sideways (-1..1), drool, face mark, feature scale
    float4 _EarInL, _EarInR;   // pink inner ear: base xz, tip xz (head space)
    float4 _HeadA;      // inner ear radius, ear root z, fur-free face radius x / z
    float4 _EarPivot;   // ear root x (mirrored for the left ear), ear root z
    float4 _EarPose;    // left / right swing (radians), left / right flatten (0..1)
    float4 _BodyA;      // chest spot, blush strength, fur extras (1 stars, 2 waffle, 3 rosettes), belly stripe
    half4 _EyeColor2, _EyeColorB, _EyeColorB2;   // the iris runs from _EyeColor (top) to _EyeColor2 (bottom); B: the left eye
    float4 _EyeFx;      // swirl
    float4 _FaceMap;    // the painted head: corner xz, 1 / size, on
    half4 _ClothA, _ClothB;
    float4 _ClothC;     // clothes on the body: start, end (squares from the head), kind, open front
    float _Invalid, _Flash;
    float4 _JellyLag, _JellyPivot, _JellyParams;
    half _Gloss;
    float _StencilRef;
    float _FurLength, _FurDensity, _Shell;
CBUFFER_END

// ears twitch and flatten: head vertices carry a signed ear weight in uv1.w (- left, + right, 0 = not an ear)
float3 PawEar(float3 posOS, float4 uv1)
{
    float w = abs(uv1.w);
    if (w < 0.001) return posOS;
    float s = uv1.w < 0.0 ? -1.0 : 1.0;
    float ang = (s < 0.0 ? _EarPose.x : _EarPose.y) * w;
    float flat = (s < 0.0 ? _EarPose.z : _EarPose.w) * w;
    float2 piv = float2(s * _EarPivot.x, _EarPivot.y);
    float2 d = posOS.xz - piv;
    float cs = cos(ang), sn = sin(ang);
    d = float2(d.x * cs - d.y * sn, d.x * sn + d.y * cs) * (1.0 - 0.42 * flat);
    posOS.xz = piv + d;
    return posOS;
}

// carried cats trail behind the grab point and sag away from it
float3 PawJelly(float3 posWS)
{
    float3 d = posWS - _JellyPivot.xyz;
    float w = saturate(length(d.xz) / max(_JellyParams.x, 0.1));
    float w2 = w * w;
    float3 off = _JellyLag.xyz * w2;
    off.y -= _JellyParams.y * w2;
    // a little secondary wobble across the body
    off.xz += _JellyLag.zx * float2(1, -1) * _JellyParams.z * w2 * sin(dot(d.xz, float2(2.1, 1.7)));
    return posWS + off;
}

#endif
