using UnityEngine;

namespace TeamG.Gameplay
{
    // PlayerInputControllerから入力を受け取り、ボールのチャージと発射を行う
    // カメラの操作やHUDの制御は行わない
    public class PlayerThrow : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Transform throwPoint;
        [SerializeField] private PaintBall ballPrefab;
        [Tooltip("Assign only this player's root, not the scene/world root.")]
        [SerializeField] private Transform ownerRoot;

        [Header("Throw")]
        [SerializeField, Min(0.1f)] private float minSpeed = 8f;
        [SerializeField, Min(0.1f)] private float maxSpeed = 22f;
        [SerializeField, Min(0.01f)] private float chargeSeconds = 1.2f;
        [SerializeField, Min(0f)] private float cooldownSeconds = 0.25f;

        [Header("Aim (read only - no camera control)")]
        [SerializeField, Min(1f)] private float aimDistance = 100f;
        [SerializeField] private LayerMask aimMask = ~0;

        private PaintBall heldBall;
        private Animator animator;
        private float chargeStartedAt;
        private float nextThrowAt;
        private bool focused = true;

        public bool isThrowing = false;

        public float Charge01
        {
            get
            {
                if (heldBall == null)
                {
                    return 0f;
                }

                return Mathf.Clamp01(
                    (Time.time - chargeStartedAt) / Mathf.Max(0.01f, chargeSeconds));
            }
        }

        // Keep this signature compatible with RodeoSplashDemoBuilder.
        public void Configure(Camera camera, Transform point, PaintBall prefab, Transform owner)
        {
            playerCamera = camera;
            throwPoint = point;
            ballPrefab = prefab;
            ownerRoot = owner;
        }

        private void Awake()
        {
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }

            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }

            if (ownerRoot == null)
            {
                ownerRoot = transform;
            }

            animator = GetComponentInChildren<Animator>();
        }

        private void Start()
        {
            if (playerCamera == null || throwPoint == null || ballPrefab == null)
            {
                Debug.LogError("PlayerThrow: Player Camera、Throw Point、Ball Prefabを設定してください。", this);
                enabled = false;
            }

            if (animator == null)
            {
                Debug.LogWarning("PlayerThrow: Animatorが見つかりません。", this);
            }
        }

        // PlayerInputControllerから、投げるボタンを押したときに呼ばれる
        public void BeginThrow()
        {
            if (!CanThrow() || heldBall != null || Time.time < nextThrowAt)
            {
                return;
            }

            if (animator != null)
            {
                animator.SetTrigger("ThrowStandby");
            }

            heldBall = Instantiate(ballPrefab, throwPoint.position, throwPoint.rotation);
            heldBall.Prepare(throwPoint);
            chargeStartedAt = Time.time;
        }

        // PlayerInputControllerから、投げるボタンを離したときに呼ばれる
        public void ReleaseThrow()
        {
            if (!CanThrow() || heldBall == null)
            {
                return;
            }

            if (animator != null)
            {
                animator.SetTrigger("Throw");
            }

            PaintBall ball = heldBall;
            float speed = Mathf.Lerp(minSpeed, Mathf.Max(minSpeed, maxSpeed), Charge01);
            Vector3 target = GetAimPoint();
            Vector3 direction = target - ball.transform.position;

            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = playerCamera.transform.forward;
            }

            heldBall = null;
            ball.Launch(direction.normalized * speed, ownerRoot);
            isThrowing = true;
            nextThrowAt = Time.time + cooldownSeconds;
        }

        // PlayerInputControllerからキャンセル入力を受け取る
        public void CancelThrow()
        {
            CancelCharge();

            if (animator != null)
            {
                animator.SetTrigger("ThrowCancel");
            }
        }

        private bool CanThrow()
        {
            return enabled &&
                   focused &&
                   Time.timeScale > 0f &&
                   playerCamera != null &&
                   throwPoint != null &&
                   ballPrefab != null;
        }

        private Vector3 GetAimPoint()
        {
            // 画面中央の照準を使用。カメラ自体は操作しない
            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            float maxDistance = Mathf.Max(1f, aimDistance);
            Vector3 target = ray.GetPoint(maxDistance);
            float nearestDistance = float.PositiveInfinity;

            // 発射時のみRaycastAllを使用し、自分自身のColliderを除外する
            RaycastHit[] hits = Physics.RaycastAll(
                ray, maxDistance, aimMask, QueryTriggerInteraction.Ignore);

            foreach (RaycastHit hit in hits)
            {
                if (ownerRoot != null && hit.collider.transform.IsChildOf(ownerRoot))
                {
                    continue;
                }

                if (hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                target = hit.point;
            }

            return target;
        }

        private void CancelCharge()
        {
            if (heldBall != null)
            {
                Destroy(heldBall.gameObject);
            }

            heldBall = null;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            focused = hasFocus;

            if (!hasFocus)
            {
                CancelCharge();
            }
        }

        private void OnDisable()
        {
            CancelCharge();
        }

        // アニメーションイベントなどから呼び出す場合に使用
        private void ResetAnim()
        {
            if (animator != null)
            {
                animator.SetTrigger("ThrowCancel");
                isThrowing = false;
            }
        }
    }
}
