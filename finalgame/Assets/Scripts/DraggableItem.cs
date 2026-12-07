using UnityEngine;

namespace BrewRush
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class DraggableItem : Interactable
    {
        [SerializeField] private ItemDefinition definition;
        [SerializeField] private Transform liquidSurface;

        private Transform returnParent;
        private Pose returnPose;

        public ItemDefinition Definition => definition;
        public ItemPlacementPoint Placement { get; private set; }
        public ItemPreparationState PreparationState => Placement?.ProcessingItemState ?? definition.PreparationState;
        public bool IsDragging { get; private set; }
        public override InteractionMode Mode => InteractionMode.InstructionOnly;
        public override bool IsAvailable => definition != null && !IsDragging;
        internal bool IsPlacementLocked => Placement != null && Placement.IsLocked;
        internal BoxCollider Body { get; private set; }
        internal Transform LiquidSurface => liquidSurface;

        private void Awake()
        {
            Body = GetComponent<BoxCollider>();
        }

        public override string GetInstruction(bool isHolding) => $"Hold [LMB] to drag {definition.DisplayName}";

        internal bool BeginDrag()
        {
            if (!isActiveAndEnabled || !IsAvailable || IsPlacementLocked)
                return false;

            returnParent = transform.parent;
            returnPose = new Pose(transform.position, transform.rotation);
            IsDragging = true;
            transform.SetParent(null, true);
            Body.enabled = false;
            return true;
        }

        internal void EndDrag(bool placed)
        {
            if (!IsDragging)
                return;
            if (!placed)
            {
                if (Placement != null && Placement.isActiveAndEnabled)
                    Attach(Placement);
                else
                {
                    ClearPlacement();
                    Transform parent = returnParent != null && returnParent.gameObject.activeInHierarchy
                        ? returnParent : null;
                    transform.SetParent(parent, true);
                    transform.SetPositionAndRotation(returnPose.position, returnPose.rotation);
                }
            }
            returnParent = null;
            IsDragging = false;
            Body.enabled = true;
        }

        internal void Attach(ItemPlacementPoint placement)
        {
            Placement = placement;
            transform.SetParent(placement.transform, true);
            transform.SetPositionAndRotation(placement.transform.position, placement.transform.rotation);
        }

        internal void Discard()
        {
            ClearPlacement();
            IsDragging = false;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        internal void ClearPlacement()
        {
            if (Placement != null)
                Placement.Release(this);
            Placement = null;
        }

        private void OnDestroy()
        {
            ClearPlacement();
        }
    }
}
