using UnityEngine;

namespace TeamG.UI
{
    /// <summary>照準の色の候補。設定画面と照準の表示で同じものを使う。</summary>
    public static class ReticlePalette
    {
        public static readonly Color[] Colors =
        {
            new Color(1f, 0.25f, 0.25f),   // 赤（今までの色に近い）
            Color.white,
            new Color(1f, 0.92f, 0.2f),    // 黄
            new Color(0.3f, 0.9f, 1f),     // 水色
            new Color(0.35f, 1f, 0.45f),   // 緑
            new Color(1f, 0.4f, 0.85f),    // ピンク
        };

        /// <summary>設定画面に出す色の名前のキー（Colors と同じ順番）</summary>
        public static readonly string[] NameKeys =
        {
            "color.red", "color.white", "color.yellow", "color.cyan", "color.green", "color.magenta",
        };

        public static Color Get(int index)
        {
            return Colors[Mathf.Clamp(index, 0, Colors.Length - 1)];
        }
    }
}
