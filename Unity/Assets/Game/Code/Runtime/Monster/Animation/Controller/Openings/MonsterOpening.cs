namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Monster.Constants;
    using UnityEngine;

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
        private float _panelAmount;
        private float _strokeFrom;
        private CurtainHidingSpot _curtain;
        private bool _curtainGripAcquired;
        private bool _opened;
        private const float ClothGripAllowance = .035f;

        /// <summary>
        /// Gets a value indicating whether the interaction has finished.
        /// </summary>
        public bool Inspected { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the panel was left open.
        /// </summary>
        public bool Opened
        {
            get => this._curtain ? this._curtain.HasOpening : this._opened;
            private set => this._opened = value;
        }

        /// <summary>
        /// Gets a value indicating whether the released door can close.
        /// </summary>
        internal bool CanClose =>
            !this._carrying
            && (
                this.IsCurtain
                    ? this.HasPanel
                        && (
                            this._curtain
                                ? this._curtain.HasOpening
                                : this._panelAmount > HidingGeometry.Small
                        )
                    : this.Opened
                        && (
                            this._kind == MonsterOpeningKind.Locker
                            || this.IsBarrel
                        )
            );

        internal bool IsCurtain =>
            this._kind
                is MonsterOpeningKind.CurtainLeft
                    or MonsterOpeningKind.CurtainRight;

        // The monster faces the cloth, so its right is the rail's left.
        internal bool CurtainGathersLeft =>
            this._kind == MonsterOpeningKind.CurtainRight;

        internal void BindCurtain(CurtainHidingSpot curtain) =>
            this._curtain = curtain;

        internal void SelectCurtainDirection(bool left) =>
            this._kind = left
                ? MonsterOpeningKind.CurtainRight
                : MonsterOpeningKind.CurtainLeft;

        internal void SelectClosingDirection()
        {
            if (this._curtain)
            {
                this.SelectCurtainDirection(this._curtain.GatheredToLeft);
            }
        }

        /// <summary>Gets a value indicating whether this is a lid.</summary>
        internal bool IsBarrel => this._kind == MonsterOpeningKind.Barrel;

        private bool HasPanel =>
            this._movingPart
            && this._openPose
            && this._movingPart.parent == this._openPose.parent;

        /// <summary>Gets the return clip for this articulated panel.</summary>
        internal string ClosingClip =>
            this._kind switch
            {
                MonsterOpeningKind.Barrel =>
                    MonsterContactConstants.BarrelClose,
                MonsterOpeningKind.CurtainLeft =>
                    MonsterContactConstants.CurtainRight,
                MonsterOpeningKind.CurtainRight =>
                    MonsterContactConstants.CurtainLeft,
                _ => MonsterContactConstants.LockerClose,
            };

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
                MonsterOpeningKind.CurtainLeft
                or MonsterOpeningKind.CurtainRight when this._closing =>
                    this.ClosingClip,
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
            this._panelAmount = 0f;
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

        /// <summary>Keeps the rail where the hand released it.</summary>
        internal void ReleaseCurtain()
        {
            if (this._curtain)
            {
                this._curtain.ReleaseMonsterRail();
            }

            this._closing = false;
            this._curtainGripAcquired = false;
            this._progress = 0f;
            this.Inspected = false;
            this.Opened = false;
        }

        internal void FinishCurtainStroke()
        {
            if (this._curtain && this._curtainGripAcquired)
            {
                this.PlacePanel(this._closing ? 0f : 1f);
            }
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
            if (this.IsCurtain)
            {
                this._strokeFrom = this._curtain
                    ? Mathf.Abs(this._curtain.VisibleRail)
                    : this._panelAmount;
                this._curtainGripAcquired = false;
                if (this._curtain)
                {
                    this._curtain.BeginMonsterRail();
                }
            }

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
        /// <returns>Whether a locker started to open from rest.</returns>
        internal bool Pull(float progress, float gap)
        {
            if (this.Inspected || this._carrying)
            {
                return false;
            }

            float start = this.GripStart;
            float end = this.GripEnd;
            float contactRange = GameConfiguration.Float(
                SettingId.Monster_Animation_Contact_GripGap
            );
            if (this._curtain)
            {
                // Acquire the fabric once and hold it through the stroke.
                // Rechecking contact each frame left the rail short of its stop.
                this._curtainGripAcquired |=
                    progress >= start
                    && progress < end
                    && gap <= contactRange + ClothGripAllowance;
                if (!this._curtainGripAcquired)
                {
                    return false;
                }
            }
            else if (gap > contactRange)
            {
                return false;
            }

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
            bool atRest = this._progress <= 0f;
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

            return atRest
                && this._progress > 0f
                && this.HasPanel
                && this._kind == MonsterOpeningKind.Locker
                && !this._closing;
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
            if (!this.HasPanel)
            {
                return;
            }

            this._panelAmount = amount;
            if (this._curtain)
            {
                float travel = this.CurtainGathersLeft ? amount : -amount;
                this._curtain.DriveMonsterRail(travel);
                this._movingPart.localPosition =
                    Vector3.left * (HidingGeometry.CurtainTravel * travel);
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
            float stroke =
                Mathf.SmoothStep(0f, 1f, phase)
                + (wave * wave * ripple * noise);
            return Mathf.Lerp(
                this._strokeFrom,
                this._closing ? 0f : 1f,
                stroke
            );
        }
    }
}
