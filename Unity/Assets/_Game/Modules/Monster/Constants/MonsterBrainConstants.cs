namespace Project.Monster.Constants
{
    /// <summary>Technical literals owned by MonsterBrain.</summary>
    internal static class MonsterBrainConstants
    {
        /// <summary>Value used by MonsterBrain.Initialize.</summary>
        internal const string Table = "table";

        /// <summary>Value used by MonsterBrain.Decide.</summary>
        internal const string LookDown = "look_down";

        /// <summary>Value used by MonsterBrain.Decide.</summary>
        internal const string LookAround = "look_around";

        /// <summary>Value used by MonsterBrain.Enter.</summary>
        internal const string Alert = "alert";

        /// <summary>Value used by MonsterBrain.Enter.</summary>
        internal const string TargetLost = "target_lost";

        /// <summary>Value used by MonsterBrain.Enter.</summary>
        internal const string HitReaction = "hit_reaction";

        /// <summary>Knees give way after a stunning impact.</summary>
        internal const string HitToStunned = "hit_to_stunned";

        /// <summary>Value used by MonsterBrain.Enter.</summary>
        internal const string Stunned = "stunned";

        /// <summary>Value used by MonsterBrain.Enter.</summary>
        internal const string StunRecovery = "stun_recovery";

        /// <summary>Value used by MonsterBrain.Enter.</summary>
        internal const string Idle = "idle";

        /// <summary>Value used by MonsterBrain.ChoosePatrol.</summary>
        internal const int ChoosePatrolMinArgument1 = 32;

        /// <summary>Value used by MonsterBrain.ChoosePatrol.</summary>
        internal const int ChoosePatrolMinArgument2 = 2;

        /// <summary>Value used by MonsterBrain.TryInspectTable.</summary>
        internal const string LookUnderTable = "look_under_table";
    }
}
