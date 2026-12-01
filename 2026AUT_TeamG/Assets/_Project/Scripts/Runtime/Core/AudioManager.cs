using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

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

    private const string BGM_VOL_KEY = "BGMVolumeSave";
    private const string SE_VOL_KEY = "SEVolumeSave";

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
        LoadVolumeSettings();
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
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;

        if (bgmGroups.Length > 0)
            bgmSource.outputAudioMixerGroup = bgmGroups[0];

        seSource = gameObject.AddComponent<AudioSource>();
        seSource.playOnAwake = false;

        if (seGroups.Length > 0)
            seSource.outputAudioMixerGroup = seGroups[0];
    }

    private void LoadVolumeSettings()
    {
        SetBGMVolume(GetSavedBGMVolume());
        SetSEVolume(GetSavedSEVolume());
    }

    public void SetBGMVolume(float volume)
    {
        float db = volume <= 0.0001f ? -80f : (Mathf.Log10(volume) * 20f) + maxBgmDb;
        audioMixer.SetFloat("BGMVol", db);
        PlayerPrefs.SetFloat(BGM_VOL_KEY, volume);
        PlayerPrefs.Save();
    }

    public void SetSEVolume(float volume)
    {
        float db = volume <= 0.0001f ? -80f : (Mathf.Log10(volume) * 20f) + maxSeDb;
        audioMixer.SetFloat("SEVol", db);
        PlayerPrefs.SetFloat(SE_VOL_KEY, volume);
        PlayerPrefs.Save();
    }

    public float GetSavedBGMVolume() => PlayerPrefs.GetFloat(BGM_VOL_KEY, 1.0f);
    public float GetSavedSEVolume() => PlayerPrefs.GetFloat(SE_VOL_KEY, 1.0f);

    public void PlayBGM(string clipName)
    {
        if (bgmDictionary.TryGetValue(clipName, out AudioClip clip))
        {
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
        else
        {
            Debug.LogWarning($"BGMが見つかりません: {clipName}");
        }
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

    public void StopBGM() => bgmSource.Stop();
    public void StopSE() => seSource.Stop();
}