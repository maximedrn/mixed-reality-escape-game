namespace Project.Monster.Constants
{
    /// <summary>Technical literals owned by MonsterAnimation.</summary>
    internal static class MonsterAnimationConstants
    {
        /// <summary>Value used by MonsterAnimation.Play.</summary>
        internal const string BaseLayer = "Base Layer.";

        /// <summary>Scenes named for their exact captured state.</summary>
        internal const string GalleryFolder =
            "Assets/Game/Content/Scenes/Tests/Animations";

        /// <summary>Path format relative to the project root.</summary>
        internal const string ScenePath = "{0}/{1}/{2}.unity";

        /// <summary>Idle scene category.</summary>
        internal const string IdleFolder = "Idle";

        /// <summary>Awareness scene category.</summary>
        internal const string AwarenessFolder = "Awareness";

        /// <summary>Locomotion scene category.</summary>
        internal const string LocomotionFolder = "Locomotion";

        /// <summary>Doors scene category.</summary>
        internal const string DoorsFolder = "Doors";

        /// <summary>Attacks scene category.</summary>
        internal const string AttacksFolder = "Attacks";

        /// <summary>Stun scene category.</summary>
        internal const string StunFolder = "Stun";

        /// <summary>Containers scene category.</summary>
        internal const string ContainersFolder = "Containers";

        /// <summary>Curtains scene category.</summary>
        internal const string CurtainsFolder = "Curtains";

        /// <summary>Right-hand backhand.</summary>
        internal const string Backhand = "attack_backhand";

        /// <summary>Descending fist.</summary>
        internal const string Down = "attack_down";

        /// <summary>Ascending fist.</summary>
        internal const string Up = "attack_up";

        /// <summary>Open hand at neck height.</summary>
        internal const string Final = "attack_final";

        /// <summary>Value used by MonsterAnimation.Tick.</summary>
        internal const string LimpWalk = "limp_walk";

        /// <summary>Value used by MonsterAnimation.Tick.</summary>
        internal const string WalkStart = "walk_start";

        /// <summary>Value used by MonsterAnimation.Tick.</summary>
        internal const string TurnLeft = "turn_left";

        /// <summary>Value used by MonsterAnimation.Tick.</summary>
        internal const string TurnRight = "turn_right";

        /// <summary>Value used by MonsterAnimation.Tick.</summary>
        internal const string WalkStop = "walk_stop";

        /// <summary>Value used by MonsterAnimation.Tick.</summary>
        internal const string Idle = "idle";

        /// <summary>Breathing after exertion.</summary>
        internal const string IdleExhausted = "idle_exhausted";

        /// <summary>Identifies motions with an attack contact window.</summary>
        /// <param name="clip">The requested state.</param>
        /// <returns>Whether to follow the tracked player.</returns>
        internal static bool IsStrike(string clip) =>
            clip is Backhand or Down or Up or Final;
    }
}
