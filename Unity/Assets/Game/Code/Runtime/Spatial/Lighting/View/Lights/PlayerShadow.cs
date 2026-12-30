namespace Project.Spatial
{
    using Project.Core.Configuration;
    using UnityEngine;

    /// <summary>Follows the headset with a shadow-only body proxy.</summary>
    public sealed class PlayerShadow : MonoBehaviour
    {
        [SerializeField]
        private MeshRenderer _body;

        [SerializeField]
        private Collider _floor;

        private Vector3? _lastHorizontal;
        private float _ground;
        private float _height;

        /// <summary>Fits the proxy to the tracked floor.</summary>
        /// <param name="body">The low-poly human silhouette.</param>
        /// <param name="floor">The calibrated walking surface.</param>
        public void Bind(MeshRenderer body, Collider floor)
        {
            this._body = body;
            this._floor = floor;
        }

        /// <summary>
        /// Scales the shadow to the player's measured height.
        /// </summary>
        /// <param name="head">The actual or simulated headset pose.</param>
        public void Place(Transform head)
        {
            if (!head || !this._floor || !this._floor.enabled)
            {
                this._body.enabled = false;
                this._lastHorizontal = null;
                return;
            }

            Vector3 eye = head.position;
            Vector3 ground = new(eye.x, 0f, eye.z);
            float step = GameConfiguration.Float(
                SettingId.Room_Shadow_Resample
            );
            if (
                !this._lastHorizontal.HasValue
                || (ground - this._lastHorizontal.Value).sqrMagnitude
                    >= step * step
            )
            {
                this.SampleFloor(ground);
            }

            if (this._body.enabled)
            {
                this.Fit(head, eye);
            }
        }

        /// <summary>Samples the floor only after moving horizontally.</summary>
        /// <param name="ground">World coordinates under the head.</param>
        private void SampleFloor(Vector3 ground)
        {
            this._lastHorizontal = ground;
            float range = GameConfiguration.Float(SettingId.Room_Shadow_Range);
            Vector3 origin = ground;
            origin.y = this._floor.bounds.max.y + range;
            this._body.enabled = this._floor.Raycast(
                new Ray(origin, Vector3.down),
                out RaycastHit hit,
                range + this._floor.bounds.size.y
            );
            this._ground = hit.point.y;
        }

        /// <summary>Adapts the player's shadow to height and stance.</summary>
        /// <param name="head">View transform supplying the heading.</param>
        /// <param name="eye">Position of the headset.</param>
        private void Fit(Transform head, Vector3 eye)
        {
            float desired = Mathf.Clamp(
                eye.y
                    - this._ground
                    + GameConfiguration.Float(SettingId.Room_Shadow_Crown),
                GameConfiguration.Float(SettingId.Room_Shadow_Shortest),
                GameConfiguration.Float(SettingId.Room_Shadow_Tallest)
            );
            float speed = GameConfiguration.Float(
                SettingId.Room_Shadow_AdjustSpeed
            );
            if (this._height > 0f)
            {
                this._height = Mathf.MoveTowards(
                    this._height,
                    desired,
                    Time.unscaledDeltaTime * speed
                );
            }
            else
            {
                this._height = desired;
            }

            this.transform.SetPositionAndRotation(
                new Vector3(eye.x, this._ground, eye.z),
                Quaternion.Euler(0f, head.eulerAngles.y, 0f)
            );
            this.transform.localScale = new Vector3(1f, this._height, 1f);
        }
    }
}
