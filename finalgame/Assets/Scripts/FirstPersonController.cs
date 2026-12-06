using UnityEngine;
using UnityEngine.InputSystem;

namespace BrewRush
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController), typeof(PlayerInput))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private Transform view;
        [SerializeField, Min(0.1f)] private float moveSpeed = 3.2f;
        [SerializeField, Min(0.1f)] private float acceleration = 18f;
        [SerializeField, Min(0.01f)] private float mouseSensitivity = 0.10f;
        [SerializeField, Range(10f, 89f)] private float pitchLimit = 80f;

        private CharacterController character;
        private InputAction moveAction;
        private InputAction lookAction;
        private Vector2 moveVelocity;
        private float verticalSpeed;
        private float pitch;
        private bool wantsCursorLock;
        private bool isDragging;
        private int cursorCapturedFrame = -1;

        public bool HasControl => isActiveAndEnabled && !isDragging && Application.isFocused &&
                                  Cursor.lockState == CursorLockMode.Locked;
        internal bool CanStartDrag => HasControl && cursorCapturedFrame != Time.frameCount;

        private void Awake()
        {
            character = GetComponent<CharacterController>();
            pitch = Mathf.DeltaAngle(0f, view.localEulerAngles.x);
        }

        private void OnEnable()
        {
            wantsCursorLock = true;
            if (Application.isFocused)
                SetCursorLock(true);
        }

        private void Start()
        {
            var actions = GetComponent<PlayerInput>().actions;
            moveAction = actions.FindAction("Player/Move", true);
            lookAction = actions.FindAction("Player/Look", true);
        }

        private void Update()
        {
            if (!Application.isFocused)
                return;
            if (isDragging)
            {
                Move(moveAction.ReadValue<Vector2>(), Time.deltaTime);
                return;
            }

            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                wantsCursorLock = false;
                SetCursorLock(false);
            }
            else if (!HasControl && Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                wantsCursorLock = true;
                SetCursorLock(true);
                return;
            }

            if (HasControl)
                Look(lookAction.ReadValue<Vector2>());

            Move(HasControl ? moveAction.ReadValue<Vector2>() : Vector2.zero, Time.deltaTime);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            moveVelocity = Vector2.zero;
            if (isActiveAndEnabled)
                SetCursorLock(hasFocus && wantsCursorLock && !isDragging);
        }

        internal void SetDragging(bool active)
        {
            isDragging = active;
            moveVelocity = Vector2.zero;
            SetCursorLock(!active && isActiveAndEnabled && Application.isFocused && wantsCursorLock);
        }

        private void OnDisable()
        {
            moveVelocity = Vector2.zero;
            verticalSpeed = 0f;
            SetCursorLock(false);
        }

        private void Look(Vector2 delta)
        {
            pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, -pitchLimit, pitchLimit);
            view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            transform.Rotate(0f, delta.x * mouseSensitivity, 0f, Space.Self);
        }

        private void Move(Vector2 direction, float deltaTime)
        {
            var desired = Vector2.ClampMagnitude(direction, 1f) * moveSpeed;
            moveVelocity = Vector2.MoveTowards(moveVelocity, desired, acceleration * deltaTime);
            if (character.isGrounded && verticalSpeed < 0f)
                verticalSpeed = -2f;
            verticalSpeed += Physics.gravity.y * deltaTime;

            Vector3 velocity = (transform.right * moveVelocity.x) + (transform.forward * moveVelocity.y);
            velocity.y = verticalSpeed;
            character.Move(velocity * deltaTime);
        }

        private void SetCursorLock(bool locked)
        {
            if (locked && Cursor.lockState != CursorLockMode.Locked)
                cursorCapturedFrame = Time.frameCount;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
