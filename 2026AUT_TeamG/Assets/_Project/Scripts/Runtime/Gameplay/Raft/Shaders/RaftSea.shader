Shader "TeamG/Raft Sea"
{
    Properties
    {
        [Header(Calm)]
        _CalmDeep ("深い色（穏やか）", Color) = (0.01, 0.16, 0.27, 1)
        _CalmShallow ("浅い色（穏やか）", Color) = (0.08, 0.55, 0.58, 1)
        [Header(Rough)]
        _RoughDeep ("深い色（荒波）", Color) = (0.012, 0.06, 0.09, 1)
        _RoughShallow ("浅い色（荒波）", Color) = (0.08, 0.27, 0.28, 1)
        [Header(Surface)]
        _Clarity ("透明度（m）", Range(0.2, 8)) = 2.2
        _RippleScale ("さざ波の細かさ", Range(0.1, 3)) = 0.8
        _RippleStrength ("さざ波の強さ", Range(0, 1)) = 0.28
        _FoamColor ("泡の色", Color) = (0.93, 0.98, 1, 1)
        _EdgeFoam ("いかだの周りの泡（m）", Range(0, 2)) = 0.55
        _Whitecap ("波頭の泡", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }

        Pass
        {
            Name "Sea"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "RaftSeaCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CalmDeep;
                half4 _CalmShallow;
                half4 _RoughDeep;
                half4 _RoughShallow;
                half4 _FoamColor;
                float _Clarity;
                float _RippleScale;
                float _RippleStrength;
                float _EdgeFoam;
                float _Whitecap;
            CBUFFER_END

            // SeaAtmosphere と空のシェーダーで共通の色
            float4 _SeaSkyHorizon;
            float4 _SeaSkyZenith;

            struct Attributes { float4 positionOS : POSITION; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 flatXZ : TEXCOORD1;      // 波で動く前の位置
                float eyeDepth : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            // 遠くは板が粗いので、波を消してちらつきを防ぐ
            float FarFade(float2 xz) { return 1.0 - smoothstep(110.0, 300.0, length(xz)); }

            // x = 高さ、yz = 傾き。SeaSurface.GetHeight と同じ計算
            float3 Waves(float2 xz)
            {
                float3 sum = 0;
                for (int i = 0; i < 4; i++)
                {
                    float4 w = _SeaWaves[i];
                    float s, c;
                    sincos(dot(w.xy, xz) - w.z * _SeaTime + w.w, s, c);
                    sum += _SeaAmplitude[i] * float3(s, w.x * c, w.y * c);
                }
                return sum * FarFade(xz);
            }

            float RippleHeight(float2 p)
            {
                float2 wind = float2(0.6, 0.8) * _SeaTime * lerp(0.6, 1.6, _SeaRoughness);
                return FbmN(p + wind, 2) + FbmN(p * 1.7 - wind * 0.7 + 13.0, 2) * 0.6;
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                o.flatXZ = ws.xz;
                ws.y += Waves(ws.xz).x;
                o.positionWS = ws;
                o.positionCS = TransformWorldToHClip(ws);
                o.eyeDepth = -TransformWorldToView(ws).z;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float rough = _SeaRoughness;
                float3 wave = Waves(i.flatXZ);
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);

                // さざ波（遠くほど弱める）
                float detail = _RippleStrength * lerp(0.55, 1.5, rough) / (1.0 + i.eyeDepth * 0.05);
                float2 rp = i.flatXZ * _RippleScale;
                float e = 0.12;
                float r0 = RippleHeight(rp);
                float2 ripple = float2(RippleHeight(rp + float2(e, 0)) - r0, RippleHeight(rp + float2(0, e)) - r0) / e;
                float3 N = normalize(float3(-wave.y - ripple.x * detail, 1.0, -wave.z - ripple.y * detail));
                if (dot(N, V) < 0.02) N = normalize(N + V * (0.02 - dot(N, V)));

                // 水の中を透かす
                float2 uv = i.positionCS.xy / _ScaledScreenParams.xy;
                float straight = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - i.eyeDepth;
                float2 bent = uv + N.xz * 0.05 * saturate(straight) / max(1.0, i.eyeDepth * 0.2);
                float depth = LinearEyeDepth(SampleSceneDepth(bent), _ZBufferParams) - i.eyeDepth;
                if (depth < 0.0) { bent = uv; depth = straight; }

                float3 deep = lerp(_CalmDeep.rgb, _RoughDeep.rgb, rough);
                float3 shallow = lerp(_CalmShallow.rgb, _RoughShallow.rgb, rough);
                float see = exp(-max(0.0, depth) / _Clarity);
                Light sun = GetMainLight();
                float3 light = sun.color * (0.35 + 0.65 * saturate(sun.direction.y)) + 0.15;

                float crest = saturate(wave.x / max(0.05, dot(_SeaAmplitude, 1.0)) * 0.5 + 0.5);
                float3 water = lerp(deep, shallow, 0.10 + 0.40 * crest * crest) * light;
                // 太陽の方を見ると、波の薄いところが明るく透ける
                float through = pow(saturate(dot(-V, normalize(sun.direction * float3(1, 0.2, 1)))), 3.0);
                water += shallow * sun.color * through * crest * crest * 0.5;
                water = lerp(water, SampleSceneColor(bent) * lerp(shallow, 1.0, 0.35), see * 0.85);

                // 空の映り込みと太陽のきらめき
                float fresnel = 0.02 + 0.98 * pow(1.0 - saturate(dot(N, V)), 5.0);
                float3 R = reflect(-V, N);
                float3 sky = lerp(_SeaSkyHorizon.rgb, _SeaSkyZenith.rgb, pow(saturate(abs(R.y)), 0.55));
                float3 color = lerp(water, sky, fresnel * 0.85);
                float3 H = normalize(sun.direction + V);
                color += sun.color * pow(saturate(dot(N, H)), 380.0) * 3.0 * (1.0 - rough * 0.8);

                // 泡：波頭と、いかだの周り
                float2 drift = float2(0.12, 0.2) * _SeaTime;
                float cells = FbmN(i.flatXZ * 0.9 + drift + ripple * 0.15, 3);
                float streak = FbmN(i.flatXZ * float2(0.35, 0.16) - drift * 0.5, 3);
                float cap = smoothstep(0.62, 1.0, crest * 0.75 + streak * 0.55) * smoothstep(0.38, 0.62, cells);
                float foam = cap * _Whitecap * smoothstep(0.1, 0.9, rough) * 1.4;
                float edge = 1.0 - saturate(straight / max(0.01, _EdgeFoam * lerp(1.0, 2.0, rough)));
                foam = max(foam, smoothstep(0.35, 0.75, edge + (cells - 0.5) * 0.9) * step(0.0, straight));
                color = lerp(color, _FoamColor.rgb * (light + 0.1), saturate(foam) * 0.9);

                return half4(MixFog(color, i.fog), 1.0);
            }
            ENDHLSL
        }
    }
}
