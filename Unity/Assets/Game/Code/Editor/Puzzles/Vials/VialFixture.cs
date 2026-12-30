namespace Project.Editor
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions;
    using UnityEngine;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>Authors rounded glass and threaded caps.</summary>
    internal static class VialFixture
    {
        /// <summary>Fits curved glass above a flat foot.</summary>
        /// <param name="box">The previously authored bottle bounds.</param>
        /// <returns>The rounded glass collider.</returns>
        internal static CapsuleCollider RoundGlass(BoxCollider box)
        {
            CapsuleCollider glass =
                box.gameObject.AddComponent<CapsuleCollider>();
            glass.center = box.center;
            glass.height = box.size.y;
            glass.radius =
                Mathf.Min(box.size.x, box.size.z) * UnitConstants.Half;
            Vector3 bottom =
                box.center
                + (
                    Vector3.down
                    * ((box.size.y - VialFootDepth) * UnitConstants.Half)
                );
            box.center = bottom;
            box.size = new Vector3(
                glass.radius * VialFootWidth,
                VialFootDepth,
                glass.radius * VialFootWidth
            );
            return glass;
        }

        /// <summary>Connects the bottle's glass and movable stopper.</summary>
        /// <param name="body">The throwable glass body.</param>
        /// <param name="glass">The round grab and collision surface.</param>
        /// <param name="cork">The original textured cap.</param>
        /// <param name="mounted">
        /// Whether it rests until first picked up.
        /// </param>
        internal static void Bind(
            Rigidbody body,
            Collider glass,
            Transform cork,
            bool mounted = false
        )
        {
            ScrewCapContact cap = null;
            if (cork && cork.TryGetComponent(out Renderer renderer))
            {
                Transform point = Node(
                    nameof(ScrewCapContact),
                    body.transform,
                    Vector3.zero
                );
                Bounds bounds = renderer.localBounds;
                point.SetPositionAndRotation(
                    cork.TransformPoint(bounds.center),
                    cork.rotation
                );
                CapsuleCollider volume =
                    point.gameObject.AddComponent<CapsuleCollider>();
                Vector3 relative = new(
                    Mathf.Abs(cork.lossyScale.x / point.lossyScale.x),
                    Mathf.Abs(cork.lossyScale.y / point.lossyScale.y),
                    Mathf.Abs(cork.lossyScale.z / point.lossyScale.z)
                );
                Vector3 size = Vector3.Scale(bounds.size, relative);
                volume.radius = Mathf.Min(size.x, size.z) * UnitConstants.Half;
                volume.height = Mathf.Max(
                    size.y,
                    UnitConstants.DiameterFactor * volume.radius
                );
                volume.isTrigger = true;
                cap = point.gameObject.AddComponent<ScrewCapContact>();
                cap.Bind(cork, body);
            }

            body.maxDepenetrationVelocity = GameConfiguration.Float(
                SettingId.Escape_VialSeparationSpeed
            );
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode =
                CollisionDetectionMode.ContinuousDynamic;
            PortableItemFactory.FitGrip(
                body,
                glass,
                cap,
                radial: true,
                mounted: mounted
            );
        }
    }
}
