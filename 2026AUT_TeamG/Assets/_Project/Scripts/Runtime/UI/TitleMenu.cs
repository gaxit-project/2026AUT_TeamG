using TeamG.Core;
using TeamG.Gameplay;
using UnityEngine;

namespace TeamG.UI
{
    /// <summary>タイトル画面のボタン</summary>
    public sealed class TitleMenu : MonoBehaviour
    {
        bool isLoading;   // 2回押されても、1回しか移らないように

        void Start()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBGM("bgm_title");
            }
        }

        public void OnStart()
        {
            StartMatch(MatchMode.VsTarget);
        }

        // 後でボタンを足すときの例：
        // public void OnLocalVersus() => StartMatch(MatchMode.LocalVersus);
        // public void OnOnline()      => StartMatch(MatchMode.Online);

        void StartMatch(MatchMode mode)
        {
            if (isLoading) return;
            isLoading = true;

            AudioManager.Instance?.PlaySE("se_decide");
            if (AudioManager.Instance != null) AudioManager.Instance.StopBGM();
            MatchSession.Begin(mode);
            SceneLoader.Load(SceneNames.Main);
        }

        public void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
