using TeamG.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TeamG.Gameplay
{
    /// <summary>自分の操作：投げる・やめる・軌道の線・コントローラーの振動</summary>
    [DefaultExecutionOrder(50)]   // 視点が動いた後に線を引く
    [RequireComponent(typeof(RaftFighter), typeof(RaftThrower))]
    public sealed class RaftPlayerControl : MonoBehaviour
    {
        const int LinePoints = 40;

        [SerializeField] InputActionReference throwAction;
        [SerializeField] FirstPersonView view;
        [SerializeField] SeaSurface surface;
        [SerializeField] LineRenderer line;
        [SerializeField, Tooltip("画面の中央の、何m先を狙うか")] float aimDistance = 16f;
        [SerializeField, Range(0.2f, 1f), Tooltip("溜めている間の視点の速さ")] float chargeLookScale = 0.6f;

        readonly Vector3[] points = new Vector3[LinePoints];
        RaftFighter fighter;
        RaftThrower thrower;
        InputAction cancelAction;
        float rumbleUntil;
        bool rumbling;

        /// <summary>true の間だけ投げられる</summary>
        public bool CanThrow { get; set; }

        void Awake()
        {
            fighter = GetComponent<RaftFighter>();
            thrower = GetComponent<RaftThrower>();
            cancelAction = new InputAction("Cancel", InputActionType.Button);
            cancelAction.AddBinding("<Gamepad>/leftTrigger");
            cancelAction.AddBinding("<Gamepad>/buttonEast");
            cancelAction.AddBinding("<Mouse>/rightButton");
        }

        void OnEnable()
        {
            throwAction.action.Enable();
            cancelAction.Enable();
            fighter.Damaged += OnDamaged;
            fighter.Fell += OnFell;
        }

        void OnDisable()
        {
            throwAction.action.Disable();
            cancelAction.Disable();
            fighter.Damaged -= OnDamaged;
            fighter.Fell -= OnFell;
            if (line != null) line.enabled = false;   // 終了時は線が先に消えていることがある
            StopRumble();
        }

        void OnDestroy() => cancelAction.Dispose();

        void Update()
        {
            if (rumbling && (Time.unscaledTime > rumbleUntil || Time.timeScale <= 0f)) StopRumble();
            if (Time.timeScale <= 0f) return;

            if (!CanThrow)
            {
                if (thrower.IsCharging) thrower.Cancel();
                return;
            }

            InputAction action = throwAction.action;
            if (action.WasPressedThisFrame()) thrower.BeginCharge();
            if (cancelAction.WasPressedThisFrame()) thrower.Cancel();

            // 離した瞬間を取りこぼしても投げられるように「押されていない」で見る
            if (thrower.IsCharging && !action.IsPressed())
            {
                float charge = thrower.Charge01;
                if (thrower.Release(AimDirection())) Rumble(0.1f, 0.2f + 0.3f * charge, 0.08f);
            }
        }

        void LateUpdate()
        {
            view.LookScale = thrower.IsCharging ? chargeLookScale : 1f;
            line.enabled = thrower.IsCharging && CanThrow;
            if (line.enabled) DrawLine();
        }

        Vector3 AimDirection()
        {
            Transform eye = view.transform;
            return (eye.position + eye.forward * aimDistance - thrower.HandPosition).normalized;
        }

        /// <summary>今離したらどう飛ぶかを線で見せる</summary>
        void DrawLine()
        {
            const float step = 0.05f;
            Vector3 position = thrower.HandPosition;
            Vector3 velocity = AimDirection() * thrower.SpeedAt(thrower.Charge01);
            int count = 0;
            while (count < LinePoints)
            {
                points[count++] = position;
                position += velocity * step + Vector3.down * (0.5f * thrower.BallGravity * step * step);
                velocity += Vector3.down * (thrower.BallGravity * step);
                if (position.y < surface.GetHeight(position, Time.time)) break;
            }
            line.positionCount = count;
            line.SetPositions(points);
        }

        void OnDamaged(Vector3 direction, float strength)
        {
            view.Shake(1.5f + 4f * strength);
            Rumble(0.3f + 0.7f * strength, 0.5f, 0.15f + 0.2f * strength);
        }

        void OnFell() => Rumble(1f, 0.6f, 0.5f);

        void Rumble(float low, float high, float seconds)
        {
            Gamepad pad = Gamepad.current;
            GameSettings settings = SettingsService.Current;
            if (pad == null || !settings.vibration) return;
            pad.SetMotorSpeeds(low * settings.vibrationStrength, high * settings.vibrationStrength);
            rumbleUntil = Time.unscaledTime + seconds;
            rumbling = true;
        }

        void StopRumble()
        {
            rumbling = false;
            if (Gamepad.current != null) Gamepad.current.ResetHaptics();
        }
    }
}
