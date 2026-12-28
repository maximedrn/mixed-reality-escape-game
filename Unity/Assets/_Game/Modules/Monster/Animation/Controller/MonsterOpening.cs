namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Monster.Constants;
    using UnityEngine;

    /// <summary>Opening movement captured for each type of prop.</summary>
    public enum MonsterOpeningKind
    {
        /// <summary>Barrel lid.</summary>
        Barrel,

        /// <summary>Chest lid.</summary>
        Chest,

        /// <summary>Locker door.</summary>
        Locker,

        /// <summary>Curtain sliding left.</summary>
        CurtainLeft,

        /// <summary>Curtain sliding right.</summary>
        CurtainRight,
    }

    /// <summary>
    /// Place on the grip. Up points out of the surface, right runs along
    /// the handle. The optional closed and open poses share a parent.
    /// </summary>
    public sealed class MonsterOpening : MonoBehaviour
    {
        [SerializeField]
        private MonsterOpeningKind _kind;

        [SerializeField]
        private bool _left;

        [SerializeField]
        private float _radius;

        [SerializeField]
        private Transform _movingPart;

        [SerializeField]
        private Transform _openPose;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private float _progress;
        private bool _started;
        private MonsterPanel _panel;
        private bool _closing;
        private bool _carrying;
        private Vector3 _offset;
        private Vector3 _travel;
        private float _fallFrom;
        private float _fallTime;

        /// <summary>
        /// Gets a value indicating whether the interaction has finished.
        /// </summary>
        public bool Inspected { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the panel was left open.
        /// </summary>
        public bool Opened { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the released door can close.
        /// </summary>
        internal bool CanClose =>
            this.Opened
            && !this._carrying
            && (this._kind == MonsterOpeningKind.Locker || this.IsBarrel);

        /// <summary>Gets a value indicating whether this is a lid.</summary>
        internal bool IsBarrel => this._kind == MonsterOpeningKind.Barrel;

        /// <summary>Gets the return clip for this articulated panel.</summary>
        internal string ClosingClip =>
            this.IsBarrel
                ? MonsterContactConstants.BarrelClose
                : MonsterContactConstants.LockerClose;

        /// <summary>Gets first contact in the selected clip.</summary>
        internal float GripStart
        {
            get
            {
                if (this._carrying || (this.IsBarrel && this._closing))
                {
                    return 0f;
                }

                return GameConfiguration.Float(
                    this.IsBarrel
                        ? SettingId.Monster_Animation_Contact_LidGrip
                        : SettingId.Monster_Animation_Contact_GripStart
                );
            }
        }

        /// <summary>Gets the last frame of the grip.</summary>
        internal float GripEnd
        {
            get
            {
                if (this._carrying)
                {
                    return GameConfiguration.Float(
                        SettingId.Monster_Animation_Contact_LidRelease
                    );
                }

                if (this.IsBarrel && !this._closing)
                {
                    return 1f;
                }

                return GameConfiguration.Float(
                    this.IsBarrel
                        ? SettingId.Monster_Animation_Contact_LidRest
                        : SettingId.Monster_Animation_Contact_GripEnd
                );
            }
        }

        /// <summary>
        /// Gets a value indicating whether the left hand pulls.
        /// </summary>
        internal bool Left => this._left;

        /// <summary>Gets the edge radius for fingertip placement.</summary>
        internal float Radius
        {
            get
            {
                if (this._radius > 0f)
                {
                    return this._radius;
                }

                return GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_GripRadius
                );
            }
        }

        /// <summary>Gets the matching captured movement.</summary>
        internal string Clip =>
            this._kind switch
            {
                MonsterOpeningKind.Barrel when this._carrying =>
                    MonsterContactConstants.BarrelDrop,
                MonsterOpeningKind.Barrel when this._closing =>
                    MonsterContactConstants.BarrelClose,
                MonsterOpeningKind.Barrel => MonsterContactConstants.Barrel,
                MonsterOpeningKind.Chest => MonsterContactConstants.ChestOpen,
                MonsterOpeningKind.Locker when this._closing =>
                    MonsterContactConstants.LockerClose,
                MonsterOpeningKind.Locker => MonsterContactConstants.Locker,
                MonsterOpeningKind.CurtainLeft =>
                    MonsterContactConstants.CurtainLeft,
                _ => MonsterContactConstants.CurtainRight,
            };

        /// <summary>Sets the grip of an imported or procedural prop.</summary>
        /// <param name="kind">Which clip to use.</param>
        /// <param name="left">Which arm will pull the grip.</param>
        /// <param name="radius">Handle radius in metres.</param>
        /// <param name="part">The optional hinge or slider.</param>
        /// <param name="openPose">Its open pose in the same frame.</param>
        public void Configure(
            MonsterOpeningKind kind,
            bool left,
            float radius,
            Transform part = null,
            Transform openPose = null
        )
        {
            this._kind = kind;
            this._left = left;
            this._radius = radius;
            this._movingPart = part;
            this._panel = part ? part.GetComponent<MonsterPanel>() : null;
            this._openPose = openPose;
            this.Inspected = false;
            this.Opened = false;
            this._started = false;
            this._closing = false;
            this._carrying = false;
            this._offset = Vector3.zero;
            this._fallFrom = 0f;
        }

        /// <summary>
        /// Lets go of a raised lid when the monster sees the player.
        /// The fall continues after the hand is reassigned to an attack.
        /// </summary>
        /// <returns>Whether a held lid was released.</returns>
        public bool DropLid()
        {
            if (!this._carrying)
            {
                return false;
            }

            this._carrying = false;
            this.Inspected = true;
            this.Opened = false;
            this._fallFrom = 1f;
            this._fallTime = 0f;
            return true;
        }

        /// <summary>
        /// Restore the same hinge for a new session in this room.
        /// </summary>
        internal void ResetPanel()
        {
            if (this._started)
            {
                this._offset = Vector3.zero;
                this.PlacePanel(0f);
            }

            this._progress = 0f;
            this._fallFrom = 0f;
            this._started = false;
            this._closing = false;
            this._carrying = false;
            this.Inspected = false;
            this.Opened = false;
        }

        /// <summary>
        /// Prepare a repeatable first frame for an isolated interaction.
        /// Opening the prop here avoids playing the approach before a close.
        /// </summary>
        /// <param name="raised">Start with the panel already open.</param>
        internal void PreparePreview(bool raised)
        {
            this.ResetPanel();
            this.Begin(false);
            if (raised)
            {
                this.PlacePanel(1f);
                this.Opened = true;
            }
        }

        /// <summary>Keeps the raised lid in hand for the side swing.</summary>
        /// <param name="right">Monster's right when it saw the player.</param>
        /// <returns>Whether the hand holds a raised lid.</returns>
        internal bool BeginDrop(Vector3 right)
        {
            if (!this.IsBarrel || !this.CanClose || this.Inspected)
            {
                return false;
            }

            this._carrying = true;
            this._travel =
                right.normalized
                * GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_LidCarry
                );
            return true;
        }

        /// <summary>Moves the lid before solving the grip.</summary>
        /// <param name="phase">Normalized time in the drop clip.</param>
        /// <returns>Whether the fingers still hold the lid.</returns>
        internal bool Carry(float phase)
        {
            if (!this._carrying)
            {
                return false;
            }

            float release = this.GripEnd;
            float u = Mathf.InverseLerp(0f, release, phase);
            this._offset = this._travel * Mathf.SmoothStep(0f, 1f, u);
            this.PlacePanel(1f);
            if (phase < release)
            {
                return true;
            }

            this.DropLid();
            return false;
        }

        /// <summary>
        /// Resumes interrupted openings from their current pose.
        /// </summary>
        /// <param name="closing">Reacquire the door from its open pose.</param>
        internal void Begin(bool closing)
        {
            if (closing && !this._closing)
            {
                this._progress = 0f;
                this._closing = true;
                this.Inspected = false;
            }

            if (this._started)
            {
                return;
            }

            this._started = true;
            this._progress = 0f;
            if (this._movingPart)
            {
                this._startPosition = this._movingPart.localPosition;
                this._startRotation = this._movingPart.localRotation;
            }
        }

        /// <summary>
        /// Advances the part only while the palm is in range.
        /// </summary>
        /// <param name="progress">Animation phase.</param>
        /// <param name="gap">Distance to the handle in metres.</param>
        internal void Pull(float progress, float gap)
        {
            if (
                this.Inspected
                || this._carrying
                || gap
                    > GameConfiguration.Float(
                        SettingId.Monster_Animation_Contact_GripGap
                    )
            )
            {
                return;
            }

            float start = this.GripStart;
            float end = this.GripEnd;
            if (this.IsBarrel && !this._closing)
            {
                end = GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_LidRaised
                );
            }

            float blend = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_BlendSpeed
            );
            float desired = Mathf.InverseLerp(start, end, progress);

            // Wait for the recorded gesture to catch up after interruption.
            // Keep the original resting pose even if the action is cancelled.
            desired = Mathf.Max(desired, this._progress);
            this._progress = Mathf.MoveTowards(
                this._progress,
                desired,
                Time.deltaTime * blend
            );
            this.PlacePanel(this.PanelPosition(this._progress));

            if (this._progress >= 1f)
            {
                // The raised barrel still awaits a visual decision.
                this.Opened = !this._closing;
                this.Inspected = !this.IsBarrel || this._closing;
            }
        }

        /// <summary>Accelerates into the stroke before braking.</summary>
        /// <param name="phase">Time within the lifting gesture.</param>
        /// <returns>The same asymmetric easing as the baked arm.</returns>
        private static float Lift(float phase) =>
            phase
            * phase
            * phase
            * (
                MonsterContactConstants.LiftCubic
                - (MonsterContactConstants.LiftQuartic * phase)
            );

        /// <summary>Accelerates the released panel along the hinge.</summary>
        private void Update()
        {
            if (this._fallFrom <= 0f)
            {
                return;
            }

            float duration = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_LidDropSeconds
            );
            this._fallTime += Time.deltaTime;
            float t =
                duration > 0f ? Mathf.Clamp01(this._fallTime / duration) : 1f;
            this.PlacePanel(this._fallFrom * (1f - (t * t)));

            // An authored landing point may be beside the barrel. Only
            // gravity accelerates the lid. Keep its lateral speed constant.
            if (this._movingPart && this._openPose)
            {
                Vector3 travel =
                    this._startPosition - this._openPose.localPosition;
                travel.y = 0f;
                this._movingPart.localPosition += travel * (t - (t * t));
            }

            if (t >= 1f)
            {
                this._fallFrom = 0f;
            }
        }

        /// <summary>Uses the same authored limits for grip and fall.</summary>
        /// <param name="amount">Fraction of travel from the rest pose.</param>
        private void PlacePanel(float amount)
        {
            if (
                !this._movingPart
                || !this._openPose
                || this._movingPart.parent != this._openPose.parent
            )
            {
                return;
            }

            if (this._panel)
            {
                this._panel.Show(amount > 0f || this._offset != Vector3.zero);
            }

            this._movingPart.localPosition = Vector3.Lerp(
                this._startPosition,
                this._openPose.localPosition,
                amount
            );

            // The stroke is in the actor's frame, even on a rotated prop.
            // Reapply it from the pivot each frame, including during fall.
            if (this._offset != Vector3.zero)
            {
                this._movingPart.position += this._offset;
            }

            this._movingPart.localRotation = Quaternion.Slerp(
                this._startRotation,
                this._openPose.localRotation,
                amount
            );
        }

        /// <summary>Matches the prop to the grip phase of its clip.</summary>
        /// <param name="phase">Progress between grip and release.</param>
        /// <returns>Amount of opening along the authored travel.</returns>
        private float PanelPosition(float phase)
        {
            float angle = Mathf.PI * phase;
            float wave = Mathf.Sin(angle);
            if (this._kind == MonsterOpeningKind.Barrel)
            {
                return this._closing
                    ? 1f - Mathf.SmoothStep(0f, 1f, phase)
                    : Lift(phase);
            }

            if (this._kind == MonsterOpeningKind.Chest)
            {
                float start = GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_ChestStart
                );
                float end = GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_ChestEnd
                );
                return Lift(Mathf.InverseLerp(start, end, phase));
            }

            if (this._kind == MonsterOpeningKind.Locker)
            {
                float lift = Mathf.SmoothStep(0f, 1f, phase);
                return this._closing ? 1f - lift : lift;
            }

            // Fabric catches and releases. Keep both rail endpoints exact.
            float primary = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_CurtainPrimary
            );
            float secondary = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_CurtainSecondary
            );
            float mix = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_CurtainMix
            );
            float ripple = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_CurtainRipple
            );
            float noise =
                Mathf.Sin(primary * angle)
                + (mix * Mathf.Sin(secondary * angle));
            return Mathf.SmoothStep(0f, 1f, phase)
                + (wave * wave * ripple * noise);
        }
    }
}
