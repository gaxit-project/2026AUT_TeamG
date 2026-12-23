
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;

namespace TeamG.Gameplay
{
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Health Settings")]
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private int currentHealth = 100;
        [SerializeField] private int damageAmount = 10;
        [SerializeField] private int headExtraDamage = 20;

        [Header("Hit Settings")]
        [SerializeField] private bool isHitEnabled = true;

        [Header("Hit Test Flags")]
        [SerializeField] private bool testBodyHit = false;
        [SerializeField] private bool testHeadHit = false;

        [Header("Hit Colliders")]
        [SerializeField] private Collider headCollider;
        [SerializeField] private Collider bodyCollider;

        [Header("Rodeo")]
        [SerializeField] private FallOffRodeo fallOffRodeo;

        [Header("Health Slider")]
        [SerializeField] private Slider healthSlider;

        private Coroutine shakeCoroutine;
        private Vector3 originalCameraPosition;

        public bool IsDead => currentHealth <= 0;


        private void Update()
        {
            // Body被弾テスト
            if (testBodyHit)
            {
                testBodyHit = false;

                TakeDamage(damageAmount);

                Debug.Log("Body Hit Test!");
            }

            // Head被弾テスト
            if (testHeadHit)
            {
                testHeadHit = false;

                TakeDamage(damageAmount + headExtraDamage);

                Debug.Log("Head Hit Test!");
            }
        }


        private void OnCollisionEnter(Collision collision)
        {
            // 被弾処理がOFFなら何もしない
            if (!isHitEnabled)
                return;

            if (!collision.gameObject.CompareTag("Ball"))
                return;

            bool isHeadHit = false;
            bool isBodyHit = false;

            // 接触したColliderを確認
            foreach (ContactPoint contact in collision.contacts)
            {
                if (contact.thisCollider == headCollider)
                {
                    isHeadHit = true;
                }

                if (contact.thisCollider == bodyCollider)
                {
                    isBodyHit = true;
                }
            }

            // Headに当たった場合
            if (isHeadHit)
            {
                TakeDamage(damageAmount + headExtraDamage);

                if (fallOffRodeo != null)
                {
                    fallOffRodeo.ApplyHeadHitEffect();
                }

                Debug.Log("Head Hit! 大ダメージ！");
            }
            // Bodyに当たった場合
            else if (isBodyHit)
            {
                TakeDamage(damageAmount);

                Debug.Log("Body Hit! 通常ダメージ！");
            }
        }

        private void TakeDamage(int amount)
        {
            currentHealth = Mathf.Max(0, currentHealth - amount);

            if (healthSlider != null)
            {
                healthSlider.value =
                    (float)currentHealth / maxHealth;
            }

            if (currentHealth <= 0)
            {
                Debug.Log("Player is dead.");
            }
        }

    }
}
