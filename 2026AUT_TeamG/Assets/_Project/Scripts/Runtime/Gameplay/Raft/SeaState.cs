using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TeamG.Gameplay
{
    public enum SeaPhase { Calm, Warning, Rough }

    /// <summary>海の状態。穏やか → 予兆 → 荒波 を繰り返す</summary>
    public sealed class SeaState : MonoBehaviour
    {
        [SerializeField] Vector2 calmSeconds = new Vector2(10f, 15f);
        [SerializeField] float warningSeconds = 2f;
        [SerializeField] Vector2 roughSeconds = new Vector2(5f, 8f);
        [SerializeField, Range(0f, 1f)] float warningRoughness = 0.3f;
        [SerializeField] float changeSpeed = 0.6f;   // 荒さが1秒に変わる量

        float timer;
        bool cycling = true;

        public SeaPhase Phase { get; private set; }
        /// <summary>0 = 穏やか ～ 1 = 荒波</summary>
        public float Roughness { get; private set; }
        /// <summary>海の状態が変わった瞬間（音や表示に使う）</summary>
        public event Action<SeaPhase> PhaseChanged;

        void Awake() => Enter(SeaPhase.Calm);

        /// <summary>true = 荒波がやってくる、false = ずっと穏やか（タイトルやカウントダウン用）</summary>
        public void SetCycling(bool value)
        {
            cycling = value;
            Enter(SeaPhase.Calm);
        }

        void FixedUpdate()
        {
            if (cycling) timer -= Time.fixedDeltaTime;
            if (timer <= 0f)
            {
                Enter(Phase == SeaPhase.Rough ? SeaPhase.Calm : Phase + 1);
            }

            float target = Phase == SeaPhase.Rough ? 1f
                : Phase == SeaPhase.Warning ? warningRoughness : 0f;
            Roughness = Mathf.MoveTowards(Roughness, target, changeSpeed * Time.fixedDeltaTime);
        }

        void Enter(SeaPhase next)
        {
            bool changed = Phase != next;
            Phase = next;
            timer = next == SeaPhase.Calm ? Random.Range(calmSeconds.x, calmSeconds.y)
                : next == SeaPhase.Warning ? warningSeconds
                : Random.Range(roughSeconds.x, roughSeconds.y);
            if (changed) PhaseChanged?.Invoke(next);
        }
    }
}
