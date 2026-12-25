// Drawn outline for props and toys: an inflated back-face hull in ink, the same trick as the cats' outline but
// without a stencil. Added as a second material on a renderer, so every inked object reads like a sticker.
Shader "Pawtchwork/Ink"
{
    Properties
    {
        _OutlineColor ("Color", Color) = (0.2,0.12,0.1,1)
        _OutlineWidth ("Width", Float) = 0.03
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" }

        Pass
        {
            Name "Ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; };

            V vert(A i)
            {
                V o;
                float3 ws = TransformObjectToWorld(i.positionOS.xyz);
                float3 n = normalize(TransformObjectToWorldNormal(i.normalOS));
                // keep the rim mostly horizontal so the line reads from the top-down camera
                n.y *= 0.35;
                ws += normalize(n + 1e-5) * _OutlineWidth;
                o.positionCS = TransformWorldToHClip(ws);
                return o;
            }

            half4 frag(V i) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
    FallBack Off
}
