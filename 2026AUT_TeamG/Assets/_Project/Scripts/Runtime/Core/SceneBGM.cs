using UnityEngine;

namespace TeamG.Core
{
    /// <summary>シーンが始まったときに流す BGM。空なら BGM を止める。</summary>
    public sealed class SceneBGM : MonoBehaviour
    {
        [SerializeField, Tooltip("流す BGM の名前。空なら止める")] string bgmName;

        void Start()
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null) return;

            if (string.IsNullOrEmpty(bgmName))
            {
                audio.StopBGM();
                return;
            }

            if (audio.IsPlayingBGM(bgmName)) return;

            audio.PlayBGM(bgmName);
        }
    }
}
