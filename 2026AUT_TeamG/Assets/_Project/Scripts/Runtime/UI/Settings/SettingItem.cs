using System;
using System.Collections.Generic;
using TeamG.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TeamG.UI
{
    /// <summary>
    /// 設定画面の1行。左に項目名、右に Unity 標準の Slider / Toggle / Dropdown のどれか1つ。
    /// Key（LocalizationTable のキー）で、どの設定とつなぐかが決まる（SettingsBindings）。
    /// 行を足すときは、似た行を複製して Key を書き換えるだけ。
    /// </summary>
    public sealed class SettingItem : MonoBehaviour
    {
        public enum ValueFormat { Percent, Multiplier }

        [Header("項目")]
        [SerializeField, Tooltip("LocalizationTable のキー（例：sound.bgm）。説明文は「キー.desc」")]
        string key;
        [SerializeField] TextMeshProUGUI label;
        [SerializeField, Tooltip("選ばれたときに色が変わる背景")] Image background;

        [Header("操作する部品（どれか1つ）")]
        [SerializeField] Slider slider;
        [SerializeField] Toggle toggle;
        [SerializeField] TMP_Dropdown dropdown;

        [Header("スライダー用")]
        [SerializeField, Tooltip("値の刻み（0 なら刻まない）")] float step = 0.05f;
        [SerializeField] ValueFormat format = ValueFormat.Percent;
        [SerializeField, Tooltip("80% などの数字を出す文字")] TextMeshProUGUI valueText;

        [Header("トグル用")]
        [SerializeField, Tooltip("オン / オフ を出す文字")] TextMeshProUGUI toggleText;

        /// <summary>この行の値が変わったとき</summary>
        public event Action<SettingItem> ValueChanged;

        public string Key => key;
        public string DescriptionKey => key + ".desc";
        public TextMeshProUGUI Label => label;
        public Image Background => background;

        /// <summary>この行で操作する部品（パッドで選ぶ対象）</summary>
        public Selectable Control =>
            slider != null ? slider : toggle != null ? (Selectable)toggle : dropdown;

        public TMP_Dropdown Dropdown => dropdown;

        public bool IsBound => getFloat != null || getBool != null || getIndex != null;

        Func<float> getFloat;
        Action<float> setFloat;
        Func<bool> getBool;
        Action<bool> setBool;
        Func<int> count;
        Func<int, string> optionText;
        Func<int> getIndex;
        Action<int> setIndex;
        readonly List<string> options = new List<string>();

        /// <summary>組み立てるとき（エディターのメニュー）に部品を設定する</summary>
        public void Setup(string key, TextMeshProUGUI label, Image background,
            Slider slider, Toggle toggle, TMP_Dropdown dropdown,
            float step, ValueFormat format, TextMeshProUGUI valueText, TextMeshProUGUI toggleText)
        {
            this.key = key;
            this.label = label;
            this.background = background;
            this.slider = slider;
            this.toggle = toggle;
            this.dropdown = dropdown;
            this.step = step;
            this.format = format;
            this.valueText = valueText;
            this.toggleText = toggleText;
        }

        // ────────────────────────── つなぐ（SettingsBindings が呼ぶ） ──────────────────────────

        public bool BindSlider(Func<float> get, Action<float> set)
        {
            if (slider == null) return false;
            getFloat = get;
            setFloat = set;
            slider.onValueChanged.AddListener(OnSliderChanged);
            return true;
        }

        public bool BindToggle(Func<bool> get, Action<bool> set)
        {
            if (toggle == null) return false;
            getBool = get;
            setBool = set;
            toggle.onValueChanged.AddListener(OnToggleChanged);
            return true;
        }

        public bool BindChoice(Func<int> count, Func<int, string> optionText, Func<int> get, Action<int> set)
        {
            if (dropdown == null) return false;
            this.count = count;
            this.optionText = optionText;
            getIndex = get;
            setIndex = set;
            dropdown.onValueChanged.AddListener(OnDropdownChanged);
            return true;
        }

        // ────────────────────────── 表示 ──────────────────────────

        /// <summary>文字（言語）を作り直して、値も今の設定に合わせる</summary>
        public void RefreshTexts()
        {
            if (label != null) label.text = Localization.Get(key);

            if (dropdown != null && getIndex != null)
            {
                options.Clear();
                int n = count();
                for (int i = 0; i < n; i++) options.Add(optionText(i));
                dropdown.ClearOptions();
                dropdown.AddOptions(options);
            }
            RefreshValue();
        }

        /// <summary>値の表示を、今の設定に合わせる（このときは設定を書き換えない）</summary>
        public void RefreshValue()
        {
            if (slider != null && getFloat != null)
            {
                slider.SetValueWithoutNotify(getFloat());
                UpdateValueText();
            }
            if (toggle != null && getBool != null)
            {
                toggle.SetIsOnWithoutNotify(getBool());
                UpdateToggleText();
            }
            if (dropdown != null && getIndex != null)
            {
                int n = dropdown.options.Count;
                dropdown.SetValueWithoutNotify(Mathf.Clamp(getIndex(), 0, Mathf.Max(0, n - 1)));
                dropdown.RefreshShownValue();
            }
        }

        void UpdateValueText()
        {
            if (valueText == null || slider == null) return;
            float v = slider.value;
            valueText.text = format == ValueFormat.Percent ? $"{Mathf.RoundToInt(v * 100f)}%" : $"×{v:0.0}";
        }

        void UpdateToggleText()
        {
            if (toggleText != null) toggleText.text = Localization.Get(toggle.isOn ? "common.on" : "common.off");
        }

        // ────────────────────────── 値が変わったとき ──────────────────────────

        void OnSliderChanged(float value)
        {
            if (step > 0f)
            {
                float snapped = Mathf.Clamp(Mathf.Round((value - slider.minValue) / step) * step + slider.minValue,
                    slider.minValue, slider.maxValue);
                if (!Mathf.Approximately(snapped, value)) slider.SetValueWithoutNotify(snapped);
                value = snapped;
            }
            UpdateValueText();
            if (Mathf.Abs(value - getFloat()) < 0.0001f) return;
            setFloat(value);
            ValueChanged?.Invoke(this);
        }

        void OnToggleChanged(bool isOn)
        {
            setBool(isOn);
            UpdateToggleText();
            ValueChanged?.Invoke(this);
        }

        void OnDropdownChanged(int index)
        {
            setIndex(index);
            ValueChanged?.Invoke(this);
        }

        /// <summary>
        /// パッドの左右で値を変える（SettingStepInput から呼ばれる）。
        /// スライダーは Unity が自分で左右に動くので、トグルとドロップダウンだけここで扱う。
        /// </summary>
        public void Step(int dir)
        {
            if (toggle != null && getBool != null)
            {
                toggle.isOn = !toggle.isOn;   // onValueChanged が呼ばれて設定に入る
            }
            else if (dropdown != null && getIndex != null && !dropdown.IsExpanded)
            {
                int n = dropdown.options.Count;
                if (n <= 1) return;
                dropdown.value = (dropdown.value + dir + n) % n;
            }
        }
    }
}
