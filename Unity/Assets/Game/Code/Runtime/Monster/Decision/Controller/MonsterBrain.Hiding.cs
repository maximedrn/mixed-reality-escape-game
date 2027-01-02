namespace Project.Monster
{
    using Project.Core.Configuration;
    using UnityEngine;

    public sealed partial class MonsterBrain
    {
        private const float WorkshopRetryDelay = 1f;
        private HidingSpot[] _hidingSpots = System.Array.Empty<HidingSpot>();
        private HidingSpot _hideInspection;
        private HidingSpot _nearHide;
        private bool _hideFacing;
        private bool _hideOpened;
        private bool _hideSawPlayer;
        private float _hideResumeAt;
        private bool _curtainPeek;
        private bool _curtainClosing;
        private CurtainHidingSpot _workshopCurtain;
        private float _workshopApproachAt;
        private bool _workshopInspection;

        /// <summary>Queues a reproducible inspection in the development room.</summary>
        /// <param name="curtain">The production curtain to approach.</param>
        public void QueueWorkshopInspection(CurtainHidingSpot curtain)
        {
            this._workshopCurtain = curtain;
            this._workshopApproachAt =
                Time.time
                + GameConfiguration.Float(
                    SettingId.Hiding_WorkshopInspectionDelay
                );
            this._movement.Stop();
        }

        private bool UpdateHidingInspection(
            float now,
            NavigationSignal? nav,
            bool finished,
            bool canAttack
        )
        {
            if (this._hideInspection)
            {
                return this.AdvanceHidingInspection(
                    now,
                    nav,
                    finished,
                    canAttack
                );
            }

            if (this._workshopCurtain)
            {
                if (now < this._workshopApproachAt)
                {
                    return true;
                }

                CurtainHidingSpot target = this._workshopCurtain;
                this._workshopCurtain = null;
                if (this.ApproachHide(target))
                {
                    this._workshopInspection = true;
                    if (!target.HasOpening)
                    {
                        target.ObserveMonsterGrip();
                    }
                    Debug.Log(
                        GameConfiguration.Text(TextId.Hiding_WorkshopInspection)
                    );
                    return true;
                }
            }

            HidingSpot witnessed = this._perception.WitnessedHide(now);
            if (witnessed)
            {
                return this.ApproachHide(witnessed);
            }

            if (
                this.State != MonsterState.Patrol
                || this._perception.PhysicalSight
            )
            {
                return false;
            }

            HidingSpot nearby = null;
            float radius = GameConfiguration.Float(
                SettingId.Hiding_PatrolDistance
            );
            foreach (HidingSpot spot in this._hidingSpots)
            {
                if (
                    spot
                    && (spot.Approach - this.transform.position).sqrMagnitude
                        <= radius * radius
                    && Vector3.Dot(
                        this.transform.forward,
                        spot.Approach - this.transform.position
                    ) >= 0f
                )
                {
                    nearby = spot;
                    break;
                }
            }

            bool passed = nearby && nearby != this._nearHide;
            this._nearHide = nearby;
            return passed
                && Random.value
                    < GameConfiguration.Float(SettingId.Hiding_PatrolChance)
                && this.ApproachHide(nearby);
        }

        private bool ApproachHide(HidingSpot spot)
        {
            Vector3 point = this._room.InverseTransformPoint(spot.Approach);
            point.y = this._movement.Position.y;
            float reach = GameConfiguration.Float(
                SettingId.Hiding_InspectionReach
            );
            if (spot is CurtainHidingSpot curtain)
            {
                curtain.SelectInspectionSide(this.transform.position);
                reach = HidingGeometry.CurtainInspectionTolerance;
            }
            bool alreadyNear =
                (point - this._movement.Position).sqrMagnitude <= reach * reach;
            if (!alreadyNear && !this._movement.MoveTo(point))
            {
                return false;
            }

            this._hideInspection = spot;
            this._hideFacing = alreadyNear;
            this._navigationSignal = null;
            if (alreadyNear)
            {
                this._movement.Stop();
            }

            return true;
        }

        private bool AdvanceHidingInspection(
            float now,
            NavigationSignal? nav,
            bool finished,
            bool canAttack
        )
        {
            HidingSpot spot = this._hideInspection;
            MonsterOpening opening = spot.Opening;
            if (nav is NavigationSignal.Blocked or NavigationSignal.Unreachable)
            {
                if (
                    this._workshopInspection
                    && spot is CurtainHidingSpot curtain
                )
                {
                    this.CancelHidingInspection();
                    this._workshopCurtain = curtain;
                    this._workshopApproachAt = now + WorkshopRetryDelay;
                    return true;
                }

                this.CancelHidingInspection();
                return false;
            }

            if (!this._hideFacing)
            {
                if (nav == NavigationSignal.Arrived || !this._movement.HasPath)
                {
                    this._hideFacing = true;
                    this._movement.Stop();
                }

                return true;
            }

            if (this._hideOpened)
            {
                this._hideSawPlayer |= this._perception.PhysicalSight;
                if (
                    this._animationController.InspectBarrel(
                        this._perception.PhysicalSight
                    )
                )
                {
                    return true;
                }

                if (this._animationController.Busy)
                {
                    return true;
                }

                if (
                    canAttack
                    && !(
                        this._workshopInspection
                        && opening.IsCurtain
                        && !this._curtainClosing
                    )
                )
                {
                    this.Enter(MonsterState.Attack, now);
                    return true;
                }

                if (opening.IsCurtain && !this._curtainClosing)
                {
                    if (finished && opening.CanClose && !this._curtainPeek)
                    {
                        this._curtainPeek = true;
                        this._hideResumeAt =
                            now
                            + GameConfiguration.Float(
                                SettingId.Hiding_PeekSeconds
                            );
                    }

                    if (this._curtainPeek && now < this._hideResumeAt)
                    {
                        return true;
                    }

                    if (this._curtainPeek && opening.CanClose)
                    {
                        if (!this.FacesCover(spot))
                        {
                            return true;
                        }

                        if (this.CloseCurtain(spot))
                        {
                            return true;
                        }
                    }
                }

                if (finished && opening.CanClose && !opening.IsCurtain)
                {
                    this._actionToken =
                        this._animationController.RequestClosing(opening);
                    if (this._actionToken != 0)
                    {
                        return true;
                    }
                }

                if (finished)
                {
                    this._hideResumeAt =
                        now
                        + GameConfiguration.Float(SettingId.Hiding_PeekSeconds);
                }

                if (now >= this._hideResumeAt)
                {
                    this.CancelHidingInspection();
                    this.ResumeBest(
                        now,
                        this._perception.PhysicalSight
                            && this._memory.Visual != null,
                        canAttack
                    );
                }

                return true;
            }

            if (!this.FacesCover(spot))
            {
                return true;
            }

            if (this._animationController.Busy)
            {
                return true;
            }

            if (opening.IsCurtain && opening.CanClose)
            {
                this.CloseCurtain(spot);
            }
            else
            {
                this._actionToken = this._animationController.RequestOpening(
                    opening
                );
            }
            this._hideOpened = this._actionToken != 0;
            this._hideResumeAt = now;
            if (!this._hideOpened)
            {
                this.CancelHidingInspection();
            }

            return this._hideOpened;
        }

        private bool CloseCurtain(HidingSpot spot)
        {
            this._actionToken = this._animationController.RequestClosing(
                spot.Opening
            );
            this._curtainClosing = this._actionToken != 0;
            if (
                this._curtainClosing
                && this._workshopInspection
                && spot is CurtainHidingSpot curtain
            )
            {
                curtain.ObserveMonsterClosing();
            }

            return this._curtainClosing;
        }

        private bool FacesCover(HidingSpot spot)
        {
            Vector3 forward = Vector3
                .ProjectOnPlane(this.transform.forward, Vector3.up)
                .normalized;
            Vector3 toward = Vector3
                .ProjectOnPlane(
                    spot.InspectionDirection(this.transform.position),
                    Vector3.up
                )
                .normalized;
            return Vector3.Dot(forward, toward)
                >= GameConfiguration.Float(
                    spot.Opening.IsCurtain
                        ? SettingId.Hiding_CurtainFacingDot
                        : SettingId.Hiding_FacingDot
                );
        }

        private void CancelHidingInspection()
        {
            if (this._hideInspection && this._hideInspection.Opening)
            {
                MonsterOpening opening = this._hideInspection.Opening;
                if (opening.IsCurtain)
                {
                    opening.ReleaseCurtain();
                }
                else
                {
                    opening.ResetPanel();
                }
                if (this._hideSawPlayer && !opening.IsCurtain)
                {
                    this._hideInspection.Expose();
                }
            }

            this._hideInspection = null;
            this._hideFacing = false;
            this._hideOpened = false;
            this._hideSawPlayer = false;
            this._curtainPeek = false;
            this._curtainClosing = false;
            this._workshopInspection = false;
        }
    }
}
