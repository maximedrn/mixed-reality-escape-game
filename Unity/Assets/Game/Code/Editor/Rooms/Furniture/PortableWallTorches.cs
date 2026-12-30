namespace Project.Editor
{
    using System.Linq;
    using Project.Interactions;
    using UnityEngine;
    using static Project.Editor.Constants.RoomDecorationConstants;

    /// <summary>
    /// Separates the detachable torch from its fixed wall bracket.
    /// </summary>
    internal static class PortableWallTorches
    {
        /// <summary>Upgrades the fitted and flattened room export.</summary>
        /// <param name="room">Root of the aligned room.</param>
        internal static void Install(Transform room)
        {
            Transform[] parts = room.GetComponentsInChildren<Transform>(true);
            Transform[] shafts = parts
                .Where(part => part.name == TorchShaft)
                .ToArray();
            foreach (Transform shaft in shafts)
            {
                if (shaft.parent.name != PortableTorch)
                {
                    Mount(shaft, shafts, parts);
                }

                Refinish(shaft);
            }
        }

        /// <summary>
        /// Moves the hot parts and lights onto the portable body.
        /// </summary>
        /// <param name="shaft">The wooden handle used for the grip.</param>
        /// <param name="shafts">Both authored handles in the room.</param>
        /// <param name="parts">Existing meshes and light transforms.</param>
        private static void Mount(
            Transform shaft,
            Transform[] shafts,
            Transform[] parts
        )
        {
            Bounds handle = RoomDecorationInstaller.LocalBounds(shaft);
            Transform support = shaft.parent;
            Transform torch = new GameObject(PortableTorch).transform;
            torch.SetParent(support, false);
            torch.SetPositionAndRotation(shaft.position, shaft.rotation);
            BoxCollider grip = torch.gameObject.AddComponent<BoxCollider>();
            grip.size = Vector3.Scale(handle.size, shaft.localScale);
            grip.center = Vector3.Scale(handle.center, shaft.localScale);

            // The wall plate and its bent support remain in the scene.
            // The flame's descendants stay with its existing visual root.
            foreach (Transform part in parts)
            {
                if (
                    PortableTorchParts.Contains(part.name)
                    && !part.IsChildOf(torch)
                    && Nearest(part.position, shafts) == shaft
                )
                {
                    part.SetParent(torch, true);
                }
            }

            shaft.SetParent(torch, true);
            RoomDecorationInstaller.BindPortable(
                torch.gameObject,
                grip,
                WorldCue.Wood,
                mounted: true
            );
        }

        /// <summary>
        /// Restores wood grain and forged metal on existing props.
        /// </summary>
        /// <param name="shaft">The mounted wooden grip.</param>
        private static void Refinish(Transform shaft)
        {
            if (shaft.TryGetComponent(out Renderer wood))
            {
                wood.sharedMaterial = FittedCabinetFinish.Oak();
            }

            Material iron = DoorWorkshop.Iron();
            foreach (Transform piece in shaft.parent)
            {
                if (
                    TorchHardware.Contains(piece.name)
                    && piece.TryGetComponent(out Renderer part)
                )
                {
                    part.sharedMaterial = iron;
                }
            }
        }

        /// <summary>Finds which flattened fixture owned a part.</summary>
        /// <param name="point">Part position in room space.</param>
        /// <param name="shafts">Available torch handles.</param>
        /// <returns>Handle nearest the part.</returns>
        private static Transform Nearest(Vector3 point, Transform[] shafts) =>
            shafts
                .OrderBy(shaft => (shaft.position - point).sqrMagnitude)
                .First();
    }
}
