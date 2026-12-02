using UnityEngine;
using TeamG.Core;

namespace TeamG.Gameplay
{
    public class PlayerEffects : MonoBehaviour
    {
        //Hitしたときの試験的なプログラムです。以降、様々なエフェクトを出す場合はこのスクリプトを変更してください。

        [Header("出現させる画像（Sprite）")]
        public Sprite hitSprite; // ← ここに画像を直接ドラッグ＆ドロップ

        [Header("画像のサイズ調整")]
        public Vector3 spriteScale = new Vector3(1f, 1f, 1f);

        [Header("判定するタグ名")]
        public string targetTag = "Enemy";

        // Is Trigger がオフの場合
        private void OnCollisionEnter(Collision collision)
        {
            if (collision.gameObject.CompareTag(targetTag))
            {
                // ヒット時のSEを再生する
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySE("se_Hit");
                }
                // ヒット時の画像を出現させる
                SpawnSprite(collision.contacts[0].point);
            }
        }

        // Is Trigger がオンの場合
        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(targetTag))
            {
                SpawnSprite(other.ClosestPoint(transform.position));
            }
        }

        private void SpawnSprite(Vector3 position)
        {
            if (hitSprite == null) return;

            // 空のオブジェクトをコード上で作成
            GameObject obj = new GameObject("HitEffect");
            obj.transform.position = position;
            obj.transform.localScale = spriteScale;

            // 画像を表示するコンポーネントを追加して画像をセット
            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = hitSprite;

            // 0.5秒後に消去
            Destroy(obj, 0.5f);
        }
    }
}
