namespace Project.Monster
{
    using UnityEngine;

    /// <summary>Tracked geometry needed by fixtures, independent of the SDK.</summary>
    public readonly struct HidingHandSample
    {
        /// <summary>Stores an observed wrist, palm, and thumb-index contact.</summary>
        public HidingHandSample(
            Vector3 wrist,
            Vector3 palm,
            Vector3 pinch,
            bool gripping,
            bool pinching = false,
            Vector3? index = null,
            Vector3? thumb = null,
            Vector3? middle = null,
            Vector3? ring = null,
            Vector3? little = null
        )
        {
            this.Tracked = true;
            this.Wrist = wrist;
            this.Palm = palm;
            this.Pinch = pinch;
            this.Index = index ?? pinch;
            this.Thumb = thumb ?? pinch;
            this.Middle = middle ?? palm;
            this.Ring = ring ?? palm;
            this.Little = little ?? palm;
            this.Gripping = gripping;
            this.Pinching = pinching;
        }

        /// <summary>Whether this observation has a tracked hand.</summary>
        public bool Tracked { get; }

        /// <summary>Wrist position in world metres.</summary>
        public Vector3 Wrist { get; }

        /// <summary>Centre of the palm.</summary>
        public Vector3 Palm { get; }

        /// <summary>Thumb-index midpoint.</summary>
        public Vector3 Pinch { get; }

        /// <summary>Tracked index fingertip in world metres.</summary>
        public Vector3 Index { get; }

        /// <summary>Tracked thumb fingertip in world metres.</summary>
        public Vector3 Thumb { get; }

        /// <summary>Tracked middle fingertip in world metres.</summary>
        public Vector3 Middle { get; }

        /// <summary>Tracked ring fingertip in world metres.</summary>
        public Vector3 Ring { get; }

        /// <summary>Tracked little fingertip in world metres.</summary>
        public Vector3 Little { get; }

        /// <summary>Whether a recognized hold is active.</summary>
        public bool Gripping { get; }

        /// <summary>Whether the thumb and index are pinched together.</summary>
        public bool Pinching { get; }
    }
}
