namespace Project.Monster
{
    using System;
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Monster.Constants;
    using UnityEngine;

    /// <summary>Manages monster movement data and behavior.</summary>
    internal sealed class MonsterMovement
    {
        private readonly Transform _body;
        private readonly MonsterAnimation _animation;
        private readonly Transform _room;

        private readonly MonsterNavigation _graph;
        private readonly MonsterPerception _perception;
        private readonly float[] _retreatAngles;
        private readonly List<Vector3> _waypoints = new();
        private readonly RaycastHit[] _hits = new RaycastHit[
            MonsterMovementConstants.HitsHits
        ];

        private int _waypoint;
        private float _blockedTime;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterMovement"/>
        /// class.
        /// </summary>
        /// <param name="body">The body.</param>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="graph">The graph.</param>
        /// <param name="perception">The perception.</param>
        /// <param name="animation">
        /// Door clearance for the evaluated pose.
        /// </param>
        public MonsterMovement(
            Transform body,
            Transform room,
            MonsterNavigation graph,
            MonsterPerception perception,
            MonsterAnimation animation
        )
        {
            this._body = body;
            this._animation = animation;
            this._room = room;
            this._graph = graph;
            this._perception = perception;
            float shallow = GameConfiguration.Float(
                SettingId.Monster_Navigation_RetreatAngle
            );
            float steep = GameConfiguration.Float(
                SettingId.Monster_Navigation_WideRetreatAngle
            );
            this._retreatAngles = new[]
            {
                0f,
                -shallow,
                shallow,
                -steep,
                steep,
            };
        }

        /// <summary>Raised when signal.</summary>
        public event Action<NavigationSignal> Signal;

        /// <summary>Gets the position.</summary>
        public Vector3 Position => this._body.localPosition;

        /// <summary>Gets the destination.</summary>
        public Vector3 Destination { get; private set; }

        /// <summary>Gets a value indicating whether has path.</summary>
        public bool HasPath => this._waypoint < this._waypoints.Count;

        /// <summary>Gets the actual speed.</summary>
        public float ActualSpeed { get; private set; }

        /// <summary>Gets the turn angle.</summary>
        public float TurnAngle { get; private set; }

        /// <summary>Moves to.</summary>
        /// <param name="target">The destination of the operation.</param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool MoveTo(Vector3 target)
        {
            this.Stop();
            if (!this._graph.TryPath(this.Position, target, this._waypoints))
            {
                this.Signal?.Invoke(NavigationSignal.Unreachable);
                return false;
            }

            this.Destination = this._waypoints[^1];
            return true;
        }

        /// <summary>Stops.</summary>
        public void Stop()
        {
            this._waypoints.Clear();
            this._waypoint = 0;
            this.ActualSpeed = 0f;
            this.TurnAngle = 0f;
            this._blockedTime = 0f;
        }

        /// <summary>Computes begin frame.</summary>
        public void BeginFrame()
        {
            this.ActualSpeed = 0f;
            this.TurnAngle = 0f;
        }

        /// <summary>Computes face.</summary>
        /// <param name="target">The destination of the operation.</param>
        /// <param name="deltaTime">The elapsed time in seconds.</param>
        public void Face(Vector3 target, float deltaTime)
        {
            Vector3 direction = target - this.Position;
            direction.y = 0f;
            if (
                direction.sqrMagnitude
                < GameConfiguration.Float(
                    SettingId.Monster_Movement_FacingEpsilon
                )
            )
            {
                return;
            }

            Quaternion desired = Quaternion.LookRotation(direction, Vector3.up);
            this.TurnAngle = Vector3.SignedAngle(
                this._body.localRotation * Vector3.forward,
                direction,
                Vector3.up
            );

            // The animated pivot supplies the full change of heading.
            // Applying navigation yaw as well would double the turn.
            if (this._animation.ControlsHeading(this.TurnAngle))
            {
                return;
            }

            float maxDegreesDelta =
                GameConfiguration.Float(SettingId.Monster_Movement_TurnSpeed)
                * deltaTime;
            this._body.localRotation = Quaternion.RotateTowards(
                this._body.localRotation,
                desired,
                maxDegreesDelta
            );
        }

