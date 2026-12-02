using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TeamG.Core
{
    /// <summary>
    /// 視点の感度と上下反転を反映する。
    /// プロジェクト共通の入力（InputSystem.actions）の Player/Look に「上書き」を付けるので、
    /// Cinemachine の視点操作にも、ほかのスクリプトにも同じように効く。
    /// </summary>
    public static class InputSettingsApplier
    {
        const string LookAction = "Player/Look";
        const float PadBaseScale = 10f;   // 入力ファイルでパッドに付けていた倍率

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            SettingsService.Changed -= Apply;
            SettingsService.Changed += Apply;
            Apply(SettingsService.Current);
        }

        static void Apply(GameSettings s)
        {
            InputAction look = InputSystem.actions != null ? InputSystem.actions.FindAction(LookAction) : null;
            if (look == null) return;

            for (int i = 0; i < look.bindings.Count; i++)
            {
                InputBinding binding = look.bindings[i];
                if (binding.isComposite || binding.isPartOfComposite) continue;

                float scale;
                if (binding.path.Contains("Gamepad"))
                {
                    scale = PadBaseScale * s.padSensitivity;
                }
                else if (binding.path.Contains("Joystick"))
                {
                    scale = s.padSensitivity;
                }
                else if (binding.path.Contains("Pointer") || binding.path.Contains("Mouse"))
                {
                    scale = s.mouseSensitivity;
                }
                else
                {
                    continue;
                }

                string value = scale.ToString("0.###", CultureInfo.InvariantCulture);
                string processors = $"ScaleVector2(x={value},y={value})";
                if (s.invertY) processors += ",InvertVector2(invertX=false,invertY=true)";

                look.ApplyBindingOverride(i, new InputBinding { overrideProcessors = processors });
            }
        }
    }
}
