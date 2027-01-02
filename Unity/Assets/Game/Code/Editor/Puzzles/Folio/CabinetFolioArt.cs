namespace Project.Editor
{
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Editor.Constants.BookcaseDisplayLayout;
    using static Project.Editor.Constants.EscapeSetLayout;
    using static Project.Editor.SalonPuzzleArt;

    /// <summary>Hangs the clue book on a side-mounted iron bracket.</summary>
    internal static class CabinetFolioArt
    {
        /// <summary>Anchors the clue book beside the case.</summary>
        /// <param name="frame">The measured bookcase front.</param>
        /// <param name="outer">The bookcase's outer dimensions.</param>
        /// <param name="bookShelf">Height of the row of marked books.</param>
        /// <param name="palette">The cabinet's materials.</param>
        internal static void Install(
            Transform frame,
            BoxCollider outer,
            float bookShelf,
            SalonPuzzleArt palette
        )
        {
            float edge = outer.size.x * UnitConstants.Half;
            float height = bookShelf + FolioRise;
            float side = 1f;
            Vector3 panel = SidePanel(frame, outer, edge, height, side);
            Vector3 position = new(
                panel.x + FolioLateralOffset,
                height,
                FolioDepth
            );
            if (
                Physics.CheckBox(
                    frame.TransformPoint(position),
                    FolioClearance,
                    frame.rotation,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                )
            )
            {
                side = -1f;
                panel = SidePanel(frame, outer, edge, height, side);
                position.x = panel.x - FolioLateralOffset;
            }

            Transform mount = Node(FolioMount, frame, position);
            mount.localRotation = Quaternion.Euler(0f, side * FolioYaw, 0f);

            Vector3 plate =
                panel
                + (Vector3.right * (side * PlateSize.x * UnitConstants.Half));
            Vector3 behind =
                position
                + (mount.localRotation * (Vector3.forward * FolioBackOffset));
            Shape(frame, PrimitiveType.Cube, plate, PlateSize, palette.Metal);
            foreach (float level in Sides)
            {
                Vector3 rise = Vector3.up * (level * ArmSpacing);
                Vector3 axis = behind - plate;
                Shape(
                    frame,
                    PrimitiveType.Cube,
                    plate + (axis * UnitConstants.Half) + rise,
                    new Vector3(ArmThickness, ArmThickness, axis.magnitude),
                    palette.Metal
                ).localRotation = Quaternion.LookRotation(axis);
            }
        }

        /// <summary>Measures the panel behind the overhanging trim.</summary>
        /// <param name="frame">The measured bookcase front.</param>
        /// <param name="outer">The bookcase envelope.</param>
        /// <param name="edge">Half the full case width.</param>
        /// <param name="height">Height of the iron attachment.</param>
        /// <param name="side">Which panel to sample.</param>
        /// <returns>Point on the side panel in the bookcase frame.</returns>
        private static Vector3 SidePanel(
            Transform frame,
            BoxCollider outer,
            float edge,
            float height,
            float side
        )
        {
            Vector3 start = new(
                side * (edge + FolioLateralOffset),
                height,
                SidePlateDepth
            );
            Ray ray = new(frame.TransformPoint(start), -side * frame.right);
            float reach =
                FolioLateralOffset
                + (SideTrimInset * UnitConstants.DiameterFactor);
            if (
                outer.TryGetComponent(out MeshCollider mesh)
                && mesh.Raycast(ray, out RaycastHit hit, reach)
            )
            {
                return frame.InverseTransformPoint(hit.point);
            }

            return new Vector3(
                side * (edge - SideTrimInset),
                height,
                SidePlateDepth
            );
        }
    }
}
