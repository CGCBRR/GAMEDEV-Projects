using System;
using UnityEngine;

namespace BrewRush
{
    public sealed class OvenStation : PreparationStation
    {
        [Serializable]
        private struct BurnOutcome
        {
            public ItemDefinition ready;
            public ItemDefinition burnt;
        }

        [SerializeField] private BurnOutcome[] burnOutcomes = Array.Empty<BurnOutcome>();
        [SerializeField, Min(0.1f)] private float burnDelay = 5f;
        [SerializeField, Min(0f)] private float warningTime = 2f;
        [SerializeField] private Transform doorHinge;
        [SerializeField] private float openAngle = 100f;
        [SerializeField] private Renderer lightIndicator;
        [SerializeField] private Material idleLight;
        [SerializeField] private Material heatingLight;
        [SerializeField] private Material readyLight;
        [SerializeField] private Material warningLight;
        [SerializeField] private Material burntLight;

        private float readyElapsed;
        private float doorAngle;
        private DraggableItem timedFood;
        private bool warningShown;

        protected override ItemPreparationState? ActiveItemState => ItemPreparationState.Heating;

        private bool IsCloseToBurning => CompletedItem == timedFood &&
                                         readyElapsed >= Mathf.Max(0f, burnDelay - warningTime);

        private void Awake()
        {
            doorAngle = openAngle;
            RotateDoor();
        }

        public override string GetInstruction(bool isHolding)
        {
            var completed = CompletedItem;
            if (completed != null)
            {
                if (completed.PreparationState == ItemPreparationState.Burnt)
                    return "Burnt. Click and drag to remove.";
                return IsCloseToBurning ? "Almost burnt. Click and drag to remove." : "Click and drag to remove.";
            }

            var food = OutputPoint != null ? OutputPoint.Occupant : null;
            if (State != PreparationState.Processing && food != null && !food.IsDragging &&
                food.PreparationState == ItemPreparationState.Unheated && OutputPoint.Accepts(food.Definition))
                return $"[E] Heat the {food.Definition.DisplayName.ToLowerInvariant()}";
            return base.GetInstruction(isHolding);
        }

        protected override void Update()
        {
            if (Time.timeScale == 0f)
                return;
            base.Update();
            var food = CompletedItem;
            if (food != timedFood)
            {
                timedFood = food;
                readyElapsed = 0f;
                warningShown = false;
                if (food != null)
                {
                    bool burnt = food.PreparationState == ItemPreparationState.Burnt;
                    BrewFeedback.Emit(burnt ? FeedbackParticles.Smoke : FeedbackParticles.HotFood,
                        food.transform.position + Vector3.up * .09f, food.transform);
                    if (!burnt)
                        BrewFeedback.Play(FeedbackSound.Bell, .73f);
                }
            }
            else if (food != null && food.PreparationState == ItemPreparationState.Ready && !food.IsDragging)
                TickBurnTimer(food, Time.deltaTime);

            float angle = State == PreparationState.Processing ? 0f : openAngle;
            doorAngle = Mathf.MoveTowards(doorAngle, angle, 360f * Time.deltaTime);
            RotateDoor();
            UpdateIndicator();
        }

        private void TickBurnTimer(DraggableItem food, float deltaTime)
        {
            readyElapsed += deltaTime;
            if (!warningShown && IsCloseToBurning)
            {
                warningShown = true;
                BrewFeedback.Play(FeedbackSound.Warning, .68f);
                Feedback?.ShowNotice(food.Definition.Id == "heated-bread" ? "Bread is burning!" : "Croissant is burning!");
            }
            if (readyElapsed < burnDelay)
                return;

            foreach (var outcome in burnOutcomes)
            {
                if (food.Definition == outcome.ready)
                {
                    ReplaceCompletedItem(outcome.burnt);
                    return;
                }
            }
        }

        private void RotateDoor()
        {
            if (doorHinge != null)
                doorHinge.localRotation = Quaternion.Euler(doorAngle, 0f, 0f);
        }

        private void UpdateIndicator()
        {
            if (lightIndicator == null)
                return;
            var food = CompletedItem;
            Material light = idleLight;
            if (State == PreparationState.Processing)
                light = heatingLight;
            else if (food != null)
            {
                if (food.PreparationState == ItemPreparationState.Burnt)
                    light = burntLight;
                else if (IsCloseToBurning && Mathf.FloorToInt(Time.time * 5f) % 2 == 0)
                    light = warningLight;
                else
                    light = readyLight;
            }
            if (light != null && lightIndicator.sharedMaterial != light)
                lightIndicator.sharedMaterial = light;
        }
    }
}
