namespace Project.Monster
{
    using UnityEngine;
    using static HidingGeometry;

    public sealed partial class CurtainHidingSpot
    {
        private const float PinchReach = .15f;
        private const float PalmReach = .15f;
        private const float PalmedDepth = .26f;
        private const float HoldDepth = .62f;
        private const float PinnedDepth = .24f;
        private const float PalmSidewaysThreshold = .045f;
        private const int LeftHand = -1;
        private const int RightHand = 1;

        private int _pinchHand;
        private int _pushingHand;
        private Vector3 _handOrigin;
        private float _originAmount;
        private float _contactSide;
        private float _gatherSide;

        private void TrackHands(HidingHandSample left, HidingHandSample right)
        {
            HidingHandSample held = this._pinchHand == LeftHand ? left : right;
            if (this._pinchHand != 0 && held.Tracked && held.Pinching)
            {
                Vector3 point = this.transform.InverseTransformPoint(
                    held.Pinch
                );
                if (Mathf.Abs(point.z) <= HoldDepth)
                {
                    point.z = Mathf.Clamp(point.z, -PinnedDepth, PinnedDepth);
                    this._cloth.MoveGrab(point);
                    this.SetHandRail(
                        this._originAmount
                            + (this._handOrigin.x - point.x) / CurtainTravel
                    );
                    return;
                }
            }

            if (this._pinchHand != 0)
            {
                this._cloth.Release();
                this._pinchHand = 0;
            }

            if (
                this.TryPinch(left, LeftHand) || this.TryPinch(right, RightHand)
            )
            {
                this._pushingHand = 0;
                return;
            }

            HidingHandSample push =
                this._pushingHand == LeftHand ? left : right;
            if (this._pushingHand != 0 && push.Tracked && !push.Pinching)
            {
                Vector3 palm = this.transform.InverseTransformPoint(push.Palm);
                if (
                    Mathf.Abs(palm.z) <= HoldDepth
                    && Mathf.Abs(palm.x) <= CurtainWidth * .5f + PalmReach
                    && palm.y >= CurtainHem - PalmReach
                    && palm.y <= CurtainHeight + PalmReach
                )
                {
                    float depth =
                        (this._handOrigin.z - palm.z)
                        * this._contactSide
                        / PalmedDepth;
                    float handSlide = this._handOrigin.x - palm.x;
                    float travel =
                        Mathf.Abs(handSlide) >= PalmSidewaysThreshold
                            ? handSlide / CurtainTravel
                            : Mathf.Max(0f, depth) * this._gatherSide;
                    this.SetHandRail(this._originAmount + travel);
                    return;
                }
            }

            this._pushingHand = 0;
            if (!this.TryPalm(left, LeftHand))
            {
                this.TryPalm(right, RightHand);
            }
        }

        private bool TryPinch(HidingHandSample hand, int side)
        {
            if (!hand.Tracked || !hand.Pinching)
            {
                return false;
            }

            Vector3 point = this.transform.InverseTransformPoint(hand.Pinch);
            if (
                Mathf.Abs(point.x) > CurtainWidth * .5f + HoldDepth
                || Mathf.Abs(point.z) > HoldDepth
                || !this._cloth.Grab(point, PinchReach)
            )
            {
                return false;
            }

            this._pinchHand = side;
            this._handOrigin = point;
            this._originAmount = this._wanted = this._draw;
            return true;
        }

        private bool TryPalm(HidingHandSample hand, int side)
        {
            if (!hand.Tracked || hand.Pinching)
            {
                return false;
            }

            Vector3 point = this.transform.InverseTransformPoint(hand.Palm);
            if (
                Mathf.Abs(point.z) > PalmReach
                || this._cloth.FindContact(point, PalmReach) < 0
            )
            {
                return false;
            }

            this._pushingHand = side;
            this._handOrigin = point;
            this._contactSide = point.z >= 0f ? 1f : -1f;
            this._gatherSide = point.x >= 0f ? 1f : -1f;
            this._originAmount = this._wanted = this._draw;
            return true;
        }

        private void ReleaseHands()
        {
            this._pushingHand = this._pinchHand = 0;
            this._cloth.Release();
        }

        private void SetHandRail(float target)
        {
            bool crossedClosed =
                Mathf.Abs(this._originAmount) >= RailLatch
                && this._originAmount * target <= 0f;
            this._wanted =
                crossedClosed || Mathf.Abs(target) < RailLatch
                    ? 0f
                    : Mathf.Clamp(target, -1f, 1f);
        }
    }
}
