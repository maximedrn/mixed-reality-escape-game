namespace Project.Interface
{
    using UnityEngine;

    /// <summary>
    /// Resizes the sculpted button mesh when its UI rectangle changes size.
    /// </summary>
    internal sealed class ResponsiveButtonMesh : MonoBehaviour
    {
        private Transform _mesh;
        private RectTransform _surface;
        private float _depth;
        private float _emphasis = 1f;

        /// <summary>Binds a decorative mesh to the button rectangle.</summary>
        /// <param name="mesh">The decorative mesh transform.</param>
        /// <param name="depth">The fixed physical depth of the relief.</param>
        internal void Configure(Transform mesh, float depth)
        {
            this._mesh = mesh;
            this._depth = depth;
            this._surface = (RectTransform)this.transform;
            this.Resize();
        }

        /// <summary>
        /// Resizes the visible relief independently of its hitbox.
        /// </summary>
        /// <param name="value">Visual hover or press size multiplier.</param>
        internal void SetEmphasis(float value)
        {
            this._emphasis = value;
            this.Resize();
        }

        /// <summary>
        /// Updates the decorative geometry when the layout changes.
        /// </summary>
        private void OnRectTransformDimensionsChange() => this.Resize();

        /// <summary>
        /// Matches the mesh footprint to its parent UI surface.
        /// </summary>
        private void Resize()
        {
            if (this._mesh && this._surface)
            {
                Vector2 size = this._surface.rect.size;
                this._mesh.localScale = new Vector3(
                    size.x * this._emphasis,
                    size.y * this._emphasis,
                    this._depth
                );
            }
        }
    }
}
