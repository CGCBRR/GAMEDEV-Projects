using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BrewRush
{
    public sealed class CustomerOrderBubble : MonoBehaviour
    {
        [Serializable]
        private struct OrderSlot
        {
            public RectTransform root;
            public Image icon;
            public TMP_Text caption;
            public GameObject checkmark;
        }

        [SerializeField] private OrderSlot[] slots = Array.Empty<OrderSlot>();
        [SerializeField] private Image patienceFill;
        [SerializeField] private Color highPatience = new Color(.24f, .66f, .40f);
        [SerializeField] private Color mediumPatience = new Color(.91f, .64f, .16f);
        [SerializeField] private Color lowPatience = new Color(.81f, .28f, .22f);

        private Camera playerCamera;

        internal void Show(CustomerOrder order, Camera view)
        {
            playerCamera = view;
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                bool visible = i < order.Count;
                slot.root.gameObject.SetActive(visible);
                if (!visible)
                    continue;
                slot.root.anchoredPosition = new Vector2(order.Count == 1 ? 0f : (i == 0 ? -46f : 46f), 9f);
                slot.icon.sprite = order.ItemAt(i).Icon;
                slot.caption.text = order.ItemAt(i).DisplayName;
            }
            RefreshCheckmarks(order);
            SetPatience(1f);
            gameObject.SetActive(true);
            FaceCamera();
        }

        internal void Hide() => gameObject.SetActive(false);

        internal void RefreshCheckmarks(CustomerOrder order)
        {
            for (int i = 0; i < slots.Length; i++)
                slots[i].checkmark.SetActive(i < order.Count && order.IsDelivered(i));
        }

        internal void SetPatience(float amount)
        {
            patienceFill.fillAmount = amount;
            patienceFill.color = amount >= .67f ? highPatience : amount >= .33f ? mediumPatience : lowPatience;
        }

        private void LateUpdate() => FaceCamera();

        private void FaceCamera()
        {
            if (playerCamera == null)
                return;
            Vector3 awayFromCamera = transform.position - playerCamera.transform.position;
            if (awayFromCamera.sqrMagnitude > .0001f)
                transform.rotation = Quaternion.LookRotation(awayFromCamera, playerCamera.transform.up);
        }
    }
}
