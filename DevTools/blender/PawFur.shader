// Shell fur for the plush cats: a handful of inflated, alpha-clipped shells per part. Strands are seeded on the
// un-inflated surface so they line up from shell to shell; tips bend with the carry lag and a soft idle breeze.
// The shell index (0..1) comes from a per-material-slot property block.
Shader "Pawtchwork/Fur"
{
    Properties
    {
        _CoatBase ("Coat Base", Color) = (1,1,1,1)
        _CoatBelly ("Coat Belly", Color) = (1,1,1,1)
        _CoatMark ("Coat Mark", Color) = (0.3,0.3,0.3,1)
        _CoatMark2 ("Coat Mark 2", Color) = (0.2,0.2,0.2,1)
        _Pattern ("Pattern", Float) = 0
        _Seed ("Seed", Float) = 0
        _Stripes ("Stripes", Float) = 3
        _EyeColor ("Eye Color", Color) = (1,0.82,0.2,1)
        _EyeStyle ("Eye Style", Float) = 0
        _NoseColor ("Nose", Color) = (1,0.55,0.6,1)
        _InnerEar ("Inner Ear", Color) = (1,0.7,0.72,1)
        _PadColor ("Paw Pads", Color) = (1,0.62,0.7,1)
        _Ink ("Ink", Color) = (0.13,0.09,0.11,1)
        _Look ("Pupils (left xy, right zw)", Vector) = (0,0,0,0)
        _EyeA ("Eyes (gap, height, size, tall)", Vector) = (0.158,0.03,1,1)
        _EyeB ("Eyes (left ratio, pupil, slit, sparkle)", Vector) = (1,1,0,0)
        _EyeMode ("Eye mode (left, right, widen, dilate)", Vector) = (0,0,1,0)
        _Lids ("Lids (left, right, tilt, lower)", Vector) = (0,0,0,0)
        _BrowA ("Brows (strength, slope, raise, lashes)", Vector) = (0,0,0,0)
        _MouthA ("Mouth (style, open, tongue, teeth)", Vector) = (0,0,0,0)
        _MouthB ("Mouth (tongue x, drool, mark, feature scale)", Vector) = (0,0,0,1)
        _EarInL ("Inner ear left", Vector) = (-0.255,0.27,-0.335,0.44)
        _EarInR ("Inner ear right", Vector) = (0.255,0.27,0.335,0.44)
        _HeadA ("Head (inner ear radius, ear root z, face rx, face rz)", Vector) = (0.07,0.27,0.34,0.25)
        _EarPivot ("Ear pivot", Vector) = (0.27,0.27,0,0)
        _EarPose ("Ear pose", Vector) = (0,0,0,0)
        _BodyA ("Body (chest spot, blush)", Vector) = (0,1,0,0)
        _Invalid ("Invalid", Range(0,1)) = 0
        _Flash ("Flash", Range(0,1)) = 0
        _JellyLag ("Jelly Lag (world)", Vector) = (0,0,0,0)
        _JellyPivot ("Jelly Pivot (world)", Vector) = (0,0,0,0)
        _JellyParams ("Jelly (radius, droop, wobble, -)", Vector) = (2.4,0,0,0)
        _Gloss ("Gloss", Range(0,1)) = 0.2
        _StencilRef ("Stencil Ref", Float) = 1
        _FurLength ("Fur Length", Float) = 0.035
        _FurDensity ("Fur Density", Float) = 90
        _Shell ("Shell", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "PawCatCore.hlsl"
        ENDHLSL

        Pass
        {
            Name "FurShell"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PawCommon.hlsl"
            #include "PawCatShade.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                float4 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float3 normalOS : TEXCOORD3;
                float2 uv0 : TEXCOORD4;
                float4 uv1 : TEXCOORD5;
                half4 color : COLOR;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float s = _Shell;
                float3 nWS = normalize(TransformObjectToWorldNormal(i.normalOS));
                float3 ws = TransformObjectToWorld(PawEar(i.positionOS.xyz, i.uv1));
                float t = _Time.y;
                float3 breeze = float3(sin(t * 2.1 + ws.x * 3.1 + ws.z * 1.7), 0, cos(t * 1.7 + ws.z * 2.6 - ws.x)) * 0.0045;
                float3 sway = float3(-_JellyLag.x, 0, -_JellyLag.z) * 0.07 + breeze;
                ws += nWS * (_FurLength * s) + sway * (s * s);
                ws.y -= 0.004 * s * s;
                ws = PawJelly(ws);
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = nWS;
                o.positionOS = i.positionOS.xyz;
                o.normalOS = i.normalOS;
                o.uv0 = i.uv0;
                o.uv1 = i.uv1;
                o.color = i.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                int part = (int)round(i.uv1.y);
                if (part == 6) clip(-1);        // paw pads stay smooth
                float3 p = i.positionOS;
                float3 nOS = normalize(i.normalOS);
                if (part == 1)
                {
                    // keep the painted face and the ears clean
                    float2 q = p.xz;
                    float face = length((q - float2(0, -0.04)) / max(_HeadA.zw, 0.1));
                    if ((face < 1.0 && nOS.y > 0.15) || q.y > _HeadA.y) clip(-1);
                }
                float3 sp = p * _FurDensity;
                float3 cell = floor(sp);
                float3 f = frac(sp) - 0.5 - (PawHash33(cell) - 0.5) * 0.5;
                float dist = length(f);
                // soft, even plush: thick tufts that taper gently (thin sparse tips read as dark speckle)
                float rad = lerp(0.6, 0.2, _Shell) * (0.85 + 0.3 * PawHash31(cell + 7.13));
                clip(rad - dist);

                half3 albedo = PawCatAlbedo(part, p, nOS, i.uv0, i.uv1, i.color.rgb);
                albedo = PawInvalidStripes(albedo, i.positionCS);
                half ao = lerp(0.93h, 1.03h, (half)_Shell);
                half3 col = PawCatLight(albedo, i.positionWS, i.normalWS, ao);
                col = lerp(col, half3(1, 1, 1), _Flash);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
