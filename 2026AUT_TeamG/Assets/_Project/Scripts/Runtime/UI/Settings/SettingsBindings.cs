using System;
using TeamG.Core;
using UnityEngine;

namespace TeamG.UI
{
    /// <summary>
    /// 設定画面の行（Key）と、GameSettings の値をつなぐ表。
    /// 新しい項目を足すときは：
    ///   1. GameSettings に値を足す
    ///   2. LocalizationTable に「キー」と「キー.desc」を足す
    ///   3. ここの switch に、そのキーの case を足す
    ///   4. Panel の中で、似た行（Slider / Toggle / Dropdown）を複製して、SettingItem の Key を書き換える
    /// </summary>
    public static class SettingsBindings
    {
        static GameSettings S => SettingsService.Current;

        static readonly string[] ScreenModeKeys = { "mode.borderless", "mode.windowed", "mode.fullscreen" };

        /// <summary>Key に合わせて、行に値の読み書きをつなぐ。知らない Key や部品の種類が違うときは false</summary>
        public static bool Bind(SettingItem item)
        {
            switch (item.Key)
            {
                // ── サウンド ──
                case "sound.master": return item.BindSlider(() => S.masterVolume, v => S.masterVolume = v);
                case "sound.bgm":    return item.BindSlider(() => S.bgmVolume, v => S.bgmVolume = v);
                case "sound.se":     return item.BindSlider(() => S.seVolume, v => S.seVolume = v);

                // ── 操作 ──
                case "controls.padSens":     return item.BindSlider(() => S.padSensitivity, v => S.padSensitivity = v);
                case "controls.mouseSens":   return item.BindSlider(() => S.mouseSensitivity, v => S.mouseSensitivity = v);
                case "controls.invertY":     return item.BindToggle(() => S.invertY, v => S.invertY = v);
                case "controls.vibration":   return item.BindToggle(() => S.vibration, v => S.vibration = v);
                case "controls.vibStrength": return item.BindSlider(() => S.vibrationStrength, v => S.vibrationStrength = v);

                // ── 画面 ──
                case "display.language":
                    return item.BindChoice(() => 2,
                        i => Localization.Get(i == 1 ? "lang.en" : "lang.ja"),
                        () => S.language == "en" ? 1 : 0,
                        i => S.language = i == 1 ? "en" : "ja");

                case "display.screenMode":
                    return item.BindChoice(() => DisplaySettingsApplier.ScreenModes.Length,
                        i => Localization.Get(ScreenModeKeys[i]),
                        () => Mathf.Max(0, Array.IndexOf(DisplaySettingsApplier.ScreenModes, S.screenMode)),
                        i => S.screenMode = DisplaySettingsApplier.ScreenModes[i]);

                case "display.resolution":
                    return item.BindChoice(() => DisplaySettingsApplier.Resolutions.Count + 1,
                        i => i == 0 ? Localization.Get("res.auto") : ResolutionText(i - 1),
                        () => S.resolutionIndex + 1,
                        i => S.resolutionIndex = i - 1);

                case "display.quality":
                    return item.BindChoice(() => QualitySettings.names.Length + 1,
                        i => i == 0 ? Localization.Get("quality.default") : QualitySettings.names[i - 1],
                        () => S.qualityLevel + 1,
                        i => S.qualityLevel = i - 1);

                case "display.vsync": return item.BindToggle(() => S.vSync, v => S.vSync = v);

                case "display.fps":
                    return item.BindChoice(() => DisplaySettingsApplier.FrameRates.Length,
                        i => DisplaySettingsApplier.FrameRates[i] == 0
                            ? Localization.Get("fps.unlimited")
                            : $"{DisplaySettingsApplier.FrameRates[i]} fps",
                        () => Mathf.Max(0, Array.IndexOf(DisplaySettingsApplier.FrameRates, S.frameRateLimit)),
                        i => S.frameRateLimit = DisplaySettingsApplier.FrameRates[i]);

                // ── あそびやすさ ──
                case "access.shake":       return item.BindSlider(() => S.cameraShake, v => S.cameraShake = v);
                case "access.reticleSize": return item.BindSlider(() => S.reticleSize, v => S.reticleSize = v);
                case "access.hud":         return item.BindSlider(() => S.hudScale, v => S.hudScale = v);

                case "access.reticleColor":
                    return item.BindChoice(() => ReticlePalette.Colors.Length,
                        i => $"<color=#{ColorUtility.ToHtmlStringRGB(ReticlePalette.Colors[i])}>●</color> {Localization.Get(ReticlePalette.NameKeys[i])}",
                        () => Mathf.Clamp(S.reticleColor, 0, ReticlePalette.Colors.Length - 1),
                        i => S.reticleColor = i);
            }
            return false;
        }

        static string ResolutionText(int index)
        {
            Vector2Int r = DisplaySettingsApplier.Resolutions[index];
            return $"{r.x} × {r.y}";
        }
    }
}
