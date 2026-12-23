using UnityEngine;

namespace TeamG.Gameplay
{
    public enum RaftDifficulty { Easy, Normal, Hard }

    /// <summary>相手（CPU）。よける・踏ん張る・溜めて投げる</summary>
    [RequireComponent(typeof(RaftFighter), typeof(RaftThrower))]
    public sealed class RaftEnemyAI : MonoBehaviour
    {
        [System.Serializable]
        public struct Skill
        {
            [Tooltip("ボールに気づくまでの秒数")] public float reaction;
            [Tooltip("よけようとする確率"), Range(0f, 1f)] public float dodgeChance;
            [Tooltip("狙いのずれ（m）")] public float aimError;
            [Tooltip("投げる間隔（秒）")] public float throwInterval;
            [Tooltip("荒波で踏ん張る上手さ"), Range(0f, 1f)] public float balance;
        }

        [SerializeField] RaftFighter target;
        [SerializeField] SeaState sea;
        [SerializeField] float wanderRadius = 2.2f;
        [SerializeField, Tooltip("上から：よわい、ふつう、つよい")] Skill[] skills =
        {
            new Skill { reaction = 0.45f, dodgeChance = 0.35f, aimError = 1.9f, throwInterval = 2.8f, balance = 0.6f },
            new Skill { reaction = 0.30f, dodgeChance = 0.60f, aimError = 1.2f, throwInterval = 2.0f, balance = 0.8f },
            new Skill { reaction = 0.18f, dodgeChance = 0.85f, aimError = 0.4f, throwInterval = 1.0f, balance = 1.0f },
        };

        RaftFighter fighter;
        Rigidbody body;
        RaftBall judgedBall;     // よけるかどうかを決め終わったボール
        bool dodgeThisBall;
        Vector3 wanderPoint;
        float wanderTimer;
        float throwTimer;
        float releaseAt;         // この溜め具合になったら投げる
        float lapseTimer;        // 気を抜いている残り時間
        float nextLapse;

        public RaftDifficulty Difficulty { get; set; } = RaftDifficulty.Normal;
        /// <summary>true の間だけ動く</summary>
        public bool Active { get; set; }

        Skill Current => skills[Mathf.Clamp((int)Difficulty, 0, skills.Length - 1)];

        void Awake()
        {
            fighter = GetComponent<RaftFighter>();
            body = GetComponent<Rigidbody>();
        }

        void OnEnable() => fighter.Move.UseAiInput = true;

        void OnDisable() => fighter.Move.UseAiInput = false;

        public void ResetForRound()
        {
            judgedBall = null;
            wanderTimer = 0f;
            lapseTimer = 0f;
            nextLapse = Random.Range(1f, 3f);
            throwTimer = Random.Range(0.6f, 1.4f);
        }

        void Update()
        {
            if (!Active || fighter.HasFallen)
            {
                fighter.Move.SetWorldInput(Vector3.zero);
                if (fighter.Thrower.IsCharging) fighter.Thrower.Cancel();
                return;
            }

            fighter.Move.SetWorldInput(sea.Roughness > 0.35f ? Balance() : Dodge());
            UpdateThrow();
        }

        /// <summary>荒波：傾きと逆へ踏ん張りながら、真ん中へ戻る。たまに気を抜く</summary>
        Vector3 Balance()
        {
            nextLapse -= Time.deltaTime;
            if (nextLapse <= 0f)
            {
                nextLapse = Random.Range(1.2f, 2.5f);
                if (Random.value > Current.balance) lapseTimer = Random.Range(0.4f, 0.9f);
            }

            lapseTimer -= Time.deltaTime;
            if (lapseTimer > 0f) return Vector3.zero;

            Vector3 toHome = Flat(fighter.Home - fighter.Position);
            return Vector3.ClampMagnitude(toHome * 0.6f - fighter.Move.SlideAcceleration * 0.25f, 1f);
        }

