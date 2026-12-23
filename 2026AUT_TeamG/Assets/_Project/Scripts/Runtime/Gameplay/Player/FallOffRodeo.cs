
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TeamG.Gameplay
{
    public class FallOffRodeo : MonoBehaviour
    {
        [Header("Base of Raycast")]
        [SerializeField] private Transform rayPosition;
        [SerializeField] private float rayDistance = 10f; // レイキャストの距離
        [SerializeField] private float cameraElapsedTime = 0f; // 視点制御が失敗している時間の計測
        [SerializeField] private float cameraTimeToFall = 3f; // 視点制御が失敗している時間のリミット（この時間を超えると落下する）
        [SerializeField] private string targetTag = "Test";
        [SerializeField] private LayerMask targetLayer;

        [Header("Move on Rodeo")]
        [SerializeField] private InputActionReference leftStickAction;
        // （ロデオの閾値を超えるとLスティックの入力の判定が有効になる）
        [SerializeField] private float requiredYawRange = 30f; // ロデオの回転角度の閾値（左右方向）
        [SerializeField] private float requiredPitchRange = 15f; // ロデオの回転角度の閾値（上下方向）
        [SerializeField] private float requiredStickInput = 0.5f; // Lスティックの入力の閾値

        [SerializeField] private float stickElapsedTime = 0f; // Lスティックの入力が閾値を下回る時間の計測
        [SerializeField] private float stickTimeToFall = 3f; // Lスティックの入力が閾値を下回る時間のリミット（この時間を超えると落下する）

        [Header("Stick Indicator")]
        [SerializeField] private Image circleImage;
        [SerializeField] private RectTransform circleRect;
        [SerializeField] private RectTransform stickPoint;

        [SerializeField] private Color trackingColor = Color.green;
        [SerializeField] private Color notTrackingColor = Color.red;

        [Header("Head Hit Effect")]
        [SerializeField] private float headHitStickMultiplier = 1.25f;
        [SerializeField] private float headHitDifficultyDuration = 3f;

        private float headHitDifficultyTimer = 0f;

        [Header("Fall of Flags")]
        [SerializeField] private bool isHit = false;
        [SerializeField] private bool isTracking = false;
        [SerializeField] private bool isFalling = false;

        private RaycastHit hit;
        private Rigidbody rb;
        private RodeoMachine rodeoMachine;

        public bool IsFalling => isFalling;

        void Start()
        {
            if (rayPosition == null)
            {
                Debug.LogError("Base of Raycast is not assigned.");
                enabled = false;
                return;
            }

            rb = GetComponent<Rigidbody>();

            if (rb == null)
            {
                Debug.LogError("Rigidbody is not assigned.");
                enabled = false;
                return;
            }

            rb.useGravity = false;
            rb.isKinematic = true;

            rodeoMachine = GetComponentInParent<RodeoMachine>();

            if (rodeoMachine == null)
            {
                Debug.LogError("RodeoMachine is not found.");
                enabled = false;
                return;
            }

            if (leftStickAction == null || leftStickAction.action == null)
            {
                Debug.LogError("Left Stick Action is not assigned.");
                enabled = false;
                return;
            }
        }

        private void Update()
        {
            if (isFalling) return;

            // Headに当たった後のペナルティ時間を計測
            if (headHitDifficultyTimer > 0f)
            {
                headHitDifficultyTimer -= Time.deltaTime;
            }

            // ① 視点制御の判定
            isHit = Physics.Raycast(
                rayPosition.position,
                rayPosition.forward,
                out hit,
                rayDistance,
                targetLayer
            );

            Debug.DrawRay(
                rayPosition.position,
                rayPosition.forward * rayDistance,
                Color.red
            );

            bool isCameraControlled =
                isHit && hit.collider.CompareTag(targetTag);

            if (isCameraControlled)
            {
                cameraElapsedTime = 0f;
            }
            else
            {
                cameraElapsedTime += Time.deltaTime;
            }

            // ② ロデオの回転角度とスティック入力を取得
            float currentYaw = rodeoMachine.currentYaw;
            float currentPitch = rodeoMachine.currentPitch;

            Vector2 leftStickInput =
                leftStickAction.action.ReadValue<Vector2>();

            float currentRequiredStickInput = requiredStickInput;

            if (headHitDifficultyTimer > 0f)
            {
                currentRequiredStickInput *= headHitStickMultiplier;
            }

            currentRequiredStickInput = Mathf.Min(
                currentRequiredStickInput, 1f
            );

            // ③ 左右方向（Yaw）の追従判定
            bool isYawTracking = true;

            if (Mathf.Abs(currentYaw) >= requiredYawRange)
            {
                isYawTracking =
                    Mathf.Abs(leftStickInput.x) >= currentRequiredStickInput &&
                    currentYaw * leftStickInput.x > 0f;
            }

            // ④ 上下方向（Pitch）の追従判定
            bool isPitchTracking = true;

            if (Mathf.Abs(currentPitch) >= requiredPitchRange)
            {
                isPitchTracking =
                    Mathf.Abs(leftStickInput.y) >= currentRequiredStickInput &&
                    currentPitch * leftStickInput.y > 0f;
            }

            // ⑤ 左右・上下の両方を判定
            isTracking = isYawTracking && isPitchTracking;
            // UI表示を更新
            UpdateStickIndicator(leftStickInput);
            UpdateTrackingColor();

            // ⑥ Lスティックの失敗時間を計測
            if (isTracking)
            {
                stickElapsedTime = 0f;
            }
            else
            {
                stickElapsedTime += Time.deltaTime;
            }

            // ⑦ それぞれ独立して落下判定
            if (cameraElapsedTime >= cameraTimeToFall ||
                stickElapsedTime >= stickTimeToFall)
            {
                Fall();
            }
        }

        // Lスティックの入力に合わせて点を移動
        private void UpdateStickIndicator(Vector2 input)
        {
            if (circleRect == null || stickPoint == null)
                return;

            // 円の半径を取得
            float radius = circleRect.rect.width / 2f;

            // 点の大きさを考慮して移動範囲を制限
            radius -= stickPoint.rect.width / 2f;

            // 入力値を円の中に収める
            Vector2 position = input * radius;
            position = Vector2.ClampMagnitude(position, radius);

            // 点の位置を更新
            stickPoint.anchoredPosition = position;
        }

        // 追従状態によって円の色を変更
        private void UpdateTrackingColor()
        {
            if (circleImage == null)
                return;

            circleImage.color = isTracking
                ? trackingColor
                : notTrackingColor;
        }

        // Headに当たったときの処理
        public void ApplyHeadHitEffect()
        {
            headHitDifficultyTimer = headHitDifficultyDuration;

            Debug.Log("Head Hit! ロデオ操作が難しくなった！");
        }

        // 落ちる処理
        private void Fall()
        {
            if (isFalling) return;

            isFalling = true;

            rb.useGravity = true;
            rb.isKinematic = false;

            Debug.Log("ロデオから落下！");
        }
    }
}
