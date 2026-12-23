using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TeamG.Gameplay
{
    /// <summary>いかだで戦う人。ダメージ、吹き飛び、海に落ちたかを持つ（自分と相手で共通）</summary>
    [DefaultExecutionOrder(-50)]   // CPU や表示より先に準備を終える
    [RequireComponent(typeof(Rigidbody), typeof(RaftPlayerMove))]
    public sealed class RaftFighter : MonoBehaviour
    {
        [SerializeField] string displayName = "1P";
        [SerializeField] Color color = Color.cyan;
        [SerializeField] SeaSurface surface;
        [SerializeField, Tooltip("傾けて見せる体")] Transform visual;
        [SerializeField, Tooltip("一人称のときだけ見せる手（相手は空）")] GameObject firstPersonHand;

        [Header("ダメージ（X = 溜めなし、Y = 最大溜め）")]
        [SerializeField] Vector2 damage = new Vector2(12f, 30f);
        [SerializeField] Vector2 knockSpeed = new Vector2(2.5f, 5.5f);
        [SerializeField, Tooltip("このダメージで吹き飛びが2倍になる")] float doubleKnockDamage = 90f;

        Rigidbody body;
        Vector3 startPosition;
        Quaternion startRotation;
        Quaternion visualRest;

        static readonly List<RaftFighter> all = new List<RaftFighter>();
        /// <summary>シーンにいる全員</summary>
        public static IReadOnlyList<RaftFighter> All => all;

        public string DisplayName => displayName;
        public Color Color => color;
        public RaftPlayerMove Move { get; private set; }
        public RaftThrower Thrower { get; private set; }
        public float Damage { get; private set; }
        public bool HasFallen { get; private set; }
        public Vector3 Home => startPosition;
        public Vector3 Position => body.position;
        public Vector3 Velocity => body.linearVelocity;

        /// <summary>当たった（飛ばされた向き、強さ 0～1）</summary>
        public event Action<Vector3, float> Damaged;
        public event Action Fell;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            Move = GetComponent<RaftPlayerMove>();
            Thrower = GetComponent<RaftThrower>();
            startPosition = transform.position;
            startRotation = transform.rotation;
            if (visual != null) visualRest = visual.localRotation;
        }

        /// <summary>一人称の間は、自分の体を消して影だけ残す</summary>
        public void SetFirstPerson(bool firstPerson)
        {
            foreach (Renderer part in visual.GetComponentsInChildren<Renderer>(true))
            {
                part.shadowCastingMode = firstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
            if (firstPersonHand != null) firstPersonHand.SetActive(firstPerson);
        }

        void OnEnable() => all.Add(this);

        void OnDisable() => all.Remove(this);

        /// <summary>ラウンドの最初の状態に戻す</summary>
        public void ResetForRound()
        {
            Damage = 0f;
            HasFallen = false;
            body.linearDamping = 0f;
            body.linearVelocity = Vector3.zero;
            body.position = startPosition;
            transform.SetPositionAndRotation(startPosition, startRotation);
            Move.ResetState();
            Thrower.Cancel();
        }

        /// <summary>ボールが当たった。power = 溜め 0～1、scale = 1 直撃 / それ未満は近くに落ちたとき</summary>
        public void TakeHit(Vector3 direction, float power, float scale)
        {
            if (HasFallen) return;

            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.back;

            float speed = Mathf.Lerp(knockSpeed.x, knockSpeed.y, power) * (1f + Damage / doubleKnockDamage) * scale;
            float stun = Mathf.Min(0.9f, 0.3f + Damage * 0.0035f) * scale;
            Damage += Mathf.Lerp(damage.x, damage.y, power) * scale;

            Move.Knock(direction * speed + Vector3.up * (1.2f * scale), stun);
            if (scale >= 1f) Thrower.Cancel();   // 直撃すると溜めが消える
            Damaged?.Invoke(direction, power * scale);
        }

        void FixedUpdate()
        {
            if (HasFallen) return;
            if (body.position.y > surface.GetHeight(body.position, Time.fixedTime) - 0.2f) return;

            HasFallen = true;
            Move.ControlEnabled = false;
            Thrower.Cancel();
            body.linearDamping = 3f;   // 水の中なのでゆっくり沈む
            Fell?.Invoke();
        }

        void LateUpdate()
        {
            if (visual == null) return;

            // 進む方向へ体を傾ける。滑っているときは大きく傾いてふらつく
            Vector3 local = transform.InverseTransformDirection(body.linearVelocity);
            float wobble = Move.IsStunned || HasFallen ? Mathf.Sin(Time.time * 25f) * 14f
                : Move.SlideAcceleration.magnitude * 3f * Mathf.Sin(Time.time * 7f);
            Quaternion lean = Quaternion.Euler(Mathf.Clamp(local.z * 3f, -30f, 30f), 0f,
                Mathf.Clamp(-local.x * 3f, -30f, 30f) + wobble);
            visual.localRotation = Quaternion.Slerp(visual.localRotation, visualRest * lean,
                1f - Mathf.Exp(-10f * Time.deltaTime));
        }
    }
}
