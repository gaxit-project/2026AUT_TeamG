Shader "TeamG/Raft Sky"
{
    Properties
    {
        _CloudAmount ("雲の量（穏やか）", Range(0, 1)) = 0.42
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "RaftSeaCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _CloudAmount;
            CBUFFER_END

            float4 _SeaSkyHorizon;
            float4 _SeaSkyZenith;
            float4 _SeaSunDirection;
            float4 _SeaSunColor;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dir = input.positionOS.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float3 color = lerp(_SeaSkyHorizon.rgb, _SeaSkyZenith.rgb, pow(up, 0.55));

                float sun = saturate(dot(d, _SeaSunDirection.xyz));
                float clear = 1.0 - _SeaRoughness;
                color += _SeaSunColor.rgb * (pow(sun, 1200.0) * 6.0 + pow(sun, 12.0) * 0.18) * clear * clear;

                // 雲：荒れるほど増えて暗くなる
                float2 p = d.xz / (up + 0.12) * 1.3 + _SeaTime * float2(0.012, 0.02);
                float n = Fbm(p);
                float amount = lerp(_CloudAmount, 0.85, _SeaRoughness);
                float cloud = smoothstep(1.0 - amount, 1.25 - amount, n + 0.12) * smoothstep(0.02, 0.22, d.y);
                float3 white = lerp(float3(1.0, 1.0, 1.0), float3(0.30, 0.34, 0.38), _SeaRoughness);
                color = lerp(color, white * (0.75 + 0.25 * n), cloud * 0.85);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}
