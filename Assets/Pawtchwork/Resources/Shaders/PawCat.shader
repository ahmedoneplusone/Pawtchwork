// Pawtchwork plush cats: one material per cat. Coat patterns, faces, paw pads and tail rings are painted
// procedurally from per-vertex attributes (uv0 = spine distance / normalised spine, uv1 = belly, part, lateral),
// so every edge stays crisp at any size. A world-space "jelly" offset bends the cat while it is carried.
Shader "Pawtchwork/Cat"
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
        _EyeStyle ("Eye Style (0 iris, 1 sclera)", Float) = 0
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
        _EyeColor2 ("Eye bottom", Color) = (1,0.95,0.6,1)
        _EyeColorB ("Left eye", Color) = (1,0.82,0.2,1)
        _EyeColorB2 ("Left eye bottom", Color) = (1,0.95,0.6,1)
        _EyeFx ("Eye extras", Vector) = (0,0,0,0)
        _FaceTex ("Painted head", 2D) = "white" {}
        _FaceMap ("Painted head map", Vector) = (-0.62,-0.46,0.806,0)
        _ClothA ("Cloth", Color) = (1,1,1,1)
        _ClothB ("Cloth trim", Color) = (1,1,1,1)
        _ClothC ("Cloth (start, end, kind, open)", Vector) = (0,0,0,0)
        _Invalid ("Invalid", Range(0,1)) = 0
        _Flash ("Flash", Range(0,1)) = 0
        _JellyLag ("Jelly Lag (world)", Vector) = (0,0,0,0)
        _JellyPivot ("Jelly Pivot (world)", Vector) = (0,0,0,0)
        _JellyParams ("Jelly (radius, droop, wobble, -)", Vector) = (2.4,0,0,0)
        _Gloss ("Gloss", Range(0,1)) = 0.35
        _StencilRef ("Stencil Ref", Float) = 1
        _FurLength ("Fur Length", Float) = 0.035
        _FurDensity ("Fur Density", Float) = 90
        _Shell ("Shell", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "PawCatCore.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
            Stencil { Ref [_StencilRef] Comp Always Pass Replace }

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
                float3 ws = PawJelly(TransformObjectToWorld(PawEar(i.positionOS.xyz, i.uv1)));
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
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
                half3 albedo = PawCatAlbedo(part, i.positionOS, normalize(i.normalOS), i.uv0, i.uv1, i.color.rgb);
                albedo = PawInvalidStripes(albedo, i.positionCS);
                half3 col = PawCatLight(albedo, i.positionWS, i.normalWS, 1.0h);
                col = lerp(col, half3(1, 1, 1), _Flash);
                return half4(col, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv1 : TEXCOORD1; };
            struct V { float4 positionCS : SV_POSITION; };

            V ShadowVert(A i)
            {
                V o;
                float3 posWS = PawJelly(TransformObjectToWorld(PawEar(i.positionOS.xyz, i.uv1)));
                float3 nWS = TransformObjectToWorldNormal(i.normalOS);
            #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDirWS = normalize(_LightPosition - posWS);
            #else
                float3 lightDirWS = _LightDirection;
            #endif
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, lightDirWS));
            #if UNITY_REVERSED_Z
                posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = posCS;
                return o;
            }

            half4 ShadowFrag(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            struct A { float4 positionOS : POSITION; float4 uv1 : TEXCOORD1; };
            struct V { float4 positionCS : SV_POSITION; };
            V DepthVert(A i) { V o; o.positionCS = TransformWorldToHClip(PawJelly(TransformObjectToWorld(PawEar(i.positionOS.xyz, i.uv1)))); return o; }
            half DepthFrag(V i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex NVert
            #pragma fragment NFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv1 : TEXCOORD1; };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            V NVert(A i)
            {
                V o;
                o.positionCS = TransformWorldToHClip(PawJelly(TransformObjectToWorld(PawEar(i.positionOS.xyz, i.uv1))));
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }
            half4 NFrag(V i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = PackNormalOctQuadEncode(n);
                float2 rem = saturate(oct * 0.5 + 0.5);
                return half4(PackFloat2To888(rem), 0.0);
            #else
                return half4(n, 0.0);
            #endif
            }
            ENDHLSL
        }
    }
    FallBack Off
}