        /// <summary>穏やか：ボールが来たらよける。来ていなければ、うろうろする</summary>
        Vector3 Dodge()
        {
            Vector3 fromHome = Flat(fighter.Position - fighter.Home);
            if (fromHome.magnitude > 3f) return -fromHome.normalized;   // 端は危ない

            foreach (RaftBall ball in RaftBall.Flying)
            {
                if (ball.Owner == fighter || ball.Age < Current.reaction) continue;

                Vector3 flying = Flat(ball.Velocity);
                Vector3 toMe = Flat(fighter.Position - ball.transform.position);
                float time = Vector3.Dot(toMe, flying) / Mathf.Max(0.01f, flying.sqrMagnitude);
                if (time < 0f || time > 1.3f) continue;

                Vector3 side = toMe - flying * time;   // ボールの通り道から見た自分の位置
                if (side.magnitude > 1.4f) continue;

                if (judgedBall != ball)
                {
                    judgedBall = ball;
                    dodgeThisBall = Random.value < Current.dodgeChance;
                }
                if (!dodgeThisBall) continue;

                Vector3 way = side.magnitude > 0.05f ? side.normalized
                    : Vector3.Cross(Vector3.up, flying).normalized;
                // よけた先が端なら反対へ
                if ((fromHome + way * 1.5f).magnitude > 3.4f) way = -way;
                return way;
            }

            wanderTimer -= Time.deltaTime;
            if (wanderTimer <= 0f)
            {
                wanderTimer = Random.Range(0.8f, 2f);
                Vector2 random = Random.insideUnitCircle * wanderRadius;
                wanderPoint = fighter.Home + new Vector3(random.x, 0f, random.y);
            }
            Vector3 way2 = Flat(wanderPoint - fighter.Position);
            return way2.magnitude < 0.3f ? Vector3.zero : way2.normalized * 0.6f;
        }

        void UpdateThrow()
        {
            RaftThrower thrower = fighter.Thrower;

            if (!thrower.IsCharging)
            {
                throwTimer -= Time.deltaTime;
                if (throwTimer > 0f || fighter.Move.IsStunned) return;
                releaseAt = Random.Range(0.35f, 1f);
                throwTimer = Current.throwInterval * Random.Range(0.7f, 1.3f);
                thrower.BeginCharge();
                return;
            }

            if (thrower.Charge01 >= releaseAt) thrower.Release(Aim(thrower));
        }

        Vector3 Aim(RaftThrower thrower)
        {
            float speed = thrower.SpeedAt(thrower.Charge01);
            Vector3 from = thrower.HandPosition;
            float travel = Vector3.Distance(from, target.Position) / speed;

            // 少し先の位置を狙う。わざとずらして完璧にしない
            Vector2 error = Random.insideUnitCircle * Current.aimError;
            Vector3 aim = target.Position
                + Flat(target.Velocity) * (travel * Random.Range(0f, 0.9f))
                + new Vector3(error.x, 0f, error.y);
            return Ballistic(from, aim, speed, thrower.BallGravity);
        }

        /// <summary>その速さで目標に届く向き</summary>
        public static Vector3 Ballistic(Vector3 from, Vector3 to, float speed, float gravity)
        {
            Vector3 flat = Flat(to - from);
            float d = flat.magnitude;
            float h = to.y - from.y;
            float v2 = speed * speed;
            float root = v2 * v2 - gravity * (gravity * d * d + 2f * h * v2);
            if (d < 0.01f) return to - from;
            float tan = root > 0f ? (v2 - Mathf.Sqrt(root)) / (gravity * d) : 1f;   // 届かないなら45度
            return (flat / d + Vector3.up * tan).normalized;
        }

        // 相手の方を向く（Rigidbody の補間を壊さないように FixedUpdate で回す）
        void FixedUpdate()
        {
            if (fighter.HasFallen || target == null) return;
            Vector3 look = Flat(target.Position - fighter.Position);
            if (look.sqrMagnitude < 0.01f) return;
            body.rotation = Quaternion.LookRotation(look);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
