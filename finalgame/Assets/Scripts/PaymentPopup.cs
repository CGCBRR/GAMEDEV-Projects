using TMPro;
using UnityEngine;

namespace BrewRush
{
    public sealed class PaymentPopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(.1f)] private float duration = 1.6f;

        private Camera playerCamera;
        private RectTransform layer;
        private Vector3 location;
        private RectTransform rect;
        private float elapsed;

        internal void Show(Camera view, RectTransform parent, Vector3 worldAnchor, string text)
        {
            playerCamera = view;
            layer = parent;
            location = worldAnchor;
            label.text = text;
            rect = (RectTransform)transform;
            Position(0f);
        }

        private void Update()
        {
            if (rect == null)
                return;
            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                Destroy(gameObject);
                return;
            }
            float progress = elapsed / duration;
            Position(progress);
            label.alpha = 1f - Mathf.InverseLerp(.55f, 1f, progress);
            float entrance = Mathf.Clamp01(progress / .23f);
            rect.localScale = Vector3.one * (.92f + .08f * entrance + .13f * Mathf.Sin(entrance * Mathf.PI));
        }

        private void Position(float progress)
        {
            Vector3 screen = playerCamera.WorldToScreenPoint(location);
            Vector2 point = screen.z > 0f ? (Vector2)screen : new Vector2(Screen.width * .5f, Screen.height * .62f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, point, null, out Vector2 local);
            Rect bounds = layer.rect;
            rect.anchoredPosition = new Vector2(Mathf.Clamp(local.x, bounds.xMin + 115f, bounds.xMax - 115f),
                Mathf.Clamp(local.y + progress * 62f, bounds.yMin + 85f, bounds.yMax - 65f));
        }
    }
}
