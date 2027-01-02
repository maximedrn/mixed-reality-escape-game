namespace Project.Editor
{
    using System;
    using System.Linq;
    using Project.Core.Constants;
    using Project.Editor.Constants;
    using Project.Interface;
    using Project.Puzzles;
    using UnityEditor;
    using UnityEngine;
    using static Project.Editor.Constants.StationBookLayout;
    using static Project.Editor.SalonPuzzleArt;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Fits a real small grimoire beside every installed station.
    /// </summary>
    internal static class StationBookArt
    {
        /// <summary>
        /// Places the books using the current room and book model.
        /// </summary>
        /// <param name="controller">
        /// The menu controller supplying the model.
        /// </param>
        /// <param name="root">The selected puzzle and exit group.</param>
        /// <param name="room">The fitted room furniture.</param>
        /// <returns>Registered views in station order.</returns>
        internal static PuzzleFolio[] Install(
            GrimoireController controller,
            Transform root,
            Transform room
        )
        {
            using SerializedObject serialized = new(controller);
            GrimoireProp authoring =
                serialized.FindProperty(MenuBookField).objectReferenceValue
                as GrimoireProp;
            EscapeMechanism[] stations =
                root.GetComponentsInChildren<EscapeMechanism>();
            BoxCollider[] tables = room.GetComponentsInChildren<BoxCollider>()
                .Where(box =>
                    box.name.StartsWith(
                        Constants.RoomDecorationConstants.Table,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .ToArray();
            GrimoirePaperArt.Apply(
                authoring.GetComponentInChildren<GrimoireView>(true)
            );
            Physics.SyncTransforms();
            return stations
                .Select(station => Fit(station, authoring, tables))
                .ToArray();
        }

        /// <summary>
        /// Builds a book and a compact oak support for one puzzle.
        /// </summary>
        /// <param name="station">The source of the live puzzle content.</param>
        /// <param name="authoring">
        /// The main book model and world-space canvas.
        /// </param>
        /// <param name="tables">
        /// Measured surfaces available beside puzzles.
        /// </param>
        /// <returns>The installed puzzle book controller.</returns>
        internal static PuzzleFolio Fit(
            EscapeMechanism station,
            GrimoireProp authoring,
            BoxCollider[] tables
        )
        {
            Transform mount =
                station is BookCabinet
                    ? station.transform.Find(BookcaseDisplayLayout.FolioMount)
                    : null;
            Transform support = Node(
                nameof(PuzzleFolio),
                mount ? mount : station.transform,
                mount ? Vector3.zero : Position(station, tables)
            );
            if (station is AlchemyLab)
            {
                support.localRotation = Quaternion.Euler(0f, AlchemyYaw, 0f);
            }

            GrimoireProp prop = Object.Instantiate(authoring, support);
            Transform body = prop.transform;
            body.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            body.localScale = Vector3.one * Scale;
            body.gameObject.SetActive(true);
            if (mount)
            {
                prop.MountStationary(Vector3.zero);
                Transform volume = BookVolume(prop);
                volume.localRotation = Quaternion.Euler(
                    BookcaseDisplayLayout.FolioPitch,
                    0f,
                    0f
                );
                BindVolumeCollider(volume);
            }
            else if (station is AlchemyLab)
            {
                prop.MountOnTable(
                    support.position.y - SalonEscapeLayout.ContactSlop,
                    FlatBookPitch
                );
                BindVolumeCollider(BookVolume(prop));
            }
            else
            {
                prop.MountStationary(Vector3.up * VolumeRise);
                StationLecternArt.Install(body);
            }

            GrimoireView view = prop.GetComponentInChildren<GrimoireView>(true);
            view.gameObject.SetActive(false);
            ParticleSystem[] effects =
                body.GetComponentsInChildren<ParticleSystem>(true);
            foreach (ParticleSystem effect in effects)
            {
                effect.gameObject.SetActive(false);
            }

            PuzzleFolio folio = support.gameObject.AddComponent<PuzzleFolio>();
            folio.Bind(prop, view, station);
            support.gameObject.SetActive(false);
            return folio;
        }

        /// <summary>Finds the bound mesh hierarchy of the open pages.</summary>
        /// <param name="prop">The stationary book.</param>
        /// <returns>The volume supported by the mount.</returns>
        private static Transform BookVolume(GrimoireProp prop)
        {
            using SerializedObject serialized = new(prop);
            SerializedProperty book = serialized.FindProperty(BookVolumeField);
            return (Transform)book.objectReferenceValue;
        }

        /// <summary>Fits a solid collider to the book.</summary>
        /// <param name="volume">The open pages and binding.</param>
        private static void BindVolumeCollider(Transform volume)
        {
            Bounds bounds = RoomDecorationInstaller.LocalBounds(volume);
            BoxCollider collider =
                volume.gameObject.AddComponent<BoxCollider>();
            collider.center = bounds.center;
            collider.size = bounds.size;
        }

        /// <summary>Reserves the safe side of each station.</summary>
        /// <param name="station">The calibrated puzzle transform.</param>
        /// <param name="tables">Candidate tabletops in the room.</param>
        /// <returns>A local placement beside the working area.</returns>
        private static Vector3 Position(
            EscapeMechanism station,
            BoxCollider[] tables
        )
        {
            Transform frame = station.transform;
            if (station is AlchemyLab)
            {
                return AlchemyAt;
            }

            if (station is CounterweightChain)
            {
                return ChainAt;
            }

            foreach (Vector3 spot in TableOptions)
            {
                Vector3 point = frame.TransformPoint(spot);
                if (
                    tables.Any(table => Contains(table, point))
                    && !Physics.CheckBox(
                        point + (Vector3.up * ProbeRise),
                        Probe,
                        frame.rotation,
                        Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore
                    )
                )
                {
                    return spot;
                }
            }

            // Narrow tables need the fixed notebook bracket beside the tray.
            return TableOptions[0];
        }

        /// <summary>
        /// Checks that the footprint fits in a measured surface.
        /// </summary>
        /// <param name="table">The fitted tabletop.</param>
        /// <param name="point">
        /// Proposed center of the book on the table.
        /// </param>
        /// <returns>
        /// Whether the table has clear margins around the center.
        /// </returns>
        private static bool Contains(BoxCollider table, Vector3 point)
        {
            Vector3 local =
                table.transform.InverseTransformPoint(point) - table.center;
            Vector3 half = table.size * UnitConstants.Half;
            return Mathf.Abs(local.y - half.y) <= TableTolerance
                && Mathf.Abs(local.x) + EdgeClearance <= half.x
                && Mathf.Abs(local.z) + EdgeClearance <= half.z;
        }
    }
}
