using TeamG.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TeamG.UI
{
    public sealed class SettingsMenu : MonoBehaviour
    {
        [SerializeField] GameObject mainMenu;
        [SerializeField] GameObject settingsPanel;
        [SerializeField] Slider bgmSlider;
        [SerializeField] Slider seSlider;
        [SerializeField] Selectable firstSelected;
        [SerializeField] Selectable returnSelected;

        void Start()
        {
            settingsPanel.SetActive(false);
            bgmSlider.onValueChanged.AddListener(OnBgmChanged);
            seSlider.onValueChanged.AddListener(OnSeChanged);
        }

        /// <summary>SETTINGS ボタン</summary>
        public void Open()
        {
            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                bgmSlider.SetValueWithoutNotify(audio.GetSavedBGMVolume());
                seSlider.SetValueWithoutNotify(audio.GetSavedSEVolume());
            }

            mainMenu.SetActive(false);
            settingsPanel.SetActive(true);
            EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }

        /// <summary>BACK ボタン</summary>
        public void Close()
        {
            settingsPanel.SetActive(false);
            mainMenu.SetActive(true);
            EventSystem.current.SetSelectedGameObject(returnSelected.gameObject);
        }

        void OnBgmChanged(float value)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetBGMVolume(value);
        }

        void OnSeChanged(float value)
        {
            if (AudioManager.Instance == null) return;
            AudioManager.Instance.SetSEVolume(value);
            AudioManager.Instance.PlaySE("se_Hit");
        }
    }
}
