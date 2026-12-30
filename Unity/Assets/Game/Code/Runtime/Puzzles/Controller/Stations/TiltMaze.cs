namespace Project.Puzzles
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using Project.Interactions;
    using UnityEngine;
    using static Project.Puzzles.EscapeMechanicConstants;
    using Random = System.Random;

    /// <summary>
    /// A physical, procedural maze requiring both tracked hands.
    /// </summary>
    public sealed class TiltMaze : EscapeMechanism
    {
        private readonly HeldItemContacts _solid = new();

        [SerializeField]
        private Rigidbody _tray;

        [SerializeField]
        private Rigidbody _ball;

        [SerializeField]
        private PuzzleControl _left;

        [SerializeField]
        private PuzzleControl _right;

        [SerializeField]
        private GameObject[] _east;

        [SerializeField]
        private GameObject[] _north;

        [SerializeField]
        private Transform[] _pits;

        [SerializeField]
        private Transform _goal;

        [SerializeField]
        private PuzzleReveal _drawer;

        [SerializeField]
        private Transform _rewardAt;

        private BallMazeLayout _layout;
        private Vector3 _restOffset;
        private Quaternion _restRotation;
        private Quaternion _gripLevel;
        private Vector3 _gripOffset;
        private Vector3 _gripAxis;
        private float _pickupPitch;
        private float _pickupRoll;
        private Quaternion? _leftWrist;
        private Quaternion? _rightWrist;
        private Vector3 _restingBall;
        private Vector3 _velocity;
        private bool _moving;
        private bool _live;
        private float _fallingFor;

        /// <summary>Returns a cell center in the local tray frame.</summary>
        /// <param name="index">Its row-major grid index.</param>
        /// <returns>The center just above the playing surface.</returns>
        public static Vector3 Cell(int index)
        {
            float x = ((index % MazeSide) + UnitConstants.Half) * MazeCell;
            float z = ((index / MazeSide) + UnitConstants.Half) * MazeCell;
            return new Vector3(x - MazeHalf, 0f, z - MazeHalf);
        }

        /// <summary>
        /// Connects the two hands and the separate physics bodies.
        /// </summary>
        /// <param name="tray">The kinematic board with solid walls.</param>
        /// <param name="ball">The freely rolling body.</param>
        /// <param name="left">The left handle.</param>
        /// <param name="right">The right handle.</param>
        /// <param name="drawer">The key compartment.</param>
        /// <param name="rewardAt">The release point in the compartment.</param>
        public void BindBoard(
            Rigidbody tray,
            Rigidbody ball,
            PuzzleControl left,
            PuzzleControl right,
            PuzzleReveal drawer,
            Transform rewardAt
        )
        {
            this._tray = tray;
            this._ball = ball;
            this._left = left;
            this._right = right;
            this._drawer = drawer;
            this._rewardAt = rewardAt;
        }

        /// <summary>
        /// Connects the reusable procedural wall and trap geometry.
        /// </summary>
        /// <param name="east">
        /// Walls separating one column from the next.
        /// </param>
        /// <param name="north">Walls separating one row from the next.</param>
        /// <param name="pits">The movable trap indicators.</param>
        /// <param name="goal">The illuminated finish cell.</param>
        public void BindLayout(
            GameObject[] east,
            GameObject[] north,
            Transform[] pits,
            Transform goal
        )
        {
            this._east = east;
            this._north = north;
            this._pits = pits;
            this._goal = goal;
        }

        /// <inheritdoc/>
        public override void SetPlaying(bool playing)
        {
            this._live = playing;
            if (!playing)
            {
                this.Freeze();
                this._left.ResetControl();
                this._right.ResetControl();
            }
        }

        /// <inheritdoc/>
        protected override void ResetMechanism(Random random)
        {
            this.Freeze();
            this._fallingFor = 0f;
            this._layout = new BallMazeLayout(random);
            this._drawer.Close();
            this._tray.position = this.transform.TransformPoint(
                this._restOffset
            );
            this._tray.rotation = this.transform.rotation * this._restRotation;
            this.FitWalls(this._east, north: false);
            this.FitWalls(this._north, north: true);

            for (int i = 0; i < this._pits.Length; i++)
            {
                this._pits[i].localPosition = Cell(this._layout.Traps[i]);
            }

            this._goal.localPosition = Cell(this._layout.Exit);
            this.RestartBall();
        }

        /// <inheritdoc/>
        protected override void Advance(Transform player, float delta)
        {
            // The rigidbodies are driven on the fixed physics clock.
        }

        /// <summary>Matches a pooled wall to its current corridor.</summary>
        /// <param name="wall">The renderer and collider to reuse.</param>
        /// <param name="index">First cell along the corridor.</param>
        /// <param name="span">The number of edges in the merged wall.</param>
        /// <param name="north">
        /// Whether this is the north side of the cell.
        /// </param>
        private static void FitWall(
            GameObject wall,
            int index,
            int span,
            bool north
        )
        {
            wall.SetActive(span > 0);
            if (span == 0)
            {
                return;
            }

            Transform part = wall.transform;
            Vector3 size = part.localScale;
            Vector3 start = Cell(index) + (Vector3.up * part.localPosition.y);
            Vector3 across = north ? Vector3.forward : Vector3.right;
            Vector3 along = north ? Vector3.right : Vector3.forward;
            float halfCell = MazeCell * UnitConstants.Half;
            part.localPosition =
                start + (across * halfCell) + (along * (halfCell * (span - 1)));
            part.localScale = north
                ? new Vector3(MazeCell * span, size.y, size.z)
                : new Vector3(size.x, size.y, MazeCell * span);
        }

        /// <summary>
        /// Tests the ball against the outer lip or the tray underside.
        /// </summary>
        /// <param name="local">The position on the tray.</param>
        /// <returns>Whether the ball left the board.</returns>
        private static bool Outside(Vector3 local) =>
            local.y < -MazeCell
            || Mathf.Abs(local.x) > MazeHalf
            || Mathf.Abs(local.z) > MazeHalf;

        /// <summary>
        /// Measures the collision with one pocket in the tray plane.
        /// </summary>
        /// <param name="left">The ball's local pose.</param>
        /// <param name="right">The pocket center.</param>
        /// <returns>The planar distance.</returns>
        private static float Gap(Vector3 left, Vector3 right) =>
            new Vector2(left.x - right.x, left.z - right.z).magnitude;

        /// <summary>Returns the incline between the two held handles.</summary>
        /// <param name="across">Vector from the left grip to the right.</param>
        /// <returns>The signed lateral tilt in degrees.</returns>
        private static float Roll(Vector3 across) =>
            Mathf.Atan2(
                across.y,
                Vector3.ProjectOnPlane(across, Vector3.up).magnitude
            ) * Mathf.Rad2Deg;

        /// <summary>Measures wrist tilt across the tray.</summary>
        /// <param name="start">The wrist rotation when picked up.</param>
        /// <param name="current">The tracked rotation this frame.</param>
        /// <param name="axis">The tray's lateral axis in world space.</param>
        /// <returns>The signed tilt in degrees.</returns>
        private static float Pitch(
            Quaternion? start,
            Quaternion? current,
            Vector3 axis
        )
        {
            if (!start.HasValue || !current.HasValue)
            {
                return 0f;
            }

            Quaternion turn = current.Value * Quaternion.Inverse(start.Value);
            return Vector3.SignedAngle(Vector3.up, turn * Vector3.up, axis);
        }

        /// <summary>Captures the tray's neutral opening pose.</summary>
        private void Awake()
        {
            this._solid.Bind(this._tray, this._ball);
            this._restOffset = this._tray.transform.localPosition;
            this._restRotation = this._tray.transform.localRotation;
        }

        /// <summary>
        /// Updates the real gravity-driven ball with both hands held.
        /// </summary>
        private void FixedUpdate()
        {
            if (!this._live)
            {
                return;
            }

            if (this.Solved || !this._left.Held || !this._right.Held)
            {
                this.Freeze();
                if (
                    !this._left.Held
                    && !this._right.Held
                    && this._fallingFor <= 0f
                )
                {
                    this.ReturnToStand();
                }

                return;
            }

            if (!this._moving)
            {
                if (this._fallingFor > 0f)
                {
                    this.FallIntoPit();
                    return;
                }

                this.ResumeBall();
            }

            this.Tilt();
            this.CheckBall();
        }

        /// <summary>
        /// Locks the ball immediately if either hand lets go.
        /// </summary>
        private void Freeze()
        {
            if (this._moving)
            {
                this._restingBall = this._tray.transform.InverseTransformPoint(
                    this._ball.position
                );
                this._velocity =
                    Quaternion.Inverse(this._tray.rotation)
                    * this._ball.linearVelocity;
                this._ball.isKinematic = true;
                this._moving = false;
            }
        }

        /// <summary>
        /// Restores the suspended ball and re-zeroes the hand pose.
        /// </summary>
        private void ResumeBall()
        {
            Vector3 across = this._right.Grip - this._left.Grip;
            Vector3 center =
                (this._left.Grip + this._right.Grip) * UnitConstants.Half;
            this._gripAxis = Vector3.ProjectOnPlane(across, Vector3.up);
            this._gripOffset = this._tray.position - center;
            Quaternion current = this._tray.rotation;
            this._gripLevel = Quaternion.LookRotation(
                Vector3.ProjectOnPlane(current * Vector3.forward, Vector3.up)
            );
            Vector3 tilt = (
                Quaternion.Inverse(this._gripLevel) * current
            ).eulerAngles;
            this._pickupPitch = Mathf.DeltaAngle(0f, tilt.x);
            this._pickupRoll = Mathf.DeltaAngle(0f, tilt.z) - Roll(across);
            this._leftWrist = this._left.Wrist;
            this._rightWrist = this._right.Wrist;
            this._ball.position = this._tray.transform.TransformPoint(
                this._restingBall
            );
            this._ball.isKinematic = false;
            this._ball.linearVelocity = this._tray.rotation * this._velocity;
            this._moving = true;
        }

        /// <summary>
        /// Turns the kinematic board from the two tracked grips.
        /// </summary>
        private void Tilt()
        {
            Vector3 left = this._left.Grip;
            Vector3 right = this._right.Grip;
            Vector3 across = right - left;
            Vector3 flat = Vector3.ProjectOnPlane(across, Vector3.up);
            float yaw = Vector3.SignedAngle(this._gripAxis, flat, Vector3.up);
            Quaternion turn = Quaternion.AngleAxis(yaw, Vector3.up);
            Quaternion heading = turn * this._gripLevel;
            Vector3 center = (left + right) * UnitConstants.Half;
            this._leftWrist ??= this._left.Wrist;
            this._rightWrist ??= this._right.Wrist;
            Vector3 axis = heading * Vector3.right;
            float wristPitch =
                (
                    Pitch(this._leftWrist, this._left.Wrist, axis)
                    + Pitch(this._rightWrist, this._right.Wrist, axis)
                ) * UnitConstants.Half;
            float pitch = this._pickupPitch + wristPitch;
            float roll = this._pickupRoll + Roll(across);
            float limit = GameConfiguration.Float(SettingId.Escape_MazeTilt);

            Quaternion tilt =
                heading
                * Quaternion.Euler(
                    Mathf.Clamp(pitch, -limit, limit),
                    0f,
                    Mathf.Clamp(roll, -limit, limit)
                );
            this.MoveTray(center + (turn * this._gripOffset), tilt, held: true);
        }

        /// <summary>Parks the tray with the ball suspended.</summary>
        private void ReturnToStand()
        {
            Vector3 home = this.transform.TransformPoint(this._restOffset);
            Quaternion level = this.transform.rotation * this._restRotation;
            this.MoveTray(home, level);
        }

        /// <summary>Moves the board to the requested handheld pose.</summary>
        /// <param name="position">The center of the tray.</param>
        /// <param name="rotation">The desired world orientation.</param>
        /// <param name="held">Whether two hands are carrying the tray.</param>
        private void MoveTray(
            Vector3 position,
            Quaternion rotation,
            bool held = false
        )
        {
            float step = Time.fixedDeltaTime;
            float speed = GameConfiguration.Float(
                SettingId.Escape_MazeCarrySpeed
            );
            float turn = GameConfiguration.Float(
                SettingId.Escape_MazeTurnSpeed
            );
            Vector3 next = Vector3.MoveTowards(
                this._tray.position,
                position,
                step * speed
            );
            Quaternion angle = Quaternion.RotateTowards(
                this._tray.rotation,
                rotation,
                step * turn
            );
            Pose allowed;
            if (held)
            {
                this._tray.MovePosition(next);
                this._tray.MoveRotation(angle);
                allowed = new Pose(next, angle);
            }
            else
            {
                allowed = this._solid.Move(this._tray, next, angle);
            }

            if (!this._moving && this._fallingFor <= 0f)
            {
                this._ball.MovePosition(
                    allowed.position + (allowed.rotation * this._restingBall)
                );
            }
        }

        /// <summary>
        /// Handles pits and the finished route on the physical tray.
        /// </summary>
        private void CheckBall()
        {
            Vector3 local = this._tray.transform.InverseTransformPoint(
                this._ball.position
            );
            float threshold = GameConfiguration.Float(
                SettingId.Escape_MazePocket
            );
            if (Outside(local))
            {
                this.RestartBall();
            }
            else if (this.NearTrap(local, threshold))
            {
                this.Freeze();
                this._ball.detectCollisions = false;
                this._fallingFor = GameConfiguration.Float(
                    SettingId.Escape_MazeFallTime
                );
            }
            else if (Gap(local, Cell(this._layout.Exit)) < threshold)
            {
                this.Freeze();
                this._drawer.Open();
                this.EarnKey(this._rewardAt);
            }
        }

        /// <summary>
        /// Tests whether the ball dropped into any of the traps.
        /// </summary>
        /// <param name="local">The ball in tray coordinates.</param>
        /// <param name="threshold">The trap's radius.</param>
        /// <returns>Whether to restart the attempt.</returns>
        private bool NearTrap(Vector3 local, float threshold)
        {
            foreach (int trap in this._layout.Traps)
            {
                if (Gap(local, Cell(trap)) < threshold)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Respawns a lost ball at the entrance of the current maze.
        /// </summary>
        private void RestartBall()
        {
            this.Freeze();
            this._restingBall =
                Cell(0)
                + (
                    Vector3.up
                    * GameConfiguration.Float(SettingId.Escape_MazeBallHeight)
                );
            this._velocity = Vector3.zero;
            this._ball.detectCollisions = true;
            this._ball.isKinematic = true;
            this._ball.position = this._tray.transform.TransformPoint(
                this._restingBall
            );
        }

        /// <summary>
        /// Lowers the ball into the pit before respawning it.
        /// </summary>
        private void FallIntoPit()
        {
            float duration = GameConfiguration.Float(
                SettingId.Escape_MazeFallTime
            );
            float depth = GameConfiguration.Float(
                SettingId.Escape_MazeFallDepth
            );
            this._fallingFor -= Time.fixedDeltaTime;
            float fraction = Mathf.Clamp01(1f - (this._fallingFor / duration));
            Vector3 falling =
                this._restingBall + (Vector3.down * (fraction * depth));
            this._ball.MovePosition(
                this._tray.transform.TransformPoint(falling)
            );
            if (this._fallingFor <= 0f)
            {
                this.RestartBall();
            }
        }

        /// <summary>
        /// Coalesces each straight run into one renderer and one collider.
        /// </summary>
        /// <param name="walls">Reusable wall segments along one axis.</param>
        /// <param name="north">Whether the long axis of the wall is X.</param>
        private void FitWalls(GameObject[] walls, bool north)
        {
            int step = north ? 1 : MazeSide;
            for (int row = 0; row < MazeSide; ++row)
            {
                int start = north ? row * MazeSide : row;
                int offset = 0;
                while (offset < MazeSide)
                {
                    int index = start + (offset * step);
                    int span = this.WallSpan(
                        index,
                        MazeSide - offset,
                        step,
                        north
                    );
                    FitWall(walls[index], index, span, north);
                    for (int skip = 1; skip < span; ++skip)
                    {
                        walls[index + (skip * step)].SetActive(false);
                    }

                    offset += Mathf.Max(1, span);
                }
            }
        }

        /// <summary>
        /// Counts consecutive closed edges in a corridor wall.
        /// </summary>
        /// <param name="first">The first candidate cell index.</param>
        /// <param name="limit">
        /// The cells remaining in that row or column.
        /// </param>
        /// <param name="step">The cell stride along the wall axis.</param>
        /// <param name="north">
        /// Whether to use the north edge of each cell.
        /// </param>
        /// <returns>The number of contiguous edges to merge.</returns>
        private int WallSpan(int first, int limit, int step, bool north)
        {
            int span = 0;
            while (
                span < limit && this._layout.Wall(first + (span * step), north)
            )
            {
                ++span;
            }

            return span;
        }
    }
}
