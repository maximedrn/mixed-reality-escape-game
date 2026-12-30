namespace Project.Editor
{
    using System.IO;
    using Project.Monster;
    using UnityEditor;
    using static Project.Editor.Constants.AnimationMenuPaths;

    /// <summary>
    /// Open each authored animation scene through its catalog.
    /// </summary>
    internal static class AnimationPreviewCommands
    {
        /// <summary>Runs open alert in the editor.</summary>
        [MenuItem(Alert)]
        private static void OpenAlert() => Preview(Alert);

        /// <summary>Runs open attack backhand in the editor.</summary>
        [MenuItem(AttackBackhand)]
        private static void OpenAttackBackhand() => Preview(AttackBackhand);

        /// <summary>Runs open attack down in the editor.</summary>
        [MenuItem(AttackDown)]
        private static void OpenAttackDown() => Preview(AttackDown);

        /// <summary>Runs open attack final in the editor.</summary>
        [MenuItem(AttackFinal)]
        private static void OpenAttackFinal() => Preview(AttackFinal);

        /// <summary>Runs open attack up in the editor.</summary>
        [MenuItem(AttackUp)]
        private static void OpenAttackUp() => Preview(AttackUp);

        /// <summary>Runs open barrel close in the editor.</summary>
        [MenuItem(BarrelClose)]
        private static void OpenBarrelClose() => Preview(BarrelClose);

        /// <summary>Runs open barrel drop in the editor.</summary>
        [MenuItem(BarrelDrop)]
        private static void OpenBarrelDrop() => Preview(BarrelDrop);

        /// <summary>Runs open barrel open in the editor.</summary>
        [MenuItem(BarrelOpen)]
        private static void OpenBarrelOpen() => Preview(BarrelOpen);

        /// <summary>Runs open chest open in the editor.</summary>
        [MenuItem(ChestOpen)]
        private static void OpenChestOpen() => Preview(ChestOpen);

        /// <summary>Runs open curtain open left in the editor.</summary>
        [MenuItem(CurtainOpenLeft)]
        private static void OpenCurtainOpenLeft() => Preview(CurtainOpenLeft);

        /// <summary>Runs open curtain open right in the editor.</summary>
        [MenuItem(CurtainOpenRight)]
        private static void OpenCurtainOpenRight() => Preview(CurtainOpenRight);

        /// <summary>Runs open door duck in the editor.</summary>
        [MenuItem(DoorDuck)]
        private static void OpenDoorDuck() => Preview(DoorDuck);

        /// <summary>Runs open door stand in the editor.</summary>
        [MenuItem(DoorStand)]
        private static void OpenDoorStand() => Preview(DoorStand);

        /// <summary>Runs open door walk in the editor.</summary>
        [MenuItem(DoorWalk)]
        private static void OpenDoorWalk() => Preview(DoorWalk);

        /// <summary>Runs open hit reaction in the editor.</summary>
        [MenuItem(HitReaction)]
        private static void OpenHitReaction() => Preview(HitReaction);

        /// <summary>Runs open hit to stunned in the editor.</summary>
        [MenuItem(HitToStunned)]
        private static void OpenHitToStunned() => Preview(HitToStunned);

        /// <summary>Runs open idle in the editor.</summary>
        [MenuItem(Idle)]
        private static void OpenIdle() => Preview(Idle);

        /// <summary>Runs open idle exhausted in the editor.</summary>
        [MenuItem(IdleExhausted)]
        private static void OpenIdleExhausted() => Preview(IdleExhausted);

        /// <summary>Runs open limp walk in the editor.</summary>
        [MenuItem(LimpWalk)]
        private static void OpenLimpWalk() => Preview(LimpWalk);

        /// <summary>Runs open locker close in the editor.</summary>
        [MenuItem(LockerClose)]
        private static void OpenLockerClose() => Preview(LockerClose);

        /// <summary>Runs open locker open in the editor.</summary>
        [MenuItem(LockerOpen)]
        private static void OpenLockerOpen() => Preview(LockerOpen);

        /// <summary>Runs open look around in the editor.</summary>
        [MenuItem(LookAround)]
        private static void OpenLookAround() => Preview(LookAround);

        /// <summary>Runs open look down in the editor.</summary>
        [MenuItem(LookDown)]
        private static void OpenLookDown() => Preview(LookDown);

        /// <summary>Runs open look under table in the editor.</summary>
        [MenuItem(LookUnderTable)]
        private static void OpenLookUnderTable() => Preview(LookUnderTable);

        /// <summary>Runs open stun recovery in the editor.</summary>
        [MenuItem(StunRecovery)]
        private static void OpenStunRecovery() => Preview(StunRecovery);

        /// <summary>Runs open stunned in the editor.</summary>
        [MenuItem(Stunned)]
        private static void OpenStunned() => Preview(Stunned);

        /// <summary>Runs open target lost in the editor.</summary>
        [MenuItem(TargetLost)]
        private static void OpenTargetLost() => Preview(TargetLost);

        /// <summary>Runs open turn left in the editor.</summary>
        [MenuItem(TurnLeft)]
        private static void OpenTurnLeft() => Preview(TurnLeft);

        /// <summary>Runs open turn right in the editor.</summary>
        [MenuItem(TurnRight)]
        private static void OpenTurnRight() => Preview(TurnRight);

        /// <summary>Runs open walk start in the editor.</summary>
        [MenuItem(WalkStart)]
        private static void OpenWalkStart() => Preview(WalkStart);

        /// <summary>Runs open walk stop in the editor.</summary>
        [MenuItem(WalkStop)]
        private static void OpenWalkStop() => Preview(WalkStop);

        /// <summary>
        /// Opens the authored scene for the selected animation.
        /// </summary>
        /// <param name="menu">Unity menu path whose leaf is the clip.</param>
        private static void Preview(string menu)
        {
            if (!DevelopmentScenePlayer.CanOpen())
            {
                return;
            }

            int index = MonsterGallery.Index(Path.GetFileName(menu));
            string scene = MonsterGallery.Path(index);
            if (!File.Exists(scene))
            {
                MonsterGalleryBuild.Generate();
            }

            DevelopmentScenePlayer.Play(scene);
        }
    }
}
