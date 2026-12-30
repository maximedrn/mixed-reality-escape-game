namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.IO.Compression;
    using System.Linq;
    using Newtonsoft.Json.Linq;
    using Project.Core.Configuration;
    using Project.Editor.Constants;
    using UnityEngine;

    /// <summary>
    /// Reads ScanSpace room exports and the corresponding native Quest scan in
    /// Unity metres.
    /// </summary>
    internal static class ScanSpaceRoom
    {
        /// <summary>Reads the scan space room inputs.</summary>
        /// <param name="path">The file or asset path.</param>
        /// <returns>The decoded .</returns>
        public static Plan Read(string path)
        {
            string json;
            if (
                Path.GetExtension(path)
                    .Equals(
                        ScanSpaceRoomConstants.Scanspace,
                        StringComparison.OrdinalIgnoreCase
                    )
            )
            {
                using ZipArchive archive = ZipFile.OpenRead(path);
                ZipArchiveEntry entry = archive.GetEntry(
                    ScanSpaceRoomConstants.RoomFloorplanJson
                );
                if (entry == null)
                {
                    throw new InvalidDataException(
                        GameConfiguration.Text(
                            TextId.Editor_ScanRead_ArchiveMissing
                        )
                    );
                }

                using StreamReader reader = new StreamReader(entry.Open());
                json = reader.ReadToEnd();
            }
            else
            {
                json = File.ReadAllText(path);
            }

            RoomDocument document = ReadDocument(JObject.Parse(json));
            if (
                document == null
                || document.Surfaces == null
                || document.Objects == null
            )
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(
                        TextId.Editor_ScanRead_FormatUnsupported
                    )
                );
            }

            if (document.RoomCount > 1)
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(TextId.Editor_ScanRead_SingleRoom)
                );
            }

            Plan plan = new Plan();
            List<float> floors = new List<float>();
            List<float> wallBottoms = new List<float>();
            ReadMeasuredSurfaces(document, plan, floors, wallBottoms);

            if (plan.Walls.Count < ScanSpaceRoomConstants.ReadValue2)
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(TextId.Editor_ScanRead_WallsMissing)
                );
            }

            List<float> levels = floors.Count > 0 ? floors : wallBottoms;
            levels.Sort();
            plan.Floor = levels[
                levels.Count / ScanSpaceRoomConstants.ReadValue2
            ];

            ReadMeasuredFurniture(document, plan);

            return plan;
        }

        /// <summary>Reads Quest.</summary>
        /// <param name="path">The file or asset path.</param>
        /// <returns>The decoded Quest.</returns>
        public static Plan ReadQuest(string path)
        {
            QuestDocument document = JObject
                .Parse(File.ReadAllText(path))
                .ToObject<QuestDocument>();
            if (document?.SpatialEntities == null)
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(TextId.Editor_ScanRead_MrukExpected)
                );
            }

            QuestEntity[] rooms = document
                .SpatialEntities.Where(entity =>
                    entity.RoomLayoutMETA != null
                    && !string.IsNullOrEmpty(entity.RoomLayoutMETA.FloorUuid)
                )
                .ToArray();
            if (rooms.Length != 1)
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(
                        TextId.Editor_ScanRead_MrukSingleRoom
                    )
                );
            }

            QuestEntity room = rooms[0];
            Dictionary<string, QuestEntity> entities =
                document.SpatialEntities.ToDictionary(entity => entity.Uuid);
            QuestLayout layout = room.RoomLayoutMETA;
            if (
                layout.WallUuids == null
                || !entities.TryGetValue(
                    layout.FloorUuid,
                    out QuestEntity floor
                )
                || floor.LocatableMETA == null
            )
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(TextId.Editor_ScanRead_FloorMissing)
                );
            }

            Plan plan = new Plan
            {
                RoomId = room.Uuid,
                Floor = floor.LocatableMETA.UnityPosition.y,
            };
            ReadQuestWalls(entities, layout, plan);

            if (plan.Walls.Count < ScanSpaceRoomConstants.ReadValue2)
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(
                        TextId.Editor_ScanRead_MrukWallsMissing
                    )
                );
            }

            ReadQuestFurniture(room, entities, plan);

            return plan;
        }

        /// <summary>Reads document.</summary>
        /// <param name="root">The root of the object hierarchy.</param>
        /// <returns>The decoded document.</returns>
        private static RoomDocument ReadDocument(JObject root)
        {
            if (root[ScanSpaceRoomConstants.Surfaces] is JArray)
            {
                RoomDocument floorPlan = root.ToObject<RoomDocument>();
                if (floorPlan.Version != 1)
                {
                    throw new InvalidDataException(
                        GameConfiguration.Text(
                            TextId.Editor_ScanRead_VersionUnsupported
                        )
                    );
                }

                return floorPlan;
            }

            // Apple CapturedRoom / CapturedStructure encodes categories as
            // single-key
            // objects. ScanSpace can export this original RoomPlan
            // representation too.
            if (
                root[ScanSpaceRoomConstants.Walls] is not JArray walls
                || root[ScanSpaceRoomConstants.Objects] is not JArray objects
            )
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(
                        TextId.Editor_ScanRead_ContentMissing
                    )
                );
            }

            List<Surface> surfaces = new List<Surface>();
            AddSurfaces(walls, ScanSpaceRoomConstants.Wall);
            AddSurfaces(
                root[ScanSpaceRoomConstants.Floors] as JArray,
                ScanSpaceRoomConstants.Floor
            );
            return new RoomDocument
            {
                Version = root.Value<int?>(ScanSpaceRoomConstants.Version) ?? 1,
                RoomCount = root[ScanSpaceRoomConstants.Rooms] is JArray rooms
                    ? rooms.Count
                    : 1,
                Surfaces = surfaces.ToArray(),
                Objects = objects
                    .Select(item => new RoomObject
                    {
                        Id = item.Value<string>(
                            ScanSpaceRoomConstants.Identifier
                        ),
                        Category = CategoryName(
                            item[ScanSpaceRoomConstants.Category]
                        ),
                        Confidence = CategoryName(
                            item[ScanSpaceRoomConstants.Confidence]
                        ),
                        Transform = item[ScanSpaceRoomConstants.Transform]
                            ?.ToObject<float[]>(),
                        Dimensions = item[ScanSpaceRoomConstants.Dimensions]
                            ?.ToObject<float[]>(),
                    })
                    .ToArray(),
            };

            void AddSurfaces(JArray entries, string kind)
            {
                if (entries == null)
                {
                    return;
                }

                foreach (JToken item in entries)
                {
                    surfaces.Add(
                        new Surface
                        {
                            Kind = kind,
                            Transform = item[ScanSpaceRoomConstants.Transform]
                                ?.ToObject<float[]>(),
                            Dimensions = item[ScanSpaceRoomConstants.Dimensions]
                                ?.ToObject<float[]>(),
                        }
                    );
                }
            }
        }

        /// <summary>Computes category name.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The resulting string.</returns>
        private static string CategoryName(JToken value) =>
            value is JObject category
                ? category.Properties().FirstOrDefault()?.Name
                : value?.Value<string>();

        /// <summary>Computes supported.</summary>
        /// <param name="category">The category.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private static bool Supported(string category) =>
            category == ScanSpaceRoomConstants.Table
            || category == ScanSpaceRoomConstants.Chair
            || category == ScanSpaceRoomConstants.Storage
            || category == ScanSpaceRoomConstants.Bed;

        /// <summary>Reads size.</summary>
        /// <param name="values">The values.</param>
        /// <returns>The decoded size.</returns>
        private static Vector3 ReadSize(float[] values)
        {
            if (
                values == null
                || values.Length != ScanSpaceRoomConstants.ReadSizeValue
                || values.Any(value => !float.IsFinite(value) || value < 0f)
            )
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(TextId.Editor_ScanRead_SizeInvalid)
                );
            }

            return new Vector3(
                values[0],
                values[1],
                values[ScanSpaceRoomConstants.ReadValue2]
            );
        }

        /// <summary>Reads transform.</summary>
        /// <param name="matrix">The matrix.</param>
        /// <param name="position">Receives the position.</param>
        /// <param name="rotation">Receives the rotation.</param>
        private static void ReadTransform(
            float[] matrix,
            out Vector3 position,
            out Quaternion rotation
        )
        {
            if (
                matrix == null
                || matrix.Length != ScanSpaceRoomConstants.ReadTransformValue
                || matrix.Any(value => !float.IsFinite(value))
            )
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(
                        TextId.Editor_ScanRead_TransformInvalid
                    )
                );
            }

            // ScanSpace uses right-handed ARKit matrices, stored column-major.
            // Reflect Z on both sides.
            position = new Vector3(
                matrix[ScanSpaceRoomConstants.ReadTransformPosition],
                matrix[ScanSpaceRoomConstants.ReadTransformPosition2],
                -matrix[ScanSpaceRoomConstants.ReadTransformPosition3]
            );
            Vector3 up = new(
                matrix[ScanSpaceRoomConstants.ReadTransformUp],
                matrix[ScanSpaceRoomConstants.ReadTransformUp2],
                -matrix[ScanSpaceRoomConstants.ReadTransformUp3]
            );
            Vector3 forward = new(
                -matrix[ScanSpaceRoomConstants.ReadTransformForward],
                -matrix[ScanSpaceRoomConstants.ReadTransformForward2],
                matrix[ScanSpaceRoomConstants.ReadTransformForward3]
            );
            Vector3 right = new(
                matrix[0],
                matrix[1],
                -matrix[ScanSpaceRoomConstants.ReadValue2]
            );
            if (
                Mathf.Abs(up.sqrMagnitude - 1f)
                    > ScanSpaceRoomConstants.ReadTransformValue2
                || Mathf.Abs(forward.sqrMagnitude - 1f)
                    > ScanSpaceRoomConstants.ReadTransformValue2
                || Vector3.Dot(Vector3.Cross(up, forward), right)
                    < ScanSpaceRoomConstants.ReadTransformValue3
            )
            {
                throw new InvalidDataException(
                    GameConfiguration.Text(
                        TextId.Editor_ScanRead_RotationInvalid
                    )
                );
            }

            rotation = Quaternion.LookRotation(forward, up);
        }

        /// <summary>
        /// Converts MRUK's Z-up volume dimensions to Unity's Y-up convention.
        /// </summary>
        /// <param name="nativeSize">
        /// The dimensions in the MRUK coordinate system.
        /// </param>
        /// <returns>The dimensions in Unity coordinates.</returns>
        private static Vector3 UnitySize(Vector3 nativeSize)
        {
            float width = nativeSize.x;
            float height = nativeSize.z;
            float depth = nativeSize.y;
            return new Vector3(width, height, depth);
        }

        /// <summary>
        /// Adds RoomPlan walls and floor measurements to the plan.
        /// </summary>
        /// <param name="document">The document.</param>
        /// <param name="plan">The plan.</param>
        /// <param name="floors">The floors.</param>
        /// <param name="wallBottoms">The wall bottoms.</param>
        private static void ReadMeasuredSurfaces(
            RoomDocument document,
            Plan plan,
            List<float> floors,
            List<float> wallBottoms
        )
        {
            foreach (Surface surface in document.Surfaces)
            {
                if (
                    surface.Kind != ScanSpaceRoomConstants.Wall
                    && surface.Kind != ScanSpaceRoomConstants.Floor
                )
                {
                    continue;
                }

                ReadTransform(
                    surface.Transform,
                    out Vector3 position,
                    out Quaternion rotation
                );
                Vector3 size = ReadSize(surface.Dimensions);
                if (surface.Kind == ScanSpaceRoomConstants.Floor)
                {
                    floors.Add(position.y);
                    continue;
                }

                Vector3 halfWidth =
                    rotation
                    * Vector3.right
                    * (size.x * ScanSpaceRoomConstants.CenterValue);
                if (
                    halfWidth.sqrMagnitude < ScanSpaceRoomConstants.ReadValue
                    || size.y <= 0f
                )
                {
                    throw new InvalidDataException(
                        GameConfiguration.Text(
                            TextId.Editor_ScanRead_WallDimensions
                        )
                    );
                }

                plan.Walls.Add(
                    new Wall(position - halfWidth, position + halfWidth)
                );
                wallBottoms.Add(
                    position.y - (size.y * ScanSpaceRoomConstants.CenterValue)
                );
            }
        }

        /// <summary>Adds supported RoomPlan furniture to the plan.</summary>
        /// <param name="document">The document.</param>
        /// <param name="plan">The plan.</param>
        private static void ReadMeasuredFurniture(
            RoomDocument document,
            Plan plan
        )
        {
            foreach (RoomObject item in document.Objects)
            {
                if (!Supported(item.Category))
                {
                    plan.OtherObjects++;
                    continue;
                }

                ReadTransform(
                    item.Transform,
                    out Vector3 position,
                    out Quaternion rotation
                );
                Vector3 size = ReadSize(item.Dimensions);
                if (
                    size.x <= ScanSpaceRoomConstants.ReadValue3
                    || size.y <= ScanSpaceRoomConstants.ReadValue3
                    || size.z <= ScanSpaceRoomConstants.ReadValue3
                )
                {
                    throw new InvalidDataException(
                        GameConfiguration.Format(
                            TextId.Editor_ScanRead_FurnitureDimensions,
                            item.Id
                        )
                    );
                }

                plan.Furniture.Add(
                    new Furniture
                    {
                        Id = item.Id,
                        Category = item.Category,
                        Confidence = item.Confidence,
                        Center = position,
                        Rotation = rotation,
                        Size = size,
                    }
                );
            }
        }

        /// <summary>Reconstructs walls from the MRUK room layout.</summary>
        /// <param name="entities">The entities.</param>
        /// <param name="layout">The layout.</param>
        /// <param name="plan">The plan.</param>
        private static void ReadQuestWalls(
            Dictionary<string, QuestEntity> entities,
            QuestLayout layout,
            Plan plan
        )
        {
            foreach (string uuid in layout.WallUuids)
            {
                if (
                    !entities.TryGetValue(uuid, out QuestEntity wall)
                    || wall.LocatableMETA == null
                    || wall.Bounded2DMETA?.Extent == null
                )
                {
                    throw new InvalidDataException(
                        GameConfiguration.Text(TextId.Editor_ScanRead_WallPose)
                    );
                }

                QuestPlane plane = wall.Bounded2DMETA;
                QuestPose pose = wall.LocatableMETA;

                // The SDK flips local X when converting a native MRUK plane
                // into Unity.
                Vector3 start = new(
                    -plane.Offset.x - plane.Extent.Width,
                    0f,
                    0f
                );
                Vector3 end = new(-plane.Offset.x, 0f, 0f);
                Wall segment = new(
                    pose.UnityPosition + (pose.UnityRotation * start),
                    pose.UnityPosition + (pose.UnityRotation * end)
                );
                if (segment.Length > ScanSpaceRoomConstants.ReadQuestValue)
                {
                    plan.Walls.Add(segment);
                }
            }
        }

        /// <summary>
        /// Extracts supported furniture volumes from MRUK entities.
        /// </summary>
        /// <param name="room">The room.</param>
        /// <param name="entities">The entities.</param>
        /// <param name="plan">The plan.</param>
        private static void ReadQuestFurniture(
            QuestEntity room,
            Dictionary<string, QuestEntity> entities,
            Plan plan
        )
        {
            foreach (
                string uuid in room.SpaceContainerMETA?.Uuids
                    ?? Array.Empty<string>()
            )
            {
                if (
                    !entities.TryGetValue(uuid, out QuestEntity entity)
                    || entity.LocatableMETA == null
                    || entity.Bounded3DMETA?.Extent == null
                )
                {
                    continue;
                }

                string category = entity.SemanticLabelMETA?.ToLowerInvariant();
                if (!Supported(category))
                {
                    continue;
                }

                QuestVolume volume = entity.Bounded3DMETA;
                Vector3 nativeSize = new(
                    volume.Extent.Width,
                    volume.Extent.Height,
                    volume.Extent.Depth
                );
                if (
                    nativeSize.x <= 0f
                    || nativeSize.y <= 0f
                    || nativeSize.z <= 0f
                )
                {
                    continue;
                }

                Vector3 center =
                    volume.Offset
                    + (nativeSize * ScanSpaceRoomConstants.CenterValue);
                center.x = -center.x;
                Quaternion rotation = entity.LocatableMETA.UnityRotation;

                // MRUK volume height is local Z; authored furniture height is
                // local Y.
                plan.Furniture.Add(
                    new Furniture
                    {
                        Id = uuid,
                        Category = category,
                        Center =
                            entity.LocatableMETA.UnityPosition
                            + (rotation * center),
                        Rotation =
                            rotation
                            * Quaternion.Euler(
                                ScanSpaceRoomConstants.ReadQuestRotation,
                                0f,
                                0f
                            ),
                        Size = UnitySize(nativeSize),
                    }
                );
            }
        }

        /// <summary>Represents wall data.</summary>
        internal readonly struct Wall
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="Wall"/> struct.
            /// </summary>
            /// <param name="start">The start.</param>
            /// <param name="end">The end.</param>
            public Wall(Vector3 start, Vector3 end)
            {
                this.Start = new Vector2(start.x, start.z);
                this.End = new Vector2(end.x, end.z);
            }

            /// <summary>Gets the start.</summary>
            public Vector2 Start { get; }

            /// <summary>Gets the end.</summary>
            public Vector2 End { get; }

            /// <summary>Gets the length.</summary>
            public float Length => Vector2.Distance(this.Start, this.End);

            /// <summary>Gets the direction.</summary>
            public Vector2 Direction => (this.End - this.Start).normalized;

            /// <summary>Gets the center.</summary>
            public Vector2 Center =>
                (this.Start + this.End) * ScanSpaceRoomConstants.CenterValue;
        }

        /// <summary>Manages furniture data and behavior.</summary>
        internal sealed class Furniture
        {
            /// <summary>Gets or sets the ID.</summary>
            public string Id { get; set; }

            /// <summary>Gets or sets the category.</summary>
            public string Category { get; set; }

            /// <summary>Gets or sets the confidence.</summary>
            public string Confidence { get; set; }

            /// <summary>Gets or sets the center.</summary>
            public Vector3 Center { get; set; }

            /// <summary>Gets or sets the rotation.</summary>
            public Quaternion Rotation { get; set; }

            /// <summary>Gets or sets the size.</summary>
            public Vector3 Size { get; set; }
        }

        /// <summary>Manages plan data and behavior.</summary>
        internal sealed class Plan
        {
            /// <summary>Gets the walls.</summary>
            public List<Wall> Walls { get; } = new();

            /// <summary>Gets or sets the room ID.</summary>
            public string RoomId { get; set; }

            /// <summary>Gets or sets the floor.</summary>
            public float Floor { get; set; }

            /// <summary>Gets the furniture.</summary>
            public List<Furniture> Furniture { get; } = new();

            /// <summary>Gets or sets the other objects.</summary>
            public int OtherObjects { get; set; }
        }

        /// <summary>Manages room document data and behavior.</summary>
        [Serializable]
        private sealed class RoomDocument
        {
            /// <summary>Gets or sets the version.</summary>
            public int Version { get; set; }

            /// <summary>Gets or sets the room count.</summary>
            public int RoomCount { get; set; }

            /// <summary>Gets or sets the surfaces.</summary>
            public Surface[] Surfaces { get; set; }

            /// <summary>Gets or sets the objects.</summary>
            public RoomObject[] Objects { get; set; }
        }

        /// <summary>Manages surface data and behavior.</summary>
        [Serializable]
        private sealed class Surface
        {
            /// <summary>Gets or sets the kind.</summary>
            public string Kind { get; set; }

            /// <summary>Gets or sets the transform.</summary>
            public float[] Transform { get; set; }

            /// <summary>Gets or sets the dimensions.</summary>
            public float[] Dimensions { get; set; }
        }

        /// <summary>Manages room object data and behavior.</summary>
        [Serializable]
        private sealed class RoomObject
        {
            /// <summary>Gets or sets the ID.</summary>
            public string Id { get; set; }

            /// <summary>Gets or sets the category.</summary>
            public string Category { get; set; }

            /// <summary>Gets or sets the confidence.</summary>
            public string Confidence { get; set; }

            /// <summary>Gets or sets the transform.</summary>
            public float[] Transform { get; set; }

            /// <summary>Gets or sets the dimensions.</summary>
            public float[] Dimensions { get; set; }
        }

        /// <summary>Manages Quest document data and behavior.</summary>
        [Serializable]
        private sealed class QuestDocument
        {
            /// <summary>Gets or sets the spatial entities.</summary>
            public QuestEntity[] SpatialEntities { get; set; }
        }

        /// <summary>Manages Quest entity data and behavior.</summary>
        [Serializable]
        private sealed class QuestEntity
        {
            /// <summary>Gets or sets the UUID.</summary>
            public string Uuid { get; set; }

            /// <summary>Gets or sets the semantic label meta.</summary>
            public string SemanticLabelMETA { get; set; }

            /// <summary>Gets or sets the locatable meta.</summary>
            public QuestPose LocatableMETA { get; set; }

            /// <summary>Gets or sets the room layout meta.</summary>
            public QuestLayout RoomLayoutMETA { get; set; }

            /// <summary>Gets or sets the space container meta.</summary>
            public QuestContainer SpaceContainerMETA { get; set; }

            /// <summary>Gets or sets the bounded 2 dmeta.</summary>
            public QuestPlane Bounded2DMETA { get; set; }

            /// <summary>Gets or sets the bounded 3 dmeta.</summary>
            public QuestVolume Bounded3DMETA { get; set; }
        }

        /// <summary>Manages Quest pose data and behavior.</summary>
        [Serializable]
        private sealed class QuestPose
        {
            /// <summary>Gets or sets the position.</summary>
            public Vector3 Position { get; set; }

            /// <summary>Gets or sets the orientation.</summary>
            public Quaternion Orientation { get; set; }

            /// <summary>Gets the unity position.</summary>
            public Vector3 UnityPosition =>
                new(this.Position.x, this.Position.y, -this.Position.z);

            /// <summary>Gets the unity rotation.</summary>
            public Quaternion UnityRotation =>
                CreateUnityRotation(this.Orientation);

            /// <summary>
            /// Converts the MRUK quaternion to Unity's coordinate convention.
            /// </summary>
            /// <param name="orientation">
            /// The orientation stored by MRUK.
            /// </param>
            /// <returns>The corresponding Unity rotation.</returns>
            private static Quaternion CreateUnityRotation(
                Quaternion orientation
            )
            {
                float convertedX = -orientation.z;
                float convertedY = orientation.w;
                float convertedZ = -orientation.x;
                float convertedW = orientation.y;
                return new Quaternion(
                    convertedX,
                    convertedY,
                    convertedZ,
                    convertedW
                );
            }
        }

        /// <summary>Manages Quest layout data and behavior.</summary>
        [Serializable]
        private sealed class QuestLayout
        {
            /// <summary>Gets or sets the floor UUID.</summary>
            public string FloorUuid { get; set; }

            /// <summary>Gets or sets the wall uuids.</summary>
            public string[] WallUuids { get; set; }
        }

        /// <summary>Manages Quest container data and behavior.</summary>
        [Serializable]
        private sealed class QuestContainer
        {
            /// <summary>Gets or sets the uuids.</summary>
            public string[] Uuids { get; set; }
        }

        /// <summary>Manages Quest plane data and behavior.</summary>
        [Serializable]
        private sealed class QuestPlane
        {
            /// <summary>Gets or sets the offset.</summary>
            public Vector2 Offset { get; set; }

            /// <summary>Gets or sets the extent.</summary>
            public QuestExtent Extent { get; set; }
        }

        /// <summary>Manages Quest volume data and behavior.</summary>
        [Serializable]
        private sealed class QuestVolume
        {
            /// <summary>Gets or sets the offset.</summary>
            public Vector3 Offset { get; set; }

            /// <summary>Gets or sets the extent.</summary>
            public QuestExtent Extent { get; set; }
        }

        /// <summary>Manages Quest extent data and behavior.</summary>
        [Serializable]
        private sealed class QuestExtent
        {
            /// <summary>Gets or sets the width.</summary>
            public float Width { get; set; }

            /// <summary>Gets or sets the height.</summary>
            public float Height { get; set; }

            /// <summary>Gets or sets the depth.</summary>
            public float Depth { get; set; }
        }
    }
}
