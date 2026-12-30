namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Newtonsoft.Json.Linq;
    using Project.Core.Configuration;
    using Project.Spatial.Constants;
    using Project.Spatial.Infrastructure;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using static Project.Editor.Constants.ScanSpaceSceneBuilderConstants;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Bakes measured furniture into a copy of an editable, physically aligned
    /// room.
    /// </summary>
    internal static class ScanSpaceSceneBuilder
    {
        private static readonly Dictionary<string, string[]> _models = new()
        {
            { Table, new[] { TableLarge, Workbench } },
            { Chair, new[] { Chair1 } },
            {
                Storage,
                new[]
                {
                    Bookcase2,
                    Cabinet,
                    NightstandShelf,
                    ShelfArch,
                    CrateWooden,
                    ShelfSimple,
                }
            },
        };

        /// <summary>Generates.</summary>
        /// <param name="sourceScene">The source scene.</param>
        /// <param name="scanSpacePath">The scan space path.</param>
        /// <param name="plan">The plan.</param>
        /// <param name="quest">The Quest.</param>
        /// <param name="fit">The fit.</param>
        /// <param name="keepUnmatched">Whether to use keep unmatched.</param>
        /// <returns>The resulting string.</returns>
        public static string Generate(
            string sourceScene,
            string scanSpacePath,
            ScanSpaceRoom.Plan plan,
            ScanSpaceRoom.Plan quest,
            ScanSpaceAlignment.Fit fit,
            bool keepUnmatched
        )
        {
            string scanPath = Path.Combine(
                Path.GetDirectoryName(sourceScene),
                RoomSnapshotFileConstants.ScanFileName
            );
            Directory.CreateDirectory(LocalRoot);
            string folder = AssetDatabase.GenerateUniqueAssetPath(
                string.Format(GenerateFormat, LocalRoot, DateTime.Now)
            );
            string scenePath = string.Format(GenerateFormat2, folder);
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            try
            {
                if (!AssetDatabase.CopyAsset(sourceScene, scenePath))
                {
                    throw new IOException(
                        GameConfiguration.Text(
                            TextId.Editor_ScanBuild_DuplicateFailed
                        )
                    );
                }

                Scene scene = EditorSceneManager.OpenScene(scenePath);
                FixedRoomAlignment alignment =
                    Object.FindFirstObjectByType<FixedRoomAlignment>();
                RoomSnapshotPreview content =
                    Object.FindFirstObjectByType<RoomSnapshotPreview>();
                if (!alignment || !content)
                {
                    throw new InvalidDataException(
                        GameConfiguration.Text(
                            TextId.Editor_ScanBuild_OriginalRequired
                        )
                    );
                }

                using SerializedObject settings = new SerializedObject(
                    alignment
                );
                if (
                    settings.FindProperty(RoomUuid).stringValue != quest.RoomId
                    || settings.FindProperty(Content).objectReferenceValue
                        != content.gameObject
                )
                {
                    throw new InvalidDataException(
                        GameConfiguration.Text(
                            TextId.Editor_ScanBuild_ScanMismatch
                        )
                    );
                }

                Transform root = content.transform;
                if (root.Find(FurnitureRootName))
                {
                    throw new InvalidDataException(
                        GameConfiguration.Text(
                            TextId.Editor_ScanBuild_AlreadyImported
                        )
                    );
                }

                Dictionary<string, GameObject> prefabs = LoadPrefabs(plan);
                List<CapturedFurniture> captured = FindCapturedFurniture(root);
                Bounds[] imported = plan
                    .Furniture.Select(item => AlignedBounds(item, fit.Pose))
                    .ToArray();
                HashSet<int> replaced = MatchFurniture(
                    plan.Furniture,
                    imported,
                    captured
                );
                for (int i = 0; i < captured.Count; i++)
                {
                    if (!keepUnmatched || replaced.Contains(i))
                    {
                        Object.DestroyImmediate(captured[i].Object);
                    }
                }

                GameObject group = new GameObject(FurnitureRootName);
                group.transform.SetParent(root, false);
                string meshes = string.Format(GenerateFormat3, folder);
                IEnumerable<int> visible = Enumerable
                    .Range(0, plan.Furniture.Count)
                    .Where(i => plan.Furniture[i].Category != Bed);
                foreach (int i in visible)
                {
                    ScanSpaceRoom.Furniture item = plan.Furniture[i];

                    EditorUtility.DisplayProgressBar(
                        GameConfiguration.Text(
                            TextId.Editor_ScanBuild_ProgressTitle
                        ),
                        GameConfiguration.Format(
                            TextId.Editor_ScanBuild_Progress,
                            i + 1,
                            plan.Furniture.Count,
                            item.Category
                        ),
                        (float)i / plan.Furniture.Count
                    );
                    GameObject prefab = SelectTemplate(item, prefabs);
                    BakeFurniture(
                        group.transform,
                        item,
                        prefab,
                        fit.Pose,
                        meshes,
                        i
                    );
                }

                FixedRoomRenderBudget.Configure(root, scenePath);
                File.Copy(
                    scanPath,
                    string.Format(
                        GenerateFormat4,
                        folder,
                        RoomSnapshotFileConstants.ScanFileName
                    )
                );
                string sourceName =
                    ScanSpace + Path.GetExtension(scanSpacePath);
                File.Copy(
                    scanSpacePath,
                    string.Format(GenerateFormat4, folder, sourceName)
                );
                int replacedFurniture = keepUnmatched
                    ? replaced.Count
                    : captured.Count;
                Vector3 translation = fit.Pose.Offset;
                JObject record = new JObject
                {
                    [RecordSourceScene] = sourceScene,
                    [RecordSourceFile] = sourceName,
                    [RecordYawDegrees] = fit.Pose.Yaw,
                    [RecordTranslationMeters] = new JObject
                    {
                        [RecordX] = translation.x,
                        [RecordY] = translation.y,
                        [RecordZ] = translation.z,
                    },
                    [RecordWallCoverage] = fit.Coverage,
                    [RecordWallRmsMeters] = fit.Rms,
                    [RecordImportedFurniture] = plan.Furniture.Count,
                    [RecordReplacedFurniture] = replacedFurniture,
                };
                File.WriteAllText(
                    string.Format(GenerateFormat5, folder),
                    record.ToString()
                );
                AssetDatabase.Refresh();
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, scenePath))
                {
                    throw new IOException(
                        GameConfiguration.Text(
                            TextId.Editor_ScanBuild_SaveFailed
                        )
                    );
                }

                Selection.activeGameObject = group;
                Debug.Log(
                    GameConfiguration.Format(
                        TextId.Editor_ScanBuild_Summary,
                        plan.Furniture.Count,
                        replacedFurniture,
                        fit.Coverage,
                        fit.Rms,
                        scenePath
                    )
                );
                return scenePath;
            }
            catch
            {
                EditorSceneManager.OpenScene(sourceScene);
                AssetDatabase.DeleteAsset(folder);
                throw;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>Restores first furniture name.</summary>
        /// <param name="group">The group.</param>
        /// <param name="scenePath">The scene path.</param>
        internal static void RestoreFirstFurnitureName(
            Transform group,
            string scenePath
        )
        {
            Transform firstPiece = group.Find(ScanSpaceFurniture2);
            if (!firstPiece)
            {
                return;
            }

            string folder = Path.GetDirectoryName(scenePath);
            string recordPath = Path.Combine(folder, ScanSpaceAlignmentJson);
            if (!File.Exists(recordPath))
            {
                return;
            }

            JObject record = JObject.Parse(File.ReadAllText(recordPath));
            ScanSpaceRoom.Plan plan = ScanSpaceRoom.Read(
                Path.Combine(folder, record.Value<string>(RecordSourceFile))
            );
            if (
                plan.Furniture.Count == 0
                || !firstPiece.TryGetComponent(out BoxCollider collider)
            )
            {
                return;
            }

            ScanSpaceRoom.Furniture item = plan.Furniture[0];
            if (
                (item.Size - collider.size).magnitude
                > RestoreFirstFurnitureNameValue
            )
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(
                        TextId.Editor_ScanBuild_FirstFurnitureMismatch
                    )
                );
            }

            GameObject prefab = SelectTemplate(item, LoadPrefabs(plan));
            firstPiece.name = FurnitureName(item, prefab, 0);
            EditorUtility.SetDirty(firstPiece.gameObject);
        }

        /// <summary>Reconciles existing furniture.</summary>
        /// <param name="root">The root of the object hierarchy.</param>
        /// <returns>The resulting int.</returns>
        internal static int ReconcileExistingFurniture(Transform root)
        {
            Transform scanSpace = root.Find(FurnitureRootName);
            if (!scanSpace)
            {
                return 0;
            }

            Bounds[] measured = scanSpace
                .GetComponentsInChildren<MeshFilter>(true)
                .Where(filter => filter.sharedMesh)
                .Select(filter =>
                {
                    Matrix4x4 toRoom =
                        root.worldToLocalMatrix
                        * filter.transform.localToWorldMatrix;
                    return TransformBounds(filter.sharedMesh.bounds, toRoom);
                })
                .ToArray();
            int disabled = 0;
            foreach (CapturedFurniture candidate in FindCapturedFurniture(root))
            {
                if (!candidate.Object.activeSelf)
                {
                    continue;
                }

                if (
                    !measured.Any(bounds =>
                        OverlappingSurface(candidate.Bounds, bounds)
                    )
                )
                {
                    continue;
                }

                candidate.Object.SetActive(false);
                EditorUtility.SetDirty(candidate.Object);
                disabled++;
                Debug.Log(
                    GameConfiguration.Format(
                        TextId.Editor_ScanBuild_OverlapsRemoved,
                        candidate.Object.name
                    )
                );
            }

            return disabled;
        }

        /// <summary>Loads prefabs.</summary>
        /// <param name="plan">The plan.</param>
        /// <returns>
        /// The resulting dictionary&lt;string, game object&gt;.
        /// </returns>
        private static Dictionary<string, GameObject> LoadPrefabs(
            ScanSpaceRoom.Plan plan
        )
        {
            string[] names = plan
                .Furniture.Where(item => item.Category != Bed)
                .SelectMany(item => _models[item.Category])
                .Distinct()
                .ToArray();
            Dictionary<string, GameObject> prefabs = names.ToDictionary(
                name => name,
                name =>
                    AssetDatabase.LoadAssetAtPath<GameObject>(
                        ArtAssetPaths.FurniturePrefab(name)
                    )
            );
            if (
                prefabs.Values.Any(prefab =>
                    !prefab || !prefab.GetComponent<ParametricFurniture>()
                )
            )
            {
                prefabs = FurnitureAssets.PrepareRoomFurniture(names);
            }

            return prefabs;
        }

        /// <summary>Selects template.</summary>
        /// <param name="item">The item.</param>
        /// <param name="prefabs">The prefabs.</param>
        /// <returns>The resulting game object.</returns>
        private static GameObject SelectTemplate(
            ScanSpaceRoom.Furniture item,
            Dictionary<string, GameObject> prefabs
        )
        {
            GameObject best = null;
            float bestScore = float.PositiveInfinity;
            foreach (string model in _models[item.Category])
            {
                GameObject prefab = prefabs[model];
                Vector3 original = prefab
                    .GetComponent<ParametricFurniture>()
                    .SourceSize;
                float score = FurnitureAppearanceSpawner.Distortion(
                    item.Size,
                    original
                );
                if (
                    item.Category == Storage
                    && FurnitureAppearanceSpawner.StorageForm(item.Size.y)
                        != FurnitureAppearanceSpawner.StorageForm(original.y)
                )
                {
                    score += SelectTemplateScore;
                }

                if (score >= bestScore)
                {
                    continue;
                }

                bestScore = score;
                best = prefab;
            }

            return best;
        }

        /// <summary>Bakes furniture.</summary>
        /// <param name="parent">The parent transform or container.</param>
        /// <param name="item">The item.</param>
        /// <param name="prefab">The prefab.</param>
        /// <param name="alignment">The alignment.</param>
        /// <param name="meshPath">The mesh path.</param>
        /// <param name="index">The index.</param>
        private static void BakeFurniture(
            Transform parent,
            ScanSpaceRoom.Furniture item,
            GameObject prefab,
            ScanSpaceAlignment.Pose alignment,
            string meshPath,
            int index
        )
        {
            Object targetObject = PrefabUtility.InstantiatePrefab(prefab);
            GameObject temporary = (GameObject)targetObject;
            Mesh mesh;
            Material[] materials;
            try
            {
                temporary.GetComponent<ParametricFurniture>().Resize(item.Size);
                mesh = Object.Instantiate(
                    temporary.GetComponent<MeshFilter>().sharedMesh
                );
                materials = temporary
                    .GetComponent<MeshRenderer>()
                    .sharedMaterials;
            }
            finally
            {
                Object.DestroyImmediate(temporary);
            }

            if ((mesh.bounds.size - item.Size).magnitude > BakeFurnitureValue)
            {
                Object.DestroyImmediate(mesh);
                throw new InvalidDataException(
                    GameConfiguration.Format(
                        TextId.Editor_ScanBuild_FitFailed,
                        prefab.name,
                        item.Id
                    )
                );
            }

            string pieceName = FurnitureName(item, prefab, index);
            mesh.name = pieceName;
            if (!AssetDatabase.LoadMainAssetAtPath(meshPath))
            {
                ArtAssetPaths.EnsureParent(meshPath);
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, meshPath);
            }

            GameObject piece = new GameObject(pieceName);
            piece.transform.SetParent(parent, false);
            Quaternion rotation = alignment.Rotation * item.Rotation;
            piece.transform.localRotation = rotation;
            piece.transform.localPosition =
                alignment.Apply(item.Center) - (rotation * mesh.bounds.center);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            piece.AddComponent<MeshRenderer>().sharedMaterials = materials;
            BoxCollider collider = piece.AddComponent<BoxCollider>();
            collider.center = mesh.bounds.center;
            collider.size = mesh.bounds.size;
            RoomFurnitureContacts.Apply(collider);
        }

        /// <summary>Computes furniture name.</summary>
        /// <param name="item">The item.</param>
        /// <param name="prefab">The prefab.</param>
        /// <param name="index">The index.</param>
        /// <returns>The resulting string.</returns>
        private static string FurnitureName(
            ScanSpaceRoom.Furniture item,
            GameObject prefab,
            int index
        )
        {
            string identifier = string.IsNullOrEmpty(item.Id)
                ? index.ToString()
                : item.Id;
            return string.Format(
                FurnitureNameFormat,
                item.Category,
                identifier,
                ArtAssetPaths.FurnitureIdentity(prefab.name)
            );
        }

        /// <summary>Finds captured furniture.</summary>
        /// <param name="root">The root of the object hierarchy.</param>
        /// <returns>The resulting list&lt;captured furniture&gt;.</returns>
        private static List<CapturedFurniture> FindCapturedFurniture(
            Transform root
        )
        {
            List<CapturedFurniture> furniture = new List<CapturedFurniture>();
            foreach (
                MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(
                    true
                )
            )
            {
                if (
                    !filter.name.Contains(PrefabSpawnerClone)
                    || !filter.sharedMesh
                )
                {
                    continue;
                }

                string category = _models
                    .FirstOrDefault(entry =>
                        entry.Value.Any(model =>
                            filter.name.StartsWith(
                                model + Value,
                                StringComparison.Ordinal
                            )
                        )
                    )
                    .Key;
                if (category == null)
                {
                    continue;
                }

                Matrix4x4 toRoot =
                    root.worldToLocalMatrix
                    * filter.transform.localToWorldMatrix;
                Bounds bounds = TransformBounds(
                    filter.sharedMesh.bounds,
                    toRoot
                );
                furniture.Add(
                    new CapturedFurniture
                    {
                        Object = filter.gameObject,
                        Category = category,
                        Bounds = bounds,
                    }
                );
            }

            return furniture;
        }

        /// <summary>Computes overlapping surface.</summary>
        /// <param name="a">The A input.</param>
        /// <param name="b">The B input.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private static bool OverlappingSurface(Bounds a, Bounds b)
        {
            Vector3 overlap = Vector3.Max(
                Vector3.zero,
                Vector3.Min(a.max, b.max) - Vector3.Max(a.min, b.min)
            );
            float common = overlap.x * overlap.y * overlap.z;
            float smaller = Mathf.Min(
                a.size.x * a.size.y * a.size.z,
                b.size.x * b.size.y * b.size.z
            );
            return smaller > 0f
                && common / smaller >= OverlappingSurfaceValue
                && (
                    Mathf.Abs(a.max.y - b.max.y) <= OverlappingSurfaceValue2
                    || common / smaller >= OverlappingSurfaceValue3
                );
        }

        /// <summary>Computes aligned bounds.</summary>
        /// <param name="item">The item.</param>
        /// <param name="pose">The pose.</param>
        /// <returns>The resulting bounds.</returns>
        private static Bounds AlignedBounds(
            ScanSpaceRoom.Furniture item,
            ScanSpaceAlignment.Pose pose
        ) =>
            TransformBounds(
                new Bounds(Vector3.zero, item.Size),
                Matrix4x4.TRS(
                    pose.Apply(item.Center),
                    pose.Rotation * item.Rotation,
                    Vector3.one
                )
            );

        /// <summary>Transforms bounds.</summary>
        /// <param name="bounds">The spatial bounds of the geometry.</param>
        /// <param name="matrix">The matrix.</param>
        /// <returns>The resulting bounds.</returns>
        private static Bounds TransformBounds(Bounds bounds, Matrix4x4 matrix)
        {
            Bounds result = new Bounds(
                matrix.MultiplyPoint3x4(bounds.center),
                Vector3.zero
            );
            for (int i = 0; i < TransformBoundsValue; i++)
            {
                Vector3 corner =
                    bounds.center
                    + Vector3.Scale(
                        bounds.extents,
                        new Vector3(
                            (i & 1) == 0 ? -1 : 1,
                            (i & TransformBoundsCorner) == 0 ? -1 : 1,
                            (i & TransformBoundsCorner2) == 0 ? -1 : 1
                        )
                    );
                result.Encapsulate(matrix.MultiplyPoint3x4(corner));
            }

            return result;
        }

        /// <summary>Computes match furniture.</summary>
        /// <param name="furniture">The furniture.</param>
        /// <param name="imported">The imported.</param>
        /// <param name="captured">The captured.</param>
        /// <returns>The resulting hash set&lt;int&gt;.</returns>
        private static HashSet<int> MatchFurniture(
            List<ScanSpaceRoom.Furniture> furniture,
            Bounds[] imported,
            List<CapturedFurniture> captured
        )
        {
            HashSet<int> replaced = new HashSet<int>();
            CollectMatchingFurniture(furniture, imported, captured, replaced);

            return replaced;
        }

        /// <summary>
        /// Matches measured furniture volumes against captured furniture.
        /// </summary>
        /// <param name="furniture">The furniture.</param>
        /// <param name="imported">The imported.</param>
        /// <param name="captured">The captured.</param>
        /// <param name="replaced">The replaced.</param>
        private static void CollectMatchingFurniture(
            List<ScanSpaceRoom.Furniture> furniture,
            Bounds[] imported,
            List<CapturedFurniture> captured,
            HashSet<int> replaced
        )
        {
            for (int i = 0; i < imported.Length; i++)
            {
                for (int j = 0; j < captured.Count; j++)
                {
                    MatchFurniturePair(
                        furniture,
                        imported,
                        captured,
                        replaced,
                        i,
                        j
                    );
                }
            }
        }

        /// <summary>
        /// Tests whether the imported and captured furniture represent the same
        /// physical volume.
        /// </summary>
        /// <param name="furniture">The furniture.</param>
        /// <param name="imported">The imported.</param>
        /// <param name="captured">The captured.</param>
        /// <param name="replaced">The replaced.</param>
        /// <param name="i">The i.</param>
        /// <param name="j">The j.</param>
        private static void MatchFurniturePair(
            List<ScanSpaceRoom.Furniture> furniture,
            Bounds[] imported,
            List<CapturedFurniture> captured,
            HashSet<int> replaced,
            int i,
            int j
        )
        {
            Bounds a = imported[i];
            Bounds b = captured[j].Bounds;
            Vector3 overlap = Vector3.Max(
                Vector3.zero,
                Vector3.Min(a.max, b.max) - Vector3.Max(a.min, b.min)
            );
            float common = overlap.x * overlap.y * overlap.z;
            float smaller = Mathf.Min(
                a.size.x * a.size.y * a.size.z,
                b.size.x * b.size.y * b.size.z
            );
            if (smaller <= 0f)
            {
                return;
            }

            float fraction = common / smaller;
            float centerDistance =
                Vector3.Distance(a.center, b.center)
                / Mathf.Max(
                    MatchFurnitureCenterDistance,
                    Mathf.Min(a.size.magnitude, b.size.magnitude)
                );
            bool sameCategory = furniture[i].Category == captured[j].Category;

            // A long ScanSpace table may cover several smaller native MRUK
            // volumes.
            if (
                sameCategory switch
                {
                    true => fraction >= MatchFurnitureValue
                        || (
                            fraction >= MatchFurnitureValue2
                            && centerDistance <= MatchFurnitureValue3
                        ),
                    false => (
                        fraction >= MatchFurnitureValue4
                        && centerDistance <= MatchFurnitureValue5
                    ) || OverlappingSurface(a, b),
                }
            )
            {
                replaced.Add(j);
            }
        }

        /// <summary>Manages captured furniture data and behavior.</summary>
        private sealed class CapturedFurniture
        {
            /// <summary>Gets or sets the object.</summary>
            public GameObject Object { get; set; }

            /// <summary>Gets or sets the category.</summary>
            public string Category { get; set; }

            /// <summary>Gets or sets the bounds.</summary>
            public Bounds Bounds { get; set; }
        }
    }
}
