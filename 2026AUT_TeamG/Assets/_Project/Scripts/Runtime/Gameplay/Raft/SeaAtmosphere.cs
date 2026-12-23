using UnityEngine;

namespace TeamG.Gameplay
{
    /// <summary>海の荒さに合わせて、空・光・霧・雨を変える</summary>
    public sealed class SeaAtmosphere : MonoBehaviour
    {
        [System.Serializable]
        public struct Look
        {
            public Color horizon;
            public Color zenith;
            public Color sun;
            public float sunIntensity;
            public float fogDensity;
        }

        [SerializeField] SeaState sea;
        [SerializeField] Light sunLight;
        [SerializeField] Look calm = new Look
        {
            horizon = new Color(0.74f, 0.88f, 0.94f), zenith = new Color(0.16f, 0.46f, 0.80f),
            sun = new Color(1f, 0.95f, 0.84f), sunIntensity = 1.5f, fogDensity = 0.0025f,
        };
        [SerializeField] Look rough = new Look
        {
            horizon = new Color(0.38f, 0.45f, 0.49f), zenith = new Color(0.13f, 0.17f, 0.22f),
            sun = new Color(0.72f, 0.82f, 0.90f), sunIntensity = 0.65f, fogDensity = 0.010f,
        };

        static readonly int HorizonId = Shader.PropertyToID("_SeaSkyHorizon");
        static readonly int ZenithId = Shader.PropertyToID("_SeaSkyZenith");
        static readonly int SunDirectionId = Shader.PropertyToID("_SeaSunDirection");
        static readonly int SunColorId = Shader.PropertyToID("_SeaSunColor");

        void OnEnable() => Apply(0f);

        void Update() => Apply(sea.Roughness);

        /// <summary>0 = 穏やか ～ 1 = 荒波 の空にする</summary>
        public void Apply(float t)
        {
            Color horizon = Color.Lerp(calm.horizon, rough.horizon, t);
            Color zenith = Color.Lerp(calm.zenith, rough.zenith, t);
            Color sun = Color.Lerp(calm.sun, rough.sun, t);

            Shader.SetGlobalColor(HorizonId, horizon);
            Shader.SetGlobalColor(ZenithId, zenith);
            Shader.SetGlobalColor(SunColorId, sun);
            Shader.SetGlobalVector(SunDirectionId, -sunLight.transform.forward);

            sunLight.color = sun;
            sunLight.intensity = Mathf.Lerp(calm.sunIntensity, rough.sunIntensity, t);

            RenderSettings.fogColor = horizon;
            RenderSettings.fogDensity = Mathf.Lerp(calm.fogDensity, rough.fogDensity, t);
            RenderSettings.ambientSkyColor = Color.Lerp(horizon, zenith, 0.35f);
            RenderSettings.ambientEquatorColor = horizon * 0.8f;
            RenderSettings.ambientGroundColor = zenith * 0.45f;
        }
    }
}
