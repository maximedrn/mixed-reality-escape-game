namespace Project.Interactions
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Interactions.Constants.VialVisualConstants;

    /// <summary>Displays a level meniscus and a falling stream.</summary>
    public sealed class VialLiquid : MonoBehaviour
    {
        private readonly float[] _volumeBins = new float[CavityBins];
        private readonly RaycastHit[] _hits = new RaycastHit[
            StreamProbeCapacity
        ];

        [SerializeField]
        private Renderer _volume;

        [SerializeField]
        private Renderer _surface;

        [SerializeField]
        private LineRenderer _stream;

        [SerializeField]
        private Transform _mouth;

        [SerializeField]
        private Color _pigment;

        [SerializeField]
        private bool _restocks;

        [SerializeField]
        private float _lipRadius;

        [SerializeField]
        private Vector2[] _profile;

        private VialCavity _interior;

        private Rigidbody _body;
        private ItemImpactEmitter _impact;
        private MaterialPropertyBlock _properties;
        private ObjectGrip _grip;
        private float _amount = FullAmount;
        private Vector3 _lastUp;
        private float _lastAmount = -1f;
        private Matrix4x4 _lastFrame;
        private float _level;
        private Transform _receiver;
        private float _receiverRadius;
        private float _receiverDepth;
        private float _flowPerSecond = 1f / EmptySeconds;
        private float _received;

        /// <summary>
        /// Gets a value indicating whether the vial can still pour.
        /// </summary>
        public bool HasLiquid => this._amount > EmptyVolumeEpsilon;

        /// <summary>Gets the fraction of the inner cavity occupied.</summary>
        public float FillFraction => this._amount;

        /// <summary>Gets the pouring lip in the calibrated room.</summary>
        public Vector3 Mouth => this._mouth.position;

        /// <summary>Gets the interior mesh frame for scene upgrades.</summary>
        public Transform Cavity => this._volume.transform;

        /// <summary>Fits the visuals to an existing throwable bottle.</summary>
        /// <param name="volume">Ellipsoid inside the glass.</param>
        /// <param name="surface">A flat meniscus inside the volume.</param>
        /// <param name="stream">World-space stream from the mouth.</param>
        /// <param name="mouth">Position and axis of the bottle opening.</param>
        /// <param name="pigment">Color of the contents.</param>
        /// <param name="restocks">
        /// Whether the ingredient renews upright.
        /// </param>
        /// <param name="glass">Actual rim radius and ring profile.</param>
        public void Bind(
            Renderer volume,
            Renderer surface,
            LineRenderer stream,
            Transform mouth,
            Color pigment,
            bool restocks,
            (float Radius, Vector2[] Profile) glass
        )
        {
            this._volume = volume;
            this._surface = surface;
            this._stream = stream;
            this._mouth = mouth;
            this._pigment = pigment;
            this._restocks = restocks;
            this._lipRadius = glass.Radius;
            this._profile = glass.Profile;
        }

        /// <summary>
        /// Aligns the existing stream to the measured glass lip.
        /// </summary>
        /// <param name="local">
        /// Opening center relative to the glass mesh.
        /// </param>
        /// <param name="rim">Radius of the opening in mesh units.</param>
        /// <param name="strand">Material of the falling liquid.</param>
        public void RebindLip(Vector3 local, float rim, Material strand)
        {
            this._mouth.localPosition = local;
            this._lipRadius = rim;
            this._stream.sharedMaterial = strand;
        }

        /// <summary>Sets the received brew and its natural pigment.</summary>
        /// <param name="amount">Volume fraction inside the glass.</param>
        /// <param name="pigment">Pigment of the current liquid.</param>
        public void SetFill(float amount, Color pigment)
        {
            this._amount = amount;
            this._pigment = pigment;
            this._lastAmount = -1f;
            if (this._properties != null)
            {
                this._properties.SetColor(PigmentProperty, pigment);
                if (!this._impact || !this._impact.IsBroken)
                {
                    this.UpdateSurface();
                }

                this._properties.SetFloat(Style, StreamStyle);
                this._stream.SetPropertyBlock(this._properties);
            }
        }

        /// <summary>Registers a vessel that can receive this stream.</summary>
        /// <param name="rim">The opening of the receiving vessel.</param>
        /// <param name="radius">Usable opening radius in meters.</param>
        /// <param name="depth">Usable depth beneath the rim.</param>
        /// <param name="pourTime">Seconds to empty a full vial.</param>
        public void BindReceiver(
            Transform rim,
            float radius,
            float depth,
            float pourTime
        )
        {
            this._receiver = rim;
            this._receiverRadius = radius;
            this._receiverDepth = depth;

            // Recipe units measure the contents of a fresh bottle.
            this._flowPerSecond = FullAmount / pourTime;
        }

        /// <summary>
        /// Consumes the fraction collected since the last tick.
        /// </summary>
        /// <returns>Volume in multiples of a full vial.</returns>
        public float TakeCollected()
        {
            float received = this._received;
            this._received = 0f;
            return received;
        }

        /// <summary>Restores the fill at the start of a run.</summary>
        public void Refill()
        {
            this._received = 0f;
            this.SetFill(FullAmount, this._pigment);
        }

        /// <summary>Restores liquid poured before its recipe step.</summary>
        /// <param name="fraction">Volume in multiples of a full vial.</param>
        public void ReturnCollected(float fraction)
        {
            this._amount = Mathf.Min(
                FullAmount,
                this._amount + (fraction * FullAmount)
            );
        }

        /// <summary>Initializes the liquid and stream renderers.</summary>
        private void Awake()
        {
            this._grip = this.GetComponent<ObjectGrip>();
            this._body = this.GetComponent<Rigidbody>();
            this.TryGetComponent(out this._impact);
            this._amount = FullAmount;
            this._properties = new MaterialPropertyBlock();
            this._properties.SetColor(PigmentProperty, this._pigment);
            this._interior =
                this._profile != null && this._profile.Length > 0
                    ? new VialCavity(this._profile)
                    : VialCavity.Default;
            this._interior.SetProfile(this._properties);
            this._volume.SetPropertyBlock(this._properties);
            this._properties.SetFloat(Style, 1f);
            this._surface.SetPropertyBlock(this._properties);
            this._properties.SetFloat(Style, StreamStyle);
            this._stream.SetPropertyBlock(this._properties);
            this._stream.positionCount = StreamSegments;
        }

        /// <summary>
        /// Updates the level only when tilted or changing volume.
        /// </summary>
        private void LateUpdate() => this.SimulateFlow(Time.deltaTime);

        /// <summary>Moves the same liquid used by the visible stream.</summary>
        /// <param name="delta">Time in the current pouring pose.</param>
        private void SimulateFlow(float delta)
        {
            if (this._impact && this._impact.IsBroken)
            {
                return;
            }

            float angle = Vector3.Dot(this._mouth.up, Vector3.up);
            bool pouring =
                this._grip
                && this._grip.IsOpen
                && this.HasLiquid
                && delta > 0f
                && angle < GameConfiguration.Float(SettingId.Escape_PourTilt);
            this._stream.enabled = pouring;
            if (pouring)
            {
                float remaining = this._amount - (delta * this._flowPerSecond);
                remaining = remaining > EmptyVolumeEpsilon ? remaining : 0f;
                if (this.TraceStream())
                {
                    this._received += (this._amount - remaining) / FullAmount;
                }

                this._amount = remaining;
            }
            else if (this._restocks && angle >= RefillAngle)
            {
                this._amount = Mathf.MoveTowards(
                    this._amount,
                    FullAmount,
                    delta * RefillRate
                );
            }

            this.UpdateSurface();
        }

        /// <summary>
        /// Clips the volume at a horizontal world-space plane.
        /// </summary>
        private void UpdateSurface()
        {
            Matrix4x4 matrix = this._volume.localToWorldMatrix;
            Vector3 localUp = new(matrix.m10, matrix.m11, matrix.m12);
            float origin = this._volume.transform.position.y;
            bool newLevel =
                localUp != this._lastUp
                || !Mathf.Approximately(this._amount, this._lastAmount);
            if (!newLevel && this._lastFrame.Equals(matrix))
            {
                return;
            }

            this._lastFrame = matrix;
            Vector3 normal = localUp.normalized;
            if (newLevel)
            {
                this._lastUp = localUp;
                this._lastAmount = this._amount;
                this._level = this._interior.Level(
                    normal,
                    this._amount,
                    this._volumeBins
                );
            }

            float rise = this._level * localUp.magnitude;
            this._properties.SetFloat(Style, 0f);
            this._properties.SetVector(
                PlaneProperty,
                new Vector4(0f, 1f, 0f, origin + rise)
            );
            this._volume.SetPropertyBlock(this._properties);

            this._properties.SetFloat(Style, 1f);
            this._properties.SetMatrix(
                CavityFrame,
                this._volume.transform.worldToLocalMatrix
            );
            this._surface.SetPropertyBlock(this._properties);
            Transform top = this._surface.transform;
            top.localPosition = normal * (this._level - SurfaceInset);
            top.localRotation = Quaternion.FromToRotation(Vector3.back, normal);
            top.localScale = Vector3.one * SliceSpan;
            this._volume.enabled = this.HasLiquid;
            this._surface.enabled = this.HasLiquid;
        }

        /// <summary>
        /// Samples the ballistic arc and clips it at a surface.
        /// </summary>
        /// <returns>Whether the stream actually enters the receiver.</returns>
        private bool TraceStream()
        {
            Vector3 mouth = this._mouth.position;
            Vector3 axis = this._mouth.up;
            Vector3 slope = Vector3.ProjectOnPlane(Vector3.down, axis);
            float wet = Mathf.SmoothStep(0f, 1f, slope.magnitude);
            Vector3 tangent = slope.normalized;
            float radius = this
                ._mouth.TransformVector(Vector3.right * this._lipRadius)
                .magnitude;
            Vector3 lowest = tangent * (radius * wet);
            Vector3 rim = mouth + lowest;
            Vector3 origin = rim + (axis * ProbeOffset);
            Vector3 velocity = (axis * StreamSpeed) + (tangent * StreamSlide);
            Vector3 previous = origin;
            bool canReceive = this._receiver;
            bool collected =
                canReceive
                && (this.StartsInside(rim) || this.EntersReceiver(rim, origin));
            this._stream.SetPosition(0, mouth + (lowest * RimAttachment));
            this._stream.SetPosition(1, rim);
            this._stream.SetPosition(UnitConstants.DiameterFactor, origin);
            for (int i = RimSamples; i < StreamSegments; ++i)
            {
                float t =
                    (float)(i - UnitConstants.DiameterFactor)
                    / (StreamSegments - RimSamples)
                    * StreamLifetime;
                Vector3 at =
                    origin
                    + (velocity * t)
                    + (Physics.gravity * (UnitConstants.Half * t * t));
                if (this.FindImpact(previous, at, out Vector3 impact))
                {
                    this.CollapseStream(i, impact);
                    return collected
                        || (
                            canReceive && this.EntersReceiver(previous, impact)
                        );
                }

                collected |=
                    canReceive
                    && !collected
                    && this.EntersReceiver(previous, at);
                this._stream.SetPosition(i, at);
                previous = at;
            }

            return collected;
        }

        /// <summary>Allows a neck inserted into the opening to pour.</summary>
        /// <param name="mouth">The outlet of the vial.</param>
        /// <returns>Whether the mouth is inside the open vessel.</returns>
        private bool StartsInside(Vector3 mouth)
        {
            Vector3 local = this._receiver.InverseTransformPoint(mouth);
            return local.y <= 0f
                && local.y >= -this._receiverDepth
                && this.InOpening(local);
        }

        /// <summary>Tests the radial clearance from the rim.</summary>
        /// <param name="local">A point in the receiving vessel frame.</param>
        /// <returns>Whether the point fits inside the opening.</returns>
        private bool InOpening(Vector3 local) =>
            (local.x * local.x) + (local.z * local.z)
            <= this._receiverRadius * this._receiverRadius;

        /// <summary>Tests a stream segment against the open vessel.</summary>
        /// <param name="worldStart">Start of the unobstructed segment.</param>
        /// <param name="worldEnd">End of the unobstructed segment.</param>
        /// <returns>Whether the segment enters the vessel.</returns>
        private bool EntersReceiver(Vector3 worldStart, Vector3 worldEnd)
        {
            Vector3 start = this._receiver.InverseTransformPoint(worldStart);
            Vector3 end = this._receiver.InverseTransformPoint(worldEnd);
            if (start.y <= 0f || end.y > 0f)
            {
                return false;
            }

            Vector3 entry = Vector3.Lerp(
                start,
                end,
                start.y / (start.y - end.y)
            );
            return this.InOpening(entry);
        }

        /// <summary>
        /// Finds the first physical surface other than this glass.
        /// </summary>
        /// <param name="origin">Start of the latest arc segment.</param>
        /// <param name="target">Unobstructed position of the sample.</param>
        /// <param name="impact">Contact point or the original target.</param>
        /// <returns>
        /// Whether liquid hits the scene before the next sample.
        /// </returns>
        private bool FindImpact(
            Vector3 origin,
            Vector3 target,
            out Vector3 impact
        )
        {
            Vector3 direction = target - origin;
            float distance = direction.magnitude;
            Ray ray = new(origin, direction);
            int count = Physics.RaycastNonAlloc(
                ray,
                this._hits,
                distance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore
            );
            impact = target;
            bool found = false;
            for (int i = 0; i < count; ++i)
            {
                RaycastHit hit = this._hits[i];
                if (hit.rigidbody != this._body && hit.distance <= distance)
                {
                    distance = hit.distance;
                    impact = hit.point;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Ends the stream where it hits the bowl or ground.</summary>
        /// <param name="start">First sample beyond the contact.</param>
        /// <param name="end">The physical point of contact.</param>
        private void CollapseStream(int start, Vector3 end)
        {
            for (int i = start; i < StreamSegments; ++i)
            {
                this._stream.SetPosition(i, end);
            }
        }
    }
}
