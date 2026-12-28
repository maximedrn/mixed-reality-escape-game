namespace Project.Monster.Constants
{
    /// <summary>Skeleton identifiers and contact constants.</summary>
    internal static class MonsterContactConstants
    {
        /// <summary>Imported First identifier.</summary>
        internal const string First = "1";

        /// <summary>Imported Shoulder identifier.</summary>
        internal const string Shoulder = "Shoulder";

        /// <summary>Imported Head identifier.</summary>
        internal const string Head = "Head";

        /// <summary>Imported Chest identifier.</summary>
        internal const string Chest = "Spine2";

        /// <summary>Imported Barrel identifier.</summary>
        internal const string Barrel = "barrel_open";

        /// <summary>Lower the lid without releasing the grip.</summary>
        internal const string BarrelClose = "barrel_close";

        /// <summary>Release the lid and draw the arm back.</summary>
        internal const string BarrelDrop = "barrel_drop";

        /// <summary>Imported ChestOpen identifier.</summary>
        internal const string ChestOpen = "chest_open";

        /// <summary>Imported Locker identifier.</summary>
        internal const string Locker = "locker_open";

        /// <summary>Separate return movement for a released door.</summary>
        internal const string LockerClose = "locker_close";

        /// <summary>Imported CurtainLeft identifier.</summary>
        internal const string CurtainLeft = "curtain_open_left";

        /// <summary>Imported CurtainRight identifier.</summary>
        internal const string CurtainRight = "curtain_open_right";

        /// <summary>Imported Duck identifier.</summary>
        internal const string Duck = "door_duck";

        /// <summary>Imported Pass identifier.</summary>
        internal const string Pass = "door_walk";

        /// <summary>Imported Stand identifier.</summary>
        internal const string Stand = "door_stand";

        /// <summary>Imported DoorFrame identifier.</summary>
        internal const string DoorFrame = "DOOR_FRAME";

        /// <summary>The left side skeleton prefix.</summary>
        internal const string Left = "Left";

        /// <summary>The right side skeleton prefix.</summary>
        internal const string Right = "Right";

        /// <summary>Pelvis transform suffix in the game rig.</summary>
        internal const string Hips = "Hips";

        /// <summary>Thigh transform suffix.</summary>
        internal const string Thigh = "UpLeg";

        /// <summary>Shin transform suffix.</summary>
        internal const string Shin = "Leg";

        /// <summary>Ankle transform suffix.</summary>
        internal const string Ankle = "Foot";

        /// <summary>Toe transform suffix.</summary>
        internal const string Toe = "ToeBase";

        /// <summary>Reused physics query capacity per foot.</summary>
        internal const int GroundHits = 8;

        /// <summary>The upper arm joint suffix.</summary>
        internal const string Arm = "Arm";

        /// <summary>The forearm joint suffix.</summary>
        internal const string ForeArm = "ForeArm";

        /// <summary>The wrist joint suffix.</summary>
        internal const string Hand = "Hand";

        /// <summary>The index knuckle joint suffix.</summary>
        internal const string Index = "HandIndex1";

        /// <summary>The middle knuckle joint suffix.</summary>
        internal const string Middle = "HandMiddle1";

        /// <summary>Outer edge of the palm support plane.</summary>
        internal const string Pinky = "HandPinky1";

        /// <summary>The law of cosines denominator coefficient.</summary>
        internal const float CosineDivisor = 2f;

        /// <summary>Hermite lift reaches one with zero end slope.</summary>
        internal const float LiftCubic = 4f;

        /// <summary>Fourth-order correction to brake the stroke.</summary>
        internal const float LiftQuartic = 3f;
    }
}
