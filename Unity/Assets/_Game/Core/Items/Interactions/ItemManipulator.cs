using UnityEngine;

namespace RoomGeneration.Items.Interactions
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ItemGrabber))]
    public sealed class ItemManipulator : MonoBehaviour
    {
        private ItemGrabber _grabber;

        public InteractionPoint ActivePoint { get; private set; }
        public bool IsInteracting => ActivePoint != null;

        private void Awake() => _grabber = GetComponent<ItemGrabber>();

        public bool TryBegin(InteractionPoint point)
        {
            if (
                !isActiveAndEnabled
                || IsInteracting
                || _grabber.HeldItem
                || !point
                || !point.IsAvailable
                || point.Manipulator
            )
            {
                return false;
            }

            ItemInstance item = point.Item;
            if (item && item.IsHeld && !point.AllowWhileHeld)
            {
                return false;
            }

            point.CaptureReferencePose();
            point.Manipulator = this;
            ActivePoint = point;
            point.Detachment?.Begin();
            if (point.Primitive == InteractionPrimitive.Press)
            {
                item.NotifyActivation(point);
            }
            else if (item)
            {
                item.NotifyManipulationStarted(point);
            }

            return true;
        }

        public void MoveFree(Vector3 translation, Quaternion rotationDelta)
        {
            InteractionPoint point = ActivePoint;
            if (!point || point.Primitive != InteractionPrimitive.Free)
            {
                return;
            }

            Transform target = point.Target;
            Vector3 position = target.position + translation;
            Quaternion rotation = rotationDelta * target.rotation;
            if (point.FreeRadius > 0f)
            {
                Transform frame = point.ReferenceFrame;
                Vector3 origin = point.ReferencePose.position;
                Vector3 offset = frame.InverseTransformPoint(position) - origin;
                position = frame.TransformPoint(origin + Vector3.ClampMagnitude(offset, point.FreeRadius));
            }

            if (target.position == position && target.rotation == rotation)
            {
                return;
            }

            DetachablePart part = point.Detachment;
            if (part != null)
            {
                part.SetPose(part.LimitPosition(position), rotation);
            }
            else
            {
                target.SetPositionAndRotation(position, rotation);
            }

            ItemInstance item = point.Item;
            if (item)
            {
                item.NotifyManipulated(point);
            }
        }

        public void Rotate(float angleDelta)
        {
            InteractionPoint point = ActivePoint;
            if (!point || point.Primitive != InteractionPrimitive.Rotate || !AdjustValue(point, angleDelta))
            {
                return;
            }

            Transform frame = point.ReferenceFrame;
            Quaternion rotation = Quaternion.AngleAxis(point.Value, point.Axis);
            Pose rest = point.ReferencePose;
            point.Target.SetPositionAndRotation(
                frame.TransformPoint(rotation * rest.position),
                frame.rotation * rotation * rest.rotation
            );
            point.Item.NotifyManipulated(point);
        }

        public void Slide(float distanceDelta)
        {
            InteractionPoint point = ActivePoint;
            if (!point || point.Primitive != InteractionPrimitive.Slide || !AdjustValue(point, distanceDelta))
            {
                return;
            }

            point.Target.position = point.ReferenceFrame.TransformPoint(
                point.ReferencePose.position + (point.Axis * point.Value)
            );
            point.Item.NotifyManipulated(point);
        }

        private static bool AdjustValue(InteractionPoint point, float delta)
        {
            float value = Mathf.Clamp(point.Value + delta, point.Limits.x, point.Limits.y);
            if (Mathf.Approximately(value, point.Value))
            {
                return false;
            }

            point.Value = value;
            return true;
        }

        public void End(bool allowReattachment = true)
        {
            InteractionPoint point = ActivePoint;
            ActivePoint = null;
            if (!point)
            {
                return;
            }

            point.Manipulator = null;
            point.Detachment?.End(allowReattachment);
            if (point.Primitive != InteractionPrimitive.Press && point.Item)
            {
                point.Item.NotifyManipulationEnded(point);
            }
        }

        private void OnDisable() => End(allowReattachment: false);
    }
}
