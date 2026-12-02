using System.Collections.Generic;
using UnityEngine;

namespace TeamG.Core
{
    /// <summary>画面の設定（画面モード・解像度・画質・垂直同期・フレームレート）を反映する。</summary>
    public static class DisplaySettingsApplier
    {
        /// <summary>設定画面で選べる画面モード</summary>
        public static readonly FullScreenMode[] ScreenModes =
        {
            FullScreenMode.FullScreenWindow,     // ボーダーレス
            FullScreenMode.Windowed,             // ウィンドウ
            FullScreenMode.ExclusiveFullScreen,  // フルスクリーン（排他）
        };

        /// <summary>設定画面で選べるフレームレートの上限（0 = 上限なし）</summary>
        public static readonly int[] FrameRates = { 30, 60, 120, 144, 0 };

        static List<Vector2Int> resolutions;

        /// <summary>選べる解像度（大きい順、同じ大きさは1つにまとめる）</summary>
        public static IReadOnlyList<Vector2Int> Resolutions
        {
            get
            {
                if (resolutions == null)
                {
                    resolutions = new List<Vector2Int>();
                    foreach (Resolution r in Screen.resolutions)
                    {
                        var size = new Vector2Int(r.width, r.height);
                        if (!resolutions.Contains(size)) resolutions.Add(size);
                    }
                    resolutions.Sort((a, b) => (b.x * b.y).CompareTo(a.x * a.y));
                }
                return resolutions;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            resolutions = null;
            SettingsService.Changed -= Apply;
            SettingsService.Changed += Apply;
            Apply(SettingsService.Current);
        }

        static void Apply(GameSettings s)
        {
            // 画質
            if (s.qualityLevel >= 0 && s.qualityLevel < QualitySettings.names.Length
                && QualitySettings.GetQualityLevel() != s.qualityLevel)
            {
                QualitySettings.SetQualityLevel(s.qualityLevel, true);
            }

            // 垂直同期とフレームレート
            QualitySettings.vSyncCount = s.vSync ? 1 : 0;
            Application.targetFrameRate = s.frameRateLimit > 0 ? s.frameRateLimit : -1;

#if !UNITY_EDITOR
            // 画面モードと解像度（エディターの Game ビューでは効かないので、ビルドしたときだけ）
            Vector2Int size = new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
            if (s.resolutionIndex >= 0 && s.resolutionIndex < Resolutions.Count)
            {
                size = Resolutions[s.resolutionIndex];
            }
            if (Screen.width != size.x || Screen.height != size.y || Screen.fullScreenMode != s.screenMode)
            {
                Screen.SetResolution(size.x, size.y, s.screenMode);
            }
#endif
        }
    }
}
