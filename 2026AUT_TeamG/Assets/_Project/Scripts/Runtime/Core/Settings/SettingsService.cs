using System;
using System.IO;
using UnityEngine;

namespace TeamG.Core
{
    /// <summary>設定の窓口。読み込み・保存・変更の通知をする。中身の反映は各 Applier の担当。</summary>
    public static class SettingsService
    {
        const string FileName = "settings.json";

        public static GameSettings Current { get; private set; } = new GameSettings();

        /// <summary>設定が変わったとき。反映する部品はこれを聞く</summary>
        public static event Action<GameSettings> Changed;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        // 最初のシーンを読む前に、自動で読み込む（どの Awake よりも先）
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            Load();
        }

        public static void Load()
        {
            GameSettings loaded = null;
            try
            {
                if (File.Exists(FilePath))
                {
                    loaded = JsonUtility.FromJson<GameSettings>(File.ReadAllText(FilePath));
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"設定の読み込みに失敗したので、初期値を使います: {e.Message}");
            }

            Current = loaded ?? new GameSettings();
            Current.Clamp();
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(Current, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"設定の保存に失敗しました: {e.Message}");
            }
        }

        /// <summary>今の設定をゲームに反映する（保存はしない）</summary>
        public static void Apply()
        {
            Current.Clamp();
            Changed?.Invoke(Current);
        }

        /// <summary>設定をまるごと差し替えて反映する（キャンセルで元に戻すときなど）</summary>
        public static void Replace(GameSettings settings)
        {
            Current = settings ?? new GameSettings();
            Apply();
        }

        /// <summary>すべて初期値に戻す（言語だけは今のまま）</summary>
        public static void ResetToDefault()
        {
            var defaults = new GameSettings { language = Current.language };
            Replace(defaults);
        }
    }
}
