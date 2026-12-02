using TeamG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TeamG.UI
{
    /// <summary>
    /// 「あそびやすさ」の HUD の大きさを反映する。HUD の Canvas（Canvas Scaler が付いている物）に付ける。
    /// 基準の解像度を小さくすると、同じ画面に対して文字や絵が大きく表示される仕組みを使う。
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class HudScaler : MonoBehaviour
    {
        CanvasScaler scaler;
        Vector2 baseResolution;
        float baseScaleFactor;

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            baseResolution = scaler.referenceResolution;
            baseScaleFactor = scaler.scaleFactor;
        }

        void OnEnable()
        {
            SettingsService.Changed += Apply;
            Apply(SettingsService.Current);
        }

        void OnDisable()
        {
            SettingsService.Changed -= Apply;
        }

        void Apply(GameSettings s)
        {
            scaler.referenceResolution = baseResolution / s.hudScale;
            scaler.scaleFactor = baseScaleFactor * s.hudScale;   // Constant Pixel Size のとき用
        }
    }
}
