// Silhouette outline for the picked-up / hovered cat: an inflated back-face hull that only draws where the
// cat itself did not (stencil), so it hugs the outside of the whole multi-part body.
Shader "Pawtchwork/Outline"
{
    Properties
    {
        _OutlineColor ("Color", Color) = (1,1,1,1)
        _OutlineWidth ("Width", Float) = 0
        _JellyLag ("Jelly Lag (world)", Vector) = (0,0,0,0)
        _JellyPivot ("Jelly Pivot (world)", Vector) = (0,0,0,0)
        _JellyParams ("Jelly (radius, droop, wobble, -)", Vector) = (2.4,0,0,0)
        _StencilRef ("Stencil Ref", Float) = 1
        _EarPivot ("Ear pivot", Vector) = (0.27,0.27,0,0)
        _EarPose ("Ear pose", Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+20" }

        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual
            Stencil { Ref [_StencilRef] Comp NotEqual }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                float4 _JellyLag, _JellyPivot, _JellyParams;
                float _StencilRef;
                float4 _EarPivot, _EarPose;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv1 : TEXCOORD1; };
            struct V { float4 positionCS : SV_POSITION; };

            V vert(A i)
            {
                V o;
                // the same ear pose as the cat shader (PawCatCore.hlsl), so the line follows a twitching ear
                float3 pos = i.positionOS.xyz;
                float ew = abs(i.uv1.w);
                if (ew > 0.001)
                {
                    float es = i.uv1.w < 0.0 ? -1.0 : 1.0;
                    float ang = (es < 0.0 ? _EarPose.x : _EarPose.y) * ew;
                    float flat = (es < 0.0 ? _EarPose.z : _EarPose.w) * ew;
                    float2 piv = float2(es * _EarPivot.x, _EarPivot.y);
                    float2 ed = pos.xz - piv;
                    float cs = cos(ang), sn = sin(ang);
                    ed = float2(ed.x * cs - ed.y * sn, ed.x * sn + ed.y * cs) * (1.0 - 0.42 * flat);
                    pos.xz = piv + ed;
                }
                float3 ws = TransformObjectToWorld(pos);
                float3 d = ws - _JellyPivot.xyz;
                float w = saturate(length(d.xz) / max(_JellyParams.x, 0.1));
                float w2 = w * w;
                ws += _JellyLag.xyz * w2;
                ws.y -= _JellyParams.y * w2;
                ws.xz += _JellyLag.zx * float2(1, -1) * _JellyParams.z * w2 * sin(dot(d.xz, float2(2.1, 1.7)));
                float3 n = normalize(TransformObjectToWorldNormal(i.normalOS));
                // keep the rim mostly horizontal so the outline reads from the top-down camera
                n.y *= 0.35;
                ws += normalize(n + 1e-5) * _OutlineWidth;
                o.positionCS = TransformWorldToHClip(ws);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                clip(_OutlineWidth - 0.0005);
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
