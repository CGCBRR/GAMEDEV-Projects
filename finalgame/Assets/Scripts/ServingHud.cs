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
            string satisfaction = ledger.ResolvedCustomers == 0 ? "—" : $"{Mathf.RoundToInt(ledger.SatisfactionPercentage)}%";
            earningsLabel.text = $"EARNINGS  {ServingLedger.Money(ledger.TotalEarningsCents)}    TIPS  {ServingLedger.Money(ledger.TotalTipsCents)}";
            customerLabel.text = $"SERVED {ledger.CustomersServed}    LOST {ledger.CustomersLost}    INCORRECT {ledger.IncorrectServingAttempts}\n" +
                                 $"SATISFACTION {satisfaction}";
        }

        internal void ShowNotice(string message, bool incorrect)
        {
            noticeLabel.text = message;
            noticeBackground.color = incorrect ? new Color32(124, 57, 47, 241) : new Color32(34, 78, 62, 241);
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
