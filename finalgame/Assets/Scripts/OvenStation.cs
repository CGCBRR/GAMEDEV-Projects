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
        [SerializeField] private OvenStation secondRack;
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
        private bool rackHeating;
        private bool doorClosed;
        private Renderer[] warmingSurfaces = Array.Empty<Renderer>();
        private MaterialPropertyBlock warmth;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        protected override ItemPreparationState? ActiveItemState => ItemPreparationState.Heating;
        protected override PreparationStation DisplayStation =>
            secondRack != null && ((secondRack.IsHeating && !IsHeating) || State == PreparationState.Idle)
                ? secondRack : this;

        private bool IsHeating => State == PreparationState.Processing;
        private bool IsOvenHeating => IsHeating || (secondRack != null && secondRack.IsHeating);
        private bool HasUnheatedFood => OutputPoint != null && OutputPoint.Occupant is DraggableItem food &&
            food != null && !food.IsDragging && food.PreparationState == ItemPreparationState.Unheated &&
            OutputPoint.Accepts(food.Definition);
        private bool IsCloseToBurning => timedFood != null && CompletedItem == timedFood &&
                                         readyElapsed >= Mathf.Max(0f, burnDelay - warningTime);

        private void Awake()
        {
            doorAngle = openAngle;
            RotateDoor();
        }

        public override string GetInstruction(bool isHolding)
        {
            if (IsOvenHeating)
                return $"Heating food {Mathf.FloorToInt(DisplayStation.Progress * 100f)}%";
            if (HasUnheatedFood || (secondRack != null && secondRack.HasUnheatedFood))
                return "[E] Heat the loaded pastries";
            if (IsCloseToBurning || (secondRack != null && secondRack.IsCloseToBurning))
                return "Almost burnt. Click and drag to remove.";
            var first = CompletedItem;
            var second = secondRack != null ? secondRack.CompletedItem : null;
            if (first?.PreparationState == ItemPreparationState.Burnt ||
                second?.PreparationState == ItemPreparationState.Burnt)
                return "Burnt food. Click and drag to remove.";
            if (first != null || second != null)
                return "Click and drag to remove the pastries.";
            return base.GetInstruction(isHolding);
        }

        public override void Press()
        {
            if (IsOvenHeating)
                return;
            base.Press();
            if (secondRack != null)
                secondRack.Press();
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

            if (IsHeating != rackHeating)
            {
                rackHeating = IsHeating;
                if (rackHeating && OutputPoint.Occupant != null)
                    warmingSurfaces = OutputPoint.Occupant.GetComponentsInChildren<Renderer>();
                else
                    ClearWarmth();
            }
            if (rackHeating)
                ShowWarmth();
        }

        private void LateUpdate()
        {
            if (Time.timeScale == 0f || doorHinge == null)
                return;
            bool heating = IsOvenHeating;
            if (heating != doorClosed)
            {
                doorClosed = heating;
                BrewFeedback.Play(heating ? FeedbackSound.OvenClose : FeedbackSound.OvenOpen, .53f);
            }
            float angle = heating ? 0f : openAngle;
            doorAngle = Mathf.MoveTowards(doorAngle, angle, 360f * Time.deltaTime);
            RotateDoor();
            UpdateIndicator();
            if (secondRack != null)
                UpdateView();
        }

        private void ShowWarmth()
        {
            warmth ??= new MaterialPropertyBlock();
            Color toasted = new Color(1f, .65f, .37f);
            foreach (var renderer in warmingSurfaces)
            {
                if (renderer == null || !renderer.enabled || renderer.sharedMaterial == null ||
                    !renderer.sharedMaterial.HasProperty(BaseColor))
                    continue;
                renderer.GetPropertyBlock(warmth);
                Color original = renderer.sharedMaterial.GetColor(BaseColor);
                warmth.SetColor(BaseColor, Color.Lerp(original, original * toasted, Progress * .68f));
                renderer.SetPropertyBlock(warmth);
            }
        }

        private void ClearWarmth()
        {
            foreach (var renderer in warmingSurfaces)
                if (renderer != null)
                    renderer.SetPropertyBlock(null);
            warmingSurfaces = Array.Empty<Renderer>();
        }

        protected override void OnDisable()
        {
            ClearWarmth();
            rackHeating = false;
            doorClosed = false;
            base.OnDisable();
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
            var first = CompletedItem;
            var second = secondRack != null ? secondRack.CompletedItem : null;
            Material light = idleLight;
            if (IsOvenHeating)
                light = heatingLight;
            else if (first != null || second != null)
            {
                if ((IsCloseToBurning || (secondRack != null && secondRack.IsCloseToBurning)) &&
                    Mathf.FloorToInt(Time.time * 5f) % 2 == 0)
                    light = warningLight;
                else if (first?.PreparationState == ItemPreparationState.Burnt ||
                         second?.PreparationState == ItemPreparationState.Burnt)
                    light = burntLight;
                else
                    light = readyLight;
            }
            if (light != null && lightIndicator.sharedMaterial != light)
                lightIndicator.sharedMaterial = light;
        }
    }
}
