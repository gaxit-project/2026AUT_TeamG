using TeamG.Core;
using UnityEngine;

namespace TeamG.Gameplay
{
    /// <summary>
    /// 「あそびやすさ → 画面の揺れ」の設定に合わせて、ロデオの揺れが視点に伝わる量を減らす。
    /// 視点の親（ロデオと一緒に揺れるオブジェクトの子）に付ける。
    /// 揺れ 100% = 今までどおり、0% = 左右の向きだけついていき、前後・横の傾きは水平に保つ。
    /// </summary>
    [DefaultExecutionOrder(-100)]   // Cinemachine がカメラを動かす前に姿勢を決める
    public sealed class CameraShakeStabilizer : MonoBehaviour
    {
        Quaternion restLocalRotation;

        void Awake()
        {
            restLocalRotation = transform.localRotation;
        }

        void LateUpdate()
        {
            Transform parent = transform.parent;
            if (parent == null) return;

            float shake = SettingsService.Current.cameraShake;

            // そのまま揺れる場合の向き
            Quaternion full = parent.rotation * restLocalRotation;

            // 傾きを取り除いた向き（左右の向きだけ残す）
            Vector3 forward = Vector3.ProjectOnPlane(parent.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.ProjectOnPlane(parent.up, Vector3.up);
            Quaternion level = Quaternion.LookRotation(forward.normalized, Vector3.up) * restLocalRotation;

            transform.rotation = Quaternion.Slerp(level, full, shake);
        }
    }
}
