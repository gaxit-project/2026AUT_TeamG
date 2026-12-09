using UnityEngine;

namespace TeamG.Gameplay
{
    public class DodgeAction : MonoBehaviour
    {
        private Animator anim;

        PlayerThrow playerThrow;

        public bool isDodging = false;

        private void Awake()
        {
            if (anim == null)
            {
                anim = GetComponentInChildren<Animator>();
            }

            if (anim == null)
            {
                Debug.LogError("Animatorが見つかりません");
                enabled = false;
            }

            playerThrow = GetComponent<PlayerThrow>();

            isDodging = false;
        }

        // PlayerInputControllerから回避入力を受け取る
        public void Dodge()
        {
            if (playerThrow != null && playerThrow.isThrowing)
            {
                // 投げる最中は回避できない
                return;
            }

            if (anim == null || !enabled)
            {
                return;
            }

            isDodging = !isDodging;
            anim.SetTrigger("Dodge");
        }
    }
}
