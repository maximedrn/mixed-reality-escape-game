namespace Project.Monster
{
    using UnityEngine;
    using static HidingGeometry;

    /// <summary>A walk-in hide with a real moving lid and a checked entry route.</summary>
    public sealed class BarrelHidingSpot : HidingSpot
    {
        private const float OpenAngleFraction = .68f;
        private const float RimHysteresis = .085f;
        private const float LidSpeed = 3.2f;
        private const float HandleHeight = .03f;
        private const float HandleDepth = .35f;
        private const float GripReach = .15f;

        [SerializeField]
        private Material _wood;

        [SerializeField]
        private Material _iron;
        private readonly BarrelPassage _passage = new();
        private BarrelArt _art;
        private Transform _lift;
        private Transform _manual;
        private bool _playerWantsOpen;
        private bool _held;
        private bool _inside;
        private float _manualAmount;
        private float _entryHeight;

        /// <inheritdoc/>
        public override bool Concealed =>
            this._passage.Hidden && !this.CoverOpen;

        /// <summary>Whether the player crossed the shell or a closed lid.</summary>
        public bool InvalidPassage => this._passage.Invalid;

        /// <summary>Whether recovery requires returning into the barrel.</summary>
        public bool MustClimbOut => this._passage.MustClimbOut;

        private bool CoverOpen =>
            this._manualAmount > OpenAngleFraction
            || this._lift.localPosition.y - BarrelRim
                > BarrelLidLift * OpenAngleFraction;

        /// <summary>Assigns the shared stave and band materials.</summary>
        public void ConfigureArt(Material wood, Material iron)
        {
            this._wood = wood;
            this._iron = iron;
        }

        private void Awake()
        {
            Vector3 rim = Vector3.up * BarrelRim;
            this._lift = Node(this.transform, nameof(MonsterOpening), rim);
            Transform limit = Node(
                this.transform,
                nameof(Barrel),
                rim + Vector3.up * BarrelLidLift
            );
            this._manual = Node(
                this._lift,
                nameof(CoverOpen),
                Vector3.back * BarrelRadius
            );
            this._art = new BarrelArt(
                this.transform,
                this._manual,
                this._wood,
                this._iron
            );
            this.BindOpening(
                MonsterOpeningKind.Barrel,
                this._lift,
                limit,
                new Vector3(0f, HandleHeight, HandleDepth),
                BarrelRadius
            );
        }

        /// <inheritdoc/>
        public override void Sample(
            Vector3 head,
            HidingHandSample left,
            HidingHandSample right,
            float dt
        )
        {
            Vector3 point = this.transform.InverseTransformPoint(head);
            float radial = new Vector2(point.x, point.z).magnitude;
            float radius =
                BarrelRadius - BarrelWall + (this._inside ? RimHysteresis : 0f);
            bool inside = radial < radius;
            bool crouching = point.y < BarrelRim - HeadRadius;
            bool aboveRim = point.y > BarrelRim + HeadRadius;
            bool risen =
                aboveRim || point.y > this._entryHeight + RimHysteresis;
            this._inside = inside;
            if (crouching && this._passage.Hidden && !risen)
            {
                this._entryHeight = point.y;
            }

            bool monster =
                this._lift.localPosition.y > BarrelRim + HandleHeight;
            bool gripping = Held(left) || Held(right);
            if (gripping && !this._held && !this._passage.Hidden && !monster)
            {
                this._playerWantsOpen = !this._playerWantsOpen;
            }

            this._held = gripping;
            bool toggle = this._passage.Sample(
                inside,
                crouching,
                risen,
                aboveRim,
                this.CoverOpen,
                monster
            );
            if (toggle)
            {
                this._playerWantsOpen = !this._passage.Hidden;
                if (this._passage.Hidden)
                {
                    this._entryHeight = point.y;
                }
            }

            this._manualAmount = Mathf.MoveTowards(
                this._manualAmount,
                this._playerWantsOpen || this.RecentlyExposed ? 1f : 0f,
                LidSpeed * dt
            );
            this._manual.localRotation = Quaternion.AngleAxis(
                -BarrelLidAngle * this._manualAmount,
                Vector3.right
            );
        }

        private bool Held(HidingHandSample hand)
        {
            Vector3 handle = this._manual.TransformPoint(
                new Vector3(0f, HandleHeight, BarrelRadius + HandleDepth)
            );
            return hand.Tracked
                && hand.Gripping
                && (hand.Pinch - handle).sqrMagnitude <= GripReach * GripReach;
        }

        /// <inheritdoc/>
        public override bool AtEntrance(Vector3 point)
        {
            Vector3 local = this.transform.InverseTransformPoint(point);
            return new Vector2(local.x, local.z).magnitude
                < BarrelRadius + EntranceAllowance;
        }

        /// <inheritdoc/>
        public override bool BlocksSight(Vector3 from, Vector3 to)
        {
            // A lifted lid exposes the cavity from above. The real stave
            // colliders still block rays that hit the wooden sides.
            return this.Concealed && this.AtEntrance(to);
        }

        /// <inheritdoc/>
        public override void ResetCover()
        {
            this._passage.Reset();
            this.Opening.ResetPanel();
            this.ClearExposure();
            this._inside = this._held = this._playerWantsOpen = false;
            this._manualAmount = 0f;
            this._manual.localRotation = Quaternion.identity;
        }

        private void OnDestroy() => this._art?.Dispose();
    }
}
