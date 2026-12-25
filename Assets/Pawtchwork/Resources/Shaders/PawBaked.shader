// A prop rendered in Blender (Cycles), seen from straight above: a flat picture lying on the floor, with its own
// soft shadow in the alpha. The picture holds the prop's colours under soft, even light, so here it gets exactly
// the floor's light on top: the key light with the window/sunbeam mask, the shade tint, the sky and real-time
// shadows. A prop in the shade is as dim as the floor around it, and a sunbeam crossing the room lights it too.
Shader "Pawtchwork/Baked"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Wrap ("Wrap", Range(0,1)) = 0.42
        _Soft ("Band Softness", Range(0.02,1)) = 0.6
        _Lift ("Self Light", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent-60" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "PawCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                half _Wrap;
                half _Soft;
                half _Lift;
            CBUFFER_END
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            V vert(A i)
            {
                V o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.uv = TRANSFORM_TEX(i.uv, _MainTex);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * _Color;
                clip(tex.a - 0.003h);
                half3 albedo = PawPop(tex.rgb);
                float3 n = float3(0, 1, 0);

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                half ndl = dot(n, light.direction);
                half wrapped = saturate((ndl + _Wrap) / (1.0h + _Wrap));
                half band = smoothstep(0.5h - _Soft * 0.5h, 0.5h + _Soft * 0.5h, wrapped);
                half lit = band * light.shadowAttenuation * PawLightMask(i.positionWS);

                half3 shadowTint = _PawShadowTint.a > 0 ? _PawShadowTint.rgb : half3(0.52h, 0.47h, 0.62h);
                half3 lightTerm = lerp(PawShade(albedo, shadowTint), light.color, lit);
                half3 col = albedo * (lightTerm + PawHemi(n) * _PawAmbStrength);
                col = lerp(col, tex.rgb, _Lift);      // a lamp shade or a screen can glow on its own
                col = MixFog(col, i.fogFactor);
                return half4(col, tex.a);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
