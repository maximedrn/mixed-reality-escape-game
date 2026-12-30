namespace Project.Interactions
{
    using UnityEngine;
    using UnityEngine.Rendering;
    using static Project.Interactions.Constants.HandItemConstants;

    /// <summary>
    /// A shared white silhouette shown on nearby grab targets.
    /// </summary>
    public sealed class ItemGrabOutline : MonoBehaviour
    {
        private static Material _material;
        private Renderer[] _shells;
        private int _hands;
        private Renderer[] _sources;
        private MaterialPropertyBlock _tint;
        private bool _guided;

        /// <summary>Finds or adds the outline on a selected item.</summary>
        /// <param name="target">The rigid item or its separate cap.</param>
        /// <returns>The outline shared by both hands.</returns>
        public static ItemGrabOutline For(GameObject target) =>
            target.TryGetComponent(out ItemGrabOutline existing)
                ? existing
                : target.AddComponent<ItemGrabOutline>();

        /// <summary>Shows the silhouette while this hand can grab.</summary>
        public void Show()
        {
            if (this._hands++ == 0)
            {
                this.RefreshShells();
            }
        }

        /// <summary>Removes the silhouette when no hand is near.</summary>
        public void Hide()
        {
            this._hands = Mathf.Max(0, this._hands - 1);
            if (this._hands == 0)
            {
                this.RefreshShells();
            }
        }

        /// <summary>Marks an item needed for the current puzzle step.</summary>
        /// <param name="guided">Whether to use the yellow guide color.</param>
        public void SetGuide(bool guided)
        {
            if (this._guided == guided)
            {
                return;
            }

            this._guided = guided;
            this.RefreshShells();
        }

        /// <summary>
        /// Reuses the source mesh for the offset outline shell.
        /// </summary>
        private void Awake()
        {
            _material ??= Resources.Load<Material>(GrabOutlineResource);
            MeshFilter[] parts = this.GetComponentsInChildren<MeshFilter>();
            this._shells = new Renderer[parts.Length];
            this._sources = new Renderer[parts.Length];
            this._tint = new MaterialPropertyBlock();
            for (int i = 0; i < parts.Length; i++)
            {
                MeshFilter part = parts[i];
                Mesh mesh = part.sharedMesh;
                if (
                    !_material
                    || !mesh
                    || !part.TryGetComponent(out MeshRenderer source)
                )
                {
                    continue;
                }

                GameObject shell = new(nameof(ItemGrabOutline));
                shell.layer = source.gameObject.layer;
                shell.transform.SetParent(part.transform, false);
                shell.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = shell.AddComponent<MeshRenderer>();
                Material[] slots = new Material[mesh.subMeshCount];
                System.Array.Fill(slots, _material);
                renderer.sharedMaterials = slots;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
                this._shells[i] = renderer;
                this._sources[i] = source;
            }
        }

        /// <summary>
        /// Updates the shell only when its visual state changes.
        /// </summary>
        private void RefreshShells()
        {
            bool visible = this._guided || this._hands > 0;
            (float r, float g, float b) = PuzzleGuideColor;
            this._tint.SetColor(
                GrabOutlineColor,
                this._guided ? new Color(r, g, b) : Color.white
            );
            for (int i = 0; i < this._shells.Length; i++)
            {
                Renderer shell = this._shells[i];
                if (shell)
                {
                    if (visible)
                    {
                        shell.SetPropertyBlock(this._tint);
                    }

                    shell.enabled = visible && this._sources[i].enabled;
                }
            }
        }
    }
}
