namespace Project.Monster
{
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using UnityEngine;

    /// <summary>A contact in world metres before solving the legs.</summary>
    internal readonly struct MonsterReach
    {
        private readonly Vector3 _target;
        private readonly Vector3 _palm;
        private readonly Vector3 _shoulder;
        private readonly float _length;
        private readonly float _weight;
        private readonly float _ceiling;

        /// <summary>
        /// Initializes a new instance of the <see cref="MonsterReach"/>
        /// struct for the current frame.
        /// </summary>
        /// <param name="target">Current moving contact.</param>
        /// <param name="palm">Animated palm.</param>
        /// <param name="shoulder">Animated arm root.</param>
        /// <param name="length">Length of the two arm segments.</param>
        /// <param name="weight">Anticipation and release envelope.</param>
        /// <param name="ceiling">Height under the top or infinity.</param>
        internal MonsterReach(
            Vector3 target,
            Vector3 palm,
            Vector3 shoulder,
            float length,
            float weight,
            float ceiling
        )
        {
            this._target = target;
            this._palm = palm;
            this._shoulder = shoulder;
            this._length = length;
            this._weight = weight;
            this._ceiling = ceiling;
        }

        /// <summary>Share the vertical error between knees and trunk.</summary>
        /// <param name="head">Animated head pivot in world space.</param>
        /// <param name="root">Upright navigation frame.</param>
        /// <param name="angle">Additional trunk flexion in degrees.</param>
        /// <returns>Pelvis offset relative to the sampled pose.</returns>
        internal float Solve(Vector3 head, Transform root, out float angle)
        {
            angle = 0f;
            if (this._weight <= 0f || this._length <= 0f)
            {
                return 0f;
            }

            Vector3 delta = this._target - this._shoulder;
            float height = this._target.y - this._palm.y;
            float gap = Mathf.Max(0f, delta.magnitude - this._length);
            float crouch = GameConfiguration.Float(
                SettingId.Monster_Animation_Reach_Crouch
            );
            float lower = Mathf.Min(0f, height * UnitConstants.Half);
            if (!float.IsPositiveInfinity(this._ceiling))
            {
                // A scan may describe a whole block instead of a thin top.
                // Keep the crown below its underside without sinking the feet.
                float clearance =
                    this._ceiling
                    - head.y
                    - GameConfiguration.Float(
                        SettingId.Monster_Animation_Reach_HeadRadius
                    );
                float dip = GameConfiguration.Float(
                    SettingId.Monster_Animation_Contact_MaxTableDip
                );

                // While rising, the head is meant to leave the space
                // below the top. Do not bend the knees by the full head
                // height while the hand is already lifting away.
                float depth = Mathf.Min(-dip, height);
                lower = Mathf.Clamp(Mathf.Min(clearance, height), depth, 0f);
            }
            else if (delta.y < 0f)
            {
                lower = Mathf.Min(lower, -gap);
            }

            lower = Mathf.Clamp(lower, -crouch, 0f);
            float forward = Mathf.Max(
                0f,
                Vector3.Dot(delta.normalized, root.forward)
            );
            float flex = Mathf.Atan2(
                lower - height + (gap * forward),
                this._length
            );
            float extension = GameConfiguration.Float(
                SettingId.Monster_Animation_Reach_Straighten
            );
            angle =
                this._weight
                * Mathf.Clamp(
                    flex * Mathf.Rad2Deg,
                    -extension,
                    GameConfiguration.Float(
                        SettingId.Monster_Animation_Reach_SpineBend
                    )
                );
            return this._weight * lower;
        }
    }
}
