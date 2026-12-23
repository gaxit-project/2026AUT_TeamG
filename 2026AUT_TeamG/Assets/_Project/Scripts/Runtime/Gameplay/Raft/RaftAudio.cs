using TeamG.Core;
using UnityEngine;

namespace TeamG.Gameplay
{
    /// <summary>
    /// 波・しぶき・投げる・当たる・合図の音。音声ファイルを使わず、起動時に計算で作る。
    /// 後で本物の効果音に替えるときは、各 Play～ の中身だけ直せばよい。
    /// </summary>
    public sealed class RaftAudio : MonoBehaviour
    {
        const int Rate = 44100;

        [SerializeField] SeaState sea;
        [SerializeField, Range(0f, 1f)] float seaVolume = 0.35f;

        AudioSource ambience;
        AudioSource effects;
        AudioClip splash, throwing, hit, beep, go;

        public static RaftAudio Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            ambience = gameObject.AddComponent<AudioSource>();
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;

            splash = Noise("splash", 1.1f, 0.10f, 4f);
            throwing = Noise("throw", 0.22f, 0.25f, 12f);
            hit = Thump();
            beep = Tone("beep", 660f, 0.14f);
            go = Tone("go", 990f, 0.45f);

            ambience.clip = SeaLoop();
            ambience.loop = true;
            ambience.volume = 0f;
            ambience.Play();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            float rough = sea.Roughness;
            ambience.volume = seaVolume * Mathf.Lerp(0.35f, 1f, rough) * SettingsService.Current.seVolume;
            ambience.pitch = Mathf.Lerp(0.85f, 1.15f, rough);
        }

        public void PlaySplash() => Play(splash, 0.9f, 1f);
        public void PlayThrow(Vector3 at, float charge) => Play(throwing, 0.5f * Near(at), Mathf.Lerp(0.8f, 1.3f, charge));
        public void PlayHit(Vector3 at, float strength) => Play(hit, strength * Mathf.Lerp(0.6f, 1f, Near(at)), Random.Range(0.9f, 1.1f));
        public void PlayBeep() => Play(beep, 0.4f, 1f);
        public void PlayGo() => Play(go, 0.45f, 1f);

        void Play(AudioClip clip, float volume, float pitch)
        {
            effects.pitch = pitch;
            effects.PlayOneShot(clip, volume * SettingsService.Current.seVolume);
        }

        static float Near(Vector3 at)
        {
            Camera view = Camera.main;
            return view == null ? 1f : Mathf.Clamp(4f / Vector3.Distance(view.transform.position, at), 0.35f, 1f);
        }

        static AudioClip Make(string clipName, float[] data)
        {
            AudioClip clip = AudioClip.Create(clipName, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Noise(string clipName, float seconds, float smooth, float fade)
        {
            var random = new System.Random(clipName.Length);
            var data = new float[(int)(seconds * Rate)];
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                low += ((float)random.NextDouble() * 2f - 1f - low) * smooth;
                data[i] = Mathf.Clamp(low * 2.5f * Mathf.Min(1f, t * 60f) * Mathf.Exp(-fade * t), -1f, 1f);
            }
            return Make(clipName, data);
        }

        static AudioClip Thump()
        {
            var random = new System.Random(7);
            var data = new float[(int)(0.3f * Rate)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                phase += 2f * Mathf.PI * Mathf.Lerp(190f, 60f, t * 6f) / Rate;
                float click = ((float)random.NextDouble() * 2f - 1f) * Mathf.Exp(-60f * t) * 0.5f;
                data[i] = Mathf.Clamp(Mathf.Sin(phase) * Mathf.Exp(-13f * t) * 0.9f + click, -1f, 1f);
            }
            return Make("hit", data);
        }

        static AudioClip Tone(string clipName, float frequency, float seconds)
        {
            var data = new float[(int)(seconds * Rate)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Min(1f, t * 200f) * Mathf.Exp(-5f * t / seconds);
            }
            return Make(clipName, data);
        }

        /// <summary>波の音。終わりと始まりを重ねて、つなぎ目を消す</summary>
        static AudioClip SeaLoop()
        {
            const int length = Rate * 8;
            const int overlap = Rate;
            var random = new System.Random(3);
            var raw = new float[length + overlap];
            float low = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                low += ((float)random.NextDouble() * 2f - 1f - low) * 0.05f;
                float t = (float)i / length;
                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 2f * t);   // 8秒で2回うねる
                raw[i] = Mathf.Clamp(low * 4f * swell, -1f, 1f);
            }

            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                if (i >= overlap) { data[i] = raw[i]; continue; }
                float k = (float)i / overlap;
                data[i] = raw[i] * Mathf.Sqrt(k) + raw[length + i] * Mathf.Sqrt(1f - k);
            }
            return Make("sea", data);
        }
    }
}
