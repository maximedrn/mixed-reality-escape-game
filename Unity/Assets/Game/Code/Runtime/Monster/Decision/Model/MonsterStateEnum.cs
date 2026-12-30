namespace Project.Monster
{
    /// <summary>Represents the high-level behavior of the monster.</summary>
    public enum MonsterState
    {
        /// <summary>Patrols the room without a current contact.</summary>
        Patrol,

        /// <summary>Reacts to a newly perceived stimulus.</summary>
        Alert,

        /// <summary>Approaches an estimated observation.</summary>
        Investigate,

        /// <summary>Examines the area around a remembered lead.</summary>
        Search,

        /// <summary>Pursues current visual evidence.</summary>
        Chase,

        /// <summary>Performs an attack action.</summary>
        Attack,

        /// <summary>Has lost contact and must choose how to proceed.</summary>
        TargetLost,

        /// <summary>Reacts to a physical item impact.</summary>
        HitReaction,

        /// <summary>Is temporarily incapacitated.</summary>
        Stunned,

        /// <summary>Recovers before resuming movement or attack.</summary>
        Recover,
    }
}
