using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoomGeneration.Items.Interactions
{
    [DisallowMultipleComponent]
    public sealed class ItemGrabber : MonoBehaviour
    {
        private readonly List<(Collider Item, Collider Owner)> _ignoredCollisions = new();
        private Collider[] _ownerColliders = Array.Empty<Collider>();
        private Rigidbody _body;
        private Vector3 _localPosition;
        private Quaternion _localRotation;
        private bool _useGravity;
        private CollisionDetectionMode _collisionMode;
        private RigidbodyInterpolation _interpolation;

        public ItemInstance HeldItem { get; private set; }

        public void Initialize(Collider[] ownerColliders)
        {
            _ownerColliders = ownerColliders;
        }

        public bool CanGrab(ItemInstance item) =>
            isActiveAndEnabled
            && !HeldItem
            && (!TryGetComponent(out ItemManipulator manipulator) || !manipulator.IsInteracting)
            && item
            && item.isActiveAndEnabled
            && !item.IsHeld
            && !item.IsBroken
            && item.Capabilities.HasFlag(ItemCapabilities.Grabbable)
            && item.TryGetComponent<Rigidbody>(out _);

        public bool TryGrab(ItemInstance item, bool snapToPoint = false)
        {
            if (!CanGrab(item))
            {
                return false;
            }

            _body = item.GetComponent<Rigidbody>();
            _localPosition = snapToPoint ? Vector3.zero : transform.InverseTransformPoint(_body.position);
            _localRotation = Quaternion.Inverse(transform.rotation) * _body.rotation;
            _useGravity = _body.useGravity;
            _collisionMode = _body.collisionDetectionMode;
            _interpolation = _body.interpolation;

            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }

            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _body.isKinematic = true;
            _body.useGravity = false;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            IgnoreOwnerCollisions(item);

            if (snapToPoint)
            {
                _body.position = transform.position;
            }

            HeldItem = item;
            item.SetHolder(this);
            return true;
        }

        private void FixedUpdate()
        {
            if (HeldItem)
            {
                _body.MovePosition(transform.TransformPoint(_localPosition));
                _body.MoveRotation(transform.rotation * _localRotation);
            }
        }

        public void Release(Vector3 initialVelocity = default)
        {
            if (!HeldItem)
            {
                return;
            }

            ItemInstance item = HeldItem;
            HeldItem = null;
            RestoreOwnerCollisions();
            if (_body && !item.IsBroken)
            {
                _body.isKinematic = false;
                _body.useGravity = _useGravity;
                _body.collisionDetectionMode = _collisionMode;
                _body.interpolation = _interpolation;
                _body.linearVelocity = initialVelocity;
                _body.angularVelocity = Vector3.zero;
                _body.WakeUp();
            }

            _body = null;
            item.SetHolder(null);
        }

        private void OnDisable() => Release();

        private void IgnoreOwnerCollisions(ItemInstance item)
        {
            foreach (Collider itemCollider in item.GetComponentsInChildren<Collider>())
            {
                if (itemCollider.TryGetComponent(out InteractionPoint point) && point.Detachment != null)
                {
                    continue;
                }

                foreach (Collider ownerCollider in _ownerColliders)
                {
                    if (
                        ownerCollider
                        && ownerCollider.enabled
                        && ownerCollider.gameObject.activeInHierarchy
                        && itemCollider.enabled
                        && !Physics.GetIgnoreCollision(itemCollider, ownerCollider)
                    )
                    {
                        Physics.IgnoreCollision(itemCollider, ownerCollider);
                        _ignoredCollisions.Add((itemCollider, ownerCollider));
                    }
                }
            }
        }

        private void RestoreOwnerCollisions()
        {
            foreach (var (item, owner) in _ignoredCollisions)
            {
                if (item && owner && item.gameObject.activeInHierarchy && owner.gameObject.activeInHierarchy)
                {
                    Physics.IgnoreCollision(item, owner, false);
                }
            }

            _ignoredCollisions.Clear();
        }
    }
}
