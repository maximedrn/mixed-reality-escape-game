namespace Project.Interface
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using Project.Monster;
    using TMPro;
    using UnityEngine;

    /// <summary>Samples the same physical covers in both modes of play.</summary>
    internal sealed class RoomHidingSession : System.IDisposable
    {
        private readonly HidingSpot[] _spots;
        private readonly TMP_FontAsset _font;
        private readonly RoomReturnZone _return;
        private HidingFeedback _feedback;

        internal RoomHidingSession(
            Transform room,
            HidingSpot[] spots,
            TMP_FontAsset font
        )
        {
            this._spots = spots;
            this._font = font;
            this._return = new RoomReturnZone(room);
        }

        internal void UseFloor(MeshCollider floor) =>
            this._return.UseFloor(floor);

        internal bool Tick(
            Transform head,
            IGameHand left,
            IGameHand right,
            float dt
        )
        {
            bool enclosed = false;
            BarrelHidingSpot invalid = null;
            HidingHandSample l = ReadHand(left);
            HidingHandSample r = ReadHand(right);
            foreach (HidingSpot spot in this._spots)
            {
                if (!spot || !spot.isActiveAndEnabled)
                {
                    continue;
                }

                spot.Sample(head.position, l, r, dt);
                if (spot is BarrelHidingSpot barrel)
                {
                    enclosed |= barrel.Concealed;
                    if (barrel.InvalidPassage)
                    {
                        invalid = barrel;
                    }
                }
            }

            bool expired = this._return.Tick(head.position, invalid, dt);
            float? deadline = this._return.Remaining;
            if (enclosed || deadline.HasValue)
            {
                this._feedback ??= new HidingFeedback(this._font);
                this._feedback.Show(
                    head,
                    enclosed,
                    deadline,
                    this._return.Warning
                );
            }
            else
            {
                this._feedback?.Clear();
            }

            return expired;
        }

        internal void Reset()
        {
            this.ClearFeedback();
            this._return.Reset();
            foreach (HidingSpot spot in this._spots)
            {
                if (spot)
                {
                    spot.ResetCover();
                }
            }
        }

        internal void ClearFeedback()
        {
            this._feedback?.Clear();
            this._return.Suspend();
        }

        internal void ShowSetup(Transform eye, TextId message)
        {
            this._feedback ??= new HidingFeedback(this._font);
            this._feedback.ShowSetup(eye, message);
        }

        private static HidingHandSample ReadHand(IGameHand hand)
        {
            if (hand?.Tracked != true)
            {
                return default;
            }

            Vector3 index = hand.IndexTip;
            Vector3 thumb = hand.ThumbTip;
            Vector3 pinch = (index + thumb) * .5f;
            Vector3 palm = (hand.Wrist.position + pinch) * .5f;
            var fingers = hand.Fingertips;
            const int MiddleTip = 2;
            const int RingTip = 3;
            const int LittleTip = 4;
            return new HidingHandSample(
                hand.Wrist.position,
                palm,
                pinch,
                hand.Gesture
                    is HandGesture.PinchIndex
                        or HandGesture.ClosedHand,
                hand.Gesture == HandGesture.PinchIndex,
                index,
                thumb,
                fingers.Length > MiddleTip ? fingers[MiddleTip] : null,
                fingers.Length > RingTip ? fingers[RingTip] : null,
                fingers.Length > LittleTip ? fingers[LittleTip] : null
            );
        }

        public void Dispose()
        {
            this._feedback?.Dispose();
            this._return.Dispose();
        }
    }
}
