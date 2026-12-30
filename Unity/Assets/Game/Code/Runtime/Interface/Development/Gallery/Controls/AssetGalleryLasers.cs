namespace Project.Interface
{
    using Project.Core.Constants;
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Interface.Constants.WorkshopGalleryControlsConstants;
    using Object = UnityEngine.Object;

    /// <summary>Shows the rays used to select buttons.</summary>
    internal sealed class AssetGalleryLasers
    {
        private readonly Material _white;
        private readonly LineRenderer _left;
        private readonly LineRenderer _right;

        /// <summary>
        /// Initializes a new instance of the <see cref="AssetGalleryLasers"/>
        /// class for the two tracked hands.
        /// </summary>
        /// <param name="parent">The gallery's room frame.</param>
        /// <param name="unlit">The shared shader material.</param>
        internal AssetGalleryLasers(Transform parent, Material unlit)
        {
            this._white = AssetGalleryButtonArt.Tint(unlit, Color.white);
            this._left = Create(parent, this._white);
            this._right = Create(parent, this._white);
        }

        /// <summary>Draws each beam up to its hit.</summary>
        /// <param name="left">The left hand aim.</param>
        /// <param name="leftLength">Distance to the left endpoint.</param>
        /// <param name="right">The right hand aim.</param>
        /// <param name="rightLength">Distance to the right endpoint.</param>
        internal void Show(
            Ray? left,
            float leftLength,
            Ray? right,
            float rightLength
        )
        {
            Trace(this._left, left, leftLength);
            Trace(this._right, right, rightLength);
        }

        /// <summary>Releases the two lines and their material.</summary>
        internal void Destroy()
        {
            Object.Destroy(this._left.gameObject);
            Object.Destroy(this._right.gameObject);
            Object.Destroy(this._white);
        }

        /// <summary>Creates a hidden world-space line for one hand.</summary>
        /// <param name="parent">The gallery's room frame.</param>
        /// <param name="white">The laser material.</param>
        /// <returns>The preallocated line.</returns>
        private static LineRenderer Create(Transform parent, Material white)
        {
            GameObject root = new(nameof(AssetGalleryLasers));
            root.transform.SetParent(parent, false);
            LineRenderer line = root.AddComponent<LineRenderer>();
            line.enabled = false;
            line.useWorldSpace = true;
            line.positionCount = UnitConstants.DiameterFactor;
            line.sharedMaterial = white;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.startWidth = LaserWidth;
            line.endWidth = LaserWidth * UnitConstants.Half;
            return line;
        }

        /// <summary>Updates a pointer while its hand is tracked.</summary>
        /// <param name="line">The preallocated beam.</param>
        /// <param name="ray">The hand aim, when available.</param>
        /// <param name="length">The hit distance.</param>
        private static void Trace(LineRenderer line, Ray? ray, float length)
        {
            if (ray is not Ray aim)
            {
                line.enabled = false;
                return;
            }

            line.SetPosition(0, aim.origin);
            line.SetPosition(1, aim.GetPoint(length));
            line.enabled = true;
        }
    }
}
