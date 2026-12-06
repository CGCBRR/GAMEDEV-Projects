using System;
using System.Collections.Generic;
using UnityEngine;

namespace BrewRush
{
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

        private static readonly HashSet<ItemPlacementPoint> active = new();
        private DraggableItem occupant;

        public string DisplayName => string.IsNullOrEmpty(displayName) ? gameObject.name : displayName;
        public bool DiscardsItems => discardItems;
        public DraggableItem Occupant => occupant;
        internal static IEnumerable<ItemPlacementPoint> Active => active;

        public bool Accepts(ItemDefinition item)
        {
            return item != null && (discardItems || Array.IndexOf(acceptedItems, item) >= 0);
        }

        public bool CanPlace(DraggableItem item)
        {
            return isActiveAndEnabled && item != null && item.isActiveAndEnabled && Accepts(item.Definition) &&
                   !transform.IsChildOf(item.transform) && (occupant == null || occupant == item);
        }

        public bool TryPlace(DraggableItem item)
        {
            if (!CanPlace(item))
                return false;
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
        }
    }
}
