using UnityEngine;
using UnityEngine.InputSystem;

namespace TeamG.Gameplay
{
    /// <summary>いかだの上の移動。海が荒いほど踏ん張りがきかない</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class RaftPlayerMove : MonoBehaviour
    {
        [SerializeField] SeaState sea;
        [SerializeField, Tooltip("相手（CPU）は空にする")] InputActionReference moveAction;
        [SerializeField] Transform view;   // カメラ。向いている方向へ進む
        [SerializeField] float speed = 5f;

        [Header("踏ん張り（X = 穏やか、Y = 荒波）")]
        [SerializeField] Vector2 moveGrip = new Vector2(60f, 10f);  // 入力中
        [SerializeField] Vector2 stopGrip = new Vector2(60f, 1f);   // 入力なし
        [SerializeField, Tooltip("ボールが当たった直後の踏ん張り")] float stunGrip = 5f;

        [Header("接地")]
        [SerializeField] float groundDistance = 1.2f;
        [SerializeField] LayerMask groundMask = ~0;

        Rigidbody body;
        Vector3 aiInput;
        float stunUntil;

        /// <summary>false の間は入力を受け付けない（カウントダウン中など）</summary>
        public bool ControlEnabled { get; set; } = true;
        /// <summary>true なら入力の代わりに SetWorldInput の向きへ動く</summary>
        public bool UseAiInput { get; set; }
        public bool IsStunned => Time.time < stunUntil;
        public bool IsGrounded { get; private set; }
        /// <summary>床の傾きで滑り落ちる向きと強さ（m/s²）</summary>
        public Vector3 SlideAcceleration { get; private set; }

        void Awake() => body = GetComponent<Rigidbody>();

        void OnEnable()
        {
            if (moveAction != null) moveAction.action.Enable();
        }

        void OnDisable()
        {
            if (moveAction != null) moveAction.action.Disable();
        }

        /// <summary>CPU 用。進みたい向き（長さ 0～1）</summary>
        public void SetWorldInput(Vector3 direction) => aiInput = direction;

        /// <summary>吹き飛ばす。stun 秒の間は踏ん張れない</summary>
        public void Knock(Vector3 velocity, float stun)
        {
            body.linearVelocity += velocity;
            stunUntil = Mathf.Max(stunUntil, Time.time + stun);
        }

        public void ResetState()
        {
            stunUntil = 0f;
            aiInput = Vector3.zero;
        }

        void FixedUpdate()
        {
            // 空中では操作できない
            IsGrounded = Physics.Raycast(body.position, Vector3.down, out RaycastHit hit,
                groundDistance, groundMask, QueryTriggerInteraction.Ignore);
            if (!IsGrounded)
            {
                SlideAcceleration = Vector3.zero;
                return;
            }

            Vector3 n = hit.normal;
            SlideAcceleration = new Vector3(n.x, 0f, n.z) * (n.y * -Physics.gravity.y);

            Vector3 target = ReadDirection() * speed;
            bool moving = target.sqrMagnitude > 0.01f;
            Vector2 range = moving ? moveGrip : stopGrip;
            float grip = Mathf.Lerp(range.x, range.y, sea.Roughness);
            if (IsStunned) grip = Mathf.Min(grip, stunGrip);

            Vector3 velocity = body.linearVelocity;
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            flat = Vector3.MoveTowards(flat, target, grip * Time.fixedDeltaTime);
            body.linearVelocity = new Vector3(flat.x, velocity.y, flat.z);
        }

        Vector3 ReadDirection()
        {
            if (!ControlEnabled) return Vector3.zero;
            if (UseAiInput || moveAction == null) return Vector3.ClampMagnitude(aiInput, 1f);

            Vector2 input = Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f);
            Quaternion facing = Quaternion.Euler(0f, view.eulerAngles.y, 0f);
            return facing * new Vector3(input.x, 0f, input.y);
        }
    }
}
