using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TeamG.UI
{
    /// <summary>タイトルの SETTINGS ボタンから、タブ付きの設定画面（SettingsScreen）を開く。</summary>
    public sealed class SettingsMenu : MonoBehaviour
    {
        [SerializeField, Tooltip("START / SETTINGS / QUIT のまとまり。設定画面を開いている間は隠す")]
        GameObject mainMenu;
        [SerializeField, Tooltip("前に作った簡単な設定パネル（もう使わない。消しても大丈夫）")]
        GameObject settingsPanel;
        [SerializeField, Tooltip("設定画面を閉じたあとに選ぶボタン（SETTINGS ボタン）")]
        Selectable returnSelected;

        void Start()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        /// <summary>SETTINGS ボタン</summary>
        public void Open()
        {
            if (SettingsScreen.IsOpen) return;
            if (mainMenu != null) mainMenu.SetActive(false);
            if (!SettingsScreen.Open(OnClosed))
            {
                // シーンに設定画面が無かったときは、元に戻す
                if (mainMenu != null) mainMenu.SetActive(true);
            }
        }

        /// <summary>前の設定パネルの BACK ボタン用（残しておく）</summary>
        public void Close()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            OnClosed();
        }

        void OnClosed()
        {
            if (mainMenu != null) mainMenu.SetActive(true);
            if (returnSelected != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(returnSelected.gameObject);
            }
        }
    }
}
