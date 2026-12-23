using System.Collections.Generic;
using Newtonsoft.Json;
using RoomGeneration.Events;
using UnityEngine;

namespace RoomGeneration.Items
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    internal sealed class ItemPhysics : MonoBehaviour
    {
        private readonly HashSet<GameObject> _targetsThisStep = new();
        private ItemInstance _item;
        private Rigidbody _body;
        private ItemPhysicsSettings _settings;
        private Vector3 _preImpactVelocity;

        internal void Initialize(ItemInstance item, ItemPhysicsSettings settings)
        {
            _item = item;
            _settings = settings;
            _body = GetComponent<Rigidbody>();
            _body.mass = item.Definition.Mass.Value;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void FixedUpdate()
        {
            // Sample our own velocity before Unity resolves the next physics step.
            _preImpactVelocity = _body.linearVelocity;
            _targetsThisStep.Clear();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!isActiveAndEnabled || _item.IsBroken || collision.contactCount == 0)
            {
                return;
            }

            Rigidbody otherBody = collision.rigidbody;
            GameObject target = otherBody ? otherBody.gameObject : collision.collider.gameObject;
            if (!_targetsThisStep.Add(target))
            {
                return;
            }

            ContactPoint contact = collision.GetContact(0);
            ItemPhysics other = otherBody ? otherBody.GetComponent<ItemPhysics>() : null;
            if (other && other.isActiveAndEnabled && !other._item.IsBroken)
            {
                ProcessItemCollision(other, contact);
                return;
            }

            float speed = _preImpactVelocity.magnitude;
            if (speed >= _settings.MinImpactSpeed || _item.CanBreak(speed))
            {
                PublishImpact(target, contact.otherCollider, contact.point);
            }

            BreakIfNeeded(speed);
        }

        private void ProcessItemCollision(ItemPhysics other, ContactPoint contact)
        {
            // Handle both participants now, so the reciprocal callback cannot emit a second event.
            other._targetsThisStep.Add(gameObject);
            float speed = _preImpactVelocity.magnitude;
            float otherSpeed = other._preImpactVelocity.magnitude;

            if (
                Mathf.Max(speed, otherSpeed) >= _settings.MinImpactSpeed
                || _item.CanBreak(speed)
                || other._item.CanBreak(otherSpeed)
            )
            {
                // One collision source: the faster item, with a stable tie-break for nearly equal speeds.
                bool otherIsSource = Mathf.Approximately(otherSpeed, speed)
                    ? other.GetInstanceID() < GetInstanceID()
                    : otherSpeed > speed;
                if (otherIsSource)
                {
                    other.PublishImpact(gameObject, contact.thisCollider, contact.point);
                }
                else
                {
                    PublishImpact(other.gameObject, contact.otherCollider, contact.point);
                }
            }

            BreakIfNeeded(speed);
            other.BreakIfNeeded(otherSpeed);
        }

        private void PublishImpact(GameObject target, Collider targetCollider, Vector3 contactPoint)
        {
            var impact = new ImpactEvent(_item, target, targetCollider, contactPoint, _preImpactVelocity, _body.mass);
            GameEvents.EmitImpact(impact);
            GameEvents.EmitNoise(
                new NoiseEvent(
                    contactPoint,
                    _settings.NoiseCoefficient * impact.ImpactSpeed,
                    NoiseKind.Collision,
                    gameObject,
                    target
                )
            );
        }

        private void BreakIfNeeded(float speed)
        {
            if (!_item.CanBreak(speed))
            {
                return;
            }

            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }

            _body.detectCollisions = false;
            _body.isKinematic = true;
            foreach (Collider collider in GetComponentsInChildren<Collider>())
            {
                collider.enabled = false;
            }

            foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
            {
                renderer.enabled = false;
            }

            _targetsThisStep.Clear();
            enabled = false;
            _item.MarkBroken();
        }
    }

    internal sealed class ItemPhysicsSettings
    {
        // Initial playtest values are configured in objects.json.
        [JsonProperty(Required = Required.Always)]
        public float NoiseCoefficient { get; set; }

        [JsonProperty(Required = Required.Always)]
        public float MinImpactSpeed { get; set; }

        public void Validate()
        {
            if (
                !float.IsFinite(NoiseCoefficient)
                || NoiseCoefficient < 0f
                || !float.IsFinite(MinImpactSpeed)
                || MinImpactSpeed <= 0f
            )
            {
                throw new JsonSerializationException("Invalid item physics settings in objects.json.");
            }
        }
    }
}
