using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using RoomGeneration.Items;
using UnityEngine;

namespace RoomGeneration.Objects
{
    internal sealed class ObjectCatalog
    {
        private readonly Dictionary<string, (GameObject Asset, Bounds Bounds)> _models = new();

        [JsonProperty("objects")]
        public ObjectDefinition[] Definitions { get; private set; }

        [JsonProperty("decoration")]
        public DecorationSettings Decoration { get; private set; }

        [JsonProperty("physics")]
        public ItemPhysicsSettings Physics { get; private set; }

        public static ObjectCatalog Load()
        {
            var json = Resources.Load<TextAsset>("objects");
            return json ? Read(json.text) : throw new InvalidOperationException("Missing Resources/objects.json.");
        }

        internal static ObjectCatalog Read(string json)
        {
            var catalog = JsonConvert.DeserializeObject<ObjectCatalog>(
                json,
                new StringEnumConverter { AllowIntegerValues = false }
            );
            if (catalog?.Definitions == null || catalog.Decoration == null || catalog.Physics == null)
            {
                throw new JsonSerializationException("objects.json requires 'objects', 'decoration' and 'physics'.");
            }

            catalog.Decoration.Validate();
            catalog.Physics.Validate();
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ObjectDefinition definition in catalog.Definitions)
            {
                if (string.IsNullOrWhiteSpace(definition?.Id) || !ids.Add(definition.Id))
                {
                    throw new JsonSerializationException("Object ids in objects.json must be nonempty and unique.");
                }

                Validate(definition);
                if (definition.Item != null)
                {
                    definition.Item.Id = definition.Id;
                }
            }

            return catalog;
        }

        public (GameObject Asset, Bounds Bounds) FindModel(string name)
        {
            if (_models.TryGetValue(name, out var model))
            {
                return model;
            }

            GameObject asset = Resources.Load<GameObject>($"Models/{name}");
            Bounds bounds = asset ? ModelBounds.Measure(asset.transform) : default;
            if (!asset || Mathf.Min(bounds.size.x, bounds.size.y, bounds.size.z) <= 0.0001f)
            {
                Debug.LogWarning($"Missing or empty object model 'Models/{name}'.");
                asset = null;
            }

            model = (asset, bounds);
            _models.Add(name, model);
            return model;
        }

        private static void Validate(ObjectDefinition definition)
        {
            var models = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (definition.Models == null || definition.Models.Length == 0)
            {
                throw new JsonSerializationException($"Object '{definition.Id}' requires at least one model.");
            }

            foreach (string model in definition.Models)
            {
                if (
                    string.IsNullOrWhiteSpace(model)
                    || model.Contains('/')
                    || model.Contains('\\')
                    || !models.Add(model)
                )
                {
                    throw new JsonSerializationException(
                        $"Object '{definition.Id}' has an invalid or repeated model name."
                    );
                }
            }

            if (definition.FurnitureType != null && string.IsNullOrWhiteSpace(definition.FurnitureType))
            {
                throw new JsonSerializationException($"Object '{definition.Id}' has an empty furniture type.");
            }

            PlacementDefinition placement = definition.Placement;
            if (
                placement != null
                && (
                    placement.Modes == null
                    || placement.Modes.Length == 0
                    || !float.IsFinite(placement.Weight)
                    || placement.Weight < 0f
                    || placement.MaxCount < 0
                )
            )
            {
                throw new JsonSerializationException($"Object '{definition.Id}' has invalid placement settings.");
            }

            if (definition.Item?.FreeParts is not { } parts)
            {
                return;
            }

            foreach (var part in parts)
            {
                if (string.IsNullOrWhiteSpace(part?.Target))
                {
                    throw new JsonSerializationException(
                        $"Object '{definition.Id}' requires a path for each free part."
                    );
                }

                if (
                    part.Detachment is { } detachment
                    && (
                        !float.IsFinite(detachment.SnapDistance)
                        || detachment.SnapDistance < 0f
                        || !float.IsFinite(detachment.SnapAngle)
                        || detachment.SnapAngle is < 0f or > 180f
                        || !float.IsFinite(detachment.Mass)
                        || detachment.Mass <= 0f
                    )
                )
                {
                    throw new JsonSerializationException($"Object '{definition.Id}' has invalid detachment settings.");
                }
            }
        }

        internal sealed class DecorationSettings
        {
            public int Seed { get; set; }
            public int Attempts { get; set; }
            public int AttemptsPerSupport { get; set; }
            public float WallPadding { get; set; }
            public float SurfaceMargin { get; set; }
            public float FloorAreaPerObject { get; set; }
            public float WallLengthPerObject { get; set; }
            public int ObjectsPerSupport { get; set; }
            public int MaxPerStructureMode { get; set; }
            public int MaxSurfaceObjects { get; set; }
            public float WallMountMin { get; set; }
            public float WallMountMax { get; set; }
            public float SpawnClearance { get; set; }
            public float DoorExtraWidth { get; set; }
            public float DoorClearanceDepth { get; set; }
            public float TableApproachPadding { get; set; }
            public float ShelfApproachDistance { get; set; }

            public void Validate()
            {
                if (
                    Attempts < 1
                    || AttemptsPerSupport < 1
                    || ObjectsPerSupport < 0
                    || MaxPerStructureMode < 0
                    || MaxSurfaceObjects < 0
                    || !(float.IsFinite(FloorAreaPerObject) && FloorAreaPerObject > 0f)
                    || !(float.IsFinite(WallLengthPerObject) && WallLengthPerObject > 0f)
                    || !Nonnegative(WallPadding)
                    || !Nonnegative(SurfaceMargin)
                    || !Nonnegative(WallMountMin)
                    || !Nonnegative(WallMountMax)
                    || WallMountMin > WallMountMax
                    || !Nonnegative(SpawnClearance)
                    || !Nonnegative(DoorExtraWidth)
                    || !Nonnegative(DoorClearanceDepth)
                    || !Nonnegative(TableApproachPadding)
                    || !Nonnegative(ShelfApproachDistance)
                )
                {
                    throw new JsonSerializationException("Invalid decoration settings in objects.json.");
                }
            }

            private static bool Nonnegative(float value) => float.IsFinite(value) && value >= 0f;
        }
    }
}
