using TeamG.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TeamG.Gameplay
{
    /// <summary>一人称の視点。いかだの傾きに合わせて画面も少し傾く</summary>
    public sealed class FirstPersonView : MonoBehaviour
    {
        [SerializeField] InputActionReference lookAction;
        [SerializeField] Transform raft;

        [Header("速さ")]
        [SerializeField] float mouseSpeed = 0.1f;
        [SerializeField] float padSpeed = 15f;
        [SerializeField] float maxPitch = 80f;

        [Header("画面の傾き（0 = 水平のまま、1 = いかだと同じ）")]
        [SerializeField, Range(0f, 1f)] float rollAmount = 0.5f;

        float yaw;
        float pitch;
        float startYaw;
        float shake;
        int skipFrames;

        /// <summary>視点の速さの倍率（溜めている間だけ遅くして狙いやすくする）</summary>
        public float LookScale { get; set; } = 1f;

        void Awake()
        {
            startYaw = transform.eulerAngles.y;
            yaw = startYaw;
        }

        /// <summary>最初の向きに戻す（ラウンド開始時）</summary>
        public void ResetView()
        {
            yaw = startYaw;
            pitch = 0f;
            shake = 0f;
        }

        /// <summary>画面を揺らす（ボールが当たったとき）</summary>
        public void Shake(float degrees) => shake = Mathf.Max(shake, degrees);

        void OnEnable()
        {
            lookAction.action.Enable();
            skipFrames = 3;   // カーソルを固定した瞬間に視点が飛ぶのを防ぐ
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void OnDisable()
        {
            lookAction.action.Disable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void LateUpdate()
        {
            InputAction action = lookAction.action;
            Vector2 look = action.ReadValue<Vector2>();

            // マウスは「動いた量」、パッドは「倒している量」なので計算を分ける
            bool isMouse = action.activeControl != null && action.activeControl.device is Pointer;
            look *= isMouse ? mouseSpeed : padSpeed * Time.deltaTime;
            look *= LookScale;
            if (skipFrames > 0 || Time.timeScale <= 0f) look = Vector2.zero;
            if (skipFrames > 0) skipFrames--;

            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -maxPitch, maxPitch);

            // いかだが横にどれだけ傾いているか
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            float tilt = Mathf.Asin(Mathf.Clamp(Vector3.Dot(raft.up, right), -1f, 1f)) * Mathf.Rad2Deg;
            float roll = -tilt * rollAmount * SettingsService.Current.cameraShake;

            // 当たったときの揺れ。だんだん小さくなる
            shake = Mathf.Lerp(shake, 0f, 1f - Mathf.Exp(-7f * Time.deltaTime));
            float amount = shake * SettingsService.Current.cameraShake;
            float shakeX = Mathf.Sin(Time.time * 47f) * amount;
            float shakeZ = Mathf.Sin(Time.time * 61f) * amount;

            transform.rotation = Quaternion.Euler(pitch + shakeX, yaw, roll + shakeZ);
        }
    }
}
