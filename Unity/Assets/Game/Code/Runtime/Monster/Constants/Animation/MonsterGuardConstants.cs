namespace Project.Monster.Constants
{
    /// <summary>Bind-pose measurements in the monster's model space.</summary>
    internal static class MonsterGuardConstants
    {
        /// <summary>Lower spine pivot.</summary>
        internal const string Spine = "Spine";

        /// <summary>Upper end of the chest.</summary>
        internal const string Neck = "Neck";

        /// <summary>Second finger joint suffix.</summary>
        internal const string Second = "2";

        /// <summary>Third finger joint suffix.</summary>
        internal const string Third = "3";

        /// <summary>Claw length beyond the final finger joint.</summary>
        internal const float Claw = .045f;

        /// <summary>Envelope of the head in model metres.</summary>
        internal const float HeadRadius = .082f;

        /// <summary>Chest envelope at the base of the neck.</summary>
        internal const float ChestRadius = .090f;

        /// <summary>
        /// Rounded up from the widest toe in passage-envelope.json.
        /// The front of the shoe retains its full longitudinal radius.
        /// </summary>
        internal const float FootHalfWidth = .040f;

        /// <summary>Radius at the wrist.</summary>
        internal const float Wrist = .034f;

        /// <summary>Radius at the palm centre.</summary>
        internal const float Palm = .049f;

        /// <summary>Radius across the knuckles.</summary>
        internal const float Knuckle = .047f;

        /// <summary>Radius around the phalanges.</summary>
        internal const float Finger = .024f;

        /// <summary>Radius along the claw.</summary>
        internal const float Tip = .022f;

        /// <summary>Angular resolution of the shoulder search.</summary>
        internal const float Step = 2f;

        /// <summary>Limit before unfolding a trapped elbow.</summary>
        internal const float MaxSwing = 124f;

        /// <summary>Bias towards moving around the front of the ribs.</summary>
        internal const float ForwardBias = 1.4f;

        /// <summary>Digit stems present on each hand.</summary>
        internal static readonly string[] Digits =
        {
            "Thumb",
            "Index",
            "Middle",
            "Ring",
            "Pinky",
        };

        /// <summary>Central body volumes in bind-pose metres.</summary>
        internal static readonly (string A, string B, float Radius)[] Torso =
        {
            ("Hips", Spine, .097f),
            (Spine, "Spine1", .069f),
            ("Spine1", "Spine2", .081f),
            ("Spine2", Neck, ChestRadius),
            (Neck, "Head", .059f),
            ("Head", "Head", HeadRadius),
        };

        /// <summary>Volumes repeated for both sides.</summary>
        internal static readonly (string A, string B, float Radius)[] Limbs =
        {
            ("UpLeg", "Leg", .057f),
            ("Leg", "Foot", .043f),
            ("Foot", "ToeBase", .060f),
            ("Shoulder", "Arm", .043f),
        };

        /// <summary>Opposing arm, excluding the attached wrist joint.</summary>
        internal static readonly (string A, string B, float Radius)[] Opposite =
        {
            ("Arm", "ForeArm", .038f),
            ("ForeArm", "Hand", .035f),
            ("Hand", "HandMiddle3", .048f),
        };
    }
}
