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

        private FPSController _fps;
        private Transform _camera;
        private ItemGrabber _leftHand;
        private ItemGrabber _rightHand;
        private ItemGrabber _activeHand;
        private InputAction _interact;
        private InputAction _throw;
        private InputAction _switchHand;

        private void Awake()
        {
            _fps = GetComponent<FPSController>();
            _camera = GetComponentInChildren<Camera>().transform;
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
        }

        private ItemGrabber CreateHand(string name, Vector3 position, Collider[] playerColliders)
        {
            var hand = new GameObject(name);
            hand.transform.SetParent(_camera, false);
            hand.transform.localPosition = position;
            var grabber = hand.AddComponent<ItemGrabber>();
            grabber.Initialize(playerColliders);
            return grabber;
        }

        private void LateUpdate()
        {
            if (!_fps.CanUseItemControls)
            {
                return;
            }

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
                _activeHand.Release(_camera.forward * _throwSpeed);
            }
        }

        private ItemInstance FindTarget()
        {
            float nearest = _grabDistance;
            ItemInstance target = null;
            foreach (
                RaycastHit hit in Physics.RaycastAll(
                    _camera.position,
                    _camera.forward,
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
            GUI.Label(new Rect((Screen.width - 10f) * 0.5f, (Screen.height - 20f) * 0.5f, 20f, 20f), "+");
            DrawHand(new Rect(12f, Screen.height - 48f, 170f, 36f), "Gauche", _leftHand);
            DrawHand(new Rect(Screen.width - 182f, Screen.height - 48f, 170f, 36f), "Droite", _rightHand);
        }

        private void DrawHand(Rect rect, string name, ItemGrabber hand)
        {
            string active = hand == _activeHand ? " (active)" : string.Empty;
            string held = hand.HeldItem ? hand.HeldItem.name : "Vide";
            GUI.Box(rect, $"{name}{active}\n{held}");
        }
    }
}
