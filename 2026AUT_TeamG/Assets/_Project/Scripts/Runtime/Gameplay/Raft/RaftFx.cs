using UnityEngine;

namespace TeamG.Gameplay
{
    /// <summary>水しぶき、当たったときの飛び散り、雨</summary>
    public sealed class RaftFx : MonoBehaviour
    {
        [SerializeField] Material particleMaterial;
        [SerializeField] SeaState sea;
        [SerializeField] SeaSurface surface;
        [SerializeField, Tooltip("荒波のとき、縁からしぶきが上がるいかだ")] Transform[] rafts;
        [SerializeField] float raftHalfSize = 4f;
        [SerializeField] float rainPerSecond = 700f;

        static readonly Color Water = new Color(0.9f, 0.97f, 1f, 0.85f);

        ParticleSystem drops;
        ParticleSystem rain;
        float sprayTimer;
        float rainRate;

        public static RaftFx Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            drops = Create("Drops", 1500);
            ParticleSystem.MainModule dropsMain = drops.main;
            dropsMain.gravityModifier = 1f;
            ParticleSystem.SizeOverLifetimeModule size = drops.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

            rain = Create("Rain", 2500);
            ParticleSystemRenderer rainRenderer = rain.GetComponent<ParticleSystemRenderer>();
            rainRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            rainRenderer.velocityScale = 0.03f;
            rainRenderer.lengthScale = 1f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        ParticleSystem Create(string objectName, int max)
        {
            var child = new GameObject(objectName);
            child.transform.SetParent(transform, false);
            var system = child.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;   // 出す数は全部スクリプトで決める
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            child.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
            system.Play();
            return system;
        }

        /// <summary>水しぶき。scale 1 = 人が落ちたとき</summary>
        public void Splash(Vector3 position, float scale)
        {
            Burst(position, Water, Mathf.RoundToInt(70 * scale), 3.5f * scale, 7f * scale, 0.16f, 1.1f);
        }

        /// <summary>ボールが当たったときの飛び散り</summary>
        public void Hit(Vector3 position, Color color, float scale)
        {
            Burst(position, color, Mathf.RoundToInt(36 * scale), 4f * scale, 3.5f * scale, 0.14f, 0.7f);
            Burst(position, Color.white, Mathf.RoundToInt(12 * scale), 6f * scale, 2f, 0.07f, 0.35f);
        }

        void Burst(Vector3 position, Color color, int count, float side, float up, float size, float life)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 circle = Random.insideUnitCircle;
                Emit(drops, position + new Vector3(circle.x, 0f, circle.y) * 0.25f,
                    new Vector3(circle.x * side, Random.Range(0.25f, 1f) * up, circle.y * side),
                    color, size * Random.Range(0.5f, 1.3f), life * Random.Range(0.6f, 1.2f));
            }
        }

        static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, Color color, float size, float life)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startColor = color,
                startSize = size,
                startLifetime = life,
            };
            system.Emit(p, 1);
        }

        void Update()
        {
            float rough = sea.Roughness;
            EmitRain(rough);

            // いかだの縁のしぶき：波が高く持ち上がっている所ほど出る
            sprayTimer -= Time.deltaTime;
            if (rough < 0.4f || sprayTimer > 0f) return;
            sprayTimer = 0.05f;

            foreach (Transform raft in rafts)
            {
                bool alongX = Random.value < 0.5f;
                float edge = Random.value < 0.5f ? -raftHalfSize : raftHalfSize;
                float along = Random.Range(-raftHalfSize, raftHalfSize);
                Vector3 local = alongX ? new Vector3(along, 0f, edge) : new Vector3(edge, 0f, along);
                Vector3 point = raft.TransformPoint(local);
                float over = surface.GetHeight(point, Time.time) - point.y;
                if (over < -0.25f) continue;

                Vector3 inward = (raft.position - point).normalized;
                for (int i = 0; i < 10; i++)
                {
                    Emit(drops, point + Random.insideUnitSphere * 0.3f,
                        inward * Random.Range(0.2f, 1.8f) + Vector3.up * Random.Range(1.5f, 4.5f),
                        Water, Random.Range(0.06f, 0.18f), Random.Range(0.4f, 0.9f));
                }
            }
        }

        void EmitRain(float rough)
        {
            Camera view = Camera.main;
            if (view == null || rough < 0.3f) return;

            rainRate += rainPerSecond * Mathf.InverseLerp(0.3f, 1f, rough) * Time.deltaTime;
            Vector3 center = view.transform.position + Vector3.up * 9f;
            var color = new Color(0.8f, 0.9f, 1f, 0.32f);
            while (rainRate >= 1f)
            {
                rainRate -= 1f;
                Vector3 at = center + new Vector3(Random.Range(-16f, 16f), Random.Range(-1f, 1f), Random.Range(-16f, 16f));
                Emit(rain, at, new Vector3(3f, -20f, 1f), color, 0.025f, 0.7f);
            }
        }
    }
}
