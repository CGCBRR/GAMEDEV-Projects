using System;
using UnityEngine;

namespace BrewRush
{
    public enum PreparationState
    {
        Idle,
        Processing,
        Completed
    }

    public class PreparationStation : Interactable
    {
        [SerializeField] private ItemPlacementPoint[] slots = Array.Empty<ItemPlacementPoint>();
        [SerializeField] private RecipeDefinition[] recipes = Array.Empty<RecipeDefinition>();
        [SerializeField, Min(0)] private int outputSlot;
        [SerializeField, Min(0.1f)] private float duration = 2f;
        [SerializeField] private bool holdToPrepare;
        [SerializeField] private bool startOnPlacement;
        [SerializeField] private string startInstruction;
        [SerializeField] private string processingInstruction;
        [SerializeField] private string[] loadInstructions = Array.Empty<string>();
        [SerializeField] private PreparationStationView view;
        [SerializeField] private ServingLedger feedback;
        [SerializeField] private string completionNotice;

        private RecipeDefinition activeRecipe;
        private DraggableItem completedItem;
        private float elapsed;

        public PreparationState State { get; private set; }
        public float Progress => Mathf.Clamp01(elapsed / Mathf.Max(0.1f, duration));
        public override InteractionMode Mode => startOnPlacement ? InteractionMode.InstructionOnly :
            holdToPrepare ? InteractionMode.Hold : InteractionMode.Press;
        protected virtual ItemPreparationState? ActiveItemState => null;
        protected virtual PreparationStation DisplayStation => this;
        protected ItemPlacementPoint OutputPoint => outputSlot >= 0 && outputSlot < slots.Length ? slots[outputSlot] : null;
        protected DraggableItem CompletedItem => HasCompletedItem() ? completedItem : null;
        protected ServingLedger Feedback => feedback;

        public override string GetInstruction(bool isHolding)
        {
            if (State == PreparationState.Processing)
                return $"{processingInstruction} {Mathf.FloorToInt(Progress * 100f)}%";
            if (HasCompletedItem())
                return $"{completedItem.Definition.DisplayName} ready. Hold [LMB] to remove.";
            if (FindRecipe() != null)
                return startInstruction;

            for (int i = 0; i < slots.Length; i++)
            {
                if (!HasAcceptedInput(slots[i]) && i < loadInstructions.Length)
                    return loadInstructions[i];
            }
            return loadInstructions.Length > 0 ? loadInstructions[0] : string.Empty;
        }

        public override void Press()
        {
            if (Mode == InteractionMode.Press)
                TryStart();
        }

        public override void BeginHold()
        {
            if (Mode == InteractionMode.Hold)
                TryStart();
        }

        public override void Hold(float deltaTime)
        {
            if (holdToPrepare)
                Advance(deltaTime);
        }

        public override void EndHold()
        {
            if (holdToPrepare && State == PreparationState.Processing)
                ResetStation();
        }

        private void OnEnable() => UpdateView();

        protected override void OnDisable()
        {
            if (State == PreparationState.Processing)
                ResetStation();
            if (view != null)
                view.Show(PreparationState.Idle, 0f);
            base.OnDisable();
        }

        protected virtual void Update()
        {
            if (Time.timeScale == 0f)
                return;
            if (State == PreparationState.Completed && !HasCompletedItem())
                ResetStation();
            if (State == PreparationState.Processing)
            {
                if (!InputsStillLocked())
                    ResetStation();
                else if (!holdToPrepare)
                    Advance(Time.deltaTime);
            }
            else if (startOnPlacement)
                TryStart();
        }

        private void TryStart()
        {
            if (!isActiveAndEnabled || State == PreparationState.Processing || HasCompletedItem())
                return;
            RecipeDefinition recipe = FindRecipe();
            if (recipe == null)
                return;

            foreach (var slot in slots)
            {
                if (!slot.TryLockForPreparation(this, ActiveItemState))
                {
                    UnlockSlots();
                    return;
                }
            }
            activeRecipe = recipe;
            completedItem = null;
            elapsed = 0f;
            State = PreparationState.Processing;
            UpdateView();
        }

        private RecipeDefinition FindRecipe()
        {
            if (outputSlot < 0 || outputSlot >= slots.Length)
                return null;
            foreach (var recipe in recipes)
            {
                if (recipe == null || recipe.Result == null || recipe.Result.Prefab == null ||
                    recipe.Result.Prefab.Definition != recipe.Result || recipe.Ingredients.Count != slots.Length)
                    continue;

                bool matches = true;
                for (int i = 0; i < slots.Length; i++)
                {
                    var ingredient = recipe.Ingredients[i];
                    if (!HasAcceptedInput(slots[i]) || slots[i].Occupant.Definition != ingredient.Item ||
                        slots[i].IsLocked || ingredient.Quantity != 1)
                    {
                        matches = false;
                        break;
                    }
                }
                if (matches)
                    return recipe;
            }
            return null;
        }

        private static bool HasAcceptedInput(ItemPlacementPoint slot)
        {
            return slot != null && slot.isActiveAndEnabled && !slot.DiscardsItems && slot.Occupant != null &&
                   slot.Occupant.isActiveAndEnabled && !slot.Occupant.IsDragging && slot.Accepts(slot.Occupant.Definition);
        }

        private bool InputsStillLocked()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null || !slots[i].HasLockedInput(this, activeRecipe.Ingredients[i].Item))
                    return false;
            }
            return true;
        }

        private void Advance(float deltaTime)
        {
            if (State != PreparationState.Processing || deltaTime <= 0f)
                return;
            if (!InputsStillLocked())
            {
                ResetStation();
                return;
            }

            elapsed = Mathf.Min(elapsed + deltaTime, duration);
            if (elapsed < duration)
            {
                UpdateView();
                return;
            }

            var output = slots[outputSlot];
            completedItem = Instantiate(activeRecipe.Result.Prefab, output.transform.position, output.transform.rotation);
            for (int i = 0; i < slots.Length; i++)
                slots[i].CommitPreparation(this, i == outputSlot ? completedItem : null);
            UnlockSlots();
            activeRecipe = null;
            State = PreparationState.Completed;
            UpdateView();
            if (!string.IsNullOrEmpty(completionNotice))
                feedback?.ShowNotice(completionNotice);
        }

        private bool HasCompletedItem()
        {
            return completedItem != null && OutputPoint != null && OutputPoint.Occupant == completedItem;
        }

        protected void ReplaceCompletedItem(ItemDefinition replacement)
        {
            var point = OutputPoint;
            if (!HasCompletedItem() || replacement == null || replacement.Prefab == null ||
                replacement.Prefab.Definition != replacement || !point.TryLockForPreparation(this))
                return;

            try
            {
                var item = Instantiate(replacement.Prefab, point.transform.position, point.transform.rotation);
                point.CommitPreparation(this, item);
                completedItem = item;
            }
            finally
            {
                point.UnlockPreparation(this);
            }
        }

        private void ResetStation()
        {
            UnlockSlots();
            activeRecipe = null;
            completedItem = null;
            elapsed = 0f;
            State = PreparationState.Idle;
            UpdateView();
        }

        private void UnlockSlots()
        {
            foreach (var slot in slots)
            {
                if (slot != null)
                    slot.UnlockPreparation(this);
            }
        }

        protected void UpdateView()
        {
            if (view != null)
            {
                var station = DisplayStation;
                view.Show(station.State, station.Progress, station.OutputPoint?.Occupant);
            }
        }
    }
}
