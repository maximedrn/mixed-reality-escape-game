namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using Project.Monster.Constants;
    using UnityEngine;
    using static Project.Core.Configuration.SettingId;

    /// <summary>
    /// The only module with access to the player's real pose. It exports
    /// limited observations and combat booleans.
    /// </summary>
    internal sealed class MonsterPerception
    {
        private readonly Transform _body;
        private readonly Transform _eye;
        private readonly Transform _player;
        private readonly Transform _room;

        private readonly DifficultyProfile _profile;
        private readonly HidingSpot[] _hidingSpots;
        private Vector3 _lastVisiblePose;
        private float _lastVisibleTime = float.NegativeInfinity;
        private HidingSpot _reportedHide;
        private RaycastHit[] _hits = new RaycastHit[
            MonsterPerceptionConstants.HitsHits
        ];

        private float _visibleSince = -1f;
        private float _lastConfirmed = float.NegativeInfinity;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterPerception"/>
        /// class.
        /// </summary>
        /// <param name="body">The body.</param>
        /// <param name="eye">The eye.</param>
        /// <param name="player">The player.</param>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="profile">
        /// The difficulty or configuration profile in effect.
        /// </param>
        public MonsterPerception(
            Transform body,
            Transform eye,
            Transform player,
            Transform room,
            DifficultyProfile profile,
            HidingSpot[] hidingSpots = null
        )
        {
            this._body = body;
            this._eye = eye;
            this._player = player;
            this._room = room;
            this._profile = profile;
            this._hidingSpots = hidingSpots ?? System.Array.Empty<HidingSpot>();
        }

        /// <summary>Gets a value indicating whether physical sight.</summary>
        public bool PhysicalSight { get; private set; }

        /// <summary>Gets a value indicating whether may attack.</summary>
        public bool MayAttack { get; private set; }

        /// <summary>Returns a cachette witnessed at its actual entrance.</summary>
        internal HidingSpot WitnessedHide(float now)
        {
            if (
                this.PhysicalSight
                || now - this._lastVisibleTime
                    > GameConfiguration.Float(Hiding_WitnessSeconds)
            )
            {
                return null;
            }

            foreach (HidingSpot spot in this._hidingSpots)
            {
                if (
                    spot
                    && spot != this._reportedHide
                    && spot.Concealed
                    && spot.AtEntrance(this._lastVisiblePose)
                )
                {
                    this._reportedHide = spot;
                    return spot;
                }
            }

            return null;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Gets the geometric limits used for the vision test.
        /// </summary>
        internal (
            Vector3 Eye,
            Vector3 Axis,
            float HalfAngle,
            float Range
        ) ObservationVision =>
            (
                this._eye.position,
                this.SightForward,
                this.SightHalfAngle,
                this._profile.InvestigateDistance
            );
#endif

        /// <summary>Gets the downward-tilted axis of the vision cone.</summary>
        private Vector3 SightForward =>
            (
                this._body.forward
                - (
                    Vector3.up
                    * GameConfiguration.Float(Monster_Perception_LookDown)
                )
            ).normalized;

        /// <summary>Gets the half-angle of the cone in radians.</summary>
        private float SightHalfAngle =>
            this._profile.VisionFov
            * GameConfiguration.Float(Monster_Perception_FovFactor)
            * Mathf.Deg2Rad;

        /// <summary>Determines whether there is contact.</summary>
        /// <param name="now">The current time in seconds.</param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool HasContact(float now) =>
            now - this._lastConfirmed <= this._profile.VisionLoseDelay;

        /// <summary>Computes poll.</summary>
        /// <param name="now">The current time in seconds.</param>
        /// <returns>The resulting monster observation?.</returns>
        public MonsterObservation? Poll(float now)
        {
            this.PhysicalSight = false;
            this.MayAttack = false;
            if (!this._player)
            {
                return null;
            }

            Vector3 origin = this._eye.position;
            Vector3 delta = this._player.position - origin;
            float distance = delta.magnitude;
            this.PhysicalSight =
                distance
                    > GameConfiguration.Float(
                        Monster_Perception_MinSightDistance
                    )
                && distance <= this._profile.InvestigateDistance
                && Vector3.Dot(this.SightForward, delta / distance)
                    >= Mathf.Cos(this.SightHalfAngle)
                && this.ClearLine(origin, this._player.position);
            if (!this.PhysicalSight)
            {
                this._visibleSince = -1f;
                return null;
            }

            this._lastVisiblePose = this._player.position;
            this._lastVisibleTime = now;
            this._reportedHide = null;

            if (this._visibleSince < 0f)
            {
                this._visibleSince = now;
            }

            if (
                !this.HasContact(now)
                && now - this._visibleSince < this._profile.VisionAcquireDelay
            )
            {
                return null;
            }

            this._lastConfirmed = now;
            VisualBand band = (distance <= this._profile.AttackDistance) switch
            {
                true => VisualBand.Attack,
                false when distance <= this._profile.ChaseDistance =>
                    VisualBand.Chase,
                false => VisualBand.Investigate,
            };
            this.MayAttack = band == VisualBand.Attack && this.CheckAttack();
            return new MonsterObservation(
                ObservationKind.Vision,
                this._body.localPosition,
                this.LocalDirection(delta),
                now,
                band
            );
        }

        /// <summary>Computes hear.</summary>
        /// <param name="noise">The noise.</param>
        /// <param name="now">The current time in seconds.</param>
        /// <returns>The resulting monster observation?.</returns>
        public MonsterObservation? Hear(NoiseEvent noise, float now)
        {
            if (
                noise.Kind == NoiseKind.MonsterFootstep
                || noise.Intensity < this._profile.HearingThreshold
                || (
                    noise.Source && noise.Source.transform.IsChildOf(this._body)
                )
                || (
                    noise.Target && noise.Target.transform.IsChildOf(this._body)
                )
            )
            {
                return null;
            }

            Vector3 delta = noise.Position - this._eye.position;
            if (
                delta.sqrMagnitude
                    > this._profile.HearingRange * this._profile.HearingRange
                || delta.sqrMagnitude
                    < GameConfiguration.Float(Monster_Perception_SoundEpsilon)
            )
            {
                return null;
            }

            return new MonsterObservation(
                ObservationKind.Hearing,
                this._body.localPosition,
                this.LocalDirection(delta),
                now,
                intensity: noise.Intensity
            );
        }

        /// <summary>Checks attack.</summary>
        /// <returns>Whether the stated condition holds.</returns>
        public bool CheckAttack()
        {
            if (!this._player)
            {
                return false;
            }

            Vector3 delta = this._player.position - this._body.position;
            if (
                delta.y
                    < GameConfiguration.Float(
                        Monster_Perception_Attack_MinHeight
                    )
                || delta.y
                    > GameConfiguration.Float(
                        Monster_Perception_Attack_MaxHeight
                    )
            )
            {
                return false;
            }

            Vector3 horizontal = Vector3.ProjectOnPlane(delta, Vector3.up);
            if (
                horizontal.sqrMagnitude
                > this._profile.AttackRange * this._profile.AttackRange
            )
            {
                return false;
            }

            if (
                horizontal.sqrMagnitude
                    > GameConfiguration.Float(
                        Monster_Perception_Attack_DirectionEpsilon
                    )
                && Vector3.Dot(this._body.forward, horizontal.normalized)
                    < GameConfiguration.Float(
                        Monster_Perception_Attack_FacingDot
                    )
            )
            {
                return false;
            }

            Vector3 destination2 =
                this._player.position
                - (
                    Vector3.up
                    * GameConfiguration.Float(
                        Monster_Perception_Attack_TargetOffset
                    )
                );
            return this.ClearLine(
                this._body.position
                    + (
                        Vector3.up
                        * GameConfiguration.Float(
                            Monster_Perception_Attack_OriginHeight
                        )
                    ),
                destination2
            );
        }

        // The real player position is only used here for collision clearance,
        // never as a destination for the decision system.

        /// <summary>Computes blocks step.</summary>
        /// <param name="nextWorld">The next world.</param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool BlocksStep(Vector3 nextWorld)
        {
            if (!this._player)
            {
                return false;
            }

            float current = Vector3
                .ProjectOnPlane(
                    this._body.position - this._player.position,
                    Vector3.up
                )
                .sqrMagnitude;
            float next = Vector3
                .ProjectOnPlane(nextWorld - this._player.position, Vector3.up)
                .sqrMagnitude;
            return next
                    < GameConfiguration.Float(
                        Monster_Perception_Clearance_BlockingRadius
                    )
                        * GameConfiguration.Float(
                            Monster_Perception_Clearance_BlockingRadius
                        )
                && next
                    < current
                        - GameConfiguration.Float(
                            Monster_Perception_Clearance_DistanceEpsilon
                        );
        }

        /// <summary>Attempts to clearance direction.</summary>
        /// <param name="direction">Receives the direction.</param>
        /// <returns>Whether the operation succeeded.</returns>
        public bool TryClearanceDirection(out Vector3 direction)
        {
            direction = default;
            if (!this._player)
            {
                return false;
            }

            Vector3 away = Vector3.ProjectOnPlane(
                this._body.position - this._player.position,
                Vector3.up
            );
            if (
                away.sqrMagnitude
                >= GameConfiguration.Float(
                    Monster_Perception_Clearance_RetreatRadius
                )
                    * GameConfiguration.Float(
                        Monster_Perception_Clearance_RetreatRadius
                    )
            )
            {
                return false;
            }

            direction = this.LocalDirection(
                away.sqrMagnitude
                > GameConfiguration.Float(
                    Monster_Perception_Clearance_DirectionEpsilon
                )
                    ? away
                    : -this._body.forward
            );
            return true;
        }

        /// <summary>Computes local direction.</summary>
        /// <param name="world">The world.</param>
        /// <returns>The resulting vector 3.</returns>
        private Vector3 LocalDirection(Vector3 world)
        {
            Vector3 direction = this._room.InverseTransformDirection(world);
            direction.y = 0f;
            return direction.normalized;
        }

        /// <summary>Clears line.</summary>
        /// <param name="origin">The origin.</param>
        /// <param name="destination">The destination of the operation.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private bool ClearLine(Vector3 origin, Vector3 destination)
        {
            foreach (HidingSpot spot in this._hidingSpots)
            {
                if (spot && spot.BlocksSight(origin, destination))
                {
                    return false;
                }
            }

            Vector3 delta = destination - origin;
            if (
                delta.sqrMagnitude
                < GameConfiguration.Float(Monster_Perception_RayEpsilon)
            )
            {
                return true;
            }

            float countInput =
                delta.magnitude
                - GameConfiguration.Float(Monster_Perception_RayMargin);
            int count = this.Trace(
                origin,
                delta.normalized,
                Mathf.Max(0, countInput)
            );
            if (count == this._hits.Length)
            {
                return false;
            }

            for (int i = 0; i < count; i++)
            {
                Collider hit = this._hits[i].collider;
                if (
                    hit
                    && hit.transform.IsChildOf(this._room)
                    && !hit.transform.IsChildOf(this._body)
                )
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Retry a saturated query before judging occlusion.</summary>
        /// <param name="origin">World origin of the sight line.</param>
        /// <param name="direction">Normalized sight direction.</param>
        /// <param name="distance">Ray length in metres.</param>
        /// <returns>Count in the reusable buffer.</returns>
        private int Trace(Vector3 origin, Vector3 direction, float distance)
        {
            int count;
            while (true)
            {
                count = Physics.RaycastNonAlloc(
                    origin,
                    direction,
                    this._hits,
                    distance,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                );
                if (
                    count < this._hits.Length
                    || this._hits.Length
                        >= MonsterPerceptionConstants.MaxSightHits
                )
                {
                    return count;
                }

                // A full result can hide a closer obstruction. Grow once
                // and reuse that storage for the rest of the session.
                this._hits = new RaycastHit[
                    MonsterPerceptionConstants.MaxSightHits
                ];
            }
        }
    }
}
