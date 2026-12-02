using TeamG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TeamG.UI
{
    /// <summary>「あそびやすさ」の照準の大きさ・色を反映する。照準（ui_reticle）に付ける。</summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class ReticleAppearance : MonoBehaviour
    {
        Graphic graphic;
        Vector3 baseScale;

        void Awake()
        {
            graphic = GetComponent<Graphic>();
            baseScale = transform.localScale;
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
            transform.localScale = baseScale * s.reticleSize;
            Color c = ReticlePalette.Get(s.reticleColor);
            c.a = graphic.color.a;
            graphic.color = c;
        }
    }
}
