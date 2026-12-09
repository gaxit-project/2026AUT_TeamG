using UnityEngine;
using UnityEngine.InputSystem;

namespace TeamG.Gameplay
{
    public class PlayerInputController : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference throwAction;
        [SerializeField] private InputActionReference cancelThrow;
        [SerializeField] private InputActionReference dodgeAction;

        private PlayerThrow playerThrow;
        private DodgeAction dodge;

        private void Awake()
        {
            if (playerThrow == null)
            {
                playerThrow = GetComponent<PlayerThrow>();
            }

            if (dodge == null)
            {
                dodge = GetComponent<DodgeAction>();
            }

            if (playerThrow == null)
            {
                Debug.LogError("PlayerInputController: PlayerThrowが設定されていません。", this);
            }

            if (dodge == null)
            {
                Debug.LogError("PlayerInputController: DodgeActionが設定されていません。", this);
            }

            if (throwAction == null || throwAction.action == null ||
                cancelThrow == null || cancelThrow.action == null ||
                dodgeAction == null || dodgeAction.action == null)
            {
                Debug.LogError("PlayerInputController: Input Action Referenceをすべて設定してください。", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            if (throwAction == null || cancelThrow == null || dodgeAction == null)
            {
                return;
            }

            // 投げるボタン：押したときにチャージ開始、離したときに発射
            throwAction.action.started += OnThrowStarted;
            throwAction.action.canceled += OnThrowCanceled;

            // キャンセル・回避ボタン
            cancelThrow.action.performed += OnCancelThrow;
            dodgeAction.action.performed += OnDodge;

            throwAction.action.Enable();
            cancelThrow.action.Enable();
            dodgeAction.action.Enable();
        }

        private void OnDisable()
        {
            if (throwAction == null || cancelThrow == null || dodgeAction == null)
            {
                return;
            }

            // Disableによるcanceledイベントで誤発射しないよう、先に解除する
            throwAction.action.started -= OnThrowStarted;
            throwAction.action.canceled -= OnThrowCanceled;
            cancelThrow.action.performed -= OnCancelThrow;
            dodgeAction.action.performed -= OnDodge;

            throwAction.action.Disable();
            cancelThrow.action.Disable();
            dodgeAction.action.Disable();
        }

        private void OnThrowStarted(InputAction.CallbackContext context)
        {
            if (!dodge.isDodging && playerThrow != null)
            {
                playerThrow.BeginThrow();
            }
        }

        private void OnThrowCanceled(InputAction.CallbackContext context)
        {
            if (!dodge.isDodging && playerThrow != null)
            {
                playerThrow.ReleaseThrow();
            }
        }

        private void OnCancelThrow(InputAction.CallbackContext context)
        {
            if (!dodge.isDodging && playerThrow != null)
            {
                playerThrow.CancelThrow();
            }
        }

        private void OnDodge(InputAction.CallbackContext context)
        {
            if (dodge != null)
            {
                dodge.Dodge();
            }
        }
    }
}
