namespace Project.Interface
{
    using Project.Core.Constants;
    using Project.Interactions;
    using UnityEngine;

    /// <summary>Routes tracked hands to the shared item interaction.</summary>
    internal static class HandGrabInput
    {
        /// <summary>Passes a hand sample to the item controller.</summary>
        /// <param name="input">The hand observation.</param>
        /// <param name="grab">The item controller for that hand.</param>
        /// <param name="other">The body held by the opposite hand.</param>
        /// <param name="left">Whether this is the tracked left hand.</param>
        /// <param name="pointer">The same hand's grimoire pointer.</param>
        internal static void Poll(
            IGameHand input,
            HandItemController grab,
            Rigidbody other,
            bool left,
            GrimoirePointerController pointer = null
        )
        {
            if (input == null || input.MenuPinched)
            {
                grab.Cancel();
                return;
            }

            Pose? aim = pointer?.ActiveAim ?? input.Aim ?? input.NearAim;
            if (
                !grab.Busy
                && pointer?.IsInteracting == true
                && !grab.TargetsHeldCap(input.Fingertips)
            )
            {
                bool open =
                    input.Tracked
                    && input.Gesture
                        is HandGesture.OpenHand
                            or HandGesture.Point;
                grab.ShowInterfaceBeam(aim, pointer.BeamPoint(aim), open);
                return;
            }

            grab.SetSide(left);
            Vector3 pinch = Vector3.Lerp(
                input.IndexTip,
                input.ThumbTip,
                UnitConstants.Half
            );
            Vector3 center = input.Gesture switch
            {
                HandGesture.PinchIndex => pinch,
                HandGesture.Point => input.IndexTip,
                _ => input.NearAim?.position ?? input.Wrist.position,
            };
            grab.SetAim(aim);
            grab.Poll(
                new GripObservation(
                    input.Tracked,
                    input.Gesture,
                    input.Wrist,
                    center,
                    input.SimulatedGrip,
                    input.NearAim?.position,
                    input.ThumbIndexSpace
                ),
                other,
                input.Fingertips
            );
        }
    }
}
