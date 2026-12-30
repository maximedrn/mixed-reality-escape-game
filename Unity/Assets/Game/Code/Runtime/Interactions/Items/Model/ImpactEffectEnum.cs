namespace Project.Interactions
{
    /// <summary>Describes the effect that an item impact can apply.</summary>
    public enum ImpactEffect
    {
        /// <summary>No direct effect.</summary>
        None,

        /// <summary>
        /// A reaction animation without a lasting movement modifier.
        /// </summary>
        Reaction,

        /// <summary>A temporary movement-speed reduction.</summary>
        Slow,

        /// <summary>A temporary interruption of movement and attacks.</summary>
        Stun,
    }
}
