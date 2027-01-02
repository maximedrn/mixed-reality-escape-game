namespace Project.Editor
{
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using Project.Interactions;
    using Project.Puzzles;
    using UnityEngine;
    using static Project.Editor.SalonPuzzleArt;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Extracts visual samples from the real gameplay fixtures.
    /// </summary>
    internal static class WorkshopGearCatalog
    {
        /// <summary>Builds the portable and articulated exhibits.</summary>
        /// <param name="root">Scene container of the catalog.</param>
        /// <param name="palette">
        /// Rendering palette shared with the puzzles.
        /// </param>
        /// <returns>Inactive templates activated by the viewing bay.</returns>
        internal static List<GameObject> Create(
            Transform root,
            SalonPuzzleArt palette
        )
        {
            Transform models = Node(
                nameof(WorkshopGearCatalog),
                root,
                Vector3.zero
            );
            models.gameObject.SetActive(false);
            Transform staging = Node(
                nameof(EscapeFixtureBuilder),
                models,
                Vector3.zero
            );
            EscapeFixtureBuilder builder = new(palette);
            List<GameObject> assets = new();
            AddLab(builder, staging, models, assets);
            AddCabinet(builder, staging, models, assets);
            AddMechanisms(builder, staging, models, assets);
            Object.DestroyImmediate(staging.gameObject);
            return assets;
        }

        /// <summary>
        /// Adds the vials, the cast-metal pot and the reward key.
        /// </summary>
        /// <param name="builder">The production fixture builder.</param>
        /// <param name="staging">
        /// Temporary dark instance used as source.
        /// </param>
        /// <param name="models">Parent retaining the visual samples.</param>
        /// <param name="assets">Gallery inventory to fill.</param>
        private static void AddLab(
            EscapeFixtureBuilder builder,
            Transform staging,
            Transform models,
            List<GameObject> assets
        )
        {
            Transform frame = Node(nameof(AlchemyLab), staging, Vector3.zero);
            AlchemyLab lab = builder.BuildLab(
                frame,
                PuzzleRoomLayout.LaboratorySize
            );
            int index = 0;
            foreach (
                VialLiquid vial in frame.GetComponentsInChildren<VialLiquid>(
                    true
                )
            )
            {
                string label = GameConfiguration.Format(
                    TextId.Workspace_AssetVial,
                    ++index
                );
                assets.Add(CloneVisual(vial.transform, models, label));
            }

            assets.Add(
                CloneVisual(
                    frame.Find(nameof(AlchemyWorkshopArt.Pot)),
                    models,
                    GameConfiguration.Text(TextId.Workspace_AssetCauldron)
                )
            );
            assets.Add(
                CloneVisual(
                    lab.Key.transform,
                    models,
                    GameConfiguration.Text(TextId.Workspace_AssetKey)
                )
            );
        }

        /// <summary>Adds all marked book variants from the cabinet.</summary>
        /// <param name="builder">The production fixture builder.</param>
        /// <param name="staging">Temporary hierarchy for the cabinet.</param>
        /// <param name="models">Parent retaining the visual samples.</param>
        /// <param name="assets">Gallery inventory to fill.</param>
        private static void AddCabinet(
            EscapeFixtureBuilder builder,
            Transform staging,
            Transform models,
            List<GameObject> assets
        )
        {
            Transform frame = Node(nameof(BookCabinet), staging, Vector3.zero);
            BoxCollider outer = frame.gameObject.AddComponent<BoxCollider>();
            outer.size = PuzzleRoomLayout.Case;
            BookCabinet cabinet = builder.BuildCabinet(
                frame,
                outer,
                PuzzleRoomLayout.SampleBookRows
            );
            int index = 0;
            foreach (
                PuzzlePiece piece in frame.GetComponentsInChildren<PuzzlePiece>(
                    true
                )
            )
            {
                if (
                    piece != cabinet.Key
                    && piece.name != EscapeSetLayout.BookDecoration
                )
                {
                    string label = GameConfiguration.Format(
                        TextId.Workspace_AssetBook,
                        ++index
                    );
                    assets.Add(CloneVisual(piece.transform, models, label));
                }
            }
        }

        /// <summary>Adds the maze, chain and portable counterweight.</summary>
        /// <param name="builder">The production fixture builder.</param>
        /// <param name="staging">
        /// Temporary hierarchy for the mechanisms.
        /// </param>
        /// <param name="models">Parent retaining the visual samples.</param>
        /// <param name="assets">Gallery inventory to fill.</param>
        private static void AddMechanisms(
            EscapeFixtureBuilder builder,
            Transform staging,
            Transform models,
            List<GameObject> assets
        )
        {
            Transform mazeFrame = Node(nameof(TiltMaze), staging, Vector3.zero);
            TiltMaze maze = builder.BuildMaze(mazeFrame);
            maze.ResetRun(
                new System.Random(QuestWorkshopLayout.MazeSampleSeed)
            );
            assets.Add(
                CloneVisual(
                    mazeFrame.Find(nameof(TiltMaze)),
                    models,
                    maze.Title
                )
            );

            Transform chainFrame = Node(
                nameof(CounterweightChain),
                staging,
                Vector3.zero
            );
            CounterweightChain chain = builder.BuildCounterweight(
                chainFrame,
                PuzzleRoomLayout.ChainStops
            );
            assets.Add(
                CloneVisual(
                    chainFrame.Find(nameof(CounterweightChain)),
                    models,
                    chain.Title
                )
            );
            PuzzlePiece[] weights =
                chainFrame.GetComponentsInChildren<PuzzlePiece>(true);
            foreach (PuzzlePiece piece in weights)
            {
                if (piece != chain.Key)
                {
                    assets.Add(
                        CloneVisual(
                            piece.transform,
                            models,
                            GameConfiguration.Text(TextId.Workspace_AssetWeight)
                        )
                    );
                }
            }
        }

        /// <summary>
        /// Copies the geometry without retaining puzzle scripts.
        /// </summary>
        /// <param name="source">The visual and collider hierarchy.</param>
        /// <param name="parent">Inactive gallery templates container.</param>
        /// <param name="title">The name shown for the model.</param>
        /// <returns>The serialized visual template.</returns>
        private static GameObject CloneVisual(
            Transform source,
            Transform parent,
            string title
        )
        {
            GameObject sample = Object.Instantiate(source.gameObject, parent);
            sample.name = title;
            sample.SetActive(true);
            MonoBehaviour[] scripts =
                sample.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (MonoBehaviour behaviour in scripts)
            {
                Object.DestroyImmediate(behaviour);
            }

            foreach (Light light in sample.GetComponentsInChildren<Light>(true))
            {
                light.enabled = false;
            }

            return sample;
        }
    }
}
