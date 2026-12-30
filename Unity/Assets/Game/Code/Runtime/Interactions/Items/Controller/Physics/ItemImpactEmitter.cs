namespace Project.Interactions
{
    using System.Collections.Generic;
    using System.Linq;
    using Project.Core.Configuration;
    using Project.Interactions.Constants;
    using UnityEngine;

    /// <summary>
    /// Converts a physical item's distinct collisions into the documented
    /// events.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ItemImpactEmitter : MonoBehaviour
    {
        private readonly HashSet<int> _contactsThisStep = new();
        private float _minimumSpeed;

        private float _noiseCoefficient;

        [SerializeField]
        private ImpactRule[] _impactRules;

        [SerializeField]
        private bool _breakable;

        [SerializeField]
        private WorldCue _impactCue;

        [SerializeField]
        private Collider _vialFloor;

        [SerializeField]
        private ParticleSystem _glassShards;

        [SerializeField]
        private bool _returnToTable;

        [SerializeField]
        private bool _canDislodge;

        private ObjectGrip _grip;
        private float _restPushSpeed;

        private Collider[] _hiddenContacts;
        private Renderer[] _hiddenGlass;
        private ParticleSystem[] _pausedEffects;
        private float _returnAt;
        private float _returnRange;
        private float _returnDelay;
        private float _flightLength;
        private bool _trackingTravel;
        private Vector3 _lastFlightPoint;

        private float _nextSound;
        private bool _ownerResets;

        private float _breakThreshold;
        private Rigidbody _body;
        private Vector3 _preImpactVelocity;
        private bool _broken;
        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private bool _restKinematic;
        private CollisionDetectionMode _restDetection;
        private bool _continuousThrow;
        private Transform _frame;
        private float _lureUntil;

        /// <summary>
        /// Gets a value indicating whether the item is awaiting its return.
        /// </summary>
        public bool IsBroken => this._broken;

        /// <summary>
        /// Enables reusable glass with floor and throw breakage.
        /// </summary>
        /// <param name="floor">The calibrated floor collision volume.</param>
        /// <param name="shards">The room's shared glass fragments.</param>
        public void BindVialReturn(Collider floor, ParticleSystem shards)
        {
            this._vialFloor = floor;
            this._glassShards = shards;
            this._breakable = true;
        }

        /// <summary>
        /// Returns a durable prop when thrown beyond its range.
        /// </summary>
        public void BindTableReturn() => this._returnToTable = true;

        /// <summary>
        /// Lets a prop leave its stable tabletop pose on impact.
        /// </summary>
        public void BindPushableRest() => this._canDislodge = true;

        /// <summary>
        /// Assign the catalog properties for this physical item.
        /// </summary>
        /// <param name="breakable">
        /// Whether a collision can break the item.
        /// </param>
        /// <param name="rule">Effect when an impact hits the monster.</param>
        public void Configure(bool breakable, ImpactRule rule)
        {
            this._breakable = breakable;
            this._impactRules = new[] { rule };
        }

        /// <summary>Assigns the surface sound for this item.</summary>
        /// <param name="cue">Material heard at impact.</param>
        /// <param name="ownerResets">Whether a parent resets the item.</param>
        public void SetImpactCue(WorldCue cue, bool ownerResets = false)
        {
            this._impactCue = cue;
            this._ownerResets = ownerResets;
        }

        /// <summary>Arm the next substantial impact after a throw.</summary>
        /// <param name="velocity">Final world-space release velocity.</param>
        public void MarkRelease(Vector3 velocity)
        {
            this._trackingTravel = this._vialFloor || this._returnToTable;
            this._lastFlightPoint = this._body.position;
            this._flightLength = 0f;
            float threshold = GameConfiguration.Float(
                SettingId.Items_Impact_ThrowMinSpeed
            );
            this._lureUntil =
                velocity.sqrMagnitude >= threshold * threshold
                    ? Time.time
                        + GameConfiguration.Float(
                            SettingId.Items_Impact_ThrowWindow
                        )
                    : 0f;
            if (
                this._lureUntil > 0f
                && this._restDetection == CollisionDetectionMode.Discrete
            )
            {
                this._continuousThrow = true;
                this._body.collisionDetectionMode =
                    CollisionDetectionMode.ContinuousDynamic;
            }
        }

        /// <summary>
        /// Restore an item even if it broke and was disabled.
        /// </summary>
        public void ResetForSession()
        {
            if (!this._body || this._ownerResets)
            {
                // An initially inactive item has never participated in play.
                return;
            }

            this._broken = false;
            if (this._grip)
            {
                this._grip.IsHeld = false;
            }

            this._trackingTravel = false;
            this._lureUntil = 0f;
            this._nextSound = 0f;
            this._preImpactVelocity = Vector3.zero;
            this._contactsThisStep.Clear();
            this.transform.SetParent(this._frame, false);
            this.transform.SetLocalPositionAndRotation(
                this._restPosition,
                this._restRotation
            );
            this.gameObject.SetActive(true);
            this._body.isKinematic = this._restKinematic;
            this._body.collisionDetectionMode = this._restDetection;
            this._continuousThrow = false;
            this._body.position = this.transform.position;
            this._body.rotation = this.transform.rotation;
            this.RestoreGlass();
            if (!this._restKinematic)
            {
                this._body.linearVelocity = Vector3.zero;
                this._body.angularVelocity = Vector3.zero;
            }

            if (this.TryGetComponent(out ObjectGrip vial))
            {
                vial.ResetCap();
            }

            if (this.TryGetComponent(out VialLiquid liquid))
            {
                liquid.Refill();
            }
        }

        /// <summary>
        /// Releases a resting body only under a sufficient push.
        /// </summary>
        /// <param name="impulse">
        /// Impulse that will be applied at contact.
        /// </param>
        /// <returns>Whether physics can now move the body.</returns>
        internal bool TryDislodge(Vector3 impulse)
        {
            float minimum = this._body.mass * this._restPushSpeed;
            if (
                !this._canDislodge
                || this._broken
                || (this._grip && this._grip.IsHeld)
                || impulse.sqrMagnitude < minimum * minimum
            )
            {
                return false;
            }

            this._body.isKinematic = false;
            this.MarkRelease(Vector3.zero);
            return true;
        }

        /// <summary>
        /// Restores only parts that were visible before a break.
        /// </summary>
        private void RestoreGlass()
        {
            if (this._hiddenContacts == null)
            {
                return;
            }

            foreach (Collider surface in this._hiddenContacts)
            {
                surface.enabled = true;
            }

            foreach (Renderer part in this._hiddenGlass)
            {
                part.enabled = true;
            }

            if (this._pausedEffects != null)
            {
                foreach (ParticleSystem effect in this._pausedEffects)
                {
                    effect.Play();
                }

                this._pausedEffects = null;
            }

            this._hiddenContacts = null;
            this._hiddenGlass = null;
        }

        /// <summary>
        /// Initializes the component and resolves its required references.
        /// </summary>
        private void Awake()
        {
            this._body = this.GetComponent<Rigidbody>();
            this.TryGetComponent(out this._grip);
            this._restPushSpeed = this._canDislodge
                ? GameConfiguration.Float(SettingId.Items_Impact_RestPushSpeed)
                : 0f;
            this._frame = this.transform.parent;
            this._restPosition = this.transform.localPosition;
            this._restRotation = this.transform.localRotation;
            this._restKinematic = this._body.isKinematic;
            this._restDetection = this._body.collisionDetectionMode;
            this._minimumSpeed = GameConfiguration.Float(
                SettingId.Items_Impact_MinSpeed
            );
            this._noiseCoefficient = GameConfiguration.Float(
                SettingId.Items_Impact_Noise
            );
            this._breakThreshold = GameConfiguration.Float(
                SettingId.Items_Impact_BreakSpeed
            );
            if (this._vialFloor || this._returnToTable)
            {
                this._returnRange = GameConfiguration.Float(
                    this._returnToTable
                        ? SettingId.Escape_PotReturnRange
                        : SettingId.Items_Impact_VialRange
                );
                this._returnDelay = GameConfiguration.Float(
                    SettingId.Items_Impact_VialReturn
                );
            }
        }

        /// <summary>
        /// Updates the item impact emitter during the physics step.
        /// </summary>
        private void FixedUpdate()
        {
            this._contactsThisStep.Clear();
            if (this._broken)
            {
                if (
                    (this._vialFloor || this._returnToTable)
                    && Time.time >= this._returnAt
                )
                {
                    this.ResetForSession();
                }

                return;
            }

            if (this._body.IsSleeping() || this._body.isKinematic)
            {
                this._preImpactVelocity = Vector3.zero;
                this._trackingTravel = false;
                if (this._continuousThrow && !this._body.isKinematic)
                {
                    this._body.collisionDetectionMode = this._restDetection;
                    this._continuousThrow = false;
                }

                return;
            }

            this._preImpactVelocity = this._body.linearVelocity;
            if (this._trackingTravel)
            {
                this.MeasureReleasedTravel();
            }
        }

        /// <summary>
        /// Recovers objects that have travelled beyond reach.
        /// </summary>
        private void MeasureReleasedTravel()
        {
            Vector3 at = this._body.position;
            this._flightLength += Vector3.Distance(at, this._lastFlightPoint);
            this._lastFlightPoint = at;
            if (this._flightLength >= this._returnRange)
            {
                if (this._returnToTable)
                {
                    this.HideUntilReturn();
                }
                else
                {
                    InteractionAudio.Play(WorldCue.GlassBreak, at);
                    this.BreakAt(at);
                }
            }
        }

        /// <summary>Processes the initial physics contact.</summary>
        /// <param name="collision">The collision.</param>
        private void OnCollisionEnter(Collision collision)
        {
            if (this.TryReceivePush(collision))
            {
                return;
            }

            float speed = this._preImpactVelocity.magnitude;
            Collider target = collision.collider;
            if (
                this._broken
                || !target
                || (this._vialFloor && this._body.isKinematic)
            )
            {
                return;
            }

            int identity = target.attachedRigidbody
                ? target.attachedRigidbody.GetInstanceID()
                : target.GetInstanceID();
            if (!this._contactsThisStep.Add(identity))
            {
                return;
            }

            Vector3 point =
                collision.contactCount > 0
                    ? collision.GetContact(0).point
                    : this.transform.position;
            bool breaks =
                this._breakable
                && (target == this._vialFloor || speed >= this._breakThreshold);
            this.PlayContact(point, collision, breaks);
            if (!breaks && speed < this._minimumSpeed)
            {
                return;
            }

            this.PublishNoise(point, speed, target);
            PhysicalItemEvents.Publish(
                new ImpactEvent(
                    this.gameObject,
                    target,
                    point,
                    speed,
                    this._body.mass,
                    this._impactRules
                )
            );
            if (breaks && this.isActiveAndEnabled)
            {
                this.BreakAt(point);
            }
        }

        /// <summary>Pushes a resting body after an impact.</summary>
        /// <param name="collision">Contact of the incoming body.</param>
        /// <returns>Whether the impact released this object.</returns>
        private bool TryReceivePush(Collision collision)
        {
            Rigidbody incoming = collision.rigidbody;
            if (
                !this._canDislodge
                || !this._body.isKinematic
                || !incoming
                || incoming.isKinematic
                || collision.contactCount == 0
            )
            {
                return false;
            }

            ContactPoint contact = collision.GetContact(0);
            float strength = HeldItemContacts.ImpactSize(
                incoming.mass,
                this._body.mass,
                collision.relativeVelocity.magnitude
            );
            Vector3 impulse = contact.normal * strength;
            if (!this.TryDislodge(impulse))
            {
                return false;
            }

            this._body.AddForceAtPosition(
                impulse,
                contact.point,
                ForceMode.Impulse
            );
            return true;
        }

        /// <summary>
        /// Removes broken glass and queues its authored return.
        /// </summary>
        /// <param name="point">Where the fragments are released.</param>
        private void BreakAt(Vector3 point)
        {
            this._broken = true;
            this._trackingTravel = false;
            PhysicalItemEvents.PublishBreak(this.gameObject);
            if (!this._vialFloor)
            {
                this.gameObject.SetActive(false);
                return;
            }

            if (this._glassShards)
            {
                this._glassShards.transform.position = point;
                this._glassShards.Play();
                this._glassShards.Emit(HandItemConstants.VialFragments);
            }

            if (this.TryGetComponent(out ObjectGrip cap))
            {
                cap.ResetCap();
            }

            this.HideUntilReturn();
        }

        /// <summary>
        /// Hides the visible parts until the authored return.
        /// </summary>
        private void HideUntilReturn()
        {
            this._broken = true;
            this._trackingTravel = false;
            this._body.isKinematic = true;
            this._hiddenContacts = this.GetComponentsInChildren<Collider>()
                .Where(surface => surface.enabled)
                .ToArray();
            foreach (Collider surface in this._hiddenContacts)
            {
                surface.enabled = false;
            }

            this._hiddenGlass = this.GetComponentsInChildren<Renderer>()
                .Where(part => part.enabled)
                .ToArray();
            foreach (Renderer part in this._hiddenGlass)
            {
                part.enabled = false;
            }

            if (this._returnToTable)
            {
                this._pausedEffects =
                    this.GetComponentsInChildren<ParticleSystem>()
                        .Where(effect => effect.isPlaying)
                        .ToArray();
                foreach (ParticleSystem effect in this._pausedEffects)
                {
                    effect.Pause();
                }
            }

            this._returnAt = Time.time + this._returnDelay;
        }

        /// <summary>
        /// Plays the contact once, independently of AI hearing.
        /// </summary>
        /// <param name="point">Contact in world space.</param>
        /// <param name="collision">
        /// Contact used to measure relative speed.
        /// </param>
        /// <param name="breaks">Whether this collision broke the item.</param>
        private void PlayContact(
            Vector3 point,
            Collision collision,
            bool breaks
        )
        {
            if (this._body.isKinematic)
            {
                return;
            }

            float audible = collision.relativeVelocity.magnitude;
            if (
                breaks
                || (
                    Time.time >= this._nextSound
                    && audible >= InteractionAudioConstants.AudibleSpeed
                )
            )
            {
                this._nextSound =
                    Time.time + InteractionAudioConstants.ContactWindow;
                InteractionAudio.Impact(
                    breaks ? WorldCue.GlassBreak : this._impactCue,
                    point,
                    audible
                );
            }
        }

        /// <summary>
        /// Report one distinct lure at the first qualifying hit.
        /// </summary>
        /// <param name="point">Contact in world space.</param>
        /// <param name="speed">Speed measured before the impact.</param>
        /// <param name="target">The surface struck by the item.</param>
        private void PublishNoise(Vector3 point, float speed, Collider target)
        {
            bool lure =
                this._lureUntil > Time.time
                && speed
                    >= GameConfiguration.Float(
                        SettingId.Items_Impact_ThrowImpact
                    );
            float intensity = this._noiseCoefficient * speed;
            if (lure)
            {
                this._lureUntil = 0f;
                intensity *= GameConfiguration.Float(
                    SettingId.Items_Impact_ThrowNoiseMultiplier
                );
            }

            PhysicalItemEvents.Publish(
                new NoiseEvent(
                    point,
                    intensity,
                    lure ? NoiseKind.ThrownItem : NoiseKind.ItemCollision,
                    this.gameObject,
                    target
                )
            );
        }
    }
}
