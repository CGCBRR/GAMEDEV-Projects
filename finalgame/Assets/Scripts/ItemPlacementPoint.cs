using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrewRush
{
    public interface IItemDeliveryReceiver
    {
        bool CanReceive(ItemDefinition item);
        bool TryReceive(ItemDefinition item);
    }

    [DisallowMultipleComponent]
    public sealed class ItemPlacementPoint : MonoBehaviour
    {
        [SerializeField] private string displayName;
        [SerializeField] private ItemDefinition[] acceptedItems = Array.Empty<ItemDefinition>();
        [SerializeField] private bool discardItems;
        [SerializeField] private Renderer indicator;
        [SerializeField] private Material idleMaterial;
        [SerializeField] private Material availableMaterial;
        [SerializeField] private Material targetedMaterial;
        [SerializeField] private Interactable interactionOwner;
        [SerializeField, Min(0f)] private float dragHoverHeight = 0.16f;
        [SerializeField] private ItemPlacementPoint supportPoint;
        [SerializeField] private ItemDefinition requiredSupportItem;
        [SerializeField] private Collider supportedDropTrigger;
        [SerializeField] private MonoBehaviour deliveryReceiver;

        private static readonly HashSet<ItemPlacementPoint> active = new();
        private DraggableItem occupant;
        private UnityEngine.Object preparationOwner;
        private ItemPreparationState? processingItemState;

        public string DisplayName => string.IsNullOrEmpty(displayName) ? gameObject.name : displayName;
        public bool DiscardsItems => discardItems;
        public DraggableItem Occupant => occupant;
        public bool IsLocked => preparationOwner != null;
        internal ItemPreparationState? ProcessingItemState => IsLocked ? processingItemState : null;
        internal Interactable InteractionOwner => interactionOwner;
        internal float DragHoverHeight => dragHoverHeight;
        internal bool IsDelivery => Receiver != null;
        internal static IEnumerable<ItemPlacementPoint> Active => active;
        private IItemDeliveryReceiver Receiver => deliveryReceiver != null ? deliveryReceiver as IItemDeliveryReceiver : null;

        public bool Accepts(ItemDefinition item)
        {
            return item != null && (discardItems || Array.IndexOf(acceptedItems, item) >= 0);
        }

        public bool CanPlace(DraggableItem item)
        {
            return isActiveAndEnabled && HasSupport() && !IsLocked && item != null && item.isActiveAndEnabled &&
                   !item.IsPlacementLocked && (occupant == item || Accepts(item.Definition)) &&
                   !transform.IsChildOf(item.transform) && (occupant == null || occupant == item) &&
                   (Receiver == null || Receiver.CanReceive(item.Definition));
        }

        public bool TryPlace(DraggableItem item)
        {
            if (!CanPlace(item))
                return false;
            var receiver = Receiver;
            if (receiver != null)
            {
                if (!receiver.TryReceive(item.Definition))
                    return false;
                item.Discard();
                return true;
            }
            if (discardItems)
            {
                item.Discard();
                return true;
            }
            if (item.Placement != this)
            {
                item.ClearPlacement();
                occupant = item;
            }
            item.Attach(this);
            return true;
        }

        internal void Release(DraggableItem item)
        {
            if (occupant == item)
                occupant = null;
        }

        internal bool TryLockForPreparation(UnityEngine.Object owner, ItemPreparationState? state = null)
        {
            if (owner == null || IsLocked || DiscardsItems || !isActiveAndEnabled || !HasItem(occupant) || !HasSupport())
                return false;
            preparationOwner = owner;
            processingItemState = state;
            return true;
        }

        internal bool HasLockedInput(UnityEngine.Object owner, ItemDefinition expected)
        {
            return owner != null && preparationOwner == owner && isActiveAndEnabled && HasItem(occupant) &&
                   occupant.Definition == expected;
        }

        internal void CommitPreparation(UnityEngine.Object owner, DraggableItem result = null)
        {
            if (owner == null || preparationOwner != owner || !HasItem(occupant))
                return;
            occupant.Discard();
            if (result != null)
            {
                occupant = result;
                result.Attach(this);
            }
        }

        internal void UnlockPreparation(UnityEngine.Object owner)
        {
            if (preparationOwner == owner)
            {
                preparationOwner = null;
                processingItemState = null;
            }
        }

        private bool HasSupport()
        {
            return requiredSupportItem == null ||
                   (supportPoint != null && supportPoint.isActiveAndEnabled && HasItem(supportPoint.Occupant) &&
                    supportPoint.Occupant.Definition == requiredSupportItem);
        }

        private void LateUpdate()
        {
            if (requiredSupportItem == null)
                return;
            bool supported = HasSupport();
            if (supportedDropTrigger != null && supportedDropTrigger.enabled != supported)
                supportedDropTrigger.enabled = supported;
            if (indicator != null && indicator.enabled != supported)
                indicator.enabled = supported;
        }

        private static bool HasItem(DraggableItem item)
        {
            return item != null && item.isActiveAndEnabled && !item.IsDragging;
        }

        internal void SetPreview(bool available, bool targeted)
        {
            Material material = targeted ? targetedMaterial : available ? availableMaterial : idleMaterial;
            if (indicator != null && material != null && indicator.sharedMaterial != material)
                indicator.sharedMaterial = material;
        }

        private void OnEnable() => active.Add(this);

        private void OnDisable()
        {
            active.Remove(this);
            SetPreview(false, false);
            if (supportedDropTrigger != null)
                supportedDropTrigger.enabled = false;
            if (requiredSupportItem != null && indicator != null)
                indicator.enabled = false;
        }
    }
}
