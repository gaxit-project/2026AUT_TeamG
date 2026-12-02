using TMPro;
using UnityEngine;

namespace TeamG.UI
{
    /// <summary>
    /// TextMeshPro の標準フォント（英語のみ）に、日本語フォントを「代わりに使うフォント」として足す。
    /// PC に入っている日本語フォント（Windows の游ゴシック / メイリオ）をその場で使うので、
    /// フォントファイルをプロジェクトに入れなくても日本語が表示できる。
    /// ※ 配布するゲームで見た目をそろえたくなったら、Noto Sans JP などの無料フォントで
    ///    フォントアセットを作り、TMP Settings の Fallback に入れる形に変える。
    /// </summary>
    public static class JapaneseFontFallback
    {
        static readonly (string family, string style)[] candidates =
        {
            ("Yu Gothic UI", "Regular"),
            ("Yu Gothic", "Regular"),
            ("Meiryo UI", "Regular"),
            ("Meiryo", "Regular"),
            ("MS Gothic", "Regular"),
        };

        static TMP_FontAsset created;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            if (created != null) return;

            foreach (var (family, style) in candidates)
            {
                try
                {
                    created = TMP_FontAsset.CreateFontAsset(family, style);
                }
                catch
                {
                    created = null;
                }
                if (created != null) break;
            }

            if (created == null)
            {
                Debug.LogWarning("日本語フォントが見つかりませんでした。日本語が □ で表示されます。");
                return;
            }

            created.name = "JapaneseFallback (OS)";
            if (!TMP_Settings.fallbackFontAssets.Contains(created))
            {
                TMP_Settings.fallbackFontAssets.Add(created);
            }

            // 終了するときに外す（エディターで TMP Settings に「消えたフォント」が残らないように）
            Application.quitting -= Remove;
            Application.quitting += Remove;
        }

        static void Remove()
        {
            if (created != null) TMP_Settings.fallbackFontAssets.Remove(created);
            created = null;
        }
    }
}
