using UnityEngine;
using UnityEngine.InputSystem;

namespace BrewRush
{
    [DefaultExecutionOrder(10)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonController), typeof(PlayerInteractor))]
    public sealed class PlayerItemDrag : MonoBehaviour
    {
        private const float HoverHeight = 0.16f;
        private const float Skin = 0.004f;
        private const float SnapTolerance = 0.018f;

        private FirstPersonController controller;
        private PlayerInteractor interactor;
        private DraggableItem heldItem;
        private Mouse dragMouse;
        private float dragDepth;
        private Vector3 grabOffset;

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

            if (heldItem == null || !heldItem.isActiveAndEnabled || !controller.isActiveAndEnabled ||
                !interactor.isActiveAndEnabled || !dragMouse.added || !Application.isFocused ||
                Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                Finish(null);
                return;
            }

            Vector2 cursor = dragMouse.position.ReadValue();
            bool cursorInView = interactor.ViewCamera.pixelRect.Contains(cursor);
            var pointer = interactor.ViewCamera.ScreenPointToRay(cursor);
            pointer.origin = interactor.ViewCamera.transform.position;
            ItemPlacementPoint target = cursorInView ? MoveWithPointer(pointer) : null;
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
            dragDepth = Mathf.Clamp(Vector3.Dot(item.transform.position - aim.origin, aim.direction),
                0.2f, interactor.Range);
            grabOffset = item.transform.position - aim.GetPoint(dragDepth);
            controller.SetDragging(true);
            BrewFeedback.Play(FeedbackSound.Pickup, .72f);
            mouse.WarpCursorPosition(interactor.ViewCamera.pixelRect.center);
            PreviewTargets(null);
        }

        private ItemPlacementPoint MoveWithPointer(Ray pointer)
        {
            float depth = dragDepth;
            if (Physics.Raycast(pointer, out RaycastHit hit, interactor.Range, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                depth = Mathf.Min(depth, Mathf.Max(0.16f, hit.distance - HalfExtents(heldItem).magnitude));

            if (Physics.Raycast(pointer, out hit, interactor.Range, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Collide) &&
                hit.collider.TryGetComponent(out ItemPlacementPoint point) && point.CanPlace(heldItem) &&
                FitsAt(heldItem, point.transform.position, point.transform.rotation))
            {
                Vector3 hover = point.transform.position + Vector3.up * point.DragHoverHeight;
                MoveSafely(heldItem, hover);
                if (Vector3.Distance(heldItem.transform.position, hover) <= SnapTolerance)
                    return point;
            }
            MoveSafely(heldItem, pointer.GetPoint(depth) + grabOffset + Vector3.up * HoverHeight);
            return null;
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
                if (placed && !target.DiscardsItems)
                {
                    BrewFeedback.Play(FeedbackSound.Place, .70f);
                    BrewFeedback.Emit(FeedbackParticles.Snap, target.transform.position + Vector3.up * .028f);
                }
                Physics.SyncTransforms();
            }
            foreach (var point in ItemPlacementPoint.Active)
                point.SetPreview(false, false);
            if (interactor != null)
                interactor.SetDragPrompt(null);
            if (controller != null)
                controller.SetDragging(false);
        }

        internal static bool TryDrop(DraggableItem item, ItemPlacementPoint target)
        {
            if (target == null || !target.CanPlace(item) ||
                !FitsAt(item, target.transform.position, target.transform.rotation))
                return false;
            Vector3 snapPosition = target.transform.position;
            MoveSafely(item, snapPosition);
            return Vector3.Distance(item.transform.position, snapPosition) <= Skin && target.TryPlace(item);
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

            string instruction = "Drag to a highlighted spot  •  [Esc] Cancel";
            if (target != null)
            {
                if (target.DiscardsItems)
                    instruction = $"Release to discard {heldItem.Definition.DisplayName}";
                else
                    instruction = $"Release to place at {target.DisplayName}";
            }
            interactor.SetDragPrompt(instruction);
        }

        internal static void MoveSafely(DraggableItem item, Vector3 destination)
        {
            Transform body = item.transform;
            Vector3 delta = destination - body.position;
            float distance = delta.magnitude;
            if (distance <= Mathf.Epsilon)
                return;
            Vector3 direction = delta / distance;
            if (Physics.BoxCast(body.TransformPoint(item.Body.center), HalfExtents(item), direction,
                    out RaycastHit hit, body.rotation, distance + Skin, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                distance = Mathf.Clamp(hit.distance - Skin, 0f, distance);
            body.position += direction * distance;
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
