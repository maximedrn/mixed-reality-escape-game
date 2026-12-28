namespace Project.Editor
{
    using System;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions;
    using Project.Spatial.Infrastructure;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using static Project.Core.Configuration.GameConfiguration;
    using static Project.Core.Configuration.SettingId;
    using static Project.Editor.Constants.RoomDecorationConstants;
    using Object = UnityEngine.Object;

    /// <summary>
    /// Bake accessories into the calibrated scene so build and gameplay
    /// share exactly the same placements and references.
    /// </summary>
    public static class RoomDecorationInstaller
    {
        /// <summary>
        /// Update the latest calibrated room from a batch command.
        /// </summary>
        public static void ApplyLatest()
        {
            EditorSceneManager.OpenScene(
                GrimoireSceneInstaller.LatestScenePath()
            );
            Apply();
        }

        /// <summary>
        /// Place props in the loaded room and persist the scene.
        /// </summary>
        [MenuItem(DecorMenu)]
        public static void Apply()
        {
            Project.Persistence.ConfigurationResources.RegisterSource();
            FixedRoomAlignment alignment =
                Object.FindFirstObjectByType<FixedRoomAlignment>();
            if (!alignment)
            {
                throw new InvalidOperationException(
                    Text(TextId.Editor_RoomImport_SceneRequired)
                );
            }

            Configure(alignment.ContentTransform);
            Scene scene = SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Rebuild only the props owned by this installer.</summary>
        /// <param name="room">Root of the calibrated scene.</param>
        internal static void Configure(Transform room)
        {
            Transform old = room.Find(Group);
            if (old)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            BoxCollider[] boxes = room.GetComponentsInChildren<BoxCollider>();
            Transform decor = new GameObject(Group).transform;
            decor.SetParent(room, false);
            int tables = 0;
            foreach (BoxCollider box in boxes)
            {
                if (
                    box.name.StartsWith(
                        Table,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    Populate(box, decor, tables);
                    tables++;
                    continue;
                }

                TryFit(box, decor);
            }
        }

        /// <summary>
        /// Keep the original scanned volume and fit a catalog model.
        /// </summary>
        /// <param name="box">
        /// Volume explicitly marked as a barrel or stool.
        /// </param>
        /// <param name="decor">Root for generated models.</param>
        private static void TryFit(BoxCollider box, Transform decor)
        {
            string model = box.name;
            bool fits =
                model.Equals(Barrel, StringComparison.OrdinalIgnoreCase)
                || model.Equals(Stool, StringComparison.OrdinalIgnoreCase);
            if (!fits || box.GetComponentInChildren<MeshRenderer>())
            {
                return;
            }

            GameObject asset = Load(
                model.Equals(Barrel, StringComparison.OrdinalIgnoreCase)
                    ? Barrel
                    : Stool
            );
            Object instance = PrefabUtility.InstantiatePrefab(asset, decor);
            GameObject fitted = (GameObject)instance;
            Bounds mesh = VisibleBounds(fitted);
            Vector3 size = box.bounds.size;
            float scale = size.y / mesh.size.y;
            Vector3 fittedSize = mesh.size * scale;
            float tolerance = Float(Decor_FitRatio);
            if (
                fittedSize.x * tolerance < size.x
                || fittedSize.z * tolerance < size.z
                || fittedSize.x > size.x
                || fittedSize.z > size.z
            )
            {
                Object.DestroyImmediate(fitted);
                return;
            }

            fitted.transform.localScale *= scale;
            PlaceOn(
                fitted,
                new Vector3(
                    box.bounds.center.x,
                    box.bounds.min.y,
                    box.bounds.center.z
                ),
                box.transform.rotation
            );
        }

        /// <summary>
        /// Use measured table edges to keep props out of walkways.
        /// </summary>
        /// <param name="table">Measured furniture collider.</param>
        /// <param name="decor">Root for props.</param>
        /// <param name="index">Support index for variation.</param>
        private static void Populate(
            BoxCollider table,
            Transform decor,
            int index
        )
        {
            AddSurfaceProp(table, decor, Potion, -Slot, Decor_PotionSize);
            AddSurfaceProp(
                table,
                decor,
                index == 0 ? Candle : Lantern,
                0f,
                index == 0 ? Decor_CandleSize : Decor_LanternSize
            );
            AddSurfaceProp(
                table,
                decor,
                index == 0 ? Book : Bottles,
                Slot,
                Decor_BookSize
            );
        }

        /// <summary>
        /// Fit one prop uniformly, then reject cluttered slots.
        /// </summary>
        /// <param name="table">Measured surface.</param>
        /// <param name="decor">Shared decor hierarchy.</param>
        /// <param name="name">Name in the model catalog.</param>
        /// <param name="slot">
        /// Horizontal offset in units of table width.
        /// </param>
        /// <param name="size">Maximum model dimension in metres.</param>
        private static void AddSurfaceProp(
            BoxCollider table,
            Transform decor,
            string name,
            float slot,
            SettingId size
        )
        {
            Object instance = PrefabUtility.InstantiatePrefab(
                Load(name),
                decor
            );
            GameObject prop = (GameObject)instance;
            Vector3 dimensions = VisibleBounds(prop).size;
            float largest = Mathf.Max(dimensions.x, dimensions.y, dimensions.z);
            prop.transform.localScale *= Float(size) / largest;
            Vector3 offset = new Vector3(
                table.size.x * slot,
                (table.size.y * UnitConstants.Half) + Float(Decor_TableInset),
                0f
            );
            PlaceOn(
                prop,
                table.transform.TransformPoint(table.center + offset),
                table.transform.rotation
            );
            if (!FitsSurface(table, prop))
            {
                Object.DestroyImmediate(prop);
                return;
            }

            BindItem(prop, name);
        }

        /// <summary>
        /// Keep every mesh corner inside the support footprint.
        /// </summary>
        /// <param name="table">Support volume.</param>
        /// <param name="prop">Placed model.</param>
        /// <returns>Whether the prop is supported and unobstructed.</returns>
        private static bool FitsSurface(BoxCollider table, GameObject prop)
        {
            Bounds bounds = VisibleBounds(prop);
            Vector3 center =
                table.transform.InverseTransformPoint(bounds.center)
                - table.center;
            Vector3 x = table.transform.InverseTransformVector(
                Vector3.right * bounds.extents.x
            );
            Vector3 z = table.transform.InverseTransformVector(
                Vector3.forward * bounds.extents.z
            );
            Vector3 half = table.size * UnitConstants.Half;
            if (
                Mathf.Abs(center.x) + Mathf.Abs(x.x) + Mathf.Abs(z.x) > half.x
                || Mathf.Abs(center.z) + Mathf.Abs(x.z) + Mathf.Abs(z.z)
                    > half.z
            )
            {
                return false;
            }

            Physics.SyncTransforms();
            Collider[] contacts = Physics.OverlapBox(
                bounds.center,
                bounds.extents,
                Quaternion.identity,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            return contacts.All(hit =>
                hit == table || hit.transform.IsChildOf(prop.transform)
            );
        }

        /// <summary>
        /// Add the physical or press interaction to one model.
        /// </summary>
        /// <param name="prop">Placed model.</param>
        /// <param name="name">Catalog identity.</param>
        private static void BindItem(GameObject prop, string name)
        {
            BoxCollider volume = prop.AddComponent<BoxCollider>();
            Bounds bounds = LocalBounds(prop.transform);
            volume.center = bounds.center;
            volume.size = bounds.size;
            if (name is Candle or Lantern)
            {
                BindFixture(prop);
                return;
            }

            if (name is not (Potion or Book))
            {
                return;
            }

            bool fragile = name == Potion;
            Rigidbody body = prop.AddComponent<Rigidbody>();
            body.mass = Float(fragile ? Decor_PotionMass : Decor_BookMass);
            body.collisionDetectionMode =
                CollisionDetectionMode.ContinuousDynamic;
            prop.AddComponent<ItemImpactEmitter>()
                .Configure(
                    fragile,
                    new ImpactRule
                    {
                        Effect = ImpactEffect.Reaction,
                        MinImpactStrength = Float(Decor_Impact),
                    }
                );
            if (fragile)
            {
                Transform lid = prop.GetComponentsInChildren<Transform>()
                    .FirstOrDefault(part => part.name == Cork);
                if (lid)
                {
                    float travel =
                        Float(Decor_CorkTravel)
                        / Mathf.Abs(lid.parent.lossyScale.y);
                    AddPoint(lid, VisibleBounds(lid.gameObject).center)
                        .BindSlide(lid, travel);
                }
            }
        }

        /// <summary>
        /// Place lightweight local lighting on an accessible prop.
        /// </summary>
        /// <param name="prop">Candle or lantern mesh.</param>
        private static void BindFixture(GameObject prop)
        {
            Bounds bounds = VisibleBounds(prop);
            Vector3 flame = bounds.center;
            flame.y = bounds.max.y;
            Light light = new GameObject(nameof(Light)).AddComponent<Light>();
            light.transform.SetParent(prop.transform, false);
            light.transform.position = flame;
            light.type = LightType.Point;
            light.color = Amber;
            light.range = Float(Decor_LightRange);
            light.intensity = Float(Decor_LightPower);
            light.shadows = LightShadows.None;
            AddPoint(prop.transform, flame).BindLight(light);
        }

        /// <summary>
        /// Mark a precise hand contact with a small colored sphere.
        /// </summary>
        /// <param name="parent">Prop or moving part.</param>
        /// <param name="point">Marker position in metres.</param>
        /// <returns>Interaction at the marker.</returns>
        private static ItemContact AddPoint(Transform parent, Vector3 point)
        {
            GameObject marker = GameObject.CreatePrimitive(
                PrimitiveType.Sphere
            );
            marker.name = nameof(ItemContact);
            marker.transform.SetParent(parent, false);
            marker.transform.position = point;
            marker.transform.localScale =
                Vector3.one
                * (Float(Decor_Reach) / Mathf.Abs(parent.lossyScale.y));
            marker.GetComponent<Renderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(Marker);
            SphereCollider trigger = marker.GetComponent<SphereCollider>();
            trigger.radius /= MarkerScale;
            trigger.isTrigger = true;
            marker.transform.localScale *= MarkerScale;
            return marker.AddComponent<ItemContact>();
        }

        /// <summary>Anchor the bottom of the model on the support.</summary>
        /// <param name="prop">Imported model.</param>
        /// <param name="at">Target support point.</param>
        /// <param name="rotation">Measured yaw of the support.</param>
        private static void PlaceOn(
            GameObject prop,
            Vector3 at,
            Quaternion rotation
        )
        {
            prop.transform.SetPositionAndRotation(at, rotation);
            Bounds bounds = VisibleBounds(prop);
            Vector3 basePoint = bounds.center;
            basePoint.y = bounds.min.y;
            prop.transform.position += at - basePoint;
        }

        /// <summary>
        /// Read the existing importer output for one catalog model.
        /// </summary>
        /// <param name="name">Model name.</param>
        /// <returns>Imported prefab and materials.</returns>
        private static GameObject Load(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Models + name + Glb);

        /// <summary>Measure the rendered world-space envelope.</summary>
        /// <param name="prop">Model instance.</param>
        /// <returns>World bounds of its meshes.</returns>
        private static Bounds VisibleBounds(GameObject prop)
        {
            Renderer[] renderers = prop.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer part in renderers)
            {
                bounds.Encapsulate(part.bounds);
            }

            return bounds;
        }

        /// <summary>Measure meshes in their common physical frame.</summary>
        /// <param name="root">Frame receiving the box collider.</param>
        /// <returns>Bound enclosing the rendered meshes.</returns>
        private static Bounds LocalBounds(Transform root)
        {
            bool first = true;
            Bounds local = default;
            foreach (
                MeshFilter filter in root.GetComponentsInChildren<MeshFilter>()
            )
            {
                Matrix4x4 toLocal =
                    root.worldToLocalMatrix
                    * filter.transform.localToWorldMatrix;
                Bounds bounds = TransformBounds(
                    toLocal,
                    filter.sharedMesh.bounds
                );
                if (first)
                {
                    local = bounds;
                    first = false;
                }
                else
                {
                    local.Encapsulate(bounds);
                }
            }

            return local;
        }

        /// <summary>Transform a mesh envelope into the item frame.</summary>
        /// <param name="matrix">Mesh to collider transform.</param>
        /// <param name="bounds">Original mesh envelope.</param>
        /// <returns>Axis-aligned envelope for the collider.</returns>
        private static Bounds TransformBounds(Matrix4x4 matrix, Bounds bounds)
        {
            Vector3 x = matrix.MultiplyVector(Vector3.right * bounds.extents.x);
            Vector3 y = matrix.MultiplyVector(Vector3.up * bounds.extents.y);
            Vector3 z = matrix.MultiplyVector(
                Vector3.forward * bounds.extents.z
            );
            Vector3 extent = Abs(x) + Abs(y) + Abs(z);
            Vector3 center = matrix.MultiplyPoint3x4(bounds.center);
            return new Bounds(center, extent / UnitConstants.Half);
        }

        /// <summary>Remove the sign of each projected axis.</summary>
        /// <param name="axis">Projected axis.</param>
        /// <returns>Magnitude on each coordinate.</returns>
        private static Vector3 Abs(Vector3 axis) =>
            new Vector3(
                Mathf.Abs(axis.x),
                Mathf.Abs(axis.y),
                Mathf.Abs(axis.z)
            );
    }
}
