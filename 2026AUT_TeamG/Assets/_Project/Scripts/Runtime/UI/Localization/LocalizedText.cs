using TeamG.Core;
using TMPro;
using UnityEngine;

namespace TeamG.UI
{
    /// <summary>
    /// TextMeshPro の文字を、言語の設定に合わせて切り替える。
    /// 文字のオブジェクトに付けて、Key に LocalizationTable のキー（例：title.start）を入れる。
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] string key;

        TMP_Text text;

        public string Key
        {
            get => key;
            set { key = value; Refresh(); }
        }

        void Awake()
        {
            text = GetComponent<TMP_Text>();
        }

        void OnEnable()
        {
            Localization.LanguageChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            Localization.LanguageChanged -= Refresh;
        }

        void Refresh()
        {
            if (text == null) text = GetComponent<TMP_Text>();
            if (!string.IsNullOrEmpty(key)) text.text = Localization.Get(key);
        }
    }
}
