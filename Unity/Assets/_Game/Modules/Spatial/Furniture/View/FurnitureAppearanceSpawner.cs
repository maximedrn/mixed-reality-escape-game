namespace Project.Spatial.Infrastructure
{
    using System.Collections.Generic;
    using Meta.XR.MRUtilityKit;
    using Project.Core.Configuration;
    using Project.Spatial.Constants;
    using UnityEngine;
    using Labels = Meta.XR.MRUtilityKit.MRUKAnchor.SceneLabels;

    /// <summary>
    /// Fits the themed furniture models to MRUK volumes using the SDK's volume
    /// placement.
    /// </summary>
    public sealed class FurnitureAppearanceSpawner : AnchorPrefabSpawner
    {
        // A narrow wall shelf and a full-height bookcase remain different
        // functional objects,
        // even when a mesh from another category could be compressed into their
        // volume.

        /// <summary>Computes storage form.</summary>
        /// <param name="height">The height.</param>
        /// <returns>The resulting int.</returns>
        public static int StorageForm(float height) =>
            (
                height
                < GameConfiguration.Float(
                    SettingId.Room_Furniture_StorageForm_Value
                )
            ) switch
            {
                true => 0,
                false
                    when height
                        < GameConfiguration.Float(
                            SettingId.Room_Furniture_StorageForm_Value2
                        ) => 1,
                false => GameConfiguration.Integer(
                    SettingId.Room_Furniture_StorageForm_Value3
                ),
            };

        /// <summary>Computes distortion.</summary>
        /// <param name="target">The destination of the operation.</param>
        /// <param name="original">The original.</param>
        /// <returns>The resulting float.</returns>
        public static float Distortion(Vector3 target, Vector3 original)
        {
            Vector3 logScale = new(
                Mathf.Log(target.x / original.x),
                Mathf.Log(target.y / original.y),
                Mathf.Log(target.z / original.z)
            );
            float mean =
                (logScale.x + logScale.y + logScale.z)
                / GameConfiguration.Float(
                    SettingId.Room_Furniture_Distortion_Mean
                );
            return (logScale - (Vector3.one * mean)).sqrMagnitude
                + (
                    GameConfiguration.Float(
                        SettingId.Room_Furniture_Distortion_Value
                    )
                    * mean
                    * mean
                );
        }

        /// <summary>
        /// Assigns the dependencies and settings used by the furniture
        /// appearance spawner.
        /// </summary>
        /// <param name="tables">The tables.</param>
        /// <param name="storage">The storage.</param>
        /// <param name="beds">The beds.</param>
        /// <param name="couches">The couches.</param>
        public void Configure(
            GameObject[] tables,
            GameObject[] storage,
            GameObject[] beds = null,
            GameObject[] couches = null
        )
        {
            this.SpawnOnStart = MRUK.RoomFilter.None;
            this.PrefabsToSpawn = new List<AnchorPrefabGroup>
            {
                CreateGroup(Labels.TABLE, tables),
                CreateGroup(Labels.STORAGE, storage),
            };
            if (beds != null && beds.Length > 0)
            {
                this.PrefabsToSpawn.Add(CreateGroup(Labels.BED, beds));
            }

            if (couches != null && couches.Length > 0)
            {
                this.PrefabsToSpawn.Add(CreateGroup(Labels.COUCH, couches));
            }
        }

        /// <summary>Computes populate.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        public void Populate(MRUKRoom room) => this.SpawnPrefabs(room);

        /// <summary>Clears the furniture appearance spawner state.</summary>
        public void Clear() => this.ClearPrefabs();

        /// <summary>Determines whether there is model.</summary>
        /// <param name="anchor">The anchor.</param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool HasModel(MRUKAnchor anchor) =>
            this.AnchorPrefabSpawnerObjects.TryGetValue(
                anchor,
                out GameObject model
            ) && model;

        /// <summary>Sets visible.</summary>
        /// <param name="visible">Whether the object is visible.</param>
        public void SetVisible(bool visible)
        {
            foreach (GameObject model in this.AnchorPrefabSpawnerObjects.Values)
            {
                if (model && model.activeSelf != visible)
                {
                    model.SetActive(visible);
                }
            }
        }

        /// <inheritdoc/>
        public override GameObject CustomPrefabSelection(
            MRUKAnchor anchor,
            List<GameObject> prefabs
        )
        {
            if (
                anchor.VolumeBounds is not Bounds volume
                || !ValidSize(volume.size)
            )
            {
                return null;
            }

            // MRUK's volumes use local Z for height. Furniture meshes use local
            // Y for height.
            float width = volume.size.x;
            float height = volume.size.z;
            float depth = volume.size.y;
            Vector3 dimensions = new(width, height, depth);
            Vector3 rotated = new(depth, height, width);
            GameObject best = null;
            float bestScore = float.PositiveInfinity;
            foreach (GameObject prefab in prefabs)
            {
                if (
                    !prefab
                    || !prefab.TryGetComponent(out ParametricFurniture template)
                    || !ValidSize(template.SourceSize)
                )
                {
                    continue;
                }

                float score = Mathf.Min(
                    Distortion(dimensions, template.SourceSize),
                    Distortion(rotated, template.SourceSize)
                );
                if (
                    anchor.HasAnyLabel(Labels.STORAGE)
                    && StorageForm(dimensions.y)
                        != StorageForm(template.SourceSize.y)
                )
                {
                    score += GameConfiguration.Float(
                        SettingId.Room_Furniture_CustomPrefabSelection_Score
                    );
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

        /// <summary>Collects renderers.</summary>
        /// <param name="renderers">The renderers.</param>
        internal void CollectRenderers(List<MeshRenderer> renderers)
        {
            foreach (GameObject model in this.AnchorPrefabSpawnerObjects.Values)
            {
                if (model)
                {
                    renderers.AddRange(
                        model.GetComponentsInChildren<MeshRenderer>()
                    );
                }
            }
        }

        /// <inheritdoc/>
        protected override void SpawnPrefab(MRUKAnchor anchorInfo)
        {
            if (!anchorInfo.VolumeBounds.HasValue)
            {
                return;
            }

            base.SpawnPrefab(anchorInfo);
            if (
                !this.AnchorPrefabSpawnerObjects.TryGetValue(
                    anchorInfo,
                    out GameObject model
                )
            )
            {
                return;
            }

            Bounds target = anchorInfo.VolumeBounds.Value;
            Quaternion orientation = model.transform.localRotation;
            Vector3 dimensions = new(
                Vector3.Dot(Absolute(orientation * Vector3.right), target.size),
                Vector3.Dot(Absolute(orientation * Vector3.up), target.size),
                Vector3.Dot(
                    Absolute(orientation * Vector3.forward),
                    target.size
                )
            );
            model.transform.localScale = Vector3.one;
            model.transform.localPosition = target.center;
            int parts = model
                .GetComponent<ParametricFurniture>()
                .Resize(dimensions);

            // Verify the actual generated geometry against the scanned volume.
            Bounds fitted = MeasureInAnchor(model, anchorInfo.transform);
            model.transform.localPosition += target.center - fitted.center;
            float sizeError = (target.size - fitted.size).magnitude;
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Room_Furniture_Fitted,
                    anchorInfo.Label,
                    model.name,
                    parts,
                    target.size,
                    fitted.size,
                    sizeError
                )
            );
        }

        /// <summary>Creates group.</summary>
        /// <param name="labels">The labels.</param>
        /// <param name="models">The models.</param>
        /// <returns>The resulting anchor prefab group.</returns>
        private static AnchorPrefabGroup CreateGroup(
            Labels labels,
            GameObject[] models
        ) =>
            new()
            {
                Labels = labels,
                Prefabs = new List<GameObject>(models),
                PrefabSelection = SelectionMode.Custom,
                Scaling = ScalingMode.NoScaling,
                Alignment = AlignMode.Center,
                MatchAspectRatio = true,
                CalculateFacingDirection = true,
            };

        /// <summary>Computes valid size.</summary>
        /// <param name="size">The size.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private static bool ValidSize(Vector3 size) =>
            size.x
                > GameConfiguration.Float(
                    SettingId.Room_Furniture_ValidSize_Value
                )
            && size.y
                > GameConfiguration.Float(
                    SettingId.Room_Furniture_ValidSize_Value2
                )
            && size.z
                > GameConfiguration.Float(
                    SettingId.Room_Furniture_ValidSize_Value3
                );

        /// <summary>Computes absolute.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The resulting vector 3.</returns>
        private static Vector3 Absolute(Vector3 value) =>
            new(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));

        /// <summary>Computes measure in anchor.</summary>
        /// <param name="model">The model.</param>
        /// <param name="anchor">The anchor.</param>
        /// <returns>The resulting bounds.</returns>
        private static Bounds MeasureInAnchor(
            GameObject model,
            Transform anchor
        )
        {
            Bounds result = default(Bounds);
            bool initialized = false;
            MeasureRendererBounds(model, anchor, ref result, initialized);

            return result;
        }

        /// <summary>
        /// Measures each renderer's transformed bounding corners.
        /// </summary>
        /// <param name="model">The model.</param>
        /// <param name="anchor">The anchor.</param>
        /// <param name="result">The result updated by this operation.</param>
        /// <param name="initialized">The initialized.</param>
        private static void MeasureRendererBounds(
            GameObject model,
            Transform anchor,
            ref Bounds result,
            bool initialized
        )
        {
            MeshRenderer[] renderers =
                model.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer renderer in renderers)
            {
                MeasureRendererCorners(
                    anchor,
                    ref result,
                    ref initialized,
                    renderer
                );
            }
        }

        /// <summary>
        /// Includes the transformed bounding corners of one furniture renderer.
        /// </summary>
        /// <param name="anchor">The anchor.</param>
        /// <param name="result">The result updated by this operation.</param>
        /// <param name="initialized">
        /// The initialized updated by this operation.
        /// </param>
        /// <param name="renderer">The renderer.</param>
        private static void MeasureRendererCorners(
            Transform anchor,
            ref Bounds result,
            ref bool initialized,
            MeshRenderer renderer
        )
        {
            Bounds local = renderer.localBounds;
            for (
                int corner = 0;
                corner
                    < FurnitureAppearanceSpawnerConstants.MeasureInAnchorValue;
                corner++
            )
            {
                float pointY =
                    (
                        corner
                        & GameConfiguration.Integer(
                            SettingId.Room_Furniture_MeasureInAnchor_Point_Y
                        )
                    ) == 0
                        ? -1
                        : 1;
                float pointZ =
                    (
                        corner
                        & GameConfiguration.Integer(
                            SettingId.Room_Furniture_MeasureInAnchor_Point_Z
                        )
                    ) == 0
                        ? -1
                        : 1;
                Vector3 point =
                    local.center
                    + Vector3.Scale(
                        local.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, pointY, pointZ)
                    );
                point = anchor.InverseTransformPoint(
                    renderer.transform.TransformPoint(point)
                );
                if (initialized)
                {
                    result.Encapsulate(point);
                }
                else
                {
                    result = new Bounds(point, Vector3.zero);
                    initialized = true;
                }
            }
        }
    }
}
