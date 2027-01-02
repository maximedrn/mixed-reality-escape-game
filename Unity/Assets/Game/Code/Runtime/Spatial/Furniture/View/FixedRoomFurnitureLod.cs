namespace Project.Spatial.Infrastructure
{
    using System.Collections.Generic;
    using Project.Core.Configuration;
    using Project.Core.Constants;
    using UnityEngine;

    /// <summary>
    /// Keeps one complete furniture mesh visible at a time in both eyes.
    /// </summary>
    public sealed class FixedRoomFurnitureLod : MonoBehaviour
    {
        private readonly List<Entry> _furniture = new();
        private Camera _eye;
        private float _nextSample;

        /// <summary>Gets the hysteresis.</summary>
        private static float Hysteresis =>
            GameConfiguration.Float(SettingId.Room_Lod_Hysteresis);

        /// <summary>Gets the sample interval.</summary>
        private static float SampleInterval =>
            GameConfiguration.Float(SettingId.Room_Lod_Interval);

        /// <summary>Selects level.</summary>
        /// <param name="levels">The levels.</param>
        /// <param name="previous">The previous.</param>
        /// <param name="height">The height.</param>
        /// <returns>The resulting int.</returns>
        internal static int SelectLevel(
            LOD[] levels,
            int previous,
            float height
        )
        {
            int selected = Mathf.Max(0, previous);
            float margin = previous < 0 ? 0f : Hysteresis;
            while (
                selected < levels.Length - 1
                && height
                    < levels[selected].screenRelativeTransitionHeight
                        * (1f - margin)
            )
            {
                selected++;
            }

            while (
                selected > 0
                && height
                    > levels[selected - 1].screenRelativeTransitionHeight
                        * (1f + margin)
            )
            {
                selected--;
            }

            return selected;
        }

        /// <summary>
        /// Registers the component with its runtime dependencies.
        /// </summary>
        private void OnEnable()
        {
            this._furniture.Clear();
            foreach (
                LODGroup group in this.GetComponentsInChildren<LODGroup>(true)
            )
            {
                LOD[] levels = group.GetLODs();
                if (levels.Length > 1)
                {
                    this._furniture.Add(
                        new Entry { Group = group, Levels = levels }
                    );
                }
            }

            OVRCameraRig rig = FindFirstObjectByType<OVRCameraRig>();
            this._eye = rig
                ? rig.centerEyeAnchor.GetComponent<Camera>()
                : Camera.main;
            this._nextSample = 0f;
        }

        /// <summary>
        /// Updates the fixed room furniture LOD after the frame&apos;s regular
        /// updates.
        /// </summary>
        private void LateUpdate()
        {
            if (Time.unscaledTime < this._nextSample)
            {
                return;
            }

            this._nextSample = Time.unscaledTime + SampleInterval;
            if (!this._eye || !this._eye.isActiveAndEnabled)
            {
                this._eye = Camera.main;
            }

            if (!this._eye)
            {
                return;
            }

            float projection =
                UnitConstants.DiameterFactor
                * Mathf.Tan(
                    this._eye.fieldOfView
                        * Mathf.Deg2Rad
                        / UnitConstants.DiameterFactor
                );
            Vector3 eyePosition = this._eye.transform.position;
            float lodBias = QualitySettings.lodBias;
            foreach (Entry entry in this._furniture)
            {
                LODGroup group = entry.Group;
                if (
                    !group
                    || !group.enabled
                    || !group.gameObject.activeInHierarchy
                )
                {
                    entry.Selected = -1;
                    continue;
                }

                Vector3 center = group.transform.TransformPoint(
                    group.localReferencePoint
                );
                Vector3 scale = group.transform.lossyScale;
                float size =
                    group.size
                    * Mathf.Max(
                        Mathf.Abs(scale.x),
                        Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z))
                    );
                float distance = Mathf.Max(
                    GameConfiguration.Float(SettingId.Room_Lod_MinDistance),
                    Vector3.Distance(eyePosition, center)
                );
                float height = size * lodBias / (distance * projection);
                int selected = SelectLevel(
                    entry.Levels,
                    entry.Selected,
                    height
                );
                if (entry.Selected == selected)
                {
                    continue;
                }

                entry.Selected = selected;
                group.ForceLOD(selected);
            }
        }

        /// <summary>
        /// Releases the component&apos;s active subscriptions or resources.
        /// </summary>
        private void OnDisable()
        {
            foreach (Entry entry in this._furniture)
            {
                LODGroup group = entry.Group;
                if (
                    entry.Selected >= 0
                    && group
                    && group.enabled
                    && group.gameObject.activeInHierarchy
                )
                {
                    group.ForceLOD(-1);
                }
            }

            this._furniture.Clear();
        }

        /// <summary>Manages entry data and behavior.</summary>
        private sealed class Entry
        {
            /// <summary>
            /// Gets or sets the currently selected LOD index.
            /// </summary>
            public int Selected { get; set; } = -1;

            /// <summary>Gets or sets the group.</summary>
            public LODGroup Group { get; set; }

            /// <summary>Gets or sets the levels.</summary>
            public LOD[] Levels { get; set; }
        }
    }
}
