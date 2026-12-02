using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace TeamG.Core
{
    // シングルトンで管理されるオーディオマネージャー
    // BGMとSEの再生、音量調整、保存を行う
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Audio Mixer")]
        [SerializeField] private AudioMixer audioMixer;

        [Header("音量上限設定 (dB)")]
        [Tooltip("スライダーが最大(1.0)のときのdB。画像の例なら -20 を設定")]
        [SerializeField] private float maxBgmDb = -20f;
        [SerializeField] private float maxSeDb = 0f;

        [Header("Audio Clips")]
        [SerializeField] private List<AudioClip> bgmClips;
        [SerializeField] private List<AudioClip> seClips;

        private AudioSource bgmSource;
        private AudioSource seSource;

        private Dictionary<string, AudioClip> bgmDictionary = new Dictionary<string, AudioClip>();
        private Dictionary<string, AudioClip> seDictionary = new Dictionary<string, AudioClip>();

        [System.Serializable]
        public class BgmLoopPoint
        {
            public AudioClip clip;
            [Tooltip("ループで戻る位置（秒）")] public float loopStart;
            [Tooltip("ループの終わり（秒）")] public float loopEnd;
        }

        [Header("イントロ付きループ（ループ位置を決めたい曲だけ）")]
        [SerializeField] private List<BgmLoopPoint> bgmLoopPoints = new List<BgmLoopPoint>();

        private AudioSource bgmSourceB;        // ループをつなぐための2つ目
        private BgmLoopPoint currentLoop;      // 今ループしている曲（なければ null）
        private double lastScheduledDsp;       // 最後に予約した「鳴り始める時刻」
        private double nextStartDsp;           // 次に予約する「鳴り始める時刻」
        private bool useB;                     // 次に予約するのは B か

        private void OnEnable()
        {
            SettingsService.Changed += ApplyVolumes;
        }

        private void OnDisable()
        {
            SettingsService.Changed -= ApplyVolumes;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitAudioSources();
                // Awake時点でのLoadVolumeSettings呼び出しを削除
            }
            else
            {
                Destroy(gameObject);
            }
        }

        // ★ Startで呼ぶことで、AudioMixerの準備が完了した状態から音量を反映できます
        private void Start()
        {
            if (Instance == this) ApplyVolumes(SettingsService.Current);
        }

        private void InitAudioSources()
        {
            foreach (var clip in bgmClips)
                if (clip != null) bgmDictionary[clip.name] = clip;

            foreach (var clip in seClips)
                if (clip != null) seDictionary[clip.name] = clip;

            AudioMixerGroup[] bgmGroups = audioMixer.FindMatchingGroups("BGM");
            AudioMixerGroup[] seGroups = audioMixer.FindMatchingGroups("SE");

            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSourceB = gameObject.AddComponent<AudioSource>();
            bgmSourceB.playOnAwake = false;
            if (bgmGroups.Length > 0) bgmSourceB.outputAudioMixerGroup = bgmGroups[0];
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;

            if (bgmGroups.Length > 0)
                bgmSource.outputAudioMixerGroup = bgmGroups[0];

            seSource = gameObject.AddComponent<AudioSource>();
            seSource.playOnAwake = false;

            if (seGroups.Length > 0)
                seSource.outputAudioMixerGroup = seGroups[0];
        }

        // 音量は SettingsService（settings.json）がまとめて持つ。ここではミキサーに反映するだけ。
        private void ApplyVolumes(GameSettings s)
        {
            if (Instance != this) return;
            AudioListener.volume = s.masterVolume;   // 全体の音量
            audioMixer.SetFloat("BGMVol", ToDb(s.bgmVolume, maxBgmDb));
            audioMixer.SetFloat("SEVol", ToDb(s.seVolume, maxSeDb));
        }

        private static float ToDb(float volume, float maxDb)
        {
            return volume <= 0.0001f ? -80f : (Mathf.Log10(volume) * 20f) + maxDb;
        }

        public void SetBGMVolume(float volume)
        {
            SettingsService.Current.bgmVolume = volume;
            SettingsService.Apply();
            SettingsService.Save();
        }

        public void SetSEVolume(float volume)
        {
            SettingsService.Current.seVolume = volume;
            SettingsService.Apply();
            SettingsService.Save();
        }

        public float GetSavedBGMVolume() => SettingsService.Current.bgmVolume;
        public float GetSavedSEVolume() => SettingsService.Current.seVolume;

        /// <summary>その名前の SE が登録されているか</summary>
        public bool HasSE(string clipName) => seDictionary.ContainsKey(clipName);

        public void PlayBGM(string clipName)
        {
            if (!bgmDictionary.TryGetValue(clipName, out AudioClip clip))
            {
                Debug.LogWarning($"BGMが見つかりません: {clipName}");
                return;
            }

            BgmLoopPoint loopPoint = bgmLoopPoints.Find(p => p.clip == clip);
            if (loopPoint != null)
            {
                PlayIntroLoop(loopPoint);
                return;
            }

            currentLoop = null;
            bgmSourceB.Stop();
            bgmSource.loop = true;
            if (bgmSource.clip == clip)
            {
                bgmSource.Stop();
                bgmSource.time = 0f;
                bgmSource.Play();
                return;
            }
            bgmSource.clip = clip;
            bgmSource.Play();
        }

        public void PlaySE(string clipName)
        {
            if (seDictionary.TryGetValue(clipName, out AudioClip clip))
            {
                seSource.PlayOneShot(clip);
            }
            else
            {
                Debug.LogWarning($"SEが見つかりません: {clipName}");
            }
        }

        public void PlaySE(int seNumber)
        {
            if (seNumber <= 0)
                return;

            int index = seNumber - 1;

            if (index < 0 || index >= seClips.Count || seClips[index] == null)
            {
                Debug.LogWarning(
                    $"SE番号 {seNumber} が見つかりません。AudioManagerのSE Clipsの登録順を確認してください。"
                );
                return;
            }

            seSource.PlayOneShot(seClips[index]);
        }

        private void PlayIntroLoop(BgmLoopPoint point)
        {
            bgmSource.Stop();
            bgmSourceB.Stop();
            currentLoop = point;

            double start = AudioSettings.dspTime + 0.1;

            bgmSource.loop = false;
            bgmSource.clip = point.clip;
            bgmSource.timeSamples = 0;
            bgmSource.PlayScheduled(start);

            nextStartDsp = start + point.loopEnd;
            bgmSource.SetScheduledEndTime(nextStartDsp);

            useB = true;
            ScheduleNextLoop();
        }

        /// <summary>空いている方の AudioSource に、次の1周を予約する</summary>
        private void ScheduleNextLoop()
        {
            AudioSource source = useB ? bgmSourceB : bgmSource;
            double length = currentLoop.loopEnd - currentLoop.loopStart;

            source.loop = false;
            source.clip = currentLoop.clip;
            source.timeSamples = Mathf.RoundToInt(currentLoop.loopStart * currentLoop.clip.frequency);
            source.PlayScheduled(nextStartDsp);
            source.SetScheduledEndTime(nextStartDsp + length);

            lastScheduledDsp = nextStartDsp;
            nextStartDsp += length;
            useB = !useB;
        }

        private void Update()
        {
            if (currentLoop != null && AudioSettings.dspTime > lastScheduledDsp)
            {
                ScheduleNextLoop();
            }
        }

        public bool IsPlayingBGM(string clipName)
        {
            if (currentLoop != null)
            {
                return currentLoop.clip.name == clipName;
            }

            return bgmSource.isPlaying && bgmSource.clip != null && bgmSource.clip.name == clipName;
        }

        public void StopBGM()
        {
            currentLoop = null;
            bgmSource.Stop();
            bgmSourceB.Stop();
        }

        public void StopSE() => seSource.Stop();
    }
}
