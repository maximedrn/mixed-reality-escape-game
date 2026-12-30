namespace Project.Editor
{
    using Project.Core.Constants;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>
    /// Paints the alchemy target over the measured stone wall.
    /// </summary>
    internal static class AlchemyWallPaint
    {
        /// <summary>
        /// Creates an ink overlay and a separate impact catcher.
        /// </summary>
        /// <param name="board">The pose selected at an accessible wall.</param>
        /// <returns>The surface that recognizes a thrown potion.</returns>
        internal static Collider Mark(Transform board)
        {
            float depth = SurfaceDepth(board);
            Vector3 center = CrossAt;
            center.z = depth - TargetPaintBias;
            Transform ink = Shape(
                board,
                PrimitiveType.Quad,
                center,
                new Vector3(TargetPaintSize, TargetPaintSize, 1f),
                Pigment()
            );
            Renderer renderer = ink.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            BoxCollider catcher = board.gameObject.AddComponent<BoxCollider>();
            catcher.center = center - (Vector3.forward * TargetCatchDepth);
            catcher.size = new Vector3(
                TargetPaintSize,
                TargetPaintSize,
                TargetCatchDepth
            );
            return catcher;
        }

        /// <summary>Finds the scanned support at the target center.</summary>
        /// <param name="board">The room-relative mounting pose.</param>
        /// <returns>Depth of the closest existing wall surface.</returns>
        private static float SurfaceDepth(Transform board)
        {
            Vector3 center = board.TransformPoint(CrossAt);
            Vector3 origin = center - (board.forward * TargetWallProbe);
            Ray probe = new(origin, board.forward);
            if (
                Physics.Raycast(
                    probe,
                    out RaycastHit hit,
                    TargetWallProbe * UnitConstants.DiameterFactor,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                )
            )
            {
                return board.InverseTransformPoint(hit.point).z;
            }

            return 0f;
        }

        /// <summary>Loads the shared translucent mineral pigment.</summary>
        /// <returns>Material used only by the red wall mark.</returns>
        private static Material Pigment()
        {
            Material paint = AssetDatabase.LoadAssetAtPath<Material>(
                TargetPaintMaterial
            );
            if (paint)
            {
                return paint;
            }

            paint = new Material(Shader.Find(TargetPaintShader));
            AssetDatabase.CreateAsset(paint, TargetPaintMaterial);
            return paint;
        }
    }
}
