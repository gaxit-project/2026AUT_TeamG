#ifndef RAFT_SEA_COMMON
#define RAFT_SEA_COMMON

// SeaSurface.cs / SeaAtmosphere.cs が毎フレーム入れる値
float4 _SeaWaves[4];      // x,y = 向きと細かさ、z = 速さ、w = ずれ
float4 _SeaAmplitude;     // 4つの波の高さ
float _SeaTime;
float _SeaRoughness;      // 0 = 穏やか ～ 1 = 荒波

float Hash21(float2 p)
{
    float3 q = frac(float3(p.xyx) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float ValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = Hash21(i);
    float b = Hash21(i + float2(1, 0));
    float c = Hash21(i + float2(0, 1));
    float d = Hash21(i + float2(1, 1));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float FbmN(float2 p, int octaves)
{
    float sum = 0.0;
    float weight = 0.5;
    for (int i = 0; i < octaves; i++)
    {
        sum += ValueNoise(p) * weight;
        p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 7.3;
        weight *= 0.5;
    }
    return sum;
}

float Fbm(float2 p) { return FbmN(p, 4); }

#endif
