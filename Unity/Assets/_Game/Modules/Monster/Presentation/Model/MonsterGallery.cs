namespace Project.Monster
{
    using Project.Core.Configuration;
    using A = Project.Monster.Constants.MonsterAnimationConstants;
    using B = Project.Monster.Constants.MonsterBrainConstants;
    using C = Project.Monster.Constants.MonsterContactConstants;

    /// <summary>One stable route per state, in inspection order.</summary>
    public static class MonsterGallery
    {
        private static readonly (string Clip, TextId Label)[] _entries =
        {
            (B.Idle, TextId.Gallery_Idle),
            (A.IdleExhausted, TextId.Gallery_IdleExhausted),
            (B.Alert, TextId.Gallery_Alert),
            (B.LookAround, TextId.Gallery_LookAround),
            (B.LookDown, TextId.Gallery_LookDown),
            (B.TargetLost, TextId.Gallery_TargetLost),
            (A.WalkStart, TextId.Gallery_WalkStart),
            (A.LimpWalk, TextId.Gallery_LimpWalk),
            (A.WalkStop, TextId.Gallery_WalkStop),
            (A.TurnLeft, TextId.Gallery_TurnLeft),
            (A.TurnRight, TextId.Gallery_TurnRight),
            (C.Duck, TextId.Gallery_DoorDuck),
            (C.Pass, TextId.Gallery_DoorWalk),
            (C.Stand, TextId.Gallery_DoorStand),
            (A.Backhand, TextId.Gallery_AttackBackhand),
            (A.Down, TextId.Gallery_AttackDown),
            (A.Up, TextId.Gallery_AttackUp),
            (A.Final, TextId.Gallery_AttackFinal),
            (B.HitReaction, TextId.Gallery_HitReaction),
            (B.HitToStunned, TextId.Gallery_HitToStunned),
            (B.Stunned, TextId.Gallery_Stunned),
            (B.StunRecovery, TextId.Gallery_StunRecovery),
            (B.LookUnderTable, TextId.Gallery_LookUnderTable),
            (C.Barrel, TextId.Gallery_BarrelOpen),
            (C.BarrelClose, TextId.Gallery_BarrelClose),
            (C.BarrelDrop, TextId.Gallery_BarrelDrop),
            (C.ChestOpen, TextId.Gallery_ChestOpen),
            (C.Locker, TextId.Gallery_LockerOpen),
            (C.LockerClose, TextId.Gallery_LockerClose),
            (C.CurtainLeft, TextId.Gallery_CurtainOpenLeft),
            (C.CurtainRight, TextId.Gallery_CurtainOpenRight),
        };

        /// <summary>Gets the shared test scene folder.</summary>
        public static string Folder => A.GalleryFolder;

        /// <summary>Gets the number of individually playable actions.</summary>
        public static int Count => _entries.Length;

        /// <summary>Gets the controller state at this index.</summary>
        /// <param name="index">Zero-based gallery index.</param>
        /// <returns>Native clip name.</returns>
        public static string Clip(int index) => _entries[index].Clip;

        /// <summary>Gets the localized action name key.</summary>
        /// <param name="index">Zero-based gallery index.</param>
        /// <returns>Label for the action.</returns>
        public static TextId Label(int index) => _entries[index].Label;

        /// <summary>Uses the capture name for direct lookup in Unity.</summary>
        /// <param name="index">Zero-based gallery index.</param>
        /// <returns>Asset path accepted in editor and player.</returns>
        public static string Path(int index) =>
            string.Format(A.ScenePath, Folder, Clip(index));

        /// <summary>
        /// Resolve the action by name, independent of build order.
        /// </summary>
        /// <param name="scene">Short scene name.</param>
        /// <returns>Gallery index or minus one outside the gallery.</returns>
        public static int Index(string scene)
        {
            for (int i = 0; i < Count; ++i)
            {
                if (Clip(i) == scene)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
