using TeamG.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TeamG.Gameplay
{
    /// <summary>
    /// ロデオが暴走したときに、ゲームパッドを振動させる。
    /// ・ふだんは震えない
    /// ・暴走に入った瞬間に「ドン！」と強く
    /// ・暴走中は激しさに合わせて震え続ける（左に振れたら左手、右に振れたら右手が強め）
    /// ・設定の「振動 オン/オフ」「振動の強さ」に従う
    /// ロデオ（RodeoMachine が付いているオブジェクト）に付ける。
    /// ※ 今は最後に触ったパッド（Gamepad.current）を震わせる。2人対戦にするときはプレイヤーごとのパッドに変える。
    /// </summary>
    public class RodeoRumble : MonoBehaviour
    {
        [SerializeField, Tooltip("空なら同じオブジェクトか親から探す")] RodeoMachine machine;

        [Header("暴走に入った瞬間の「ドン！」")]
        [SerializeField, Range(0f, 1f)] float kickStrength = 1f;
        [SerializeField] float kickDuration = 0.25f;

        [Header("暴走中の震え")]
        [SerializeField, Range(0f, 1f), Tooltip("重いモーター（左手側）の強さ")] float lowStrength = 0.45f;
        [SerializeField, Range(0f, 1f), Tooltip("軽いモーター（右手側）の強さ")] float highStrength = 0.25f;
        [SerializeField, Range(0f, 1f), Tooltip("振れている側を強くする量（0 = 左右同じ）")] float sideBias = 0.5f;
        [SerializeField, Range(0f, 1f), Tooltip("これより激しさが小さいときは震えない")] float intensityThreshold = 0.15f;

        float kick;        // 今の「ドン！」の残り（1 → 0）
        Gamepad lastPad;   // 震わせていたパッド（止めるとき用）

        void Awake()
        {
            if (machine == null) machine = GetComponentInParent<RodeoMachine>();
            if (machine == null) machine = GetComponentInChildren<RodeoMachine>();
        }

        void OnEnable()
        {
            if (machine != null) machine.BurstStarted += OnBurstStarted;
        }

        void OnDisable()
        {
            if (machine != null) machine.BurstStarted -= OnBurstStarted;
            Stop();   // 止めないと、再生を終えてもパッドが震え続ける
        }

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) Stop();
        }

        void OnBurstStarted()
        {
            kick = 1f;
        }

        void Update()
        {
            Gamepad pad = Gamepad.current;
            if (pad != lastPad) Stop();   // 別のパッドに替わったら、前のパッドを止める
            lastPad = pad;
            if (pad == null || machine == null) return;

            GameSettings settings = SettingsService.Current;
            bool active = settings.vibration && machine.Running && Time.timeScale > 0f;
            if (!active)
            {
                kick = 0f;
                pad.SetMotorSpeeds(0f, 0f);
                return;
            }

            kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime / Mathf.Max(0.01f, kickDuration));

            // 暴走中の震え（激しさに合わせる）
            float level = Mathf.InverseLerp(intensityThreshold, 1f, machine.Intensity);

            // 左に振れていたら左手（low）、右に振れていたら右手（high）を強く
            float side = Mathf.Clamp(machine.currentYaw / 45f, -1f, 1f);   // -1 = 左 ～ +1 = 右
            float leftWeight = 1f + sideBias * Mathf.Max(0f, -side) - sideBias * Mathf.Max(0f, side);
            float rightWeight = 1f + sideBias * Mathf.Max(0f, side) - sideBias * Mathf.Max(0f, -side);

            float low = level * lowStrength * leftWeight + kick * kickStrength;
            float high = level * highStrength * rightWeight + kick * kickStrength * 0.6f;

            float strength = settings.vibrationStrength;
            pad.SetMotorSpeeds(Mathf.Clamp01(low * strength), Mathf.Clamp01(high * strength));
        }

        void Stop()
        {
            if (lastPad != null) lastPad.SetMotorSpeeds(0f, 0f);
            kick = 0f;
        }
    }
}
