namespace Project.Editor
{
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Monster;
    using UnityEditor;
    using UnityEngine;
    using static Project.Core.Configuration.GameConfiguration;
    using static Project.Core.Configuration.SettingId;
    using static Project.Core.Configuration.TextId;
    using static Project.Editor.Constants.GalleryGeometry;

    /// <summary>
    /// Small articulated reference meshes. All dimensions below are in
    /// metres, relative to the stage floor and the actor's forward axis.
    /// </summary>
    internal static class GalleryProps
    {
        /// <summary>
        /// Position a single isolated action within the stage.
        /// </summary>
        /// <param name="id">Selected motion.</param>
        /// <param name="motion">Template actor.</param>
        /// <returns>Optional attack target.</returns>
        internal static Transform Build(TextId id, MonsterAnimation motion)
        {
            Transform actor = motion.transform;
            Transform stage = actor.parent;
            actor.localPosition = Vector3.zero;
            stage.localRotation = Quaternion.Euler(0f, Front, 0f);
            switch (id)
            {
                case Gallery_WalkStart:
                case Gallery_LimpWalk:
                case Gallery_WalkStop:
                case Gallery_DoorWalk:
                    Animator animator =
                        motion.GetComponentInChildren<Animator>();
                    RuntimeAnimatorController controller =
                        animator.runtimeAnimatorController;
                    AnimationClip clip = controller.animationClips.Single(c =>
                        c.name == stage.parent.name
                    );
                    float distance =
                        clip.length
                        * Float(Gallery_Pace)
                        / Float(Monster_Animation_Playback);
                    if (id is Gallery_WalkStart or Gallery_WalkStop)
                    {
                        distance *= Half;
                    }

                    actor.localPosition = Vector3.back * (distance * Half);
                    stage.localRotation = Quaternion.Euler(0f, Profile, 0f);
                    if (id == Gallery_DoorWalk)
                    {
                        Door(stage);
                    }

                    return null;
                case Gallery_DoorDuck:
                case Gallery_DoorStand:
                    Door(stage);
                    actor.localPosition =
                        Vector3.forward
                        * (id == Gallery_DoorDuck ? -Depth : Depth);
                    stage.localRotation = Quaternion.Euler(0f, Profile, 0f);
                    return null;
                case Gallery_TurnLeft:
                    stage.localRotation = Quaternion.Euler(
                        0f,
                        Front + QuarterTurn,
                        0f
                    );
                    return null;
                case Gallery_AttackBackhand:
                case Gallery_AttackDown:
                case Gallery_AttackUp:
                case Gallery_AttackFinal:
                    stage.localRotation = Quaternion.Euler(0f, Hands, 0f);
                    return Target(stage);
                case Gallery_BarrelOpen:
                case Gallery_BarrelClose:
                case Gallery_BarrelDrop:
                case Gallery_ChestOpen:
                case Gallery_LockerOpen:
                case Gallery_LockerClose:
                case Gallery_CurtainOpenLeft:
                case Gallery_CurtainOpenRight:
                    stage.localRotation = Quaternion.Euler(0f, Profile, 0f);
                    actor.localPosition = Vector3.back * (Depth * Half);
                    Furniture(stage, id);
                    return null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Build a visible head and neck at the tracked height.
        /// </summary>
        /// <param name="stage">Local floor.</param>
        /// <returns>Head centre followed by the attack IK.</returns>
        private static Transform Target(Transform stage)
        {
            Transform head = Pivot(
                stage,
                nameof(Target),
                new Vector3(
                    Right,
                    Float(Gallery_EyeLevel),
                    Float(Gallery_Reach)
                )
            );
            Part(head, Leather, Vector3.zero, HeadSize, PrimitiveType.Sphere);
            float offset = Float(Monster_Animation_Contact_NeckOffset);
            float radius = Float(Monster_Animation_Contact_NeckRadius);
            Part(
                head,
                Metal,
                Vector3.down * offset,
                new Vector3(
                    radius * DiameterFactor,
                    NeckHalfHeight,
                    radius * DiameterFactor
                ),
                PrimitiveType.Cylinder
            );
            Part(head, Metal, Vector3.zero, HeadBand, PrimitiveType.Cylinder);
            return head;
        }

        /// <summary>
        /// Make the visual frame match the collision aperture.
        /// </summary>
        /// <param name="stage">Local floor.</param>
        private static void Door(Transform stage)
        {
            Transform frame = Pivot(
                stage,
                nameof(MonsterDoorway),
                Vector3.zero
            );
            frame
                .gameObject.AddComponent<MonsterDoorway>()
                .Configure(DoorWidth, DoorHeight, DoorDepth, true);
            foreach (float side in new[] { -Half, Half })
            {
                float x = side * (DoorWidth + DoorPost);
                Part(
                    frame,
                    Oak,
                    new Vector3(x, DoorHeight * Half, 0f),
                    new Vector3(DoorPost, DoorHeight, DoorDepth)
                );
                foreach (float y in new[] { DoorPost, DoorHeight - DoorPost })
                {
                    Part(
                        frame,
                        Iron,
                        new Vector3(x, y, 0f),
                        new Vector3(
                            DoorPost + DoorBandOverhang,
                            DoorPost,
                            DoorDepth + DoorBandOverhang
                        )
                    );
                }
            }

            Part(
                frame,
                Oak,
                Vector3.up * (DoorHeight + (DoorPost * Half)),
                new Vector3(
                    DoorWidth + (DoorPost * PostCount),
                    DoorPost,
                    DoorDepth
                )
            );
        }

        /// <summary>
        /// Provide closed and raised frames in the same space.
        /// </summary>
        /// <param name="stage">Local floor.</param>
        /// <param name="id">Interaction to inspect.</param>
        private static void Furniture(Transform stage, TextId id)
        {
            Transform body = Pivot(
                stage,
                nameof(Furniture),
                new Vector3(Right, 0f, Depth * Half)
            );
            Transform part = Pivot(body, nameof(MonsterOpening), Vector3.zero);
            Transform limit = Pivot(
                body,
                nameof(MonsterOpening.Opened),
                Vector3.zero
            );
            MonsterOpeningKind kind;
            Vector3 handle;
            switch (id)
            {
                case Gallery_ChestOpen:
                    kind = MonsterOpeningKind.Chest;
                    handle = Chest(body, part, limit);
                    break;
                case Gallery_LockerOpen:
                case Gallery_LockerClose:
                    kind = MonsterOpeningKind.Locker;
                    handle = Locker(body, part, limit);
                    break;
                case Gallery_CurtainOpenLeft:
                case Gallery_CurtainOpenRight:
                    bool left = id == Gallery_CurtainOpenLeft;
                    kind = left
                        ? MonsterOpeningKind.CurtainLeft
                        : MonsterOpeningKind.CurtainRight;
                    handle = Curtain(body, part, limit, left);
                    break;
                default:
                    kind = MonsterOpeningKind.Barrel;
                    handle = Barrel(
                        body,
                        part,
                        limit,
                        id == Gallery_BarrelDrop
                    );
                    break;
            }

            Transform grip = Pivot(part, nameof(Grip), handle);
            bool vertical =
                kind
                is not (MonsterOpeningKind.Chest or MonsterOpeningKind.Barrel);
            if (vertical)
            {
                grip.localRotation = Quaternion.LookRotation(
                    Vector3.right,
                    Vector3.back
                );
            }

            grip.gameObject.AddComponent<MonsterOpening>()
                .Configure(kind, false, Grip, part, limit);
            if (kind is MonsterOpeningKind.Barrel or MonsterOpeningKind.Locker)
            {
                Part(
                    grip,
                    Metal,
                    Vector3.zero,
                    HandleBar,
                    PrimitiveType.Cylinder
                ).localRotation = Quaternion.Euler(0f, 0f, QuarterTurn);
                foreach (float x in new[] { -StudOffset, StudOffset })
                {
                    Part(grip, Metal, new Vector3(x, -Grip, 0f), HandleStud);
                }
            }
        }

        /// <summary>Loose lid with an independent landing position.</summary>
        /// <param name="body">Stationary barrel.</param>
        /// <param name="part">Lid centre.</param>
        /// <param name="limit">Raised position.</param>
        /// <param name="drop">Use the floor as the lower endpoint.</param>
        /// <returns>Grip in lid coordinates.</returns>
        private static Vector3 Barrel(
            Transform body,
            Transform part,
            Transform limit,
            bool drop
        )
        {
            Vector3 centre = new Vector3(
                0f,
                BarrelHeight * Half,
                BarrelDiameter * Half
            );
            Part(
                body,
                Oak,
                centre,
                new Vector3(
                    BarrelDiameter,
                    BarrelHeight * Half,
                    BarrelDiameter
                ),
                PrimitiveType.Cylinder
            );
            foreach (
                float y in new[]
                {
                    RingInset,
                    BarrelHeight * Half,
                    BarrelHeight - RingInset,
                }
            )
            {
                Part(
                    body,
                    Iron,
                    new Vector3(0f, y, centre.z),
                    new Vector3(
                        BarrelDiameter + RingOverhang,
                        RingHalfHeight,
                        BarrelDiameter + RingOverhang
                    ),
                    PrimitiveType.Cylinder
                );
            }

            Part(
                part,
                Oak,
                Vector3.zero,
                new Vector3(BarrelDiameter, BarrelLid * Half, BarrelDiameter),
                PrimitiveType.Cylinder
            );
            Vector3 rest = new Vector3(
                0f,
                BarrelHeight + (BarrelLid * Half),
                centre.z
            );

            // The loose lid keeps moving to the right after release.
            Vector3 landing = new Vector3(
                BarrelDiameter + RingOverhang,
                BarrelLid * Half,
                centre.z
            );
            part.localPosition = drop ? landing : rest;
            limit.localPosition =
                rest + (Vector3.up * Float(Monster_Animation_Reach_LidLift));
            return LidHandle;
        }

        /// <summary>
        /// Support the lid at the edge opposite the hinge.
        /// </summary>
        /// <param name="body">Stationary box.</param>
        /// <param name="part">Rear hinge.</param>
        /// <param name="limit">Open rotation.</param>
        /// <returns>Underside of the lip.</returns>
        private static Vector3 Chest(
            Transform body,
            Transform part,
            Transform limit
        )
        {
            Part(
                body,
                Oak,
                new Vector3(0f, ChestHeight * Half, ChestDepth * Half),
                new Vector3(ChestWidth, ChestHeight, ChestDepth)
            );
            part.localPosition = new Vector3(0f, ChestHeight, ChestDepth);
            limit.localPosition = part.localPosition;
            limit.localRotation = Quaternion.AngleAxis(
                Float(Monster_Animation_Reach_Hinge),
                Vector3.right
            );
            Part(
                part,
                Leather,
                new Vector3(0f, LidHalfHeight, -ChestDepth * Half),
                new Vector3(
                    ChestWidth,
                    LidThickness,
                    ChestDepth + LidLip + LidLip
                )
            );
            foreach (float x in new[] { -StrapOffset, StrapOffset })
            {
                Part(
                    part,
                    Metal,
                    new Vector3(x, LidHalfHeight, -ChestDepth * Half),
                    new Vector3(
                        StrapWidth,
                        StrapHeight,
                        ChestDepth + StrapOverlap
                    )
                );
                Part(
                    body,
                    Metal,
                    new Vector3(x, ChestHeight * Half, -StrapOffsetZ),
                    new Vector3(StrapWidth, ChestHeight, StrapDepth)
                );
            }

            return Vector3.back * (ChestDepth + LidLip);
        }

        /// <summary>A side hinge and a vertical handle.</summary>
        /// <param name="body">Stationary frame.</param>
        /// <param name="part">Door hinge.</param>
        /// <param name="limit">Door swing.</param>
        /// <returns>Handle centre.</returns>
        private static Vector3 Locker(
            Transform body,
            Transform part,
            Transform limit
        )
        {
            Vector3 origin = new Vector3(-LockerWidth, 0f, DoorSetback);
            part.localPosition = limit.localPosition = origin;
            limit.localRotation = Quaternion.AngleAxis(
                Float(Monster_Animation_Reach_Hinge),
                Vector3.up
            );
            Part(
                part,
                Oak,
                new Vector3(LockerWidth * Half, LockerHeight * Half, 0f),
                new Vector3(LockerWidth, LockerHeight, PanelThickness)
            );
            foreach (float x in new[] { 0f, LockerWidth })
            {
                Vector3 side = new Vector3(
                    x,
                    LockerHeight * Half,
                    LockerDepth * Half
                );
                Part(
                    body,
                    Oak,
                    origin + side,
                    new Vector3(WallThickness, LockerHeight, LockerDepth)
                );
            }

            foreach (
                float y in new[]
                {
                    ShelfThickness,
                    LockerHeight * Half,
                    LockerHeight - ShelfThickness,
                }
            )
            {
                Vector3 shelf = new Vector3(
                    LockerWidth * Half,
                    y,
                    (LockerDepth * Half) + ShelfInset
                );
                Part(
                    body,
                    Oak,
                    origin + shelf,
                    new Vector3(
                        LockerWidth,
                        ShelfThickness,
                        LockerDepth - PanelThickness
                    )
                );
                Part(
                    part,
                    Iron,
                    new Vector3(HingeOffset, y, -HingeDepth),
                    HingeSize
                );
            }

            return new Vector3(
                LockerWidth - HandleInset,
                LockerHeight * Float(Monster_Animation_Reach_HandleHeight),
                -HandleDepth
            );
        }

        /// <summary>Draw a pleated panel from the opposite side.</summary>
        /// <param name="body">Curtain rail.</param>
        /// <param name="part">Leading edge.</param>
        /// <param name="limit">Rail end.</param>
        /// <param name="left">Pull toward the monster's left.</param>
        /// <returns>Grip along the leading edge.</returns>
        private static Vector3 Curtain(
            Transform body,
            Transform part,
            Transform limit,
            bool left
        )
        {
            float side = left ? -1f : 1f;
            float slide = CurtainWidth * Float(Monster_Animation_Reach_Slide);
            body.localPosition -= Vector3.right * Right;
            part.localPosition = Vector3.left * (side * slide * Half);
            limit.localPosition = -part.localPosition;
            Part(
                body,
                Metal,
                new Vector3(side * CurtainWidth * Half, CurtainHeight, 0f),
                new Vector3(
                    CurtainWidth + slide + CurtainPitch,
                    RailWidth,
                    RailWidth
                )
            );
            for (int i = 0; i < CurtainFolds; ++i)
            {
                float fold = i % FoldPeriod == 0 ? 1f : -1f;
                Vector3 centre = new Vector3(
                    side * (i + Half) * CurtainPitch,
                    CurtainHeight * Half,
                    0f
                );
                Part(
                    part,
                    CurtainCloth,
                    centre,
                    new Vector3(
                        CurtainPitch * FoldRatio,
                        CurtainHeight - HemGap,
                        FabricThickness
                    )
                ).localRotation = Quaternion.Euler(0f, fold * FoldAngle, 0f);
            }

            return Vector3.up
                * (CurtainHeight * Float(Monster_Animation_Reach_HandleHeight));
        }

        /// <summary>Parent without inheriting non-uniform mesh scale.</summary>
        /// <param name="parent">Parent frame.</param>
        /// <param name="name">Hierarchy label.</param>
        /// <param name="offset">Local origin.</param>
        /// <returns>Unit-scale transform.</returns>
        private static Transform Pivot(
            Transform parent,
            string name,
            Vector3 offset
        )
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = offset;
            return child;
        }

        /// <summary>Keep ornamental geometry out of ground raycasts.</summary>
        /// <param name="parent">Parent frame.</param>
        /// <param name="material">Shared material path.</param>
        /// <param name="centre">Local centre.</param>
        /// <param name="scale">Mesh scale.</param>
        /// <param name="shape">Built-in mesh.</param>
        /// <returns>New visual.</returns>
        private static Transform Part(
            Transform parent,
            string material,
            Vector3 centre,
            Vector3 scale,
            PrimitiveType shape = PrimitiveType.Cube
        )
        {
            GameObject mesh = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(mesh.GetComponent<Collider>());
            mesh.GetComponent<Renderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(material);
            mesh.transform.SetParent(parent, false);
            mesh.transform.localPosition = centre;
            mesh.transform.localScale = scale;
            return mesh.transform;
        }
    }
}
