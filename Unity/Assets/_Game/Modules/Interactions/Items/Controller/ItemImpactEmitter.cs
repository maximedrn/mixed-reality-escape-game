namespace Project.Interactions
{
    using System.Collections.Generic;
    using Project.Core.Configuration;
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

        private float _breakThreshold;
        private Rigidbody _body;
        private Vector3 _preImpactVelocity;
        private bool _broken;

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

        /// <summary>
        /// Initializes the component and resolves its required references.
        /// </summary>
        private void Awake()
        {
            this._body = this.GetComponent<Rigidbody>();
            this._minimumSpeed = GameConfiguration.Float(
                SettingId.Items_Impact_MinSpeed
            );
            this._noiseCoefficient = GameConfiguration.Float(
                SettingId.Items_Impact_Noise
            );
            this._breakThreshold = GameConfiguration.Float(
                SettingId.Items_Impact_BreakSpeed
            );
        }

        /// <summary>
        /// Updates the item impact emitter during the physics step.
        /// </summary>
        private void FixedUpdate()
        {
            this._preImpactVelocity = this._body.linearVelocity;
            this._contactsThisStep.Clear();
        }

        /// <summary>Processes the initial physics contact.</summary>
        /// <param name="collision">The collision.</param>
        private void OnCollisionEnter(Collision collision)
        {
            float speed = this._preImpactVelocity.magnitude;
            Collider target = collision.collider;
            bool breaks = this._breakable && speed >= this._breakThreshold;
            if (
                this._broken
                || (!breaks && speed < this._minimumSpeed)
                || !target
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
            PhysicalItemEvents.Publish(
                new NoiseEvent(
                    point,
                    this._noiseCoefficient * speed,
                    NoiseKind.ItemCollision,
                    this.gameObject,
                    target
                )
            );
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
            if (breaks)
            {
                this._broken = true;
                PhysicalItemEvents.PublishBreak(this.gameObject);
                this.gameObject.SetActive(false);
            }
        }
    }
}
