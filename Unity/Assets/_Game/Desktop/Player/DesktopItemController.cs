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

        private void LateUpdate()
        {
            if (_toggleManipulation.WasPressedThisFrame())
            {
                ActiveManipulator.End();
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
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                manipulator.End();
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                // A new press starts from the current pose, without applying the initial mouse delta.
                manipulator.TryBegin(FindInteractionPoint(mouse.position.ReadValue()));
                if (!mouse.leftButton.isPressed)
                {
                    manipulator.End();
                }

                return;
            }

            if (!mouse.leftButton.isPressed)
            {
                manipulator.End();
                return;
            }

            InteractionPoint point = manipulator.ActivePoint;
            if (!point)
            {
                return;
            }

            Vector2 delta = mouse.delta.ReadValue();
            switch (point.Primitive)
            {
                case InteractionPrimitive.Free:
                    MoveFree(manipulator, delta, mouse.scroll.ReadValue().y);
                    break;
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

        private void MoveFree(ItemManipulator manipulator, Vector2 delta, float scroll)
        {
            Transform view = _camera.transform;
            Vector3 translation =
                Mathf.Abs(scroll) > 0.001f ? view.forward * (Mathf.Sign(scroll) * _depthStep) : Vector3.zero;
            Quaternion rotation = Quaternion.identity;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed))
            {
                rotation =
                    Quaternion.AngleAxis(delta.x * _rotationPerPixel, view.up)
                    * Quaternion.AngleAxis(-delta.y * _rotationPerPixel, view.right);
            }
            else
            {
                translation += ((view.right * delta.x) + (view.up * delta.y)) * _translationPerPixel;
            }

            manipulator.MoveFree(translation, rotation);
        }

        private InteractionPoint FindInteractionPoint(Vector2 cursor)
        {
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
                GUI.Box(
                    new Rect((Screen.width - 300f) * 0.5f, 12f, 300f, 40f),
                    "Manipulation | F : retour\nClic sur un point bleu | Tab : main"
                );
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
            if (_leftHand)
            {
                _leftHand.GetComponent<ItemManipulator>().End();
            }

            if (_rightHand)
            {
                _rightHand.GetComponent<ItemManipulator>().End();
            }

            if (_fps && _fps.isActiveAndEnabled && _fps.IsManipulationMode)
            {
                _activeHand = _normalActiveHand;
                _fps.SetManipulationMode(false);
            }
        }
    }
}
