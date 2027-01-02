namespace Project.Monster
{
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>A physical cover shared by room play and Quest workshops.</summary>
    public abstract class HidingSpot : MonoBehaviour
    {
        private MonsterOpening _opening;
        private float _exposedUntil;

        /// <summary>Whether the discovered cover must remain open.</summary>
        protected bool RecentlyExposed => Time.time < this._exposedUntil;

        internal void Expose() =>
            this._exposedUntil =
                Time.time
                + GameConfiguration.Float(SettingId.Hiding_RevealSeconds);

        /// <summary>Clears the previous inspection on session reset.</summary>
        protected void ClearExposure() => this._exposedUntil = 0f;

        /// <summary>Gets the IK grip on the moving cover.</summary>
        public MonsterOpening Opening => this._opening;

        /// <summary>Gets the monster's approach point on the accessible side.</summary>
        public virtual Vector3 Approach =>
            this.transform.TransformPoint(
                Vector3.forward * HidingGeometry.InspectionStandOff
            );

        internal virtual Vector3 InspectionDirection(Vector3 actor) =>
            this.Opening.transform.position - actor;

        /// <summary>Gets whether the player is currently concealed.</summary>
        public abstract bool Concealed { get; }

        /// <summary>Samples the headset and both tracked hands.</summary>
        public abstract void Sample(
            Vector3 head,
            HidingHandSample left,
            HidingHandSample right,
            float dt
        );

        /// <summary>Restores the closed fixture for the next run.</summary>
        public abstract void ResetCover();

        /// <summary>Tests a sight or attack ray against the moving cover.</summary>
        public abstract bool BlocksSight(Vector3 from, Vector3 to);

        /// <summary>Tests if the last visible pose was next to this entrance.</summary>
        public abstract bool AtEntrance(Vector3 point);

        /// <summary>Registers a grip moved by the existing monster animations.</summary>
        protected MonsterOpening BindOpening(
            MonsterOpeningKind kind,
            Transform panel,
            Transform limit,
            Vector3 contact,
            float radius = 0f
        )
        {
            Transform grip = HidingGeometry.Node(
                panel,
                nameof(MonsterOpening),
                contact
            );
            this._opening = grip.gameObject.AddComponent<MonsterOpening>();
            this._opening.Configure(kind, false, radius, panel, limit);
            return this._opening;
        }
    }
}
