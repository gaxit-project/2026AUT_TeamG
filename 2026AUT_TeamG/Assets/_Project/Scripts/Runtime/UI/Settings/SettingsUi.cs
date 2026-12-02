using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TeamG.UI
{
    /// <summary>設定画面の色。ここを変えると画面全体の雰囲気が変わる。</summary>
    public static class SettingsTheme
    {
        public static readonly Color Dim = new Color(0f, 0f, 0f, 0.65f);
        public static readonly Color Window = new Color(0.09f, 0.085f, 0.11f, 0.97f);
        public static readonly Color Line = new Color(1f, 1f, 1f, 0.08f);
        public static readonly Color Accent = new Color(1f, 0.62f, 0.11f);          // 琥珀色（ロデオ・西部の雰囲気）
        public static readonly Color RowSelected = new Color(1f, 0.62f, 0.11f, 0.16f);
        public static readonly Color RowIdle = new Color(1f, 1f, 1f, 0f);
        public static readonly Color TextBright = new Color(0.98f, 0.97f, 0.95f);
        public static readonly Color TextDim = new Color(0.66f, 0.68f, 0.74f);
        public static readonly Color Track = new Color(1f, 1f, 1f, 0.14f);

        public static string AccentHex => ColorUtility.ToHtmlStringRGB(Accent);
    }

    /// <summary>Unity 標準の UI 部品（Slider など）を作るときの絵。エディターのメニューが用意して渡す</summary>
    public struct UiSprites
    {
        public Sprite standard;
        public Sprite background;
        public Sprite inputField;
        public Sprite knob;
        public Sprite checkmark;
        public Sprite dropdown;
        public Sprite mask;

        public DefaultControls.Resources ToUgui() => new DefaultControls.Resources
        {
            standard = standard, background = background, inputField = inputField,
            knob = knob, checkmark = checkmark, dropdown = dropdown, mask = mask,
        };

        public TMPro.TMP_DefaultControls.Resources ToTmp() => new TMPro.TMP_DefaultControls.Resources
        {
            standard = standard, background = background, inputField = inputField,
            knob = knob, checkmark = checkmark, dropdown = dropdown, mask = mask,
        };
    }

    /// <summary>設定画面の部品をコードで作るための道具。</summary>
    public static class SettingsUi
    {
        /// <summary>子を名前で探して、その部品を返す（"Fill Area/Fill" のように書ける）</summary>
        public static T Find<T>(Transform root, string path) where T : Component
        {
            Transform t = root.Find(path);
            return t != null ? t.GetComponent<T>() : null;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image Image(string name, Transform parent, Color color, bool raycast = false)
        {
            RectTransform rt = Rect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, float size, Color color,
            TextAlignmentOptions align, FontStyles style = FontStyles.Normal)
        {
            RectTransform rt = Rect(name, parent);
            var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.fontStyle = style;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        /// <summary>親いっぱいに広げる（上下左右の余白つき）</summary>
        public static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>親の上側に、横いっぱいの帯を置く</summary>
        public static void TopBand(RectTransform rt, float top, float height, float left = 0, float right = 0)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(left, -top - height);
            rt.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>親の下側に、横いっぱいの帯を置く</summary>
        public static void BottomBand(RectTransform rt, float bottom, float height, float left = 0, float right = 0)
        {
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, bottom + height);
        }

        /// <summary>親の右端から、決まった幅の縦いっぱいの領域を取る</summary>
        public static void RightColumn(RectTransform rt, float width, float rightMargin = 0)
        {
            rt.anchorMin = new Vector2(1, 0);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 0.5f);
            rt.offsetMin = new Vector2(-rightMargin - width, 0);
            rt.offsetMax = new Vector2(-rightMargin, 0);
        }
    }
}
