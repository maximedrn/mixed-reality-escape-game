using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RoomGeneration.Items.Interactions
{
    internal sealed class FreePartDefinition
    {
        [JsonProperty(Required = Required.Always)]
        public string Target { get; set; }
        public DetachmentSettings Detachment { get; set; }
    }

    internal sealed class DetachmentSettings
    {
        [JsonProperty(Required = Required.Always)]
        public float SnapDistance { get; set; }

        [JsonProperty(Required = Required.Always)]
        public float SnapAngle { get; set; }

        public float Mass { get; set; } = 0.02f;
    }

    internal sealed class DetachablePart
    {
        private readonly BoxCollider _collider;
        private readonly Transform _target;
        private readonly DetachmentSettings _settings;
        private readonly ItemPhysicsSettings _physicsSettings;
        private readonly Pose _rest;
        private readonly Vector3 _localScale;
        private ItemPhysics _physics;
        private Rigidbody _body;

        public ItemInstance Item { get; }
        public Transform OriginalParent { get; }
        public bool IsDetached => _body && _target.parent == _body.transform;

        public DetachablePart(
            ItemInstance item,
            BoxCollider collider,
            DetachmentSettings settings,
            ItemPhysicsSettings physics
        )
        {
            Item = item;
            _collider = collider;
            _target = collider.transform;
            _settings = settings;
            _physicsSettings = physics;
            OriginalParent = _target.parent;
            _rest = new Pose(_target.localPosition, _target.localRotation);
            _localScale = _target.localScale;
        }

        public void Begin()
        {
            if (!_body)
            {
                // Keep the Rigidbody separate so it cannot override the attached part's local pose.
                var root = new GameObject(_target.name);
                SceneManager.MoveGameObjectToScene(root, _target.gameObject.scene);
                var part = root.AddComponent<ItemInstance>();
                part.Definition = new ItemDefinition(null, _settings.Mass, null) { Id = _target.name };
                _physics = root.AddComponent<ItemPhysics>();
                _physics.Initialize(part, _physicsSettings);
                _body = root.GetComponent<Rigidbody>();
            }

            _body.gameObject.SetActive(true);
            _physics.enabled = false;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _body.isKinematic = true;
            _body.useGravity = false;
            _collider.isTrigger = false;
            SetPose(_target.position, _target.rotation);
            _target.SetParent(_body.transform, true);
        }

        public Vector3 LimitPosition(Vector3 position)
        {
            Vector3 travel = position - _body.position;
            if (_body.SweepTest(travel, out RaycastHit hit, travel.magnitude, QueryTriggerInteraction.Ignore))
            {
                return _body.position + (travel.normalized * Mathf.Max(0f, hit.distance - 0.001f));
            }

            return position;
        }

        public void SetPose(Vector3 position, Quaternion rotation)
        {
            _body.position = position;
            _body.rotation = rotation;
            // Publish the pose for rendering and input before the next physics step.
            _body.transform.SetPositionAndRotation(position, rotation);
        }

        public void End(bool released)
        {
            if (released && OriginalParent && Item && !Item.IsBroken && CanSnap())
            {
                _collider.isTrigger = true;
                _target.SetParent(OriginalParent, false);
                _target.SetLocalPositionAndRotation(_rest.position, _rest.rotation);
                _target.localScale = _localScale;
                _body.gameObject.SetActive(false);
                return;
            }

            _body.isKinematic = false;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _body.useGravity = true;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _physics.enabled = true;
        }

        public void DestroyBody()
        {
            if (_body)
            {
                Object.Destroy(_body.gameObject);
            }
        }

        private bool CanSnap()
        {
            Vector3 travel = OriginalParent.TransformPoint(_rest.position) - _body.position;
            if (
                travel.magnitude > _settings.SnapDistance
                || Quaternion.Angle(_body.rotation, OriginalParent.rotation * _rest.rotation) > _settings.SnapAngle
            )
            {
                return false;
            }

            return !_body
                .SweepTestAll(travel, travel.magnitude, QueryTriggerInteraction.Ignore)
                .Any(hit => !hit.collider.transform.IsChildOf(Item.transform));
        }
    }
}
