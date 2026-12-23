using UnityEngine;

namespace RoomGeneration.Items.Interactions
{
    public enum InteractionPrimitive
    {
        Free,
        Rotate,
        Slide,
        Press,
    }

    [DisallowMultipleComponent]
    public sealed class InteractionPoint : MonoBehaviour
    {
        [SerializeField]
        private InteractionPrimitive _primitive;

        [SerializeField]
        private Transform _target;

        [SerializeField]
        private Transform _pivot;

        [SerializeField]
        private Vector3 _axis = Vector3.up;

        // Angles in degrees (Rotate), distances in local units (Slide).
        [SerializeField]
        private Vector2 _limits;

        [SerializeField]
        private float _freeRadius;

        [SerializeField]
        private bool _allowWhileHeld = true;

        private bool _referenceCaptured;
        private DetachablePart _detachment;
        private ItemInstance _glowItem;

        public InteractionPrimitive Primitive => _primitive;
        public Transform Target => _target;
        public Transform ReferenceFrame
        {
            get
            {
                if (_primitive == InteractionPrimitive.Rotate)
                {
                    return _pivot;
                }

                if (_detachment != null)
                {
                    return _detachment.OriginalParent;
                }

                return _target ? _target.parent : null;
            }
        }
        public Vector3 Axis => _axis.normalized;
        public Vector2 Limits => _limits;
        public float FreeRadius => _freeRadius;
        public bool AllowWhileHeld => _allowWhileHeld;
        public ItemInstance Item => _detachment != null ? _detachment.Item : GetComponentInParent<ItemInstance>();
        public ItemManipulator Manipulator { get; internal set; }
        public float Value { get; internal set; }
        internal DetachablePart Detachment => _detachment;
        internal ItemInstance ContainingItem => GetComponentInParent<ItemInstance>(true);
        internal Pose ReferencePose { get; private set; }
        internal bool IsAvailable
        {
            get
            {
                if (!isActiveAndEnabled || !IsConfigured)
                {
                    return false;
                }

                ItemInstance item = Item;
                return _detachment?.IsDetached == true || (item && item.isActiveAndEnabled && !item.IsBroken);
            }
        }

        public bool IsConfigured
        {
            get
            {
                if (_detachment != null)
                {
                    return _target;
                }

                ItemInstance item = Item;
                if (!item)
                {
                    return false;
                }

                if (_primitive == InteractionPrimitive.Press)
                {
                    return true;
                }

                // Manipulate a part of the item without taking control of its root Rigidbody.
                if (!_target || _target == item.transform || !_target.IsChildOf(item.transform))
                {
                    return false;
                }

                if (_primitive == InteractionPrimitive.Free)
                {
                    return float.IsFinite(_freeRadius) && _freeRadius >= 0f;
                }

                bool validAxis = float.IsFinite(_axis.sqrMagnitude) && _axis.sqrMagnitude > 0.0001f;
                bool validLimits =
                    float.IsFinite(_limits.x)
                    && float.IsFinite(_limits.y)
                    && _limits.x <= 0f
                    && _limits.y >= 0f
                    && _limits.x < _limits.y;
                return validAxis
                    && validLimits
                    && (
                        _primitive == InteractionPrimitive.Slide
                        || (
                            _primitive == InteractionPrimitive.Rotate
                            && _pivot
                            && _pivot.IsChildOf(item.transform)
                            && !_pivot.IsChildOf(_target)
                        )
                    );
            }
        }

        public void Initialize(
            InteractionPrimitive primitive,
            Transform target = null,
            Transform pivot = null,
            Vector3 axis = default,
            Vector2 limits = default,
            float freeRadius = 0f,
            bool allowWhileHeld = true
        )
        {
            if (Manipulator)
            {
                Manipulator.End(allowReattachment: false);
            }

            _primitive = primitive;
            _target = target;
            _pivot = pivot;
            _axis = axis;
            _limits = limits;
            _freeRadius = freeRadius;
            _allowWhileHeld = allowWhileHeld;
            _referenceCaptured = false;
            _detachment = null;
            Value = 0f;
            RefreshGlow();
        }

        internal void EnableDetachment(
            ItemInstance item,
            BoxCollider collider,
            DetachmentSettings settings,
            ItemPhysicsSettings physics
        )
        {
            _detachment = new DetachablePart(item, collider, settings, physics);
        }

        internal void CaptureReferencePose()
        {
            if (_referenceCaptured || _primitive == InteractionPrimitive.Press || _detachment != null)
            {
                return;
            }

            Transform frame = ReferenceFrame;
            ReferencePose = new Pose(
                frame.InverseTransformPoint(_target.position),
                Quaternion.Inverse(frame.rotation) * _target.rotation
            );
            _referenceCaptured = true;
        }

        private void OnEnable() => RefreshGlow();

        private void OnTransformParentChanged() => RefreshGlow();

        private void OnDisable()
        {
            if (Manipulator)
            {
                Manipulator.End(allowReattachment: false);
            }

            RefreshGlow();
        }

        private void RefreshGlow()
        {
            ItemInstance item = ContainingItem;
            if (_glowItem != item)
            {
                InteractionGlow.Refresh(_glowItem);
                _glowItem = item;
            }

            InteractionGlow.Refresh(item);
        }

        private void OnDestroy() => _detachment?.DestroyBody();
    }
}
