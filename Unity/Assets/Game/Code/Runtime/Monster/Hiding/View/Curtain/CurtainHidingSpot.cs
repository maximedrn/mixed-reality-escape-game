namespace Project.Monster
{
    using Project.Core.Configuration;
    using UnityEngine;
    using static CurtainSimulationProfile;
    using static HidingGeometry;

    /// <summary>Cloth driven by hand and monster contact.</summary>
    public sealed partial class CurtainHidingSpot : HidingSpot
    {
        private const float NearSimulation = 3f;
        private const float HandRailSpeed = 1.8f;
        private const float MonsterRailSpeed = 2.4f;
        private const float RailLatch = .045f;
        private static readonly int CullId = Shader.PropertyToID("_Cull");

        [SerializeField]
        private Material _clothMaterial;

        [SerializeField]
        private Material _railMaterial;
        private readonly (Vector3 a, Vector3 b, float radius)[] _contacts =
            new (Vector3, Vector3, float)[MaxContacts];
        private CurtainCloth _cloth;
        private CurtainHardware _hardware;
        private Transform _slider;
        private float _draw;
        private float _wanted;
        private int _contactCount;
        private bool _simulate;
        private bool _observeMonsterGrip;
        private bool _observeMonsterClosing;
        private bool _settling;
        private bool _monsterDriving;
        private float _settleUntil;
        private const float SettleSeconds = .8f;
        private const float ObservedOpening = .12f;
        private const int GripRow = 6;
        private const int GripInsetColumns = 2;

        /// <inheritdoc/>
        public override bool Concealed => this._concealed;

        /// <inheritdoc/>
        public override Vector3 Approach =>
            this.transform.TransformPoint(
                new Vector3(CurtainApproachX, 0f, CurtainStandOff)
            );

        internal override Vector3 InspectionDirection(Vector3 actor) =>
            -this.transform.forward;

        private bool _concealed;

        internal void ObserveMonsterGrip() => this._observeMonsterGrip = true;

        internal void ObserveMonsterClosing() =>
            this._observeMonsterClosing = true;

        internal float VisibleRail => this._draw;

        internal bool HasOpening =>
            Mathf.Abs(this._draw) > RailLatch
            || Mathf.Abs(this._wanted) > RailLatch;

        internal bool GatheredToLeft =>
            (Mathf.Abs(this._draw) > RailLatch ? this._draw : this._wanted)
            > 0f;

        internal void BeginMonsterRail()
        {
            this.ReleaseHands();
            this._wanted = this._draw;
            this._monsterDriving = true;
        }

        internal void DriveMonsterRail(float target) =>
            this._wanted = Mathf.Clamp(target, -1f, 1f);

        internal void ReleaseMonsterRail() => this._monsterDriving = false;

        internal void SelectInspectionSide(Vector3 actor) =>
            this.Opening.SelectCurtainDirection(
                this.HasOpening
                    ? this.GatheredToLeft
                    : this.transform.InverseTransformPoint(actor).x >= 0f
            );

        /// <summary>Assigns the authored cloth and rail materials.</summary>
        public void ConfigureArt(Material cloth, Material rail)
        {
            this._clothMaterial = cloth;
            this._railMaterial = rail;
        }

        private void Awake()
        {
            Transform fabric = Node(
                this.transform,
                nameof(CurtainCloth),
                Vector3.zero
            );
            this._cloth = new CurtainCloth();
            fabric.gameObject.AddComponent<MeshFilter>().sharedMesh =
                this._cloth.Create();
            MeshRenderer renderer =
                fabric.gameObject.AddComponent<MeshRenderer>();
            Material fabricMaterial = new Material(this._clothMaterial);
            fabricMaterial.SetFloat(
                CullId,
                (float)UnityEngine.Rendering.CullMode.Back
            );
            renderer.sharedMaterial = fabricMaterial;
            this._fabric = fabricMaterial;

            this._hardware = new CurtainHardware(
                this.transform,
                this._railMaterial,
                this._cloth
            );

            this._slider = Node(
                this.transform,
                nameof(MonsterOpening),
                Vector3.zero
            );
            Transform limit = Node(
                this.transform,
                nameof(Curtain),
                Vector3.left * CurtainTravel
            );
            MonsterOpening opening = this.BindOpening(
                MonsterOpeningKind.CurtainLeft,
                this._slider,
                limit,
                new Vector3(CurtainGripX, CurtainGripHeight, 0f)
            );
            opening.BindCurtain(this);
            opening.transform.localRotation = Quaternion.LookRotation(
                Vector3.right,
                Vector3.forward
            );
        }

        private Material _fabric;

        /// <inheritdoc/>
        public override void Sample(
            Vector3 head,
            HidingHandSample left,
            HidingHandSample right,
            float dt
        )
        {
            Vector3 local = this.transform.InverseTransformPoint(head);
            this._simulate =
                local.sqrMagnitude < NearSimulation * NearSimulation;
            this._contactCount = 0;
            this._concealed =
                local.z < 0f
                && local.z > -CurtainHideDepth
                && this.Covers(local.x, local.y);
            if (!this._simulate)
            {
                this.ReleaseHands();
                return;
            }

            this._contacts[this._contactCount++] = (local, local, HeadRadius);
            this.AddArm(left, local, -1f);
            this.AddArm(right, local, 1f);
            if (!this._monsterDriving)
            {
                this.TrackHands(left, right);
            }
        }

        private void AddArm(HidingHandSample sample, Vector3 head, float side)
        {
            if (!sample.Tracked)
            {
                return;
            }

            Vector3 wrist = this.transform.InverseTransformPoint(sample.Wrist);
            Vector3 palm = this.transform.InverseTransformPoint(sample.Palm);
            // Quest supplies the wrist. The segment towards the shoulder is
            // approximated without creating colliders on the tracked rig.
            Vector3 shoulder =
                head + new Vector3(side * ForearmLength, -ForearmLength, 0f);
            Vector3 elbow =
                wrist
                + (shoulder - wrist).normalized * ForearmLength
                + Vector3.down * ElbowDrop;
            this._contacts[this._contactCount++] = (elbow, wrist, ArmRadius);
            this._contacts[this._contactCount++] = (wrist, palm, PalmRadius);
            this.AddFinger(palm, sample.Index);
            this.AddFinger(palm, sample.Thumb);
            this.AddFinger(palm, sample.Middle);
            this.AddFinger(palm, sample.Ring);
            this.AddFinger(palm, sample.Little);
        }

        private void AddFinger(Vector3 palm, Vector3 tip)
        {
            Vector3 localTip = this.transform.InverseTransformPoint(tip);
            this._contacts[this._contactCount++] = (
                palm,
                localTip,
                FingerRadius
            );
        }

        private bool Covers(float x, float y) =>
            y > CurtainHem
            && y < CurtainHeight
            && x
                >= -CurtainWidth * .5f
                    + CurtainTravel * Mathf.Max(0f, -this._draw)
            && x
                <= CurtainWidth * .5f
                    - CurtainTravel * Mathf.Max(0f, this._draw);

        /// <inheritdoc/>
        public override bool BlocksSight(Vector3 from, Vector3 to)
        {
            Vector3 a = this.transform.InverseTransformPoint(from);
            Vector3 b = this.transform.InverseTransformPoint(to);
            if (a.z * b.z > 0f || Mathf.Abs(a.z - b.z) < Small)
            {
                return false;
            }

            Vector3 crossing = Vector3.Lerp(a, b, a.z / (a.z - b.z));
            return this.Covers(crossing.x, crossing.y);
        }

        /// <inheritdoc/>
        public override bool AtEntrance(Vector3 point)
        {
            Vector3 local = this.transform.InverseTransformPoint(point);
            return Mathf.Abs(local.x) <= CurtainWidth * .5f + EntranceAllowance
                && local.z >= -EntranceAllowance
                && local.z <= EntranceAllowance
                && local.y < CurtainHeight;
        }

        /// <inheritdoc/>
        public override void ResetCover()
        {
            this.Opening.ResetPanel();
            this.ClearExposure();
            this.ReleaseHands();
            this._wanted = 0f;
            this._monsterDriving = false;
            this._observeMonsterGrip = false;
            this._observeMonsterClosing = false;
            this._contactCount = 0;
            this._concealed = false;
        }

        private void FixedUpdate()
        {
            if (!this._slider)
            {
                return;
            }

            if (
                this._observeMonsterGrip
                && this._monsterDriving
                && Mathf.Abs(this._draw) > ObservedOpening
            )
            {
                this._observeMonsterGrip = false;
                Debug.Log(
                    GameConfiguration.Text(TextId.Hiding_WorkshopClothMoved)
                );
            }

            float target = this._wanted;
            if (
                this._observeMonsterClosing
                && Mathf.Abs(target) <= Small
                && Mathf.Abs(this._draw) <= Small
            )
            {
                this._observeMonsterClosing = false;
                Debug.Log(
                    GameConfiguration.Text(TextId.Hiding_WorkshopClothClosed)
                );
            }

            bool moving =
                this._simulate || Mathf.Abs(target - this._draw) >= Small;
            if (moving)
            {
                this._settleUntil = Time.fixedTime + SettleSeconds;
            }

            this._settling = Time.fixedTime < this._settleUntil;
            if (!moving && !this._settling)
            {
                return;
            }

            this._draw = Mathf.MoveTowards(
                this._draw,
                target,
                (this._monsterDriving ? MonsterRailSpeed : HandRailSpeed)
                    * Time.fixedDeltaTime
            );
            this._cloth.Step(
                this._draw,
                Time.fixedDeltaTime,
                new System.ReadOnlySpan<(Vector3, Vector3, float)>(
                    this._contacts,
                    0,
                    this._contactCount
                )
            );
        }

        private void LateUpdate()
        {
            if (!this._cloth.Upload())
            {
                return;
            }

            this._hardware.UpdateRings(this._cloth);
            // The hand follows the cloth's rendered position when another
            // hand has already gathered or pushed the curtain.
            int column = this.Opening.CurtainGathersLeft
                ? Columns - 1 - GripInsetColumns
                : GripInsetColumns;
            this.Opening.transform.localPosition =
                this._cloth.PointAt(GripRow * Columns + column)
                - this._slider.localPosition;
        }

        private void OnDestroy()
        {
            this._cloth?.Dispose();
            this._hardware?.Dispose();
            Destroy(this._fabric);
        }
    }
}
