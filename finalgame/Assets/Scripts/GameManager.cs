using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BrewRush
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        public enum ShiftState { Introduction, Working, Results }

        [Serializable]
        private sealed class Difficulty
        {
            public string label;
            [Min(1f)] public float seconds;
            [Range(1, 3)] public int capacity;
            [Min(.1f)] public float patience;
            [Min(.1f)] public float arrivalInterval;
            [Range(0f, 1f)] public float twoItemChance;
        }

        [SerializeField] private Difficulty[] phases =
        {
            new() { label = "Opening Hours", seconds = 120, capacity = 1, patience = 65, arrivalInterval = 12 },
            new() { label = "Busy Hours", seconds = 120, capacity = 2, patience = 60, arrivalInterval = 8, twoItemChance = .45f },
            new() { label = "Rush Hour", seconds = 120, capacity = 3, patience = 50, arrivalInterval = 5, twoItemChance = .80f }
        };
        [SerializeField] private CustomerQueue queue;
        [SerializeField] private ServingLedger ledger;
        [SerializeField] private Behaviour[] gameplayControls;
        [SerializeField] private Behaviour[] stationsAndDispensers;
        [SerializeField] private GameObject intro;
        [SerializeField] private GameObject results;
        [SerializeField] private GameObject timerPanel;
        [SerializeField] private GameObject crosshair;
        [SerializeField] private TMP_Text timer;
        [SerializeField] private TMP_Text phase;
        [SerializeField] private TMP_Text summary;

        public ShiftState State { get; private set; }
        public float RemainingSeconds { get; private set; }
        private int phaseIndex;
        private float phaseRemaining;
        private float untilArrival;
        private int displayedSeconds = -1;

        private void Awake()
        {
            ledger.AcceptingOrders = false;
            EnableAll(gameplayControls, false);
            EnableAll(stationsAndDispensers, false);
            crosshair.SetActive(false);
            timerPanel.SetActive(false);
            intro.SetActive(true);
            results.SetActive(false);
        }

        private void Update()
        {
            if (State == ShiftState.Working)
                Advance(Time.deltaTime);
            else if (Keyboard.current?.enterKey.wasPressedThisFrame == true ||
                     Keyboard.current?.numpadEnterKey.wasPressedThisFrame == true ||
                     Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                if (State == ShiftState.Introduction)
                    BeginShift();
                else
                    RestartShift();
            }
        }

        public void BeginShift()
        {
            if (State != ShiftState.Introduction || phases.Length == 0)
                return;

            foreach (var difficulty in phases)
                RemainingSeconds += Mathf.Max(1f, difficulty.seconds);
            State = ShiftState.Working;
            phaseRemaining = Mathf.Max(1f, phases[0].seconds);
            phase.text = phases[0].label;
            untilArrival = 1f;
            ledger.AcceptingOrders = true;
            intro.SetActive(false);
            timerPanel.SetActive(true);
            crosshair.SetActive(true);
            EnableAll(gameplayControls, true);
            EnableAll(stationsAndDispensers, true);
            UpdateTimer();
        }

        private void Advance(float seconds)
        {
            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - seconds);
            UpdateTimer();
            if (RemainingSeconds <= 0f)
            {
                EndShift();
                return;
            }

            phaseRemaining -= seconds;
            while (phaseRemaining <= 0f && phaseIndex + 1 < phases.Length)
            {
                phaseIndex++;
                phaseRemaining += Mathf.Max(1f, phases[phaseIndex].seconds);
                phase.text = phases[phaseIndex].label;
                untilArrival = Mathf.Min(untilArrival, phases[phaseIndex].arrivalInterval);
                ledger.ShowNotice($"{phase.text} has started!");
            }

            var current = phases[phaseIndex];
            untilArrival -= seconds;
            if (untilArrival <= 0f && queue.TrySpawn(current.capacity, current.patience, current.twoItemChance))
                untilArrival = Mathf.Max(.1f, current.arrivalInterval);
        }

        private void EndShift()
        {
            State = ShiftState.Results;
            ledger.AcceptingOrders = false;
            EnableAll(gameplayControls, false);
            EnableAll(stationsAndDispensers, false);
            queue.Close(ledger);
            crosshair.SetActive(false);
            phase.text = "Shift complete";
            summary.text = $"Earnings   {ServingLedger.Money(ledger.TotalEarningsCents)}\n" +
                           $"Tips included   {ServingLedger.Money(ledger.TotalTipsCents)}\n" +
                           $"Orders completed   {ledger.CustomersServed}\n" +
                           $"Customers unserved   {ledger.CustomersLost}\n" +
                           $"Incorrect attempts   {ledger.IncorrectServingAttempts}\n" +
                           $"Satisfaction   {ledger.SatisfactionPercentage:0.#}%";
            results.SetActive(true);
        }

        public void RestartShift()
        {
            if (State == ShiftState.Results)
                SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        private void UpdateTimer()
        {
            int seconds = Mathf.CeilToInt(RemainingSeconds);
            if (seconds == displayedSeconds)
                return;
            displayedSeconds = seconds;
            timer.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }

        private static void EnableAll(Behaviour[] behaviours, bool enabled)
        {
            foreach (var behaviour in behaviours)
                behaviour.enabled = enabled;
        }
    }
}
