using UnityEngine;

namespace TeamG.Gameplay
{
    /// <summary>波と、乗っている人の位置で傾くいかだ</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class RaftMotion : MonoBehaviour
    {
        [SerializeField] SeaState sea;

        [Header("見えている海に浮かべる（空なら、下の「波」の設定で揺れる）")]
        [SerializeField] SeaSurface surface;
        [SerializeField] float floatHeight = 0.35f;     // 海面からの高さ
        [SerializeField] float sampleDistance = 3f;     // 中心から何m先の波で傾くか

        [Header("波（X = 穏やか、Y = 荒波）")]
        [SerializeField] Vector2 waveAngle = new Vector2(2f, 12f);
        [SerializeField] Vector2 waveFrequency = new Vector2(0.15f, 0.35f);
        [SerializeField] Vector2 bobHeight = new Vector2(0.1f, 0.3f);

        [Header("体重")]
        [SerializeField] Transform[] riders;
        [SerializeField] float anglePerMeter = 1f;
        [SerializeField] float maxWeightAngle = 6f;
        [SerializeField] float response = 2f;

        Rigidbody body;
        Vector3 startPosition;
        Quaternion startRotation;
        Vector2 weightTilt;
        float phase;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            startPosition = body.position;
            startRotation = body.rotation;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;

            // 体重：重い側へ傾ける
            Vector2 load = Vector2.zero;
            foreach (Transform rider in riders)
            {
                if (rider == null) continue;
                Vector3 local = Quaternion.Inverse(startRotation) * (rider.position - startPosition);
                if (local.y < 0f) continue;   // 落ちた人は数えない
                load += new Vector2(local.x, local.z);
            }
            Vector2 target = Vector2.ClampMagnitude(load * anglePerMeter, maxWeightAngle);
            weightTilt = Vector2.Lerp(weightTilt, target, 1f - Mathf.Exp(-response * dt));

            if (surface != null) FloatOnSurface();
            else SwayByTimer(dt);
        }

        /// <summary>前後左右4か所の海面の高さから、いかだの高さと傾きを決める</summary>
        void FloatOnSurface()
        {
            Vector3 right = startRotation * Vector3.right * sampleDistance;
            Vector3 forward = startRotation * Vector3.forward * sampleDistance;
            float t = Time.fixedTime;

            float r = surface.GetHeight(startPosition + right, t);
            float l = surface.GetHeight(startPosition - right, t);
            float f = surface.GetHeight(startPosition + forward, t);
            float b = surface.GetHeight(startPosition - forward, t);

            float pitch = weightTilt.y - Mathf.Atan2(f - b, sampleDistance * 2f) * Mathf.Rad2Deg;
            float roll = -weightTilt.x + Mathf.Atan2(r - l, sampleDistance * 2f) * Mathf.Rad2Deg;
            float height = (r + l + f + b) * 0.25f + floatHeight;

            body.MovePosition(startPosition + Vector3.up * height);
            body.MoveRotation(startRotation * Quaternion.Euler(pitch, 0f, roll));
        }

        void SwayByTimer(float dt)
        {
            float rough = sea.Roughness;

            // 波：進み具合を足していくので、速さが変わっても飛ばない
            phase += Mathf.Lerp(waveFrequency.x, waveFrequency.y, rough) * 2f * Mathf.PI * dt;
            float angle = Mathf.Lerp(waveAngle.x, waveAngle.y, rough);
            float bob = Mathf.Lerp(bobHeight.x, bobHeight.y, rough);

            float pitch = weightTilt.y + angle * Mathf.Sin(phase);
            float roll = -weightTilt.x + angle * Mathf.Sin(phase * 0.7f + 1f);

            body.MovePosition(startPosition + Vector3.up * (bob * Mathf.Sin(phase * 1.3f)));
            body.MoveRotation(startRotation * Quaternion.Euler(pitch, 0f, roll));
        }
    }
}
