using UnityEngine;
using UnityEngine.InputSystem;

namespace Tohannic.Desktop.Player
{
    /// <summary>Keyboard and mouse first-person movement.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FPSController : MonoBehaviour
    {
        [SerializeField]
        private float _moveSpeed = 5f;

        [SerializeField]
        private float _mouseSensitivity = 0.1f;

        [SerializeField]
        private float _jumpHeight = 1.2f;

        [SerializeField]
        private float _pitchLimit = 85f;

        private CharacterController _controller;
        private Transform _camera;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _jumpAction;
        private float _pitch;
        private float _verticalSpeed;

        public bool CanUseItemControls { get; private set; }
        public bool IsManipulationMode { get; private set; }

        public void SetManipulationMode(bool enabled)
        {
            IsManipulationMode = enabled;
            CanUseItemControls = false;
            SetCursorLocked(!enabled);
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _camera = GetComponentInChildren<Camera>().transform;

            // WASD bindings use physical keys, so they also work as ZQSD on AZERTY.
            _moveAction = InputSystem.actions.FindAction("Player/Move", true);
            _lookAction = InputSystem.actions.FindAction("Player/Look", true);
            _jumpAction = InputSystem.actions.FindAction("Player/Jump", true);
        }

        private void OnEnable()
        {
            SetCursorLocked(!IsManipulationMode);
        }

        private void OnDisable()
        {
            CanUseItemControls = false;
            SetCursorLocked(false);
        }

        private void Update()
        {
            bool wasLocked = Cursor.lockState == CursorLockMode.Locked;
            if (!IsManipulationMode && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                SetCursorLocked(false);
            }
            else if (
                !IsManipulationMode
                && Cursor.lockState != CursorLockMode.Locked
                && Mouse.current?.leftButton.wasPressedThisFrame == true
            )
            {
                SetCursorLocked(true);
            }

            bool cursorLocked = !IsManipulationMode && Cursor.lockState == CursorLockMode.Locked;
            CanUseItemControls = wasLocked && cursorLocked;
            if (cursorLocked)
            {
                // Mouse delta is already measured per frame.
                Vector2 look = _lookAction.ReadValue<Vector2>() * _mouseSensitivity;
                transform.Rotate(0f, look.x, 0f);
                _pitch = Mathf.Clamp(_pitch - look.y, -_pitchLimit, _pitchLimit);
                _camera.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            Vector2 move = cursorLocked ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            Vector3 velocity = ((transform.right * move.x) + (transform.forward * move.y)) * _moveSpeed;

            if (_controller.isGrounded && _verticalSpeed < 0f)
            {
                _verticalSpeed = -2f;
            }

            if (_controller.isGrounded && cursorLocked && _jumpAction.WasPressedThisFrame())
            {
                _verticalSpeed = Mathf.Sqrt(-2f * Physics.gravity.y * _jumpHeight);
            }

            _verticalSpeed += Physics.gravity.y * Time.deltaTime;
            velocity.y = _verticalSpeed;

            CollisionFlags collisions = _controller.Move(velocity * Time.deltaTime);
            if ((collisions & CollisionFlags.Above) != 0 && _verticalSpeed > 0f)
            {
                _verticalSpeed = 0f;
            }
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
