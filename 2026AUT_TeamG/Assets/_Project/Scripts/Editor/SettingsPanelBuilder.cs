using TeamG.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TeamG.EditorTools
{
    /// <summary>
    /// 設定画面の Panel を、今開いているシーンの Canvas の中に組み立てるメニュー。
    /// 組み立てたあとは普通の UI（Panel / Slider / Toggle / Dropdown）なので、Inspector で自由に直せる。
    /// </summary>
    public static class SettingsPanelBuilder
    {
        [MenuItem("Tools/RODEO SPLASH/設定画面パネルを作る")]
        static void Create()
        {
            Canvas canvas = FindCanvas();
            if (canvas == null)
            {
                EditorUtility.DisplayDialog("設定画面パネルを作る",
                    "シーンに Canvas がありません。先に UI → Canvas を作ってください。", "OK");
                return;
            }

            SettingsScreen existing = Object.FindAnyObjectByType<SettingsScreen>(FindObjectsInactive.Include);
            if (existing != null &&
                !EditorUtility.DisplayDialog("設定画面パネルを作る",
                    $"このシーンにはもう設定画面（{existing.name}）があります。もう1つ作りますか？", "作る", "やめる"))
            {
                return;
            }

            var sprites = new UiSprites
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
                checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
                dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
                mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
            };

            SettingsScreen screen = SettingsScreen.CreatePanel(canvas.transform, sprites);
            Undo.RegisterCreatedObjectUndo(screen.gameObject, "設定画面パネルを作る");
            Selection.activeGameObject = screen.gameObject;
            EditorSceneManager.MarkSceneDirty(screen.gameObject.scene);

            Debug.Log($"設定画面パネルを「{canvas.name}」の中に作りました（最初は非表示です）。" +
                      "中を見たいときは、SettingsPanel のチェックを一時的に入れてください。");
        }

        static Canvas FindCanvas()
        {
            if (Selection.activeTransform != null)
            {
                Canvas selected = Selection.activeTransform.GetComponentInParent<Canvas>();
                if (selected != null) return selected.rootCanvas;
            }
            Canvas any = Object.FindAnyObjectByType<Canvas>();
            return any != null ? any.rootCanvas : null;
        }
    }
}
