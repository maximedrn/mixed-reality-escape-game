using RoomGeneration.Items;
using RoomGeneration.Items.Interactions;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tohannic.Desktop.Player
{
    [RequireComponent(typeof(FPSController))]
    public sealed class DesktopItemController : MonoBehaviour
    {
        [SerializeField]
        private float _grabDistance = 2.5f;

        [SerializeField]
        private float _throwSpeed = 8f;

        [SerializeField]
        private Vector3 _handOffset = new(0.42f, -0.38f, 0.85f);

        [SerializeField]
        private float _translationPerPixel = 0.0025f;

        [SerializeField]
        private float _rotationPerPixel = 0.5f;

        [SerializeField]
        private float _depthStep = 0.1f;

        private FPSController _fps;
        private Camera _camera;
        private ItemGrabber _leftHand;
        private ItemGrabber _rightHand;
        private ItemGrabber _activeHand;
        private ItemGrabber _normalActiveHand;
        private InputAction _interact;
        private InputAction _throw;
        private InputAction _switchHand;
        private InputAction _toggleManipulation;
        private Mouse _manipulationMouse;
        private bool _freeLeft;
        private bool _freeRight;

        private ItemManipulator ActiveManipulator => _activeHand.GetComponent<ItemManipulator>();

        private void Awake()
        {
            _fps = GetComponent<FPSController>();
            _camera = GetComponentInChildren<Camera>();
            Collider[] playerColliders = GetComponentsInChildren<Collider>();
            _leftHand = CreateHand(
                "Left Hand",
                new Vector3(-_handOffset.x, _handOffset.y, _handOffset.z),
                playerColliders
            );
            _rightHand = CreateHand("Right Hand", _handOffset, playerColliders);
            _activeHand = _rightHand;

            _interact = InputSystem.actions.FindAction("Player/Interact", true);
            _throw = InputSystem.actions.FindAction("Player/Attack", true);
            _switchHand = InputSystem.actions.FindAction("Player/SwitchHand", true);
            _toggleManipulation = InputSystem.actions.FindAction("Player/ToggleManipulation", true);
        }

        private ItemGrabber CreateHand(string name, Vector3 position, Collider[] playerColliders)
        {
            var hand = new GameObject(name);
            hand.transform.SetParent(_camera.transform, false);
            hand.transform.localPosition = position;
            var grabber = hand.AddComponent<ItemGrabber>();
            grabber.Initialize(playerColliders);
            hand.AddComponent<ItemManipulator>();
            return grabber;
        }

        private void OnEnable() => InputSystem.onDeviceChange += OnDeviceChange;

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            // A reset can report a button release even though the player never released it.
            if (device == _manipulationMouse && change is InputDeviceChange.SoftReset or InputDeviceChange.HardReset)
            {
                EndManipulation(ActiveManipulator, allowReattachment: false);
            }
        }

        private void EndManipulation(ItemManipulator manipulator, bool allowReattachment)
        {
            _manipulationMouse = null;
            manipulator.End(allowReattachment);
        }

        private void LateUpdate()
        {
            if (_toggleManipulation.WasPressedThisFrame())
            {
                EndManipulation(ActiveManipulator, allowReattachment: false);
                bool enteringManipulation = !_fps.IsManipulationMode;
                if (enteringManipulation)
                {
                    _normalActiveHand = _activeHand;
                    ItemGrabber otherHand = _activeHand == _leftHand ? _rightHand : _leftHand;
                    if (_activeHand.HeldItem && !otherHand.HeldItem)
                    {
                        _activeHand = otherHand;
                    }
                }
                else
                {
                    _activeHand = _normalActiveHand;
                }

                _fps.SetManipulationMode(enteringManipulation);
                InteractionGlow.SetPointsVisible(enteringManipulation);
                return;
            }

            if (_fps.IsManipulationMode)
            {
                UpdateManipulation();
            }
            else if (_fps.CanUseItemControls)
            {
                UpdateNormal();
            }
        }

        private void UpdateNormal()
        {
            if (_switchHand.WasPressedThisFrame())
            {
                _activeHand = _activeHand == _leftHand ? _rightHand : _leftHand;
            }

            if (_interact.WasPressedThisFrame())
            {
                if (_activeHand.HeldItem)
                {
                    _activeHand.Release();
                }
                else
                {
                    _activeHand.TryGrab(FindTarget(), snapToPoint: true);
                }
            }
            else if (_throw.WasPressedThisFrame())
            {
                _activeHand.Release(_camera.transform.forward * _throwSpeed);
            }
        }

        private void UpdateManipulation()
        {
            if (_switchHand.WasPressedThisFrame() && !ActiveManipulator.IsInteracting)
            {
                _activeHand = _activeHand == _leftHand ? _rightHand : _leftHand;
            }

            ItemManipulator manipulator = ActiveManipulator;
            Mouse mouse = manipulator.IsInteracting ? (_manipulationMouse ??= Mouse.current) : Mouse.current;
            if (mouse == null || !mouse.added || !mouse.enabled)
            {
                EndManipulation(manipulator, allowReattachment: false);
                return;
            }

            bool left = mouse.leftButton.isPressed;
            bool right = mouse.rightButton.isPressed;
            bool released = mouse.leftButton.wasReleasedThisFrame | mouse.rightButton.wasReleasedThisFrame;
            if (!manipulator.IsInteracting)
            {
                bool leftPressed = mouse.leftButton.wasPressedThisFrame;
                bool rightPressed = mouse.rightButton.wasPressedThisFrame;
                InteractionPoint candidate =
                    leftPressed || rightPressed ? FindInteractionPoint(mouse.position.ReadValue()) : null;
                if (!candidate)
                {
                    return;
                }

                bool free = candidate.Primitive == InteractionPrimitive.Free;
                if (
                    (free ? (leftPressed && left) || (rightPressed && right) : leftPressed)
                    && manipulator.TryBegin(candidate)
                )
                {
                    _manipulationMouse = mouse;
                    _freeLeft = left;
                    _freeRight = right;
                    if (!free && !left)
                    {
                        EndManipulation(manipulator, allowReattachment: false);
                    }
                }

                return;
            }

            InteractionPoint point = manipulator.ActivePoint;
            Vector2 delta = mouse.delta.ReadValue();
            if (point.Primitive == InteractionPrimitive.Free)
            {
                bool holding = left || right;
                if (holding || released)
                {
                    MoveFree(
                        manipulator,
                        delta,
                        mouse.scroll.ReadValue().y,
                        holding ? left : _freeLeft,
                        holding ? right : _freeRight
                    );
                }

                if (holding)
                {
                    _freeLeft = left;
                    _freeRight = right;
                }
                else
                {
                    EndManipulation(manipulator, allowReattachment: released);
                }

                return;
            }

            if (!left)
            {
                EndManipulation(manipulator, allowReattachment: false);
                return;
            }

            switch (point.Primitive)
            {
                case InteractionPrimitive.Rotate:
                    manipulator.Rotate(delta.x * _rotationPerPixel);
                    break;
                case InteractionPrimitive.Slide:
                    Vector3 axis = point.ReferenceFrame.TransformDirection(point.Axis);
                    Vector2 screenAxis = new(
                        Vector3.Dot(axis, _camera.transform.right),
                        Vector3.Dot(axis, _camera.transform.up)
                    );
                    float travel =
                        screenAxis.sqrMagnitude > 0.0001f ? Vector2.Dot(delta, screenAxis.normalized) : delta.x;
                    manipulator.Slide(travel * _translationPerPixel);
                    break;
            }
        }

        private void MoveFree(ItemManipulator manipulator, Vector2 delta, float scroll, bool left, bool right)
        {
            Transform view = _camera.transform;
            // The project's Input System settings normalize one wheel notch to one unit.
            Vector3 translation = view.forward * (scroll * _depthStep);
            Quaternion rotation = Quaternion.identity;
            if (left && right)
            {
                rotation = Quaternion.AngleAxis(delta.x * _rotationPerPixel, view.forward);
            }
            else if (right)
            {
                rotation =
                    Quaternion.AngleAxis(delta.x * _rotationPerPixel, view.up)
                    * Quaternion.AngleAxis(-delta.y * _rotationPerPixel, view.right);
            }
            else if (left)
            {
                translation += ((view.right * delta.x) + (view.up * delta.y)) * _translationPerPixel;
            }

            manipulator.MoveFree(translation, rotation);
        }

        private InteractionPoint FindInteractionPoint(Vector2 cursor)
        {
            // A new grip can start before physics has seen the part's last visible pose.
            Physics.SyncTransforms();
            Ray ray = _camera.ScreenPointToRay(cursor);
            float nearest = _grabDistance;
            InteractionPoint target = null;
            foreach (
                RaycastHit hit in Physics.RaycastAll(
                    ray,
                    _grabDistance,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Collide
                )
            )
            {
                if (hit.distance >= nearest || hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                var point = hit.collider.GetComponentInParent<InteractionPoint>();
                if (!point && hit.collider.isTrigger)
                {
                    continue;
                }

                nearest = hit.distance;
                target = point;
            }

            return target;
        }

        private ItemInstance FindTarget()
        {
            float nearest = _grabDistance;
            ItemInstance target = null;
            foreach (
                RaycastHit hit in Physics.RaycastAll(
                    _camera.transform.position,
                    _camera.transform.forward,
                    _grabDistance,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                )
            )
            {
                if (hit.distance >= nearest || hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                var item = hit.collider.GetComponentInParent<ItemInstance>();
                if (item && item.IsHeld)
                {
                    continue;
                }

                // The nearest solid surface can also be a wall or a piece of furniture.
                nearest = hit.distance;
                target = item;
            }

            return target;
        }

        private void OnGUI()
        {
            if (_fps.IsManipulationMode)
            {
                const string instructions =
                    "Manipulation | F pour sortir | Tab pour changer de main\n"
                    + "Libre · gauche pour déplacer, molette pour la profondeur\n"
                    + "Droite pour orienter, les deux pour tourner autour de la profondeur";
                GUI.Box(new Rect((Screen.width - 400f) * 0.5f, 12f, 400f, 56f), instructions);
            }
            else
            {
                GUI.Label(new Rect((Screen.width - 10f) * 0.5f, (Screen.height - 20f) * 0.5f, 20f, 20f), "+");
                GUI.Box(new Rect((Screen.width - 180f) * 0.5f, 12f, 180f, 24f), "F : manipulation");
            }

            DrawHand(new Rect(12f, Screen.height - 48f, 170f, 36f), "Gauche", _leftHand);
            DrawHand(new Rect(Screen.width - 182f, Screen.height - 48f, 170f, 36f), "Droite", _rightHand);
        }

        private void DrawHand(Rect rect, string name, ItemGrabber hand)
        {
            string active = hand == _activeHand ? " (active)" : string.Empty;
            InteractionPoint point = hand.GetComponent<ItemManipulator>().ActivePoint;
            string held = "Vide";
            if (hand.HeldItem)
            {
                held = hand.HeldItem.name;
            }
            else if (point)
            {
                held = point.Primitive.ToString();
            }

            GUI.Box(rect, $"{name}{active}\n{held}");
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            _manipulationMouse = null;
            if (_leftHand)
            {
                _leftHand.GetComponent<ItemManipulator>().End(allowReattachment: false);
            }

            if (_rightHand)
            {
                _rightHand.GetComponent<ItemManipulator>().End(allowReattachment: false);
            }

            if (_fps && _fps.isActiveAndEnabled && _fps.IsManipulationMode)
            {
                _activeHand = _normalActiveHand;
                _fps.SetManipulationMode(false);
            }

            InteractionGlow.SetPointsVisible(false);
        }
    }
}
