namespace Project.Monster
{
    using Project.Core.Configuration;
    using A = Project.Monster.Constants.MonsterAnimationConstants;
    using B = Project.Monster.Constants.MonsterBrainConstants;
    using C = Project.Monster.Constants.MonsterContactConstants;

    /// <summary>One stable route per state, in inspection order.</summary>
    public static class MonsterGallery
    {
        private static readonly (
            string Clip,
            TextId Label,
            string Folder
        )[] _entries =
        {
            (B.Idle, TextId.Gallery_Idle, A.IdleFolder),
            (A.IdleExhausted, TextId.Gallery_IdleExhausted, A.IdleFolder),
            (B.Alert, TextId.Gallery_Alert, A.AwarenessFolder),
            (B.LookAround, TextId.Gallery_LookAround, A.AwarenessFolder),
            (B.LookDown, TextId.Gallery_LookDown, A.AwarenessFolder),
            (B.TargetLost, TextId.Gallery_TargetLost, A.AwarenessFolder),
            (A.WalkStart, TextId.Gallery_WalkStart, A.LocomotionFolder),
            (A.LimpWalk, TextId.Gallery_LimpWalk, A.LocomotionFolder),
            (A.WalkStop, TextId.Gallery_WalkStop, A.LocomotionFolder),
            (A.TurnLeft, TextId.Gallery_TurnLeft, A.LocomotionFolder),
            (A.TurnRight, TextId.Gallery_TurnRight, A.LocomotionFolder),
            (C.Duck, TextId.Gallery_DoorDuck, A.DoorsFolder),
            (C.Pass, TextId.Gallery_DoorWalk, A.DoorsFolder),
            (C.Stand, TextId.Gallery_DoorStand, A.DoorsFolder),
            (A.Backhand, TextId.Gallery_AttackBackhand, A.AttacksFolder),
            (A.Down, TextId.Gallery_AttackDown, A.AttacksFolder),
            (A.Up, TextId.Gallery_AttackUp, A.AttacksFolder),
            (A.Final, TextId.Gallery_AttackFinal, A.AttacksFolder),
            (B.HitReaction, TextId.Gallery_HitReaction, A.StunFolder),
            (B.HitToStunned, TextId.Gallery_HitToStunned, A.StunFolder),
            (B.Stunned, TextId.Gallery_Stunned, A.StunFolder),
            (B.StunRecovery, TextId.Gallery_StunRecovery, A.StunFolder),
            (
                B.LookUnderTable,
                TextId.Gallery_LookUnderTable,
                A.AwarenessFolder
            ),
            (C.Barrel, TextId.Gallery_BarrelOpen, A.ContainersFolder),
            (C.BarrelClose, TextId.Gallery_BarrelClose, A.ContainersFolder),
            (C.BarrelDrop, TextId.Gallery_BarrelDrop, A.ContainersFolder),
            (C.ChestOpen, TextId.Gallery_ChestOpen, A.ContainersFolder),
            (C.Locker, TextId.Gallery_LockerOpen, A.DoorsFolder),
            (C.LockerClose, TextId.Gallery_LockerClose, A.DoorsFolder),
            (C.CurtainLeft, TextId.Gallery_CurtainOpenLeft, A.CurtainsFolder),
            (C.CurtainRight, TextId.Gallery_CurtainOpenRight, A.CurtainsFolder),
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
            string.Format(
                A.ScenePath,
                Folder,
                _entries[index].Folder,
                Clip(index)
            );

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
