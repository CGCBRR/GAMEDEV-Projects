using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BrewRush
{
    public sealed class ServingLedger : MonoBehaviour
    {
        [SerializeField] private RecipeDefinition[] menu = Array.Empty<RecipeDefinition>();
        [SerializeField, Min(0)] private int tipCents = 100;
        [SerializeField, Range(0f, 1f)] private float tipPatienceThreshold = .70f;
        [SerializeField] private ServingHud hud;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip successSound;

        private readonly Dictionary<ItemDefinition, int> prices = new();

        public int TotalEarningsCents { get; private set; }
        public int TotalTipsCents { get; private set; }
        public int CustomersServed { get; private set; }
        public int CustomersLost { get; private set; }
        public int IncorrectServingAttempts { get; private set; }
        public int ResolvedCustomers => CustomersServed + CustomersLost;
        public float SatisfactionPercentage => ResolvedCustomers == 0 ? 0f : 100f * CustomersServed / ResolvedCustomers;
        internal bool AcceptingOrders { get; set; } = true;

        private void Awake()
        {
            foreach (var recipe in menu)
            {
                if (recipe != null && recipe.Result != null && recipe.Price > 0 &&
                    recipe.Result.PreparationState == ItemPreparationState.FinishedProduct)
                    prices[recipe.Result] = recipe.Price * 100;
            }
        }

        private void Start() => RefreshHud();

        internal bool IsMenuProduct(ItemDefinition product) => product != null && prices.ContainsKey(product);

        internal void RecordPayment(CustomerOrder order, float patienceFraction, Vector3 location)
        {
            if (!AcceptingOrders || order == null || !order.IsComplete)
                return;

            int subtotal = 0;
            for (int i = 0; i < order.Count; i++)
            {
                if (!prices.TryGetValue(order.ItemAt(i), out int price))
                    return;
                subtotal += price;
            }
            if (!order.TryResolve(true))
                return;

            int tip = patienceFraction >= tipPatienceThreshold ? tipCents : 0;
            int payment = subtotal + tip;
            TotalEarningsCents += payment;
            TotalTipsCents += tip;
            CustomersServed++;
            RefreshHud();
            if (hud != null)
            {
                hud.ShowPayment(location, payment);
                hud.ShowNotice(tip > 0 ? $"Order complete!  {Money(tip)} tip" : "Order complete!", false);
            }
            if (audioSource != null && successSound != null)
            {
                audioSource.PlayOneShot(successSound, .54f * GameSettings.EffectsVolume);
                StartCoroutine(PlayPaymentAfter(successSound.length));
            }
            else
                BrewFeedback.Play(FeedbackSound.Payment, .56f);
        }

        private IEnumerator PlayPaymentAfter(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            BrewFeedback.Play(FeedbackSound.Payment, .56f);
        }

        internal void RecordLostCustomer(CustomerOrder order, bool announce = true)
        {
            if (order == null || !order.TryResolve(false))
                return;
            CustomersLost++;
            RefreshHud();
            if (announce)
                hud?.ShowNotice("Customer left.", true);
        }

        internal void RecordIncorrectAttempt()
        {
            if (!AcceptingOrders)
                return;
            IncorrectServingAttempts++;
            BrewFeedback.Play(FeedbackSound.Incorrect, .62f);
            RefreshHud();
            if (hud != null)
                hud.ShowNotice("Incorrect order.", true);
        }

        internal void ShowNotice(string message)
        {
            if (hud != null)
                hud.ShowNotice(message, false);
        }

        private void RefreshHud()
        {
            if (hud != null)
                hud.Refresh(this);
        }

        internal static string Money(int cents) => "$" + (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);
    }
}
