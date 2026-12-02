using UnityEngine;

namespace TeamG.UI
{
    [DefaultExecutionOrder(10000)]
    [DisallowMultipleComponent]
    public class DirectionReticle : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Transform rodeoForward;
        [SerializeField] private RectTransform blueCrosshair;
        [SerializeField] private RectTransform whiteCrosshair;

        private Canvas blueCanvas;
        private Canvas whiteCanvas;

        private void Awake()
        {
            if (playerCamera == null || rodeoForward == null ||
                blueCrosshair == null || whiteCrosshair == null ||
                blueCrosshair == whiteCrosshair)
            {
                enabled = false;
                return;
            }

            blueCanvas = blueCrosshair.GetComponentInParent<Canvas>();
            whiteCanvas = whiteCrosshair.GetComponentInParent<Canvas>();

            if (blueCanvas == null || whiteCanvas == null)
            {
                enabled = false;
            }
        }

        private void OnEnable()
        {
            Canvas.willRenderCanvases += Refresh;
        }

        private void OnDisable()
        {
            Canvas.willRenderCanvases -= Refresh;
        }

        private void LateUpdate()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (playerCamera == null || rodeoForward == null ||
                blueCrosshair == null || whiteCrosshair == null ||
                blueCanvas == null || whiteCanvas == null)
            {
                return;
            }

            // 青い十字をカメラの表示領域の中央に置く。
            Vector2 cameraCenter = playerCamera.pixelRect.center;
            Place(blueCrosshair, blueCanvas, cameraCenter);

            // カメラの位置からロデオの正面方向に仮の点を置き、画面に投影する。
            float distance = Mathf.Max(100f, playerCamera.nearClipPlane + 1f);
            Vector3 pointInRodeoDirection = playerCamera.transform.position
                                          + rodeoForward.forward * distance;
            Vector3 viewportPoint = playerCamera.WorldToViewportPoint(pointInRodeoDirection);

            // 仮の点がカメラの前にあり、画面内に入っているかを確認する。
            bool isInFront = viewportPoint.z > 0f;
            bool isInsideView = viewportPoint.x >= 0f && viewportPoint.x <= 1f
                             && viewportPoint.y >= 0f && viewportPoint.y <= 1f;
            bool showWhiteCrosshair = isInFront && isInsideView;

            if (whiteCrosshair.gameObject.activeSelf != showWhiteCrosshair)
            {
                whiteCrosshair.gameObject.SetActive(showWhiteCrosshair);
            }

            if (showWhiteCrosshair)
            {
                Vector2 screenPoint = playerCamera.ViewportToScreenPoint(viewportPoint);
                Place(whiteCrosshair, whiteCanvas, screenPoint);
            }
        }

        private static void Place(RectTransform crosshair, Canvas canvas, Vector2 screenPoint)
        {
            RectTransform parent = crosshair.parent as RectTransform;
            if (parent == null)
            {
                return;
            }

            Canvas rootCanvas = canvas.rootCanvas;
            Camera uiCamera = null;

            // Overlay の場合は null のまま。それ以外では Canvas のカメラを使う。
            if (rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                uiCamera = rootCanvas.worldCamera;
            }

            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                parent, screenPoint, uiCamera, out Vector3 worldPoint))
            {
                crosshair.position = worldPoint;
            }
        }
    }
}
