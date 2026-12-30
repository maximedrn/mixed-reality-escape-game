namespace Project.Editor
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Editor.Constants;
    using Project.Interactions;
    using Project.Puzzles;
    using Project.Spatial.Constants;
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
        /// Build the locally aligned Salon as a separate Quest app.
        /// </summary>
        public static void BuildPlaytest() =>
            BuildSalon(
                GrimoireSceneInstaller.LatestScenePath(),
                PlaytestApk,
                PlaytestPackage,
                Text(TextId.Menu_Title),
                BuildOptions.None
            );

        /// <summary>
        /// Builds a separate development player for frame captures.
        /// </summary>
        public static void BuildBenchmark() =>
            BuildSalon(
                GrimoireSceneInstaller.LatestScenePath(),
                QuestBenchmarkBuild.Apk,
                GameProduct.AndroidPackage,
                QuestBenchmarkBuild.Title,
                BuildOptions.Development
            );

        /// <summary>
        /// Place props in the loaded room and persist the scene.
        /// </summary>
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
            Transform floorDecor = PreserveFloorFurniture(old, room);
            if (old)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            BoxCollider[] boxes = room.GetComponentsInChildren<BoxCollider>();
            Transform decor = new GameObject(Group).transform;
            decor.SetParent(room, false);
            floorDecor.SetParent(decor, false);
            bool stoolFitted = floorDecor.Find(Stool) != null;
            foreach (BoxCollider box in boxes)
            {
                if (
                    box.name.StartsWith(
                        Table,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    Populate(box, decor, reading: true);
                    continue;
                }

                if (!stoolFitted)
                {
                    stoolFitted = TryFit(box, floorDecor, Stool);
                }
            }

            AddFloorDecor(room, floorDecor, stoolFitted);
        }

        /// <summary>Upgrades bottles in the saved room.</summary>
        /// <param name="room">The aligned content containing old props.</param>
        internal static void UpgradeVials(Transform room)
        {
            foreach (
                ItemContact point in room.GetComponentsInChildren<ItemContact>(
                    true
                )
            )
            {
                Transform lid = point.transform.parent;
                if (!lid || lid.name != Cork)
                {
                    continue;
                }

                Rigidbody body = lid.GetComponentInParent<Rigidbody>();
                if (
                    body
                    && !body.GetComponent<ObjectGrip>()
                    && body.TryGetComponent(out BoxCollider shape)
                )
                {
                    BindVial(body, shape);
                    Object.DestroyImmediate(point.gameObject);
                }
            }
        }

        /// <summary>
        /// Secures table props until they are first picked up.
        /// </summary>
        /// <param name="room">The calibrated scene content.</param>
        /// <param name="shards">Shared glass fragments.</param>
        internal static void SetTableItems(
            Transform room,
            ParticleSystem shards
        )
        {
            Collider floor = room.Find(Floor)?.GetComponent<Collider>();
            ItemImpactEmitter[] items =
                room.GetComponentsInChildren<ItemImpactEmitter>();
            foreach (ItemImpactEmitter item in items)
            {
                bool isVial = item.TryGetComponent(out VialLiquid _);
                if (isVial)
                {
                    item.BindVialReturn(floor, shards);
                }

                if (isVial && item.TryGetComponent(out ObjectGrip grip))
                {
                    Rigidbody body = item.GetComponent<Rigidbody>();
                    body.collisionDetectionMode =
                        CollisionDetectionMode.ContinuousSpeculative;
                    body.isKinematic = true;
                    grip.ReleaseFromRest();
                    item.BindPushableRest();
                }
            }
        }

        /// <summary>
        /// Restores firelight in older room exports.
        /// </summary>
        /// <param name="room">The calibrated room content.</param>
        internal static void UpgradeFirelight(Transform room)
        {
            HashSet<Light> bound = room.GetComponentsInChildren<TorchFlicker>(
                    true
                )
                .Select(fire => fire.Source)
                .Where(source => source)
                .ToHashSet();
            foreach (Light light in room.GetComponentsInChildren<Light>(true))
            {
                Transform torch = bound.Contains(light)
                    ? TorchFlicker.FindSconceFlame(light)
                    : TorchFlicker.BindSavedSconce(light);
                if (torch)
                {
                    AddFireEmbers(torch, false);
                    continue;
                }

                Transform holder = light.transform.parent;
                Transform flame = holder ? holder.Find(Flame) : null;
                if (flame)
                {
                    float scale = holder.GetComponentInParent<AlchemyLab>()
                        ? AlchemyWorkshopLayout.CandlePowerScale
                        : 1f;
                    FixCandle(holder.gameObject);
                    FinishCandle(holder.gameObject, light, flame, scale);
                    if (!light.GetComponent<TorchFlicker>())
                    {
                        AnimateCandle(light, flame);
                    }
                }
            }

            UpgradeLooseProps(room);
            PortableWallTorches.Install(room);
        }

        /// <summary>
        /// Configures a collider and the shared grip capability.
        /// </summary>
        /// <param name="prop">The portable object frame.</param>
        /// <param name="volume">
        /// Collider contacting the player's fingers.
        /// </param>
        /// <param name="cue">Sound of its outer material.</param>
        /// <param name="fragile">Whether hard collisions can break it.</param>
        /// <param name="mounted">
        /// Whether it rests in a bracket at startup.
        /// </param>
        /// <returns>The configured rigidbody.</returns>
        internal static Rigidbody BindPortable(
            GameObject prop,
            BoxCollider volume,
            WorldCue cue,
            bool fragile = false,
            bool mounted = false
        )
        {
            SettingId mass = fragile ? Decor_PotionMass : Decor_BookMass;
            Rigidbody body = PortableItemFactory.Configure(
                prop,
                volume,
                Float(mass),
                cue,
                mounted,
                fragile,
                bindGrip: !fragile
            );
            if (fragile && !prop.TryGetComponent(out ObjectGrip _))
            {
                BindVial(body, volume);
            }

            if (prop.name == Candle)
            {
                WaxFinish.RefineGrip(prop, volume);
            }

            if (fragile && prop.name == Potion)
            {
                VialPresentation.Apply(
                    body,
                    prop.transform,
                    PropPresentationConstants.DecorativeDye,
                    false
                );
            }

            return body;
        }

        /// <summary>Measure meshes in their common physical frame.</summary>
        /// <param name="root">Frame receiving the box collider.</param>
        /// <returns>Bound enclosing the rendered meshes.</returns>
        internal static Bounds LocalBounds(Transform root)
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

        /// <summary>
        /// Place lightweight local lighting on an accessible prop.
        /// </summary>
        /// <param name="prop">Candle or lantern mesh.</param>
        /// <param name="candle">
        /// Whether the prop needs a visible wick flame.
        /// </param>
        /// <param name="switchable">Whether the lamp has a switch.</param>
        /// <param name="powerScale">Intensity on this specific fixture.</param>
        internal static void BindFixture(
            GameObject prop,
            bool candle,
            bool switchable = true,
            float powerScale = 1f
        )
        {
            Bounds bounds = VisibleBounds(prop);
            Vector3 flame = bounds.center;
            flame.y = bounds.max.y;
            Light light = new GameObject(nameof(Light)).AddComponent<Light>();
            light.transform.SetParent(prop.transform, false);
            light.transform.position = flame;
            light.type = LightType.Point;
            light.color = Amber;
            light.range = Float(candle ? Decor_CandleRange : Decor_LightRange);
            light.intensity = Float(
                candle ? Decor_CandlePower : Decor_LightPower
            );
            light.shadows = LightShadows.None;
            GameObject visual = candle
                ? CreateFlame(prop.transform, flame)
                : null;
            Vector3 control =
                bounds.center + (Vector3.forward * bounds.extents.z);
            if (switchable)
            {
                AddPoint(prop.transform, control, visible: !candle)
                    .BindLight(light, visual);
            }

            if (visual)
            {
                FinishCandle(prop, light, visual.transform, powerScale);
                AnimateCandle(light, visual.transform);
            }
        }

        /// <summary>
        /// Removes unused fits and the flattened decorative window parts.
        /// </summary>
        /// <param name="room">Room whose physical contents are active.</param>
        internal static void RetireRoomProps(Transform room)
        {
            Transform[] parts = room.GetComponentsInChildren<Transform>(true);
            foreach (Transform part in parts)
            {
                if (part && IsRetired(part.name))
                {
                    Object.DestroyImmediate(part.gameObject);
                }
            }
        }

        /// <summary>
        /// Replaces old random loose props with staged tabletop sets.
        /// </summary>
        /// <param name="room">The fitted room.</param>
        /// <param name="puzzles">The active authored fixtures.</param>
        internal static void StageRoomProps(Transform room, Transform puzzles)
        {
            Transform decor = room.Find(Group);
            if (!decor)
            {
                return;
            }

            foreach (Transform prop in decor.Cast<Transform>().ToArray())
            {
                if (TryCue(prop.name, out _))
                {
                    Object.DestroyImmediate(prop.gameObject);
                }
            }

            BoxCollider[] tables = room.GetComponentsInChildren<BoxCollider>()
                .Where(box =>
                    box.name.StartsWith(
                        Table,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .OrderBy(box => box.name, StringComparer.Ordinal)
                .ToArray();
            BoxCollider[] spare = tables
                .Where(table => !SupportHasPuzzle(table, puzzles))
                .ToArray();
            BookCabinet cabinet = puzzles.GetComponentInChildren<BookCabinet>();
            Vector3 reading = cabinet
                ? cabinet.transform.position
                : room.position;
            foreach (
                BoxCollider table in spare.OrderBy(table =>
                    (reading - table.bounds.center).sqrMagnitude
                )
            )
            {
                if (AddSurfaceProp(table, decor, Book, Decor_BookSize, 1))
                {
                    break;
                }
            }

            foreach (BoxCollider table in spare)
            {
                AddSurfaceProp(table, decor, Candle, Decor_CandleSize, 0);
            }
        }

        /// <summary>Resolves the source of a catalog decoration.</summary>
        /// <param name="name">Name of the source model.</param>
        /// <returns>Project-relative model path.</returns>
        internal static string ModelPath(string name) =>
            Models + DecorationFolder(name) + name + Glb;

        /// <summary>Retains the candle's collider and light.</summary>
        /// <param name="candle">Scene candle that may have an old grip.</param>
        private static void FixCandle(GameObject candle)
        {
            if (candle.TryGetComponent(out ObjectGrip grip))
            {
                Object.DestroyImmediate(grip);
            }

            if (candle.TryGetComponent(out ItemImpactEmitter impact))
            {
                Object.DestroyImmediate(impact);
            }

            if (candle.TryGetComponent(out Rigidbody body))
            {
                Object.DestroyImmediate(body);
            }
        }

        /// <summary>
        /// Bakes the current Salon before building either player.
        /// </summary>
        /// <param name="path">The calibrated Unity scene.</param>
        /// <param name="apk">The requested APK path.</param>
        /// <param name="package">The Android package identifier.</param>
        /// <param name="title">The name shown in the Quest library.</param>
        /// <param name="options">The Unity build options.</param>
        private static void BuildSalon(
            string path,
            string apk,
            string package,
            string title,
            BuildOptions options
        )
        {
            Scene scene = SalonEscapeInstaller.Prepare(path);
            FixedRoomRenderBudget.ApplyQuest3Scale();
            EditorSceneManager.SaveScene(scene);
            RoomAppearanceScene.BuildQuestScene(
                path,
                apk,
                package,
                title,
                options
            );
        }

        /// <summary>
        /// Identifies geometry present in older room snapshots.
        /// </summary>
        /// <param name="part">The name stored by the snapshot baker.</param>
        /// <returns>
        /// Whether to remove that fitted or decorated object.
        /// </returns>
        private static bool IsRetired(string part) =>
            part.StartsWith(Barrel, StringComparison.OrdinalIgnoreCase)
            || part.StartsWith(
                ScanSpaceSceneBuilderConstants.Bed,
                StringComparison.OrdinalIgnoreCase
            )
            || part.StartsWith(
                ScanSpaceSceneBuilderConstants.TwinBedPrefix,
                StringComparison.OrdinalIgnoreCase
            )
            || part
                is RoomAppearanceConstants.BarredGothicCryptOpening
                    or RoomAppearanceConstants.DarkRecess
                    or RoomAppearanceConstants.ArchVoussoir
                    or RoomAppearanceConstants.StoneSill
                    or RoomAppearanceConstants.StoneJamb
                    or RoomAppearanceConstants.ForgedIronBar
                    or RoomAppearanceConstants.HammeredIronCollar
                    or RoomAppearanceConstants.IronCrossbar
                    or RoomAppearanceConstants.ColdMoonlightThroughIronGrille;

        /// <summary>
        /// Leaves the playable fixture and approach unobstructed.
        /// </summary>
        /// <param name="table">A fitted table surface.</param>
        /// <param name="puzzles">Root of the installed stations.</param>
        /// <returns>Whether a station occupies the measured surface.</returns>
        private static bool SupportHasPuzzle(
            BoxCollider table,
            Transform puzzles
        )
        {
            Bounds bounds = table.bounds;
            foreach (Transform station in puzzles)
            {
                Vector3 at = station.position;
                if (at.y >= bounds.max.y && at.y - bounds.max.y < TableStageGap)
                {
                    at.y = bounds.center.y;
                    if (bounds.Contains(at))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Upgrades decoration instances in an existing room.
        /// </summary>
        /// <param name="room">Root of the aligned scene.</param>
        private static void UpgradeLooseProps(Transform room)
        {
            Transform decor = room.Find(Group);
            if (!decor)
            {
                return;
            }

            // The floor group contains fitted furniture. Only the models
            // placed loose on surfaces belong to the hand interaction path.
            foreach (Transform prop in decor.Cast<Transform>().ToArray())
            {
                if (prop.name == Lantern)
                {
                    Object.DestroyImmediate(prop.gameObject);
                    continue;
                }

                if (prop.name == Bottles)
                {
                    BoxCollider support = FindSupport(
                        room.GetComponentsInChildren<BoxCollider>()
                            .Where(box =>
                                box.name.StartsWith(
                                    Table,
                                    StringComparison.OrdinalIgnoreCase
                                )
                            )
                            .ToArray(),
                        VisibleBounds(prop.gameObject)
                    );
                    if (support)
                    {
                        SeparateBottles(prop.gameObject, decor, support);
                    }

                    continue;
                }

                if (
                    prop.TryGetComponent(out BoxCollider volume)
                    && TryCue(prop.name, out WorldCue cue)
                )
                {
                    BindPortable(
                        prop.gameObject,
                        volume,
                        cue,
                        cue == WorldCue.Glass
                    );
                }
            }
        }

        /// <summary>Identifies the material of a movable decoration.</summary>
        /// <param name="name">Name from the decoration catalog.</param>
        /// <param name="cue">Sound made on a typical collision.</param>
        /// <returns>Whether the model is movable.</returns>
        private static bool TryCue(string name, out WorldCue cue)
        {
            cue = name switch
            {
                Book => WorldCue.Book,
                Potion or Bottles => WorldCue.Glass,
                Lantern => WorldCue.Metal,
                _ => WorldCue.Count,
            };
            return cue != WorldCue.Count;
        }

        /// <summary>Preserve the accepted placement of floor props.</summary>
        /// <param name="old">Previous decoration group, if any.</param>
        /// <param name="room">Root of the measured room.</param>
        /// <returns>Group for the floor props.</returns>
        private static Transform PreserveFloorFurniture(
            Transform old,
            Transform room
        )
        {
            Transform floor = new GameObject(FloorGroup).transform;
            floor.SetParent(room, false);
            if (!old)
            {
                return floor;
            }

            Transform source = old.Find(FloorGroup);
            if (!source)
            {
                source = old;
            }

            Transform instance = source.Find(Stool);
            if (instance)
            {
                instance.SetParent(floor, true);
            }

            return floor;
        }

        /// <summary>
        /// Keep the original scanned volume and fit a catalog model.
        /// </summary>
        /// <param name="box">
        /// Volume explicitly marked as a barrel or stool.
        /// </param>
        /// <param name="decor">Root for generated models.</param>
        /// <param name="model">Catalog name of the furniture to fit.</param>
        /// <returns>Whether a scanned volume received a fitted model.</returns>
        private static bool TryFit(
            BoxCollider box,
            Transform decor,
            string model
        )
        {
            bool fits = box.name.Equals(
                model,
                StringComparison.OrdinalIgnoreCase
            );
            if (!fits || box.GetComponentInChildren<MeshRenderer>())
            {
                return false;
            }

            GameObject asset = Load(model);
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
                return false;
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
            return true;
        }

        /// <summary>Stages accepted objects on the fitted tabletop.</summary>
        /// <param name="table">Measured furniture collider.</param>
        /// <param name="decor">Root for props.</param>
        /// <param name="reading">
        /// Whether this is the cabinet's reading table.
        /// </param>
        private static void Populate(
            BoxCollider table,
            Transform decor,
            bool reading
        )
        {
            AddSurfaceProp(table, decor, Candle, Decor_CandleSize, 0);
            if (reading)
            {
                AddSurfaceProp(table, decor, Book, Decor_BookSize, 1);
            }
        }

        /// <summary>
        /// Tries ordered, oriented positions for a prop's role.
        /// </summary>
        /// <param name="table">Measured surface.</param>
        /// <param name="decor">Shared decor hierarchy.</param>
        /// <param name="name">Name in the model catalog.</param>
        /// <param name="size">Maximum model dimension in metres.</param>
        /// <param name="role">Preferred tabletop position by model.</param>
        /// <returns>Whether a clear place was found on the furniture.</returns>
        private static bool AddSurfaceProp(
            BoxCollider table,
            Transform decor,
            string name,
            SettingId size,
            int role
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
            for (int i = 0; i < StagedSpots.Length; ++i)
            {
                Vector2 slot = StagedSpots[(role + i) % StagedSpots.Length];
                float top =
                    (table.size.y * UnitConstants.Half)
                    + Float(Decor_TableInset);
                Vector3 offset = new(
                    table.size.x * slot.x,
                    top,
                    table.size.z * slot.y
                );
                PlaceOn(
                    prop,
                    table.transform.TransformPoint(table.center + offset),
                    table.transform.rotation
                );
                if (!FitsSurface(table, prop))
                {
                    continue;
                }

                if (name == Bottles)
                {
                    SeparateBottles(prop, decor, table);
                }
                else
                {
                    BindItem(prop, name);
                }

                return true;
            }

            Object.DestroyImmediate(prop);
            return false;
        }

        /// <summary>
        /// Replaces a fused cluster with separate small flasks.
        /// </summary>
        /// <param name="cluster">
        /// Original placed cluster for the footprint.
        /// </param>
        /// <param name="decor">
        /// The stable parent of the individual props.
        /// </param>
        /// <param name="table">
        /// Support already checked for this cluster.
        /// </param>
        private static void SeparateBottles(
            GameObject cluster,
            Transform decor,
            BoxCollider table
        )
        {
            Transform pose = cluster.transform;
            Bounds envelope = LocalBounds(pose);
            for (int i = 0; i < ClusterBottleCount; ++i)
            {
                Object instance = PrefabUtility.InstantiatePrefab(
                    Load(Potion),
                    decor
                );
                GameObject bottle = (GameObject)instance;
                Vector3 center = envelope.center;
                center.x += (i - 1) * ClusterBottleSpacing * envelope.size.x;
                center.y = envelope.min.y;
                float width = pose.TransformVector(
                    Vector3.right * envelope.size.x
                ).magnitude;
                Vector3 extents = VisibleBounds(bottle).size;
                float max = Mathf.Max(extents.x, extents.z);
                bottle.transform.localScale *= width * ClusterBottleWidth / max;
                PlaceOn(bottle, pose.TransformPoint(center), pose.rotation);
                if (FitsSurface(table, bottle))
                {
                    BindItem(bottle, Potion);
                }
                else
                {
                    Object.DestroyImmediate(bottle);
                }
            }

            Object.DestroyImmediate(cluster);
        }

        /// <summary>
        /// Keep every mesh corner inside the support footprint.
        /// </summary>
        /// <param name="table">Support volume.</param>
        /// <param name="prop">Placed model.</param>
        /// <returns>Whether the prop is supported and unobstructed.</returns>
        private static bool FitsSurface(BoxCollider table, GameObject prop)
        {
            return FitsSurface(table, prop, VisibleBounds(prop));
        }

        /// <summary>
        /// Tests the post-placement footprint against all props.
        /// </summary>
        /// <param name="table">The chosen physical support.</param>
        /// <param name="prop">The object being placed.</param>
        /// <param name="bounds">Its opaque model bounds.</param>
        /// <returns>
        /// Whether the footprint is free and fits on the support.
        /// </returns>
        private static bool FitsSurface(
            BoxCollider table,
            GameObject prop,
            Bounds bounds
        )
        {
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

            bounds.Expand(DecorContactPadding);
            return IsClear(bounds, table, prop.transform);
        }

        /// <summary>Identifies the existing table under a prop.</summary>
        /// <param name="supports">Candidate surfaces in this room.</param>
        /// <param name="prop">Visible bounds of the object.</param>
        /// <returns>The supporting table, when recognized.</returns>
        private static BoxCollider FindSupport(
            BoxCollider[] supports,
            Bounds prop
        )
        {
            foreach (BoxCollider table in supports)
            {
                Bounds bounds = table.bounds;
                Vector3 contact = new(
                    prop.center.x,
                    bounds.center.y,
                    prop.center.z
                );
                float rise = prop.min.y - bounds.max.y;
                if (bounds.Contains(contact) && Mathf.Abs(rise) < prop.size.y)
                {
                    return table;
                }
            }

            return null;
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
                BindFixture(prop, name == Candle);
            }

            if (TryCue(name, out WorldCue cue))
            {
                BindPortable(prop, volume, cue, cue == WorldCue.Glass);
            }
        }

        /// <summary>Fits a grip and cap to a decorative bottle.</summary>
        /// <param name="body">The movable decorative vial.</param>
        /// <param name="box">The previously authored collision bounds.</param>
        private static void BindVial(Rigidbody body, BoxCollider box)
        {
            Transform lid = body.GetComponentsInChildren<Transform>()
                .FirstOrDefault(part => part.name == Cork);
            VialFixture.Bind(body, VialFixture.RoundGlass(box), lid);
        }

        /// <summary>
        /// Separates the wax finish and the visible flame output.
        /// </summary>
        /// <param name="candle">Original decorated candle model.</param>
        /// <param name="light">Warm illumination beside the wick.</param>
        /// <param name="flame">The small shader-animated flame.</param>
        /// <param name="powerScale">Intensity on this specific fixture.</param>
        private static void FinishCandle(
            GameObject candle,
            Light light,
            Transform flame,
            float powerScale
        )
        {
            WaxFinish.Apply(candle);
            ItemContact[] contacts =
                candle.GetComponentsInChildren<ItemContact>();
            foreach (ItemContact contact in contacts)
            {
                if (contact.TryGetComponent(out Renderer marker))
                {
                    marker.enabled = false;
                }
            }

            light.intensity = Float(Decor_CandlePower) * powerScale;
            light.range = Float(Decor_CandleRange);
            if (light.TryGetComponent(out TorchFlicker flicker))
            {
                flicker.Configure(
                    light,
                    light.intensity,
                    light.transform.position.sqrMagnitude
                );
            }

            MaterialPropertyBlock wick = new();
            wick.SetColor(
                PropPresentationConstants.BaseColor,
                PropPresentationConstants.WickTint
            );
            wick.SetFloat(
                PropPresentationConstants.FlameRadiance,
                PropPresentationConstants.CandleRadiance
            );
            flame.GetComponent<Renderer>().SetPropertyBlock(wick);
        }

        /// <summary>Matches the particles to the physical wick.</summary>
        /// <param name="light">The candle's point light.</param>
        /// <param name="flame">The visual mesh toggled with the light.</param>
        private static void AnimateCandle(Light light, Transform flame)
        {
            light
                .gameObject.AddComponent<TorchFlicker>()
                .Configure(
                    light,
                    light.intensity,
                    light.transform.position.sqrMagnitude
                );
            flame.GetComponent<Renderer>().shadowCastingMode = UnityEngine
                .Rendering
                .ShadowCastingMode
                .Off;
            AddFireEmbers(flame, true);
        }

        /// <summary>Adds small drifting embers to a saved flame.</summary>
        /// <param name="flame">The mesh carrying the effect.</param>
        /// <param name="candle">Whether the source is a candle wick.</param>
        private static void AddFireEmbers(Transform flame, bool candle)
        {
            if (flame.Find(CandleEmbers))
            {
                return;
            }

            Transform trail = new GameObject(CandleEmbers).transform;
            trail.SetParent(flame, false);
            Bounds fire = flame.GetComponent<Renderer>().bounds;
            trail.position = fire.center + (Vector3.up * fire.extents.y);
            trail.rotation = Quaternion.LookRotation(
                Vector3.up,
                Vector3.forward
            );
            ParticleSystem sparks =
                trail.gameObject.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = sparks.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = CandleEmberLimit;
            main.startColor = Amber;
            main.startSize = candle ? CandleEmberSize : TorchEmberSize;
            main.startLifetime = CandleEmberLife;
            main.startSpeed = candle ? CandleEmberSpeed : TorchEmberSpeed;
            ParticleSystem.EmissionModule emission = sparks.emission;
            emission.rateOverTime = candle ? CandleEmberRate : TorchEmberRate;
            ParticleSystem.ShapeModule shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = candle ? CandleEmberSize : TorchEmberRadius;
            shape.angle = EmberSpread;
            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(CandleEmberMaterial);
        }

        /// <summary>
        /// Create a visible source without using a transparent quad.
        /// </summary>
        /// <param name="parent">Candle reference frame.</param>
        /// <param name="wick">World position at the wick.</param>
        /// <returns>Visible flame toggled with the point light.</returns>
        private static GameObject CreateFlame(Transform parent, Vector3 wick)
        {
            GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flame.name = Flame;
            Object.DestroyImmediate(flame.GetComponent<SphereCollider>());
            flame.transform.SetParent(parent, false);
            flame.transform.position =
                wick + (Vector3.up * (FlameSize.y * UnitConstants.Half));
            flame.transform.localScale =
                FlameSize / Mathf.Abs(parent.lossyScale.y);
            flame.GetComponent<Renderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(FlameMaterial);
            return flame;
        }

        /// <summary>
        /// Mark a precise hand contact with a small colored sphere.
        /// </summary>
        /// <param name="parent">Prop or moving part.</param>
        /// <param name="point">Marker position in metres.</param>
        /// <param name="visible">Whether the contact needs a marker.</param>
        /// <returns>Interaction at the marker.</returns>
        private static ItemContact AddPoint(
            Transform parent,
            Vector3 point,
            bool visible = true
        )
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
            Renderer markerArt = marker.GetComponent<Renderer>();
            markerArt.enabled = visible;
            markerArt.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                Marker
            );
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
            AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(name));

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

        /// <summary>
        /// Fits a stool to a clear place if the room needs one.
        /// </summary>
        /// <param name="room">Root of the fitted geometry.</param>
        /// <param name="decor">Generated floor furniture.</param>
        /// <param name="stool">Whether a scanned stool was fitted.</param>
        private static void AddFloorDecor(
            Transform room,
            Transform decor,
            bool stool
        )
        {
            MeshCollider floor = room.GetComponentsInChildren<MeshCollider>()
                .FirstOrDefault(candidate => candidate.name == Floor);
            if (floor && !stool)
            {
                PlaceFloorProp(floor, decor, Stool, Decor_StoolHeight);
            }
        }

        /// <summary>
        /// Look for an unobstructed footprint near the room edge.
        /// </summary>
        /// <param name="floor">Measured floor mesh.</param>
        /// <param name="decor">Generated decoration group.</param>
        /// <param name="name">Catalog model name.</param>
        /// <param name="height">Fitted height in meters.</param>
        private static void PlaceFloorProp(
            MeshCollider floor,
            Transform decor,
            string name,
            SettingId height
        )
        {
            Object instance = PrefabUtility.InstantiatePrefab(
                Load(name),
                decor
            );
            GameObject prop = (GameObject)instance;
            prop.transform.localScale *=
                Float(height) / VisibleBounds(prop).size.y;
            Bounds room = floor.bounds;
            foreach (Vector2 slot in PerimeterLocations)
            {
                Vector3 point = new(
                    Mathf.Lerp(room.min.x, room.max.x, slot.x),
                    room.max.y + 1f,
                    Mathf.Lerp(room.min.z, room.max.z, slot.y)
                );
                float edge = Mathf.Min(
                    point.x - room.min.x,
                    room.max.x - point.x,
                    point.z - room.min.z,
                    room.max.z - point.z
                );
                if (
                    edge > PerimeterBand
                    || !floor.Raycast(
                        new Ray(point, Vector3.down),
                        out RaycastHit hit,
                        FloorProbe
                    )
                )
                {
                    continue;
                }

                Vector3 basePoint =
                    hit.point + (Vector3.up * Float(Decor_TableInset));
                PlaceOn(prop, basePoint, Quaternion.identity);
                Bounds reserve = VisibleBounds(prop);
                reserve.extents += new Vector3(WalkwayGap, 0f, WalkwayGap);
                if (
                    WithinFloor(floor, reserve)
                    && IsClear(reserve, floor, prop.transform)
                )
                {
                    BindItem(prop, name);
                    return;
                }
            }

            Object.DestroyImmediate(prop);
        }

        /// <summary>Require support for the full clearance footprint.</summary>
        /// <param name="floor">Measured floor mesh.</param>
        /// <param name="bounds">
        /// Proposed object and horizontal clearance.
        /// </param>
        /// <returns>Whether all four corners lie over the floor.</returns>
        private static bool WithinFloor(Collider floor, Bounds bounds)
        {
            foreach (float x in new[] { bounds.min.x, bounds.max.x })
            {
                foreach (float z in new[] { bounds.min.z, bounds.max.z })
                {
                    Vector3 top = new Vector3(x, bounds.max.y, z);
                    if (
                        !floor.Raycast(
                            new Ray(top, Vector3.down),
                            out _,
                            FloorProbe
                        )
                    )
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Check physical clearance, ignoring the chosen support.
        /// </summary>
        /// <param name="bounds">Placement volume.</param>
        /// <param name="support">Table or floor.</param>
        /// <param name="prop">Root of the placed model.</param>
        /// <returns>Whether the volume is unobstructed.</returns>
        private static bool IsClear(
            Bounds bounds,
            Collider support,
            Transform prop
        )
        {
            Physics.SyncTransforms();
            Collider[] contacts = Physics.OverlapBox(
                bounds.center,
                bounds.extents,
                Quaternion.identity,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            return contacts.All(hit =>
                hit.transform.IsChildOf(support.transform)
                || hit.transform.IsChildOf(prop)
            );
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

        /// <summary>Groups imported props by their use in the room.</summary>
        /// <param name="name">Name of the source model.</param>
        /// <returns>Relative model directory.</returns>
        private static string DecorationFolder(string name) =>
            name switch
            {
                Book => ReadingModels,
                Candle or Lantern => LightingModels,
                Potion or Bottles => AlchemyModels,
                _ => RoomModels,
            };
    }
}
