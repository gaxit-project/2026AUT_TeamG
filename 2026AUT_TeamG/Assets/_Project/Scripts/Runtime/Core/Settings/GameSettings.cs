using System;
using UnityEngine;

namespace TeamG.Core
{
    /// <summary>プレイヤーが変えられる設定の全部。ここに書いた値が初期値になる。</summary>
    [Serializable]
    public sealed class GameSettings
    {
        // ── サウンド ──
        public float masterVolume = 1f;
        public float bgmVolume = 0.8f;
        public float seVolume = 1f;

        // ── 操作 ──
        public float padSensitivity = 1f;     // 0.2～2.0（1 = 標準）
        public float mouseSensitivity = 1f;   // 0.2～2.0
        public bool invertY = false;          // 上下反転
        public bool vibration = true;
        public float vibrationStrength = 1f;  // 0～1

        // ── 画面 ──
        public string language = "ja";        // "ja" / "en"
        public FullScreenMode screenMode = FullScreenMode.FullScreenWindow;
        public int resolutionIndex = -1;      // -1 = モニターに合わせる
        public int qualityLevel = -1;         // -1 = プロジェクトの初期値
        public bool vSync = true;
        public int frameRateLimit = 60;       // 0 = 上限なし

        // ── あそびやすさ ──
        public float cameraShake = 1f;        // 0 = 揺れを抑える ～ 1 = そのまま
        public float reticleSize = 1f;        // 0.5～2.0
        public int reticleColor = 0;          // ReticlePalette の番号
        public float hudScale = 1f;           // 0.75～1.25

        /// <summary>ファイルが壊れていたり、変な値が入っていたりしても安全な範囲に収める</summary>
        public void Clamp()
        {
            masterVolume = Mathf.Clamp01(masterVolume);
            bgmVolume = Mathf.Clamp01(bgmVolume);
            seVolume = Mathf.Clamp01(seVolume);
            padSensitivity = Mathf.Clamp(padSensitivity, 0.2f, 2f);
            mouseSensitivity = Mathf.Clamp(mouseSensitivity, 0.2f, 2f);
            vibrationStrength = Mathf.Clamp01(vibrationStrength);
            frameRateLimit = Mathf.Max(0, frameRateLimit);
            cameraShake = Mathf.Clamp01(cameraShake);
            reticleSize = Mathf.Clamp(reticleSize, 0.5f, 2f);
            reticleColor = Mathf.Max(0, reticleColor);
            hudScale = Mathf.Clamp(hudScale, 0.75f, 1.25f);
            if (language != "ja" && language != "en") language = "ja";
        }

        public GameSettings Clone() => (GameSettings)MemberwiseClone();
    }
}
