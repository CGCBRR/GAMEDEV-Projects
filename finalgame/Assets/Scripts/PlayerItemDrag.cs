using UnityEngine;
using UnityEngine.InputSystem;

namespace BrewRush
{
    [DefaultExecutionOrder(10)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonController), typeof(PlayerInteractor))]
    public sealed class PlayerItemDrag : MonoBehaviour
    {
        private const float MinimumHoldDistance = .60f;
        private const float MaximumHoldDistance = .95f;
        private const float HoldBelowAim = .14f;
        private const float FollowSpeed = 24f;
        private const float Skin = 0.004f;
        private const float SnapTolerance = 0.018f;

        private FirstPersonController controller;
        private PlayerInteractor interactor;
        private DraggableItem heldItem;
        private Mouse dragMouse;
        private float dragDepth;
        private readonly RaycastHit[] dropHits = new RaycastHit[24];

        private void Awake()
        {
            controller = GetComponent<FirstPersonController>();
            interactor = GetComponent<PlayerInteractor>();
        }

        private void Update()
        {
            if (dragMouse == null)
            {
                Mouse mouse = Mouse.current;
                if (controller.CanStartDrag && interactor.isActiveAndEnabled && mouse?.leftButton.wasPressedThisFrame == true)
                    TryPickUp(mouse);
                return;
            }

            if (heldItem == null || !heldItem.isActiveAndEnabled || !controller.HasControl ||
                !interactor.isActiveAndEnabled || !dragMouse.added || !Application.isFocused ||
                Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                Finish(null);
                return;
            }

            ItemPlacementPoint target = FollowAim(interactor.AimRay);
            if (dragMouse.leftButton.wasReleasedThisFrame || !dragMouse.leftButton.isPressed)
                Finish(target);
            else
                PreviewTargets(target);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && dragMouse != null)
                Finish(null);
        }

        private void OnDisable()
        {
            if (dragMouse != null)
                Finish(null);
        }

        private void TryPickUp(Mouse mouse)
        {
            Ray aim = interactor.AimRay;
            if (heldItem != null || interactor.FindTarget(aim) is not DraggableItem item || !item.BeginDrag())
                return;

            heldItem = item;
            dragMouse = mouse;
            Vector3 bodyCenter = item.transform.TransformPoint(item.Body.center);
            dragDepth = Mathf.Clamp(Vector3.Dot(bodyCenter - aim.origin, aim.direction),
                MinimumHoldDistance, MaximumHoldDistance);
            BrewFeedback.Play(FeedbackSound.Pickup, .72f);
            PreviewTargets(FollowAim(aim));
        }

        private ItemPlacementPoint FollowAim(Ray aim)
        {
            Transform body = heldItem.transform;
            float blend = 1f - Mathf.Exp(-FollowSpeed * Time.deltaTime);

            ItemPlacementPoint point = FindDropTarget(aim);
            if (point != null)
            {
                Vector3 hover = point.transform.position + Vector3.up * point.DragHoverHeight;
                if (Vector3.Distance(body.position, hover) > SnapTolerance)
                    body.position = Vector3.Lerp(body.position, hover, blend);
                return point;
            }

            Vector3 centerOffset = body.TransformVector(heldItem.Body.center);
            Vector3 destination = aim.GetPoint(dragDepth) - interactor.ViewCamera.transform.up * HoldBelowAim - centerOffset;
            body.position = Vector3.Lerp(body.position, destination, blend);
            return null;
        }

        private ItemPlacementPoint FindDropTarget(Ray aim)
        {
            int count = Physics.RaycastNonAlloc(aim, dropHits, interactor.Range, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);
            RaycastHit[] hits = dropHits;
            if (count == dropHits.Length)
            {
                hits = Physics.RaycastAll(aim, interactor.Range, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Collide);
                count = hits.Length;
            }

            ItemPlacementPoint best = null;
            float targetDistance = float.PositiveInfinity;
            float obstructionDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider collider = hits[i].collider;
                float distance = hits[i].distance;
                if (!collider.isTrigger)
                {
                    if (collider.GetComponentInParent<DraggableItem>() == null)
                        obstructionDistance = Mathf.Min(obstructionDistance, distance);
                    continue;
                }
                if (distance >= targetDistance || !collider.TryGetComponent(out ItemPlacementPoint point) ||
                    !point.CanPlace(heldItem) || !FitsAt(heldItem, point.transform.position, point.transform.rotation))
                    continue;

                best = point;
                targetDistance = distance;
            }
            return targetDistance <= obstructionDistance ? best : null;
        }

        private void Finish(ItemPlacementPoint target)
        {
            var item = heldItem;
            heldItem = null;
            dragMouse = null;
            if (item != null)
            {
                bool placed = TryDrop(item, target);
                if (item != null && item.IsDragging)
                    item.EndDrag(placed);
                if (placed && target.DiscardsItems)
                    BrewFeedback.Play(FeedbackSound.Discard, .56f);
                else if (placed)
                {
                    BrewFeedback.Play(PlacementSound(item.Definition, target), .70f);
                    BrewFeedback.Emit(FeedbackParticles.Snap, target.transform.position + Vector3.up * .028f);
                }
                Physics.SyncTransforms();
            }
            foreach (var point in ItemPlacementPoint.Active)
                point.SetPreview(false, false);
            if (interactor != null)
                interactor.SetDragPrompt(null);
        }

        private static FeedbackSound PlacementSound(ItemDefinition definition, ItemPlacementPoint target)
        {
            if (definition.Id == "coffee-beans" && target.InteractionOwner is PreparationStation)
                return FeedbackSound.BeansPour;
            if (definition.Id == "empty-plate")
                return FeedbackSound.PlatePlace;
            if (definition.PreparationState is ItemPreparationState.Unheated or ItemPreparationState.Ready or ItemPreparationState.Burnt)
                return FeedbackSound.FoodPlace;
            return FeedbackSound.Place;
        }

        internal static bool TryDrop(DraggableItem item, ItemPlacementPoint target)
        {
            if (target == null || !target.CanPlace(item) ||
                !FitsAt(item, target.transform.position, target.transform.rotation))
                return false;
            return target.TryPlace(item);
        }

        private void PreviewTargets(ItemPlacementPoint target)
        {
            Vector3 cameraPosition = interactor.ViewCamera.transform.position;
            float rangeSquared = interactor.Range * interactor.Range;
            foreach (var point in ItemPlacementPoint.Active)
            {
                bool available = point.CanPlace(heldItem) &&
                                 (point.transform.position - cameraPosition).sqrMagnitude <= rangeSquared &&
                                 FitsAt(heldItem, point.transform.position, point.transform.rotation);
                point.SetPreview(available, point == target);
            }

            string instruction = "Aim at a highlighted spot and release [LMB]";
            if (target != null)
            {
                if (target.DiscardsItems)
                    instruction = $"Release to discard {heldItem.Definition.DisplayName}";
                else
                    instruction = $"Release to place at {target.DisplayName}";
            }
            interactor.SetDragPrompt(instruction);
        }

        private static bool FitsAt(DraggableItem item, Vector3 position, Quaternion rotation)
        {
            Vector3 center = position + rotation * Vector3.Scale(item.Body.center, item.transform.lossyScale);
            return !Physics.CheckBox(center, HalfExtents(item), rotation, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
        }

        private static Vector3 HalfExtents(DraggableItem item)
        {
            Vector3 scale = item.transform.lossyScale;
            scale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            Vector3 extent = Vector3.Scale(item.Body.size * 0.5f, scale);
            return Vector3.Max(extent - Vector3.one * Skin * 0.5f, Vector3.one * 0.001f);
        }
    }
}
