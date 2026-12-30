namespace Project.Editor
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using UnityEngine;

    /// <summary>
    /// Authors the shared physics, impact and grip of a prop.
    /// </summary>
    internal static class PortableItemFactory
    {
        /// <summary>Fits the common components to an authored shape.</summary>
        /// <param name="prop">The object that owns its rigidbody.</param>
        /// <param name="shape">The physical surface the hand holds.</param>
        /// <param name="mass">The default mass in kilograms.</param>
        /// <param name="cue">The sound made on impact.</param>
        /// <param name="mounted">Whether it starts parked on a support.</param>
        /// <param name="fragile">Whether its glass can break on impact.</param>
        /// <param name="bindGrip">
        /// Whether to bind the supplied collider now.
        /// </param>
        /// <returns>The prop's native physics body.</returns>
        internal static Rigidbody Configure(
            GameObject prop,
            Collider shape,
            float mass,
            WorldCue cue,
            bool mounted = false,
            bool fragile = false,
            bool bindGrip = true
        )
        {
            if (!prop.TryGetComponent(out Rigidbody body))
            {
                body = prop.AddComponent<Rigidbody>();
                body.mass = mass;
                body.isKinematic = mounted;
                body.interpolation = RigidbodyInterpolation.Interpolate;
            }

            if (!prop.TryGetComponent(out ItemImpactEmitter impact))
            {
                impact = prop.AddComponent<ItemImpactEmitter>();
                ImpactRule rule = fragile
                    ? new ImpactRule
                    {
                        Effect = ImpactEffect.Reaction,
                        MinImpactStrength = GameConfiguration.Float(
                            SettingId.Decor_Impact
                        ),
                    }
                    : default;
                impact.Configure(fragile, rule);
            }

            impact.SetImpactCue(cue);
            if (bindGrip && !prop.TryGetComponent(out ObjectGrip _))
            {
                FitGrip(body, shape, radial: mounted, mounted: mounted);
            }

            return body;
        }

        /// <summary>
        /// Binds a shaped grip and its optional moving stopper.
        /// </summary>
        /// <param name="body">The native physics body.</param>
        /// <param name="shape">The collider used by the pads.</param>
        /// <param name="cap">A separately manipulated contact.</param>
        /// <param name="radial">
        /// Whether the fingers wrap around its axis.
        /// </param>
        /// <param name="mounted">Whether it can drop from a support.</param>
        internal static void FitGrip(
            Rigidbody body,
            Collider shape,
            ScrewCapContact cap = null,
            bool radial = false,
            bool mounted = false
        )
        {
            if (!body.TryGetComponent(out ObjectGrip grip))
            {
                grip = body.gameObject.AddComponent<ObjectGrip>();
            }

            grip.Bind(shape, cap, radial, mounted);
        }
    }
}
