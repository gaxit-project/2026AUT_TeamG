using System;
using UnityEngine;

namespace TeamG.Gameplay
{
    /// <summary>
    /// ロデオマシンの動き。ふだんは小さくゆっくり揺れ、ランダムなタイミングで
    /// 本物のロデオのように「いきなり」速く大きく暴れて、しばらくすると落ち着く。
    /// </summary>
    public class RodeoMachine : MonoBehaviour
    {
        [SerializeField] Rigidbody body;

        [Header("通常時（小さく・ゆっくり）")]
        [SerializeField] float calmYawRange = 25f;        // 左右の角度
        [SerializeField] float calmYawFrequency = 0.25f;  // 左右の速さ（1秒に何往復）
        [SerializeField] float calmPitchAngle = 8f;       // 前後の角度
        [SerializeField] float calmPitchFrequency = 0.3f; // 前後の速さ

        [Header("暴走時（大きく・速く）")]
        [SerializeField] float burstYawRange = 60f;
        [SerializeField] float burstYawFrequency = 1.1f;
        [SerializeField] float burstPitchAngle = 15f;
        [SerializeField] float burstPitchFrequency = 0.9f;

        [Header("タイミング（秒・ランダム）")]
        [SerializeField] Vector2 calmDurationRange = new Vector2(3f, 7f);    // 通常が続く時間
        [SerializeField] Vector2 burstDurationRange = new Vector2(1.5f, 3f); // 暴走が続く時間

        [Header("切り替わりの速さ（大きいほど一瞬で変わる）")]
        [SerializeField] float burstAttack = 12f;  // 暴走に入るとき（いきなり）
        [SerializeField] float burstRelease = 2f;  // 通常に戻るとき（ゆっくり）

        [Header("止まる・動き出すまでの速さ")]
        [SerializeField] float powerResponse = 3f;

        Vector3 restLocalPosition;
        Quaternion restLocalRotation;

        float power = 1f;      // 揺れの強さ。1 = 全開、0 = 停止
        float intensity;       // 激しさ。0 = 通常 ～ 1 = 暴走
        float yawPhase;
        float pitchPhase;
        float modeTimer;
        bool isBursting;
        bool running = true;

        float yaw;
        public float currentYaw => yaw;                   // 今の左右の角度
        public float currentPitch { get; private set; }   // 今の前後の角度

        public bool Running => running;
        public void SetRunning(bool value) => running = value;

        /// <summary>暴走しているか</summary>
        public bool IsBursting => isBursting;
        /// <summary>今の激しさ（0 = 通常 ～ 1 = 暴走）。演出の強さを合わせたいとき用</summary>
        public float Intensity => intensity;
        /// <summary>暴走が始まった瞬間（振動・効果音・演出に使える）</summary>
        public event Action BurstStarted;

        void Awake()
        {
            restLocalPosition = transform.InverseTransformPoint(body.position);
            restLocalRotation = Quaternion.Inverse(transform.rotation) * body.rotation;
            modeTimer = RandomIn(calmDurationRange);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            // 止まる・動く
            float targetPower = running ? 1f : 0f;
            power = Mathf.Lerp(power, targetPower, 1f - Mathf.Exp(-powerResponse * dt));

            // 通常 ⇔ 暴走（入るときは一気に、戻るときはゆっくり）
            UpdateMode(dt);
            float targetIntensity = isBursting ? 1f : 0f;
            float response = isBursting ? burstAttack : burstRelease;
            intensity = Mathf.Lerp(intensity, targetIntensity, 1f - Mathf.Exp(-response * dt));

            // 激しさに合わせて、角度と速さを決める
            float yawRange = Mathf.Lerp(calmYawRange, burstYawRange, intensity);
            float yawFrequency = Mathf.Lerp(calmYawFrequency, burstYawFrequency, intensity);
            float pitchAngle = Mathf.Lerp(calmPitchAngle, burstPitchAngle, intensity);
            float pitchFrequency = Mathf.Lerp(calmPitchFrequency, burstPitchFrequency, intensity);

            // 「進み具合」を足していくので、速さが急に変わっても瞬間移動しない
            yawPhase += yawFrequency * 2f * Mathf.PI * dt;
            pitchPhase += pitchFrequency * 2f * Mathf.PI * dt;

            yaw = yawRange * power * Mathf.Sin(yawPhase);
            float pitch = pitchAngle * power * Mathf.Sin(pitchPhase);
            currentPitch = pitch;

            Quaternion rot = Quaternion.AngleAxis(yaw, Vector3.up) * Quaternion.Euler(pitch, 0f, 0f) * restLocalRotation;
            body.MovePosition(transform.TransformPoint(restLocalPosition));
            body.MoveRotation(transform.rotation * rot);
        }

        void UpdateMode(float dt)
        {
            // 止まっている間（カウントダウン中など）は暴走しない
            if (!running)
            {
                isBursting = false;
                modeTimer = RandomIn(calmDurationRange);
                return;
            }

            modeTimer -= dt;
            if (modeTimer > 0f) return;

            isBursting = !isBursting;
            modeTimer = isBursting ? RandomIn(burstDurationRange) : RandomIn(calmDurationRange);
            if (isBursting) BurstStarted?.Invoke();
        }

        static float RandomIn(Vector2 range) => UnityEngine.Random.Range(range.x, range.y);
    }
}
