namespace Project.Interactions
{
    using UnityEngine;

    /// <summary>
    /// A nearby point that can be pressed or slid by one hand.
    /// </summary>
    public sealed class ItemContact : HandContact
    {
        [SerializeField]
        private Light _light;

        [SerializeField]
        private GameObject _flame;

        [SerializeField]
        private Transform _slider;

        [SerializeField]
        private float _travel;

        private object _owner;
        private Vector3 _rest;
        private float _offset;
        private float _begin;
        private bool _initialLight;
        private bool _recorded;

        /// <summary>Assign the light operated by this point.</summary>
        /// <param name="light">Fixture controlled by the point.</param>
        /// <param name="flame">Optional visible flame on the wick.</param>
        public void BindLight(Light light, GameObject flame = null)
        {
            this._light = light;
            this._flame = flame;
            this.Remember();
        }

        /// <summary>Assign the part and its maximum upward travel.</summary>
        /// <param name="slider">Part translated in its parent's frame.</param>
        /// <param name="travel">Maximum travel in local units.</param>
        public void BindSlide(Transform slider, float travel)
        {
            this._slider = slider;
            this._travel = travel;
            this.Remember();
        }

        /// <summary>
        /// Gets whether this point is available for the gesture.
        /// </summary>
        /// <param name="pinch">
        /// Whether the user pinches instead of points.
        /// </param>
        /// <returns>Whether the point accepts this action.</returns>
        public override bool Accepts(bool pinch) =>
            this.isActiveAndEnabled
            && this._owner == null
            && (pinch ? this._slider != null : this._light != null);

        /// <summary>Toggle the fixture after an intentional press.</summary>
        public override void Press()
        {
            if (this._light)
            {
                this._light.enabled = !this._light.enabled;
                if (this._flame)
                {
                    this._flame.SetActive(this._light.enabled);
                }
            }
        }

        /// <summary>Reserve the moving part for one hand.</summary>
        /// <param name="owner">Hand that owns the movement.</param>
        /// <param name="point">Initial pinch position in world space.</param>
        /// <returns>Whether the hand acquired the point.</returns>
        public override bool Begin(object owner, Vector3 point)
        {
            if (!this.Accepts(true))
            {
                return false;
            }

            this._owner = owner;
            this._begin =
                this._slider.parent.InverseTransformPoint(point).y
                - this._offset;
            return true;
        }

        /// <summary>
        /// Move the part in its local frame within its limits.
        /// </summary>
        /// <param name="point">Current pinch position in world space.</param>
        public override void Slide(Vector3 point)
        {
            float y = this._slider.parent.InverseTransformPoint(point).y;
            this._offset = Mathf.Clamp(y - this._begin, 0f, this._travel);
            Vector3 displacement = Vector3.up * this._offset;
            this._slider.localPosition = this._rest + displacement;
        }

        /// <summary>Release the point without imparting momentum.</summary>
        /// <param name="owner">Hand releasing its reservation.</param>
        public override void Release(object owner)
        {
            if (ReferenceEquals(this._owner, owner))
            {
                this._owner = null;
            }
        }

        /// <summary>Restore the authored slide and fixture state.</summary>
        public void ResetForSession()
        {
            if (!this._recorded)
            {
                this.Remember();
            }

            this._owner = null;
            this._offset = 0f;
            if (this._slider)
            {
                this._slider.localPosition = this._rest;
            }

            if (this._light)
            {
                this._light.enabled = this._initialLight;
            }

            if (this._flame)
            {
                this._flame.SetActive(this._initialLight);
            }
        }

        /// <summary>
        /// Keep the authored closed pose as the slider origin.
        /// </summary>
        private void Awake() => this.Remember();

        /// <summary>
        /// Capture the layout and fixture settings before play.
        /// </summary>
        private void Remember()
        {
            this._recorded = true;
            this._initialLight = this._light && this._light.enabled;
            if (this._slider)
            {
                this._rest = this._slider.localPosition;
            }
        }

        /// <summary>
        /// Clear reservations when the object breaks or is hidden.
        /// </summary>
        private void OnDisable() => this._owner = null;
    }
}
