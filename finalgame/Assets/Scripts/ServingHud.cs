using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BrewRush
{
    public sealed class ServingHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text earningsLabel;
        [SerializeField] private TMP_Text customerLabel;
        [SerializeField] private GameObject notice;
        [SerializeField] private TMP_Text noticeLabel;
        [SerializeField] private Image noticeBackground;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private RectTransform paymentLayer;
        [SerializeField] private PaymentPopup paymentPrefab;

        private float noticeTime;

        internal void Refresh(ServingLedger ledger)
        {
            earningsLabel.text = $"EARNINGS\n{ServingLedger.Money(ledger.TotalEarningsCents)}";
            customerLabel.text = $"ORDERS COMPLETED\n{ledger.CustomersServed}";
        }

        internal void ShowNotice(string message, bool incorrect)
        {
            noticeLabel.text = message;
            noticeBackground.color = incorrect ? new Color32(249, 219, 200, 250) : new Color32(222, 236, 213, 250);
            notice.SetActive(true);
            noticeTime = 2f;
        }

        internal void ShowPayment(Vector3 location, int cents)
        {
            var popup = Instantiate(paymentPrefab, paymentLayer);
            popup.Show(playerCamera, paymentLayer, location, "+" + ServingLedger.Money(cents));
        }

        private void Update()
        {
            if (noticeTime <= 0f)
                return;
            noticeTime -= Time.deltaTime;
            if (noticeTime <= 0f)
                notice.SetActive(false);
        }
    }
}
