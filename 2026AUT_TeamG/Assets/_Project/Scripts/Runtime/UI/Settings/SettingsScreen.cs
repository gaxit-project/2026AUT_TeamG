using System;
using System.Collections;
using System.Collections.Generic;
using TeamG.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TeamG.UI
{
    /// <summary>
    /// タブ付きの設定画面（Canvas の中に置く Panel）。中身は Unity 標準の Slider / Toggle / Dropdown。
    /// メニュー「Tools/RODEO SPLASH/設定画面パネルを作る」で組み立てて、あとは Inspector で自由に直せる。
    /// 開くとき：SettingsScreen.Open(閉じたときの処理)
    /// 操作：上下 = 項目、左右 = 値、LB/RB（Q/E）= タブ、Y（R）= 初期設定に戻す、B（Esc）= もどる
    /// </summary>
    public sealed class SettingsScreen : MonoBehaviour
    {
        [Serializable]
        public class TabView
        {
            [Tooltip("タブ名のキー（LocalizationTable）")] public string key;
            public TextMeshProUGUI label;
            public Image underline;
            [Tooltip("このタブの行（SettingItem）を並べる場所。上から順に並ぶ")] public RectTransform page;
            public Button button;

            [NonSerialized] public readonly List<SettingItem> items = new List<SettingItem>();
            [NonSerialized] public SettingItem lastSelected;
        }

        [Header("部品")]
        [SerializeField] CanvasGroup group;
        [SerializeField] RectTransform window;
        [SerializeField] TextMeshProUGUI titleText;
        [SerializeField] TextMeshProUGUI tabPrevHint;
        [SerializeField] TextMeshProUGUI tabNextHint;
        [SerializeField] TextMeshProUGUI descriptionText;
        [SerializeField] TextMeshProUGUI changePrompt;
        [SerializeField] Button resetButton;
        [SerializeField] TextMeshProUGUI resetPrompt;
        [SerializeField] Button backButton;
        [SerializeField] TextMeshProUGUI backPrompt;
        [SerializeField] List<TabView> tabs = new List<TabView>();

        [Header("色")]
        [SerializeField] Color tabColor = SettingsTheme.TextDim;
        [SerializeField] Color tabSelectedColor = SettingsTheme.TextBright;
        [SerializeField] Color rowColor = SettingsTheme.RowIdle;
        [SerializeField] Color rowSelectedColor = SettingsTheme.RowSelected;
        [SerializeField] Color labelColor = SettingsTheme.TextDim;
        [SerializeField] Color labelSelectedColor = SettingsTheme.TextBright;
        [SerializeField, Tooltip("操作ガイドのボタン名や、確認メッセージの色")] Color accentColor = SettingsTheme.Accent;

        [Header("効果音（AudioManager に登録されていれば鳴る）")]
        [SerializeField] string seCursor = "se_cursor";
        [SerializeField] string seBack = "se_cancel";
        [SerializeField, Tooltip("効果音の音量を変えたときの試し音")] string sePreview = "se_Hit";

        [Header("動き")]
        [SerializeField] float fadeTime = 0.18f;
        [SerializeField] float resetConfirmTime = 3f;

        static SettingsScreen openScreen;

        /// <summary>設定画面が開いているか（開いている間、ほかの操作を止めたいとき用）</summary>
        public static bool IsOpen => openScreen != null;

        /// <summary>シーンにある設定画面を開く。閉じ終わったら onClosed が呼ばれる</summary>
        public static bool Open(Action onClosed = null)
        {
            if (openScreen != null) return false;
            SettingsScreen screen = FindAnyObjectByType<SettingsScreen>(FindObjectsInactive.Include);
            if (screen == null)
            {
                Debug.LogWarning("シーンに設定画面（SettingsScreen）がありません。Tools/RODEO SPLASH/設定画面パネルを作る で作ってください。");
                return false;
            }
            screen.Show(onClosed);
            return true;
        }

        readonly Dictionary<SettingItem, float> highlight = new Dictionary<SettingItem, float>();
        Action onClosed;
        int tabIndex;
        SettingItem currentItem;
        InputAction cancelAction;
        bool initialized;
        bool closing;
        bool opened;
        bool lastPadState;
        float resetArmedUntil = -1f;

        // ────────────────────────── 開く・閉じる ──────────────────────────

        public void Show(Action onClosed)
        {
            Initialize();
            this.onClosed = onClosed;
            openScreen = this;
            closing = false;
            opened = false;
            resetArmedUntil = -1f;

            gameObject.SetActive(true);
            transform.SetAsLastSibling();   // ほかの UI より手前に出す

            Localization.LanguageChanged -= RefreshAllTexts;
            Localization.LanguageChanged += RefreshAllTexts;
            RefreshAllTexts();
            SelectTab(tabIndex, playSound: false);
            StartCoroutine(Fade(true));
        }

        /// <summary>閉じる（設定はこのときファイルに保存する）</summary>
        public void Close()
        {
            if (closing || !gameObject.activeInHierarchy) return;
            closing = true;
            HideOpenDropdown();
            SettingsService.Save();
            PlaySe(seBack);
            StartCoroutine(Fade(false));
        }

        void Initialize()
        {
            if (initialized) return;
            initialized = true;

            for (int t = 0; t < tabs.Count; t++)
            {
                TabView tab = tabs[t];
                int index = t;
                if (tab.button != null) tab.button.onClick.AddListener(() => SelectTab(index, playSound: true));
                if (tab.page == null) continue;

                foreach (SettingItem item in tab.page.GetComponentsInChildren<SettingItem>(true))
                {
                    if (!SettingsBindings.Bind(item))
                    {
                        Debug.LogWarning($"設定画面：「{item.Key}」がつなげませんでした（{item.name}）。" +
                                         "SettingsBindings にキーがあるか、部品の種類（Slider/Toggle/Dropdown）が合っているか確認してください。");
                        continue;
                    }
                    item.ValueChanged += OnItemValueChanged;
                    tab.items.Add(item);
                    highlight[item] = 0f;
                    ApplyHighlight(item, 0f);
                }
                LinkNavigation(tab);
            }

            if (resetButton != null) resetButton.onClick.AddListener(RequestReset);
            if (backButton != null) backButton.onClick.AddListener(Close);
            cancelAction = InputSystem.actions != null ? InputSystem.actions.FindAction("UI/Cancel") : null;
        }

        /// <summary>上下で行を移動できるようにつなぐ（一番下から上へ、一番上から下へ回る）。左右は値の変更に使う</summary>
        static void LinkNavigation(TabView tab)
        {
            int n = tab.items.Count;
            for (int i = 0; i < n; i++)
            {
                Selectable control = tab.items[i].Control;
                if (control == null) continue;
                control.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = tab.items[(i - 1 + n) % n].Control,
                    selectOnDown = tab.items[(i + 1) % n].Control,
                };
            }
        }

        // ────────────────────────── 操作 ──────────────────────────

        void Update()
        {
            UpdateHighlight();
            if (closing || !opened) return;

            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool dropdownOpen = currentItem != null && currentItem.Dropdown != null && currentItem.Dropdown.IsExpanded;

            // ドロップダウンの一覧が開いている間は、一覧の操作を優先する（B で一覧だけ閉じる）
            if (!dropdownOpen)
            {
                if ((pad != null && pad.leftShoulder.wasPressedThisFrame) || (kb != null && kb.qKey.wasPressedThisFrame))
                    SelectTab(tabIndex - 1, playSound: true);
                if ((pad != null && pad.rightShoulder.wasPressedThisFrame) || (kb != null && kb.eKey.wasPressedThisFrame))
                    SelectTab(tabIndex + 1, playSound: true);

                if ((pad != null && pad.buttonNorth.wasPressedThisFrame) || (kb != null && kb.rKey.wasPressedThisFrame))
                    RequestReset();

                bool back = cancelAction != null
                    ? cancelAction.WasPressedThisFrame()
                    : (kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
                if (back)
                {
                    Close();
                    return;
                }
            }

            TrackSelection(dropdownOpen);

            if (resetArmedUntil > 0f && Time.unscaledTime > resetArmedUntil)
            {
                resetArmedUntil = -1f;
                ShowDescription();
            }

            // つながっているのがパッドかキーボードかで、操作ガイドの表示を変える
            bool padConnected = pad != null;
            if (padConnected != lastPadState)
            {
                lastPadState = padConnected;
                RefreshPrompts();
            }
        }

        /// <summary>今選ばれている部品から、どの行が選ばれているかを調べる</summary>
        void TrackSelection(bool dropdownOpen)
        {
            EventSystem es = EventSystem.current;
            if (es == null || dropdownOpen) return;

            GameObject selected = es.currentSelectedGameObject;
            SettingItem item = selected != null ? selected.GetComponentInParent<SettingItem>() : null;

            if (item == null || !item.gameObject.activeInHierarchy)
            {
                // マウスで何もない所をクリックして選択が外れたら、元の行を選び直す（パッドで操作が続けられるように）
                if (currentItem != null && currentItem.Control != null &&
                    (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(transform)))
                {
                    es.SetSelectedGameObject(currentItem.Control.gameObject);
                }
                return;
            }

            if (item != currentItem)
            {
                if (currentItem != null) PlaySe(seCursor);
                currentItem = item;
                if (tabIndex < tabs.Count) tabs[tabIndex].lastSelected = item;
                resetArmedUntil = -1f;
                ShowDescription();
            }
        }

        void SelectTab(int index, bool playSound)
        {
            int n = tabs.Count;
            if (n == 0) return;
            HideOpenDropdown();
            index = (index % n + n) % n;
            bool changed = index != tabIndex;
            tabIndex = index;

            for (int i = 0; i < n; i++)
            {
                bool active = i == tabIndex;
                if (tabs[i].page != null) tabs[i].page.gameObject.SetActive(active);
                if (tabs[i].label != null) tabs[i].label.color = active ? tabSelectedColor : tabColor;
                if (tabs[i].underline != null) tabs[i].underline.enabled = active;
            }

            TabView tab = tabs[tabIndex];
            SettingItem item = tab.lastSelected != null ? tab.lastSelected : (tab.items.Count > 0 ? tab.items[0] : null);
            currentItem = item;
            if (item != null && item.Control != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(item.Control.gameObject);
            }
            ShowDescription();

            if (playSound && changed) PlaySe(seCursor);
        }

        void OnItemValueChanged(SettingItem item)
        {
            SettingsService.Apply();
            PlaySe(item.Key == "sound.se" ? sePreview : seCursor);
        }

        void RequestReset()
        {
            if (resetArmedUntil > 0f)
            {
                resetArmedUntil = -1f;
                SettingsService.ResetToDefault();
                RefreshAllValues();
                ShowMessage("reset.done");
                PlaySe(seCursor);
                return;
            }

            resetArmedUntil = Time.unscaledTime + resetConfirmTime;
            ShowMessage("reset.confirm");
            PlaySe(seCursor);
        }

        void HideOpenDropdown()
        {
            if (currentItem != null && currentItem.Dropdown != null && currentItem.Dropdown.IsExpanded)
            {
                currentItem.Dropdown.Hide();
            }
        }

        // ────────────────────────── 表示 ──────────────────────────

        void RefreshAllTexts()
        {
            if (titleText != null) titleText.text = Localization.Get("settings.title");
            foreach (TabView tab in tabs)
            {
                if (tab.label != null) tab.label.text = Localization.Get(tab.key);
                foreach (SettingItem item in tab.items) item.RefreshTexts();
            }
            RefreshPrompts();
            ShowDescription();
        }

        void RefreshAllValues()
        {
            foreach (TabView tab in tabs)
                foreach (SettingItem item in tab.items) item.RefreshValue();
        }

        void RefreshPrompts()
        {
            bool pad = Gamepad.current != null;
            if (tabPrevHint != null) tabPrevHint.text = pad ? "LB" : "Q";
            if (tabNextHint != null) tabNextHint.text = pad ? "RB" : "E";
            if (changePrompt != null) changePrompt.text = $"{Key("← →")} {Localization.Get("prompt.change")}";
            if (resetPrompt != null) resetPrompt.text = $"{Key(pad ? "Y" : "R")} {Localization.Get("prompt.reset")}";
            if (backPrompt != null) backPrompt.text = $"{Key(pad ? "B" : "Esc")} {Localization.Get("prompt.back")}";
        }

        string Key(string key) => $"<color=#{ColorUtility.ToHtmlStringRGB(accentColor)}><b>{key}</b></color>";

        void ShowDescription()
        {
            if (descriptionText == null) return;
            descriptionText.text = currentItem != null ? Localization.Get(currentItem.DescriptionKey) : "";
        }

        void ShowMessage(string key)
        {
            if (descriptionText == null) return;
            descriptionText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(accentColor)}>{Localization.Get(key)}</color>";
        }

        /// <summary>選ばれている行をふわっと明るくする</summary>
        void UpdateHighlight()
        {
            if (tabIndex >= tabs.Count) return;
            foreach (SettingItem item in tabs[tabIndex].items)
            {
                float target = item == currentItem ? 1f : 0f;
                float now = highlight[item];
                if (Mathf.Approximately(now, target)) continue;
                now = Mathf.MoveTowards(now, target, Time.unscaledDeltaTime * 10f);
                highlight[item] = now;
                ApplyHighlight(item, now);
            }
        }

        void ApplyHighlight(SettingItem item, float t)
        {
            float eased = t * t * (3f - 2f * t);
            if (item.Background != null) item.Background.color = Color.Lerp(rowColor, rowSelectedColor, eased);
            if (item.Label != null) item.Label.color = Color.Lerp(labelColor, labelSelectedColor, eased);
        }

        IEnumerator Fade(bool open)
        {
            if (group != null) group.interactable = false;
            float from = open ? 0f : 1f;
            float to = open ? 1f : 0f;
            for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                float k = t / fadeTime;
                k = k * k * (3f - 2f * k);
                if (group != null) group.alpha = Mathf.Lerp(from, to, k);
                if (window != null) window.localScale = Vector3.one * Mathf.Lerp(open ? 0.96f : 1f, open ? 1f : 0.97f, k);
                yield return null;
            }
            if (group != null) group.alpha = to;
            if (window != null) window.localScale = Vector3.one;

            if (open)
            {
                if (group != null) group.interactable = true;
                opened = true;
                lastPadState = Gamepad.current != null;
            }
            else
            {
                Finish();
            }
        }

        void Finish()
        {
            Localization.LanguageChanged -= RefreshAllTexts;
            if (openScreen == this) openScreen = null;
            gameObject.SetActive(false);
            Action callback = onClosed;
            onClosed = null;
            callback?.Invoke();
        }

        void OnDisable()
        {
            // シーンを切り替えたときなどに、開いたまま消えた場合の後片付け
            Localization.LanguageChanged -= RefreshAllTexts;
            if (openScreen == this) openScreen = null;
        }

        void PlaySe(string seName)
        {
            if (string.IsNullOrEmpty(seName)) return;
            AudioManager audio = AudioManager.Instance;
            if (audio != null && audio.HasSE(seName)) audio.PlaySE(seName);
        }

        // ────────────────────────── 組み立て（エディターのメニューから使う） ──────────────────────────

        enum RowKind { Slider, Toggle, Dropdown }

        /// <summary>Canvas の中に、設定画面の Panel を一式作る（作った直後は非表示）</summary>
        public static SettingsScreen CreatePanel(Transform canvas, UiSprites sprites)
        {
            // 画面全体を覆う Panel（後ろを暗くして、クリックも止める）
            Image dim = SettingsUi.Image("SettingsPanel", canvas, SettingsTheme.Dim, raycast: true);
            SettingsUi.Stretch(dim.rectTransform);
            GameObject root = dim.gameObject;
            var screen = root.AddComponent<SettingsScreen>();
            screen.group = root.AddComponent<CanvasGroup>();

            // 本体の窓
            Image windowImage = SettingsUi.Image("Window", root.transform, SettingsTheme.Window, raycast: true);
            windowImage.sprite = sprites.background;
            windowImage.type = Image.Type.Sliced;
            screen.window = windowImage.rectTransform;
            screen.window.sizeDelta = new Vector2(1520, 900);
            RectTransform window = screen.window;

            Image strip = SettingsUi.Image("AccentStrip", window, SettingsTheme.Accent);
            SettingsUi.TopBand(strip.rectTransform, 0, 6);

            screen.titleText = SettingsUi.Text("Title", window, 54, SettingsTheme.TextBright, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            SettingsUi.TopBand(screen.titleText.rectTransform, 28, 72, 64, 64);
            screen.titleText.text = Preview("settings.title");

            // タブ
            screen.tabPrevHint = HintText("PrevHint", window, new Vector2(0, 1), new Vector2(48, -116), "LB");
            screen.tabNextHint = HintText("NextHint", window, new Vector2(1, 1), new Vector2(-48, -116), "RB");

            RectTransform bar = SettingsUi.Rect("Tabs", window);
            SettingsUi.TopBand(bar, 116, 72, 150, 150);
            var tabLayout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabLayout.spacing = 12;
            tabLayout.childControlWidth = true;
            tabLayout.childControlHeight = true;
            tabLayout.childForceExpandWidth = true;
            tabLayout.childForceExpandHeight = true;

            Image line1 = SettingsUi.Image("Line", window, SettingsTheme.Line);
            SettingsUi.TopBand(line1.rectTransform, 196, 2, 48, 48);

            RectTransform pages = SettingsUi.Rect("Pages", window);
            SettingsUi.Stretch(pages, 48, 48, 216, 232);

            string[] tabKeys = { "tab.sound", "tab.controls", "tab.display", "tab.access" };
            foreach (string key in tabKeys)
            {
                RectTransform tabRect = SettingsUi.Rect("Tab_" + key, bar);
                Image hit = tabRect.gameObject.AddComponent<Image>();
                hit.color = new Color(1, 1, 1, 0);
                var button = tabRect.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };

                var tab = new TabView { key = key, button = button };
                tab.label = SettingsUi.Text("Label", tabRect, 34, SettingsTheme.TextDim, TextAlignmentOptions.Midline, FontStyles.Bold);
                SettingsUi.Stretch(tab.label.rectTransform);
                tab.label.text = Preview(key);
                tab.underline = SettingsUi.Image("Underline", tabRect, SettingsTheme.Accent);
                SettingsUi.BottomBand(tab.underline.rectTransform, 0, 5, 24, 24);

                tab.page = SettingsUi.Rect("Page_" + key, pages);
                SettingsUi.Stretch(tab.page);
                var pageLayout = tab.page.gameObject.AddComponent<VerticalLayoutGroup>();
                pageLayout.spacing = 6;
                pageLayout.childControlWidth = true;
                pageLayout.childControlHeight = true;
                pageLayout.childForceExpandWidth = true;
                pageLayout.childForceExpandHeight = false;
                pageLayout.childAlignment = TextAnchor.UpperCenter;

                screen.tabs.Add(tab);
            }

            BuildDefaultRows(screen.tabs, sprites);
            for (int i = 1; i < screen.tabs.Count; i++) screen.tabs[i].page.gameObject.SetActive(false);

            // 説明文
            Image line2 = SettingsUi.Image("Line", window, SettingsTheme.Line);
            SettingsUi.BottomBand(line2.rectTransform, 214, 2, 48, 48);
            screen.descriptionText = SettingsUi.Text("Description", window, 30, SettingsTheme.TextDim, TextAlignmentOptions.TopLeft);
            screen.descriptionText.textWrappingMode = TextWrappingModes.Normal;
            SettingsUi.BottomBand(screen.descriptionText.rectTransform, 96, 100, 72, 72);
            screen.descriptionText.text = Preview("sound.master.desc");

            // 操作ガイド（「初期設定に戻す」「もどる」はマウスでも押せる）
            RectTransform footer = SettingsUi.Rect("Footer", window);
            SettingsUi.BottomBand(footer, 26, 56, 64, 64);
            var footerLayout = footer.gameObject.AddComponent<HorizontalLayoutGroup>();
            footerLayout.spacing = 48;
            footerLayout.childAlignment = TextAnchor.MiddleRight;
            footerLayout.childControlWidth = true;
            footerLayout.childControlHeight = true;
            footerLayout.childForceExpandWidth = false;
            screen.changePrompt = FooterItem(footer, "ChangePrompt", "← →  " + Preview("prompt.change"), out _);
            screen.resetPrompt = FooterItem(footer, "ResetPrompt", "Y  " + Preview("prompt.reset"), out screen.resetButton);
            screen.backPrompt = FooterItem(footer, "BackPrompt", "B  " + Preview("prompt.back"), out screen.backButton);

            root.SetActive(false);
            return screen;
        }

        /// <summary>最初に並べる行。並び順・大きさ・色は、あとで Panel の中で自由に変えてよい</summary>
        static void BuildDefaultRows(List<TabView> tabs, UiSprites sp)
        {
            const SettingItem.ValueFormat P = SettingItem.ValueFormat.Percent;
            const SettingItem.ValueFormat X = SettingItem.ValueFormat.Multiplier;

            Transform sound = tabs[0].page;
            CreateRow(sound, "sound.master", RowKind.Slider, sp, 0f, 1f, 0.05f, P);
            CreateRow(sound, "sound.bgm", RowKind.Slider, sp, 0f, 1f, 0.05f, P);
            CreateRow(sound, "sound.se", RowKind.Slider, sp, 0f, 1f, 0.05f, P);

            Transform controls = tabs[1].page;
            CreateRow(controls, "controls.padSens", RowKind.Slider, sp, 0.2f, 2f, 0.1f, X);
            CreateRow(controls, "controls.mouseSens", RowKind.Slider, sp, 0.2f, 2f, 0.1f, X);
            CreateRow(controls, "controls.invertY", RowKind.Toggle, sp);
            CreateRow(controls, "controls.vibration", RowKind.Toggle, sp);
            CreateRow(controls, "controls.vibStrength", RowKind.Slider, sp, 0f, 1f, 0.1f, P);

            Transform display = tabs[2].page;
            CreateRow(display, "display.language", RowKind.Dropdown, sp);
            CreateRow(display, "display.screenMode", RowKind.Dropdown, sp);
            CreateRow(display, "display.resolution", RowKind.Dropdown, sp);
            CreateRow(display, "display.quality", RowKind.Dropdown, sp);
            CreateRow(display, "display.vsync", RowKind.Toggle, sp);
            CreateRow(display, "display.fps", RowKind.Dropdown, sp);

            Transform access = tabs[3].page;
            CreateRow(access, "access.shake", RowKind.Slider, sp, 0f, 1f, 0.1f, P);
            CreateRow(access, "access.reticleSize", RowKind.Slider, sp, 0.5f, 2f, 0.1f, P);
            CreateRow(access, "access.reticleColor", RowKind.Dropdown, sp);
            CreateRow(access, "access.hud", RowKind.Slider, sp, 0.75f, 1.25f, 0.05f, P);
        }

        static SettingItem CreateRow(Transform page, string key, RowKind kind, UiSprites sp,
            float min = 0f, float max = 1f, float step = 0.05f, SettingItem.ValueFormat format = SettingItem.ValueFormat.Percent)
        {
            // 行（背景つき）
            Image background = SettingsUi.Image("Row_" + key, page, SettingsTheme.RowIdle);
            background.sprite = sp.standard;
            background.type = Image.Type.Sliced;
            RectTransform row = background.rectTransform;
            var layout = row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 78;
            layout.minHeight = 78;
            var item = row.gameObject.AddComponent<SettingItem>();

            TextMeshProUGUI label = SettingsUi.Text("Label", row, 34, SettingsTheme.TextDim, TextAlignmentOptions.MidlineLeft);
            SettingsUi.Stretch(label.rectTransform, 32, 620, 0, 0);
            label.text = Preview(key);

            RectTransform valueArea = SettingsUi.Rect("Value", row);
            SettingsUi.RightColumn(valueArea, 560, 28);

            Slider slider = null;
            Toggle toggle = null;
            TMP_Dropdown dropdown = null;
            TextMeshProUGUI valueText = null;
            TextMeshProUGUI toggleText = null;

            switch (kind)
            {
                case RowKind.Slider:
                    slider = CreateSlider(valueArea, sp, min, max);
                    valueText = SettingsUi.Text("Number", valueArea, 32, SettingsTheme.TextBright, TextAlignmentOptions.MidlineRight);
                    SettingsUi.RightColumn(valueText.rectTransform, 110);
                    valueText.text = format == SettingItem.ValueFormat.Percent ? "100%" : "×1.0";
                    break;

                case RowKind.Toggle:
                    toggle = CreateToggle(valueArea, sp, out toggleText);
                    toggle.gameObject.AddComponent<SettingStepInput>().SetItem(item);
                    break;

                case RowKind.Dropdown:
                    dropdown = CreateDropdown(valueArea, sp);
                    dropdown.gameObject.AddComponent<SettingStepInput>().SetItem(item);
                    break;
            }

            item.Setup(key, label, background, slider, toggle, dropdown, step, format, valueText, toggleText);
            return item;
        }

        static Slider CreateSlider(RectTransform parent, UiSprites sp, float min, float max)
        {
            GameObject go = DefaultControls.CreateSlider(sp.ToUgui());
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(1, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(10, -12);
            rt.offsetMax = new Vector2(-140, 12);

            var slider = go.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = max;

            var bg = SettingsUi.Find<Image>(go.transform, "Background");
            if (bg != null) bg.color = SettingsTheme.Track;
            var fill = SettingsUi.Find<Image>(go.transform, "Fill Area/Fill");
            if (fill != null) fill.color = SettingsTheme.Accent;
            var handle = SettingsUi.Find<Image>(go.transform, "Handle Slide Area/Handle");
            if (handle != null) handle.color = SettingsTheme.TextBright;
            return slider;
        }

        static Toggle CreateToggle(RectTransform parent, UiSprites sp, out TextMeshProUGUI stateText)
        {
            GameObject go = DefaultControls.CreateToggle(sp.ToUgui());
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(0, 0.5f);
            rt.pivot = new Vector2(0, 0.5f);
            rt.sizeDelta = new Vector2(260, 48);
            rt.anchoredPosition = new Vector2(10, 0);

            // チェックの箱を大きくして、暗い背景に合う色にする
            var box = SettingsUi.Find<Image>(go.transform, "Background");
            if (box != null)
            {
                RectTransform b = box.rectTransform;
                b.anchorMin = new Vector2(0, 0.5f);
                b.anchorMax = new Vector2(0, 0.5f);
                b.pivot = new Vector2(0, 0.5f);
                b.sizeDelta = new Vector2(40, 40);
                b.anchoredPosition = Vector2.zero;
                box.color = SettingsTheme.Track;
                var check = SettingsUi.Find<Image>(box.transform, "Checkmark");
                if (check != null)
                {
                    check.color = SettingsTheme.Accent;
                    check.rectTransform.sizeDelta = new Vector2(36, 36);
                }
            }

            // 標準の Label（古い Text）を TextMeshPro に置き換えて「オン/オフ」を出す
            Transform oldLabel = go.transform.Find("Label");
            if (oldLabel != null) DestroyImmediate(oldLabel.gameObject);
            stateText = SettingsUi.Text("State", go.transform, 32, SettingsTheme.TextBright, TextAlignmentOptions.MidlineLeft);
            SettingsUi.Stretch(stateText.rectTransform, 60, 0, 0, 0);
            stateText.text = "ON";

            var toggle = go.GetComponent<Toggle>();
            toggle.isOn = true;
            return toggle;
        }

        static TMP_Dropdown CreateDropdown(RectTransform parent, UiSprites sp)
        {
            GameObject go = TMP_DefaultControls.CreateDropdown(sp.ToTmp());
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(1, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(10, -26);
            rt.offsetMax = new Vector2(0, 26);

            var dropdown = go.GetComponent<TMP_Dropdown>();
            dropdown.ClearOptions();
            dropdown.AddOptions(new List<string> { "-" });

            // 暗い背景に合う色にする
            var face = go.GetComponent<Image>();
            if (face != null) face.color = new Color(1f, 1f, 1f, 0.10f);
            var caption = SettingsUi.Find<TextMeshProUGUI>(go.transform, "Label");
            if (caption != null)
            {
                caption.color = SettingsTheme.TextBright;
                caption.fontSize = 30;
                caption.alignment = TextAlignmentOptions.MidlineLeft;
            }
            var arrow = SettingsUi.Find<Image>(go.transform, "Arrow");
            if (arrow != null) arrow.color = SettingsTheme.Accent;

            Transform template = go.transform.Find("Template");
            if (template != null)
            {
                var templateRt = (RectTransform)template;
                templateRt.sizeDelta = new Vector2(templateRt.sizeDelta.x, 320);
                var templateImage = template.GetComponent<Image>();
                if (templateImage != null) templateImage.color = new Color(0.13f, 0.12f, 0.16f, 1f);

                Transform itemT = template.Find("Viewport/Content/Item");
                if (itemT != null)
                {
                    var itemRt = (RectTransform)itemT;
                    itemRt.sizeDelta = new Vector2(itemRt.sizeDelta.x, 52);
                    var content = (RectTransform)itemT.parent;
                    content.sizeDelta = new Vector2(content.sizeDelta.x, 56);
                    var itemBg = SettingsUi.Find<Image>(itemT, "Item Background");
                    if (itemBg != null) itemBg.color = new Color(1f, 1f, 1f, 0.06f);
                    var itemCheck = SettingsUi.Find<Image>(itemT, "Item Checkmark");
                    if (itemCheck != null) itemCheck.color = SettingsTheme.Accent;
                    var itemLabel = SettingsUi.Find<TextMeshProUGUI>(itemT, "Item Label");
                    if (itemLabel != null)
                    {
                        itemLabel.color = SettingsTheme.TextBright;
                        itemLabel.fontSize = 28;
                    }
                    var itemToggle = itemT.GetComponent<Toggle>();
                    if (itemToggle != null)
                    {
                        ColorBlock colors = itemToggle.colors;
                        colors.highlightedColor = SettingsTheme.Accent;
                        colors.selectedColor = SettingsTheme.Accent;
                        itemToggle.colors = colors;
                    }
                }
            }
            return dropdown;
        }

        static TextMeshProUGUI HintText(string name, Transform parent, Vector2 anchor, Vector2 position, string text)
        {
            TextMeshProUGUI hint = SettingsUi.Text(name, parent, 30, SettingsTheme.TextDim, TextAlignmentOptions.Midline, FontStyles.Bold);
            RectTransform rt = hint.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = new Vector2(100, 72);
            rt.anchoredPosition = position;
            hint.text = text;
            return hint;
        }

        static TextMeshProUGUI FooterItem(RectTransform parent, string name, string text, out Button button)
        {
            TextMeshProUGUI item = SettingsUi.Text(name, parent, 28, SettingsTheme.TextDim, TextAlignmentOptions.MidlineRight);
            item.overflowMode = TextOverflowModes.Overflow;
            item.text = text;
            button = null;
            if (name != "ChangePrompt")
            {
                item.raycastTarget = true;
                button = item.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }
            return item;
        }

        /// <summary>エディターで見るときの仮の文字（日本語フォントは再生中だけ使えるので英語で置く）</summary>
        static string Preview(string key)
        {
            return LocalizationTable.TryGet(key, "en", out string text) ? text : key;
        }
    }
}
