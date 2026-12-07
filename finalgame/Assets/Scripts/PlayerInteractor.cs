using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BrewRush
{
    [DefaultExecutionOrder(20)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonController), typeof(PlayerInput))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private TMP_Text prompt;
        [SerializeField, Min(0.1f)] private float interactionDistance = 2.5f;
        [SerializeField, Min(0.1f)] private float customerInteractionDistance = 4.5f;

        private FirstPersonController controller;
        private InputAction interactAction;
        private Interactable target;
        private Interactable heldTarget;
        private string dragPrompt;

        internal Camera ViewCamera => viewCamera;
        internal float Range => interactionDistance;
        internal Ray AimRay => new Ray(viewCamera.transform.position, viewCamera.transform.forward);
        [SerializeField] private GameObject promptPlate;

        internal void HidePrompt() => ShowPrompt(null);

        private void Start()
        {
            controller = GetComponent<FirstPersonController>();
            interactAction = GetComponent<PlayerInput>().actions.FindAction("Player/Interact", true);
            ShowPrompt(null);
        }

        private void Update()
        {
            if (Time.timeScale == 0f || dragPrompt != null)
                return;
            if (!controller.HasControl)
            {
                SetTarget(null);
                return;
            }

            Tick(interactAction.WasPressedThisFrame(), interactAction.IsPressed(), Time.deltaTime);
        }

        private void OnDisable()
        {
            dragPrompt = null;
            SetTarget(null);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                SetTarget(null);
        }

        private void Tick(bool pressed, bool held, float deltaTime)
        {
            Interactable next = FindInteractionTarget(AimRay);
            if (next is DraggableItem item && item.Placement != null && IsAvailable(item.Placement.InteractionOwner))
                next = item.Placement.InteractionOwner;
            SetTarget(next);

            if (heldTarget != null && (!held || heldTarget.Mode != InteractionMode.Hold))
                StopHold();

            if (pressed && IsAvailable(target))
            {
                switch (target.Mode)
                {
                    case InteractionMode.Press:
                        target.Press();
                        break;
                    case InteractionMode.Hold when held && heldTarget == null:
                        heldTarget = target;
                        heldTarget.BeginHold();
                        break;
                }
            }

            if (IsAvailable(heldTarget) && heldTarget.Mode == InteractionMode.Hold)
                heldTarget.Hold(deltaTime);
            if (!IsAvailable(heldTarget) || heldTarget.Mode != InteractionMode.Hold)
                StopHold();

            if (IsAvailable(target))
                ShowPrompt(target.GetInstruction(heldTarget == target));
            else
                SetTarget(null);
        }

        internal Interactable FindTarget(Ray ray)
        {
            if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return null;
            var interactable = hit.collider.GetComponentInParent<Interactable>();
            return IsAvailable(interactable) ? interactable : null;
        }

        private Interactable FindInteractionTarget(Ray ray)
        {
            if (!Physics.Raycast(ray, out RaycastHit hit, Mathf.Max(interactionDistance, customerInteractionDistance),
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return null;
            if (hit.distance <= customerInteractionDistance && hit.collider.GetComponentInParent<CustomerAgent>() is CustomerAgent customer)
            {
                var service = customer.ServicePoint;
                return service != null && service.Customer == customer && service.CanServeOrder ? service : null;
            }
            if (hit.distance > interactionDistance)
                return null;
            var interactable = hit.collider.GetComponentInParent<Interactable>();
            return IsAvailable(interactable) ? interactable : null;
        }

        internal void SetDragPrompt(string instruction)
        {
            if (!isActiveAndEnabled)
                return;
            if (instruction != null && target != null)
                SetTarget(null);
            dragPrompt = instruction;
            ShowPrompt(instruction);
        }

        private static bool IsAvailable(Interactable interactable)
        {
            return interactable != null && interactable.isActiveAndEnabled && interactable.IsAvailable;
        }

        private void SetTarget(Interactable next)
        {
            if (target != next)
            {
                if (target != null)
                    target.SetHighlighted(false);
                target = next;
                if (target != null)
                    target.SetHighlighted(true);
                StopHold();
            }
            if (target == null)
                ShowPrompt(null);
        }

        private void StopHold()
        {
            var previous = heldTarget;
            heldTarget = null;
            if (previous != null)
                previous.EndHold();
        }

        private void ShowPrompt(string instruction)
        {
            if (prompt == null)
                return;
            bool show = !string.IsNullOrWhiteSpace(instruction);
            if (show && prompt.text != instruction)
                prompt.text = instruction;
            if (prompt.gameObject.activeSelf != show)
                prompt.gameObject.SetActive(show);
            if (promptPlate != null && promptPlate.activeSelf != show)
                promptPlate.SetActive(show);
        }
    }
}
