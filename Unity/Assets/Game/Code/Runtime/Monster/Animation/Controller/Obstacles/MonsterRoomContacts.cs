namespace Project.Monster
{
    using System;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Core.Configuration.SettingId;
    using static Project.Monster.Constants.MonsterRoomContactsConstants;

    /// <summary>
    /// Maps measured furniture proxies to local grip frames once per room.
    /// The original boxes remain the navigation and calibration references.
    /// </summary>
    public static class MonsterRoomContacts
    {
        /// <summary>
        /// Reject a crouch if another piece of furniture occupies the
        /// swept space of the knees, pelvis or dangling arm. Called once
        /// before starting the action, outside the per-frame IK loop.
        /// </summary>
        /// <param name="actor">Floor-level navigation root.</param>
        /// <param name="table">Support already constrained by IK.</param>
        /// <param name="boxes">Measured volumes from the current room.</param>
        /// <returns>Whether the stance is clear of other furniture.</returns>
        public static bool HasInspectionSpace(
            Transform actor,
            BoxCollider table,
            BoxCollider[] boxes
        )
        {
            Vector3 floor = actor.position;
            float radius = GameConfiguration.Float(
                Monster_Animation_Contact_TableSpace
            );
            float ceiling = floor.y + MonsterNavMeshBuilder.Height;
            foreach (BoxCollider box in boxes)
            {
                if (
                    !box
                    || box == table
                    || box.isTrigger
                    || !box.enabled
                    || !box.gameObject.activeInHierarchy
                    || box.transform.IsChildOf(actor)
                )
                {
                    continue;
                }

                Bounds bounds = box.bounds;
                if (bounds.max.y <= floor.y || bounds.min.y >= ceiling)
                {
                    continue;
                }

                Vector3 center = floor;
                center.y = bounds.center.y;
                Vector3 gap = box.ClosestPoint(center) - center;
                if (gap.sqrMagnitude < radius * radius)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Bind supported measured meshes. Prefer authored grips, including
        /// those on a custom hinge. Never turn a solid wall into a passage.
        /// </summary>
        /// <param name="room">Root of the aligned scan.</param>
        public static void Bind(Transform room)
        {
            ResetOpenings(room);

            foreach (
                BoxCollider box in room.GetComponentsInChildren<BoxCollider>()
            )
            {
                if (
                    !box.enabled || box.GetComponentInParent<MonsterAnimation>()
                )
                {
                    continue;
                }

                if (box.isTrigger)
                {
                    if (
                        Matches(box, Passage)
                        && !box.GetComponentInChildren<MonsterDoorway>(true)
                    )
                    {
                        BindPassage(box);
                    }

                    continue;
                }

                if (
                    box.GetComponentInChildren<MonsterOpening>(true)
                    || !TryKind(box, out MonsterOpeningKind kind)
                )
                {
                    continue;
                }

                BindFurniture(room, box, kind);
            }
        }

        /// <summary>
        /// Restore room articulation without rebuilding the props.
        /// </summary>
        /// <param name="room">Root of the aligned scan.</param>
        public static void ResetOpenings(Transform room)
        {
            MonsterOpening[] panels =
                room.GetComponentsInChildren<MonsterOpening>(true);
            foreach (MonsterOpening panel in panels)
            {
                panel.ResetPanel();
            }
        }

        /// <summary>Bind only an explicit, clear portal volume.</summary>
        /// <param name="box">Free opening measured from sill to lintel.</param>
        private static void BindPassage(BoxCollider box)
        {
            Vector3 size = Vector3.Scale(box.size, box.transform.lossyScale);
            Transform sill = Frame(
                box.transform,
                Passage,
                box.center - (Vector3.up * (box.size.y * UnitConstants.Half))
            );
            sill.gameObject.AddComponent<MonsterDoorway>()
                .Configure(
                    Mathf.Abs(size.x),
                    Mathf.Abs(size.y),
                    Mathf.Abs(size.z),
                    true
                );
        }

        /// <summary>Identify the model independently of scan IDs.</summary>
        /// <param name="box">Furniture proxy.</param>
        /// <param name="kind">Interaction supported by this mesh.</param>
        /// <returns>Whether a movable panel is expected.</returns>
        private static bool TryKind(
            BoxCollider box,
            out MonsterOpeningKind kind
        )
        {
            if (Matches(box, Cabinet) || Matches(box, Locker))
            {
                kind = MonsterOpeningKind.Locker;
            }
            else if (Matches(box, Crate) || Matches(box, Chest))
            {
                kind = MonsterOpeningKind.Chest;
            }
            else if (Matches(box, CurtainLeft))
            {
                kind = MonsterOpeningKind.CurtainLeft;
            }
            else if (Matches(box, CurtainRight))
            {
                kind = MonsterOpeningKind.CurtainRight;
            }
            else
            {
                kind = MonsterOpeningKind.Barrel;
                return Matches(box, Barrel);
            }

            return true;
        }

        /// <summary>Match a name or the importer's model suffix.</summary>
        /// <param name="box">Furniture owner.</param>
        /// <param name="label">Model identity.</param>
        /// <returns>Whether the exact model is attached.</returns>
        private static bool Matches(BoxCollider box, string label) =>
            box.name.Equals(label, StringComparison.OrdinalIgnoreCase)
            || box.name.EndsWith(
                string.Format(Suffix, label),
                StringComparison.OrdinalIgnoreCase
            );

        /// <summary>Place a grip using the fitted local bounds.</summary>
        /// <param name="room">Calibrated floor frame.</param>
        /// <param name="box">Original measured volume.</param>
        /// <param name="kind">Motion family.</param>
        private static void BindFurniture(
            Transform room,
            BoxCollider box,
            MonsterOpeningKind kind
        )
        {
            Transform owner = box.transform;
            Vector3 half = box.size * UnitConstants.Half;
            bool vertical =
                kind
                is MonsterOpeningKind.Locker
                    or MonsterOpeningKind.CurtainLeft
                    or MonsterOpeningKind.CurtainRight;
            float edge = GameConfiguration.Float(
                Monster_Animation_Reach_HandleInset
            );
            float height = GameConfiguration.Float(
                Monster_Animation_Reach_HandleHeight
            );
            Vector3 point =
                box.center
                + new Vector3(
                    vertical ? half.x - (box.size.x * edge) : 0f,
                    vertical ? (box.size.y * height) - half.y : half.y,
                    -half.z
                );
            float rise = room.InverseTransformPoint(
                owner.TransformPoint(point)
            ).y;
            if (
                rise < GameConfiguration.Float(Monster_Animation_Reach_MinGrip)
                || rise
                    > GameConfiguration.Float(Monster_Animation_Reach_MaxGrip)
                || !owner.TryGetComponent(out MeshFilter mesh)
                || !mesh.sharedMesh
                || !mesh.sharedMesh.isReadable
                || !owner.TryGetComponent(out MeshRenderer renderer)
            )
            {
                return;
            }

            Vector3 axis = vertical
                ? new Vector3(-half.x, 0f, -half.z)
                : new Vector3(0f, half.y, half.z);
            Vector3 pivot = box.center + axis;
            Transform moving = Frame(owner, Panel, pivot);
            MonsterPanel panel = moving.gameObject.AddComponent<MonsterPanel>();
            if (!panel.Split(mesh.sharedMesh, renderer, box, kind))
            {
                UnityEngine.Object.Destroy(moving.gameObject);
                return;
            }

            Transform limit = Frame(owner, Limit, pivot);
            float swing = GameConfiguration.Float(
                Monster_Animation_Reach_Hinge
            );
            switch (kind)
            {
                case MonsterOpeningKind.Barrel:
                    limit.position +=
                        Vector3.up
                        * GameConfiguration.Float(
                            Monster_Animation_Reach_LidLift
                        );
                    break;
                case MonsterOpeningKind.Chest:
                    limit.localRotation = Quaternion.AngleAxis(
                        swing,
                        Vector3.right
                    );
                    break;
                case MonsterOpeningKind.Locker:
                    // Keep the swept panel short of the working stance,
                    // even on wide storage fitted to a single scan block.
                    float radius = Vector3.Distance(
                        owner.TransformPoint(point),
                        moving.position
                    );
                    float travel =
                        GameConfiguration.Float(Monster_Animation_Reach_Stance)
                        - GameConfiguration.Float(
                            Monster_Animation_Reach_StanceSlack
                        );
                    if (radius > travel)
                    {
                        swing = Mathf.Min(
                            swing,
                            Mathf.Asin(travel / radius) * Mathf.Rad2Deg
                        );
                    }

                    limit.localRotation = Quaternion.AngleAxis(
                        swing,
                        Vector3.up
                    );
                    break;
                default:
                    float slide =
                        box.size.x
                        * GameConfiguration.Float(
                            Monster_Animation_Reach_Slide
                        );
                    limit.localPosition +=
                        Vector3.right
                        * (
                            kind == MonsterOpeningKind.CurtainLeft
                                ? -slide
                                : slide
                        );
                    break;
            }

            Transform grip = Frame(moving, Grip, point - pivot);
            if (vertical)
            {
                // Local right follows the handle, local up its normal.
                grip.localRotation = Quaternion.LookRotation(
                    Vector3.right,
                    Vector3.back
                );
            }

            grip.gameObject.AddComponent<MonsterOpening>()
                .Configure(kind, false, 0f, moving, limit);
        }

        /// <summary>Create an unscaled local frame.</summary>
        /// <param name="parent">Reference transform.</param>
        /// <param name="name">Hierarchy label.</param>
        /// <param name="point">Local origin.</param>
        /// <returns>New child transform.</returns>
        private static Transform Frame(
            Transform parent,
            string name,
            Vector3 point
        )
        {
            Transform frame = new GameObject(name).transform;
            frame.SetParent(parent, false);
            frame.localPosition = point;
            return frame;
        }
    }
}
