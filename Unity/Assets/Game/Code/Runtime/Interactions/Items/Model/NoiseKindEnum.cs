namespace Project.Interactions
{
    /// <summary>Classifies semantic sounds emitted by gameplay.</summary>
    public enum NoiseKind
    {
        /// <summary>An item hit a physical surface.</summary>
        ItemCollision,

        /// <summary>The monster generated its own footstep.</summary>
        MonsterFootstep,

        /// <summary>Another gameplay stimulus.</summary>
        Other,

        /// <summary>
        /// The first substantial impact of an intentional throw.
        /// </summary>
        ThrownItem,
    }
}