        /// <summary>Advances the monster movement by one update.</summary>
        /// <param name="speed">The speed.</param>
        /// <param name="dt">The elapsed time in seconds.</param>
        public void Tick(float speed, float dt)
        {
            this.ActualSpeed = 0f;
            this.TurnAngle = 0f;
            if (!this.HasPath || dt <= 0f)
            {
                return;
            }

            Vector3 target = this._waypoints[this._waypoint];
            Vector3 delta = target - this.Position;
            if (
                delta.sqrMagnitude
                <= GameConfiguration.Float(
                    SettingId.Monster_Movement_WaypointRadius
                )
                    * GameConfiguration.Float(
                        SettingId.Monster_Movement_WaypointRadius
                    )
            )
            {
                this._waypoint++;
                if (!this.HasPath)
                {
                    this.Stop();
                    this.Signal?.Invoke(NavigationSignal.Arrived);
                }

                return;
            }

            this.Face(target, dt);
            if (
                this._animation.ControlsHeading(this.TurnAngle)
                || Mathf.Abs(this.TurnAngle)
                    > GameConfiguration.Float(
                        SettingId.Monster_Movement_TurnThreshold
                    )
            )
            {
                return;
            }

            Vector3 next = Vector3.MoveTowards(
                this.Position,
                target,
                speed * dt
            );
            if (!this.TryStep(next, dt))
            {
                if (this._animation.PreparingPassage)
                {
                    return;
                }

                this._blockedTime += dt;
                if (
                    this._blockedTime
                    > GameConfiguration.Float(
                        SettingId.Monster_Movement_BlockedTimeout
                    )
                )
                {
                    this.Stop();
                    this.Signal?.Invoke(NavigationSignal.Blocked);
                }
            }
            else
            {
                this._blockedTime = 0f;
            }
        }

        /// <summary>Computes separate from player.</summary>
        /// <param name="dt">The elapsed time in seconds.</param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool SeparateFromPlayer(float dt)
        {
            if (!this._perception.TryClearanceDirection(out Vector3 away))
            {
                return false;
            }

            bool interrupted = this.HasPath;
            this.Stop();
            foreach (float yaw in this._retreatAngles)
            {
                Vector3 next =
                    this.Position
                    + (
                        Quaternion.Euler(0, yaw, 0)
                        * away
                        * (
                            GameConfiguration.Float(
                                SettingId.Monster_Movement_RetreatSpeed
                            ) * dt
                        )
                    );
                if (
                    this._graph.TryProject(
                        next,
                        GameConfiguration.Float(
                            SettingId.Monster_Movement_RetreatProjectionRadius
                        ),
                        out Vector3 projected
                    ) && this.TryStep(projected, dt)
                )
                {
                    break;
                }
            }

            if (interrupted)
            {
                this.Signal?.Invoke(NavigationSignal.Blocked);
            }

            return true;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Copies the unconsumed A* waypoints in world space.
        /// </summary>
        /// <param name="points">Reusable storage for the active route.</param>
        internal void CopyObservationPath(List<Vector3> points)
        {
            if (!this.HasPath)
            {
                return;
            }

            points.Add(this._body.position);
            for (int i = this._waypoint; i < this._waypoints.Count; i++)
            {
                points.Add(this._room.TransformPoint(this._waypoints[i]));
            }
        }
#endif

        /// <summary>Attempts to step.</summary>
        /// <param name="next">The next.</param>
        /// <param name="dt">The elapsed time in seconds.</param>
        /// <returns>Whether the operation succeeded.</returns>
        private bool TryStep(Vector3 next, float dt)
        {
            Vector3 world = this._room.TransformPoint(next);
            if (
                this._perception.BlocksStep(world)
                || !this._animation.AllowsStep(world)
            )
            {
                return false;
            }

            Vector3 displacement = this._room.TransformVector(
                next - this.Position
            );
            float distance = displacement.magnitude;
            if (
                distance
                <= GameConfiguration.Float(
                    SettingId.Monster_Movement_StepEpsilon
                )
            )
            {
                return false;
            }

            Vector3 foot = this._body.position;
            Vector3 point2 =
                foot
                + (
                    Vector3.up
                    * (
                        this._animation.StepHeight
                        - GameConfiguration.Float(
                            SettingId.Monster_Movement_CastHeightMargin
                        )
                    )
                );
            float radius =
                MonsterNavMeshBuilder.Radius
                - GameConfiguration.Float(
                    SettingId.Monster_Movement_CastRadiusMargin
                );
            float maxDistance =
                distance
                + GameConfiguration.Float(
                    SettingId.Monster_Movement_CastDistanceMargin
                );
            int count = Physics.CapsuleCastNonAlloc(
                foot
                    + (
                        Vector3.up
                        * GameConfiguration.Float(
                            SettingId.Monster_Movement_CastFootHeight
                        )
                    ),
                point2,
                radius,
                displacement / distance,
                this._hits,
                maxDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            bool blocked = count == this._hits.Length;
            for (int i = 0; i < count && !blocked; i++)
            {
                Collider hit = this._hits[i].collider;
                blocked =
                    hit
                    && hit.transform.IsChildOf(this._room)
                    && !hit.transform.IsChildOf(this._body)
                    && !hit.name.StartsWith(
                        MonsterMovementConstants.FLOOREffectMesh,
                        StringComparison.Ordinal
                    );
            }

            if (blocked)
            {
                return false;
            }

            this._body.localPosition = next;
            this.ActualSpeed = distance / dt;
            return true;
        }
    }
}
