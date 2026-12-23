using UnityEngine;

namespace TeamG.Gameplay
{
    /// <summary>ボールを溜めて投げる（自分と相手で共通）</summary>
    public sealed class RaftThrower : MonoBehaviour
    {
        [SerializeField] RaftBall ballPrefab;
        [SerializeField, Tooltip("手の位置")] Transform hand;
        [SerializeField] SeaSurface surface;
        [SerializeField, Tooltip("溜めたときに手が動く量")] Vector3 chargeOffset = new Vector3(0.05f, 0.1f, -0.25f);

        [SerializeField, Range(0.2f, 1f), Tooltip("手に持っている間の大きさ")] float heldScale = 1f;

        [Header("投げる速さ（X = 溜めなし、Y = 最大溜め）")]
        [SerializeField] Vector2 speed = new Vector2(13f, 26f);
        [SerializeField] float chargeSeconds = 0.9f;
        [SerializeField] float cooldownSeconds = 0.4f;

        RaftFighter fighter;
        RaftBall held;
        Vector3 handRest;
        Vector3 ballScale;
        float chargeStart;
        float nextThrow;

        public bool IsCharging => held != null;
        public float Charge01 => held == null ? 0f : Mathf.Clamp01((Time.time - chargeStart) / chargeSeconds);
        public float ChargeSeconds => chargeSeconds;
        public float BallGravity => ballPrefab.Gravity;
        public Vector3 HandPosition => hand.position;
        public float SpeedAt(float charge) => Mathf.Lerp(speed.x, speed.y, charge);

        void Awake()
        {
            fighter = GetComponent<RaftFighter>();
            handRest = hand.localPosition;
        }

        public void BeginCharge()
        {
            if (held != null || Time.time < nextThrow || fighter.HasFallen) return;
            held = Instantiate(ballPrefab, hand);
            held.transform.localPosition = Vector3.zero;
            ballScale = held.transform.localScale;
            held.transform.localScale = ballScale * (heldScale * 0.7f);
            chargeStart = Time.time;
        }

        /// <summary>その向きへ投げる。投げたら true</summary>
        public bool Release(Vector3 direction)
        {
            if (held == null) return false;

            float charge = Charge01;
            RaftBall ball = held;
            held = null;
            nextThrow = Time.time + cooldownSeconds;
            hand.localPosition = handRest;
            ball.transform.localScale = ballScale;
            ball.Launch(fighter, direction.normalized * SpeedAt(charge), charge, surface);
            if (RaftAudio.Instance != null) RaftAudio.Instance.PlayThrow(hand.position, charge);
            return true;
        }

        public void Cancel()
        {
            if (held != null) Destroy(held.gameObject);
            held = null;
            hand.localPosition = handRest;
        }

        void Update()
        {
            if (held == null) return;
            float charge = Charge01;
            hand.localPosition = handRest + chargeOffset * charge;
            // 溜まりきったら震えて知らせる
            float pulse = charge >= 1f ? 1f + 0.06f * Mathf.Sin(Time.time * 30f) : 1f;
            held.transform.localScale = ballScale * (heldScale * Mathf.Lerp(0.7f, 1f, charge) * pulse);
        }
    }
}
