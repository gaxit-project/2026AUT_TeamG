using UnityEngine;

namespace TeamG.Gameplay
{
    public class DodgeAction : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Animator anim;

        PlayerThrow playerThrow;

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

            anim.SetTrigger("Dodge");
        }
    }
}
