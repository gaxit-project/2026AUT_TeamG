using System;
using UnityEngine;

namespace TeamG.Gameplay
{
    /// <summary>
    /// 海面の形。波の計算はここだけが持ち、同じ値をシェーダーにも渡す。
    /// だから「見えている波」と「いかだの傾き」がぴったり合う。
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SeaSurface : MonoBehaviour
    {
        const int WaveCount = 4;   // 変えるときは RaftSea.shader も直す

        [Serializable]
        public struct Wave
        {
            [Tooltip("進む向き（度）")] public float direction;
            [Tooltip("波の長さ（m）")] public float length;
            [Tooltip("穏やかなときの高さ（m）")] public float calmHeight;
            [Tooltip("荒波のときの高さ（m）")] public float roughHeight;
        }

        [SerializeField] SeaState sea;
        [SerializeField] Wave[] waves =
        {
            new Wave { direction = 35f,  length = 26f, calmHeight = 0.10f, roughHeight = 0.75f },
            new Wave { direction = -50f, length = 18f, calmHeight = 0.05f, roughHeight = 0.30f },
            new Wave { direction = 100f, length = 11f, calmHeight = 0.04f, roughHeight = 0.10f },
            new Wave { direction = 10f,  length = 7f,  calmHeight = 0.03f, roughHeight = 0.06f },
        };
        [SerializeField, Range(0f, 1f), Tooltip("再生していないときの見た目")] float previewRoughness;

        static readonly int WavesId = Shader.PropertyToID("_SeaWaves");
        static readonly int AmplitudeId = Shader.PropertyToID("_SeaAmplitude");
        static readonly int TimeId = Shader.PropertyToID("_SeaTime");
        static readonly int RoughnessId = Shader.PropertyToID("_SeaRoughness");

        readonly Vector4[] waveData = new Vector4[WaveCount];
        Mesh mesh;

        public float Roughness => Application.isPlaying && sea != null ? sea.Roughness : previewRoughness;

        /// <summary>その場所の海面の高さ（ワールドY）</summary>
        public float GetHeight(Vector3 position, float time)
        {
            float rough = Roughness;
            float height = transform.position.y;
            int count = Mathf.Min(waves.Length, WaveCount);
            for (int i = 0; i < count; i++)
            {
                Vector4 w = ToData(waves[i], i);
                height += Mathf.Lerp(waves[i].calmHeight, waves[i].roughHeight, rough)
                    * Mathf.Sin(w.x * position.x + w.y * position.z - w.z * time + w.w);
            }
            return height;
        }

        /// <summary>x,y = 波の向きと細かさ、z = 速さ、w = ずれ</summary>
        static Vector4 ToData(Wave wave, int index)
        {
            float k = 2f * Mathf.PI / Mathf.Max(1f, wave.length);
            float rad = wave.direction * Mathf.Deg2Rad;
            // 本物の海と同じで、長い波ほど速く進む
            return new Vector4(Mathf.Sin(rad) * k, Mathf.Cos(rad) * k, Mathf.Sqrt(9.81f * k), index * 1.7f);
        }

        void OnEnable()
        {
            BuildMesh();
            Send();
        }

        void OnDisable()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }

        void LateUpdate() => Send();

        void Send()
        {
            float rough = Roughness;
            Vector4 amplitude = Vector4.zero;
            for (int i = 0; i < WaveCount; i++)
            {
                bool exists = i < waves.Length;
                waveData[i] = exists ? ToData(waves[i], i) : Vector4.zero;
                if (exists) amplitude[i] = Mathf.Lerp(waves[i].calmHeight, waves[i].roughHeight, rough);
            }
            Shader.SetGlobalVectorArray(WavesId, waveData);
            Shader.SetGlobalVector(AmplitudeId, amplitude);
            // Rigidbody の補間は1ステップ遅れて表示されるので、海もそれに合わせる
            Shader.SetGlobalFloat(TimeId, Application.isPlaying ? Time.time - Time.fixedDeltaTime : 0f);
            Shader.SetGlobalFloat(RoughnessId, rough);
        }

        /// <summary>近くは細かく、遠くは粗い板を作る（シーンには保存しない）</summary>
        void BuildMesh()
        {
            const int cells = 200;
            const int side = cells + 1;
            var vertices = new Vector3[side * side];
            var triangles = new int[cells * cells * 6];

            for (int z = 0; z < side; z++)
            {
                for (int x = 0; x < side; x++)
                {
                    vertices[z * side + x] = new Vector3(Spread(x * 2f / cells - 1f), 0f, Spread(z * 2f / cells - 1f));
                }
            }

            int t = 0;
            for (int z = 0; z < cells; z++)
            {
                for (int x = 0; x < cells; x++)
                {
                    int i = z * side + x;
                    triangles[t++] = i;
                    triangles[t++] = i + side;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + side;
                    triangles[t++] = i + side + 1;
                }
            }

            mesh = new Mesh { name = "Sea", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1200f, 20f, 1200f));
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        static float Spread(float u) => u * 60f + u * u * u * u * u * 500f;
    }
}
