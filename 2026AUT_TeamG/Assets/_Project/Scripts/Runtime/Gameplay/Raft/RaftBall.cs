using System.Collections.Generic;
using UnityEngine;

namespace TeamG.Gameplay
{
    /// <summary>
    /// 投げるボール。毎フレーム「前の位置 → 今の位置」を調べるので、速くてもすり抜けない。
    /// </summary>
    public sealed class RaftBall : MonoBehaviour
    {
        [SerializeField] float radius = 0.22f;
        [SerializeField, Tooltip("落ちる速さ（小さいほどまっすぐ飛ぶ）")] float gravity = 7f;
        [SerializeField] float lifetime = 6f;

        [Header("近くに落ちたとき")]
        [SerializeField] float blastRadius = 1.6f;
        [SerializeField, Range(0f, 1f)] float blastScale = 0.4f;

        static readonly List<RaftBall> flying = new List<RaftBall>();
        /// <summary>飛んでいるボール（CPU がよけるために見る）</summary>
        public static IReadOnlyList<RaftBall> Flying => flying;

        readonly RaycastHit[] hits = new RaycastHit[16];
        SeaSurface surface;
        float age;
        float power;
        bool launched;
        TrailRenderer trail;

        public RaftFighter Owner { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float Age => age;
        public float Gravity => gravity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() => flying.Clear();

        void Awake()
        {
            trail = GetComponent<TrailRenderer>();
            if (trail != null) trail.emitting = false;   // 手に持っている間は尾を引かない
        }

        public static void RemoveAll()
        {
            for (int i = flying.Count - 1; i >= 0; i--) Destroy(flying[i].gameObject);
        }

        public void Launch(RaftFighter owner, Vector3 velocity, float power01, SeaSurface sea)
        {
            transform.SetParent(null, true);
            Owner = owner;
            Velocity = velocity;
            power = power01;
            surface = sea;
            launched = true;
            if (trail != null)
            {
                trail.Clear();
                trail.startColor = owner.Color;
                trail.endColor = new Color(owner.Color.r, owner.Color.g, owner.Color.b, 0f);
                trail.emitting = true;
            }
            if (!flying.Contains(this)) flying.Add(this);
        }

        void OnDestroy() => flying.Remove(this);

        void Update()
        {
            if (!launched) return;

            float dt = Time.deltaTime;
            age += dt;
            Vector3 from = transform.position;
            Vector3 step = Velocity * dt + Vector3.down * (0.5f * gravity * dt * dt);
            Velocity += Vector3.down * (gravity * dt);

            if (FindHit(from, step, out RaycastHit hit))
            {
                Burst(hit, from);
                return;
            }

            transform.position = from + step;
            transform.Rotate(step.z * 200f, 0f, -step.x * 200f, Space.World);

            if (surface != null && transform.position.y < surface.GetHeight(transform.position, Time.time))
            {
                if (RaftFx.Instance != null) RaftFx.Instance.Splash(transform.position, 0.45f);
                Remove();
            }
            else if (age > lifetime)
            {
                Remove();
            }
        }

        bool FindHit(Vector3 from, Vector3 step, out RaycastHit nearest)
        {
            nearest = default;
            float distance = step.magnitude;
            if (distance < 0.0001f) return false;

            int count = Physics.SphereCastNonAlloc(from, radius, step / distance, hits, distance,
                ~0, QueryTriggerInteraction.Ignore);
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance >= best) continue;
                if (hits[i].collider.GetComponentInParent<RaftFighter>() == Owner) continue;   // 自分には当たらない
                best = hits[i].distance;
                nearest = hits[i];
            }
            return best < float.PositiveInfinity;
        }

        void Burst(RaycastHit hit, Vector3 from)
        {
            // 最初から重なっていたときは当たった点が (0,0,0) になるので、ボールの位置を使う
            Vector3 point = hit.distance > 0f ? hit.point : from;
            RaftFighter target = hit.collider.GetComponentInParent<RaftFighter>();

            if (target != null)
            {
                target.TakeHit(Velocity, power, 1f);
            }
            else
            {
                // いかだに当たった：近くにいる相手を少しだけ飛ばす
                foreach (RaftFighter fighter in RaftFighter.All)
                {
                    if (fighter == Owner) continue;
                    Vector3 away = fighter.Position + Vector3.down * 0.8f - point;
                    float near = 1f - away.magnitude / blastRadius;
                    if (near > 0f) fighter.TakeHit(away, power, blastScale * Mathf.Lerp(0.5f, 1f, near));
                }
            }

            if (RaftFx.Instance != null) RaftFx.Instance.Hit(point, Owner.Color, target != null ? 1f : 0.6f);
            if (RaftAudio.Instance != null) RaftAudio.Instance.PlayHit(point, target != null ? 1f : 0.5f);
            Remove();
        }

        void Remove()
        {
            launched = false;
            Destroy(gameObject);
        }
    }
}
