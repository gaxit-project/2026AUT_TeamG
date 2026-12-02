using System;
using UnityEngine;

namespace TeamG.Core
{
    /// <summary>
    /// 画面に出す文字の言語切り替え。Localization.Get("キー") で今の言語の文字が返る。
    /// 文字の中身は LocalizationTable に書く。言語は SettingsService の language に従う。
    /// </summary>
    public static class Localization
    {
        /// <summary>今の言語（"ja" / "en"）。設定の値をそのまま見る</summary>
        public static string Language => SettingsService.Current.language;

        /// <summary>言語が変わったとき。文字を表示している部品はこれを聞いて書き直す</summary>
        public static event Action LanguageChanged;

        static string lastLanguage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            lastLanguage = null;
            SettingsService.Changed -= OnSettingsChanged;
            SettingsService.Changed += OnSettingsChanged;
        }

        static void OnSettingsChanged(GameSettings s)
        {
            if (s.language == lastLanguage) return;
            lastLanguage = s.language;
            LanguageChanged?.Invoke();
        }

        /// <summary>今の言語の文字。見つからなければキーをそのまま返す（足し忘れに気づけるように）</summary>
        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            if (LocalizationTable.TryGet(key, Language, out string text)) return text;
            return key;
        }

        /// <summary>{0} などを埋め込む版。例：Get("round", 2) → "ROUND 2"</summary>
        public static string Get(string key, params object[] args)
        {
            return string.Format(Get(key), args);
        }
    }
}
