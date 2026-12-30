namespace Project.Interface
{
    using Project.Core.Constants;
    using UnityEngine;
    using static Project.Interface.Constants.WorkshopGalleryControlsConstants;
    using Object = UnityEngine.Object;

    /// <summary>Displays and picks the round foreground controls.</summary>
    internal sealed class AssetGalleryPanel
    {
        private readonly Transform _root;
        private readonly Mesh _disc;
        private readonly Mesh[] _symbols = new Mesh[Layout.Length];
        private readonly (Renderer Face, Renderer Icon)[] _buttons = new (
            Renderer,
            Renderer
        )[Layout.Length];

        private readonly Material _rim;
        private readonly (Material Face, Material Icon) _rest;
        private readonly (Material Face, Material Icon) _aimed;
        private readonly (Material Face, Material Icon) _inactive;
        private bool _resizable;

        /// <summary>
        /// Initializes a new instance of the <see cref="AssetGalleryPanel"/>
        /// class in front of an exhibit.
        /// </summary>
        /// <param name="room">Root of the inspection bay.</param>
        /// <param name="wire">The unlit outline material.</param>
        internal AssetGalleryPanel(Transform room, Material wire)
        {
            this._root = new GameObject(nameof(AssetGalleryPanel)).transform;
            this._root.SetParent(room, false);
            this._disc = AssetGalleryButtonArt.Disc();
            this._rim = AssetGalleryButtonArt.Tint(wire, Rim);
            this._rest = (
                AssetGalleryButtonArt.Tint(wire, Surface),
                AssetGalleryButtonArt.Tint(wire, Ink)
            );
            this._aimed = (
                AssetGalleryButtonArt.Tint(wire, Hover),
                AssetGalleryButtonArt.Tint(wire, DarkInk)
            );
            this._inactive = (
                AssetGalleryButtonArt.Tint(wire, Inactive),
                AssetGalleryButtonArt.Tint(wire, MutedInk)
            );
            for (int i = 0; i < Layout.Length; ++i)
            {
                (AssetGalleryCommand command, float x, float y) = Layout[i];
                Vector3 center = new(x * ButtonPitch, y * ButtonPitch, 0f);
                Transform root = new GameObject(command.ToString()).transform;
                root.SetParent(this._root, false);
                root.localPosition = center;
                Layer(root, this._disc, this._rim, 0f);
                Renderer face = Layer(
                    root,
                    this._disc,
                    this._rest.Face,
                    -SurfaceDepth
                );
                face.transform.localScale = Vector3.one * FaceInset;
                this._symbols[i] = AssetGalleryButtonArt.Glyph(command);
                Renderer icon = Layer(
                    root,
                    this._symbols[i],
                    this._rest.Icon,
                    -SurfaceDepth * UnitConstants.DiameterFactor
                );
                this._buttons[i] = (face, icon);
            }
        }

        /// <summary>
        /// Gets a value indicating whether a hand aims at an active control.
        /// </summary>
        internal bool IsAimed { get; private set; }

        /// <summary>Gets the current arrangement of the controls.</summary>
        internal int Revision { get; private set; }

        /// <summary>Recognizes axis adjustment actions.</summary>
        /// <param name="action">The action to test.</param>
        /// <returns>Whether the action changes one dimension.</returns>
        internal static bool IsScale(AssetGalleryCommand action) =>
            action
                is not (
                    AssetGalleryCommand.None
                    or AssetGalleryCommand.Previous
                    or AssetGalleryCommand.Next
                    or AssetGalleryCommand.Rotate
                );

        /// <summary>Places the controls in front of the model.</summary>
        /// <param name="exhibit">The currently displayed model.</param>
        internal void Place(AssetGalleryExhibit exhibit)
        {
            Vector3 position = exhibit.PanelPosition;
            Quaternion frame = exhibit.ViewRotation;
            if (
                this._resizable == exhibit.CanResize
                && this._root.position == position
                && this._root.rotation == frame
            )
            {
                return;
            }

            ++this.Revision;
            this._resizable = exhibit.CanResize;
            this._root.SetPositionAndRotation(position, frame);
            this.Highlight(AssetGalleryCommand.None, AssetGalleryCommand.None);
        }

        /// <summary>Highlights the buttons targeted by either hand.</summary>
        /// <param name="left">Button aimed at by the left hand.</param>
        /// <param name="right">Button aimed at by the right hand.</param>
        internal void Highlight(
            AssetGalleryCommand left,
            AssetGalleryCommand right
        )
        {
            this.IsAimed =
                left != AssetGalleryCommand.None
                || right != AssetGalleryCommand.None;
            for (int i = 0; i < Layout.Length; ++i)
            {
                AssetGalleryCommand action = Layout[i].Command;
                bool hot = action == left || action == right;
                this.Paint(i, this._resizable || !IsScale(action), hot);
            }
        }

        /// <summary>Picks an enabled button along a pointing ray.</summary>
        /// <param name="pointer">The tracked hand ray.</param>
        /// <param name="length">Length of the ray up to the button.</param>
        /// <returns>The selected button or no hit.</returns>
        internal AssetGalleryCommand Find(Ray? pointer, out float length)
        {
            length = ButtonReach;
            if (pointer is not Ray ray)
            {
                return AssetGalleryCommand.None;
            }

            Vector3 origin = this._root.InverseTransformPoint(ray.origin);
            Vector3 direction = this._root.InverseTransformDirection(
                ray.direction
            );
            if (Mathf.Abs(direction.z) <= Mathf.Epsilon)
            {
                return AssetGalleryCommand.None;
            }

            float distance = -origin.z / direction.z;
            if (distance < 0f || distance > ButtonReach)
            {
                return AssetGalleryCommand.None;
            }

            Vector3 contact = origin + (direction * distance);
            AssetGalleryCommand target = this.At(
                new Vector2(contact.x, contact.y)
            );
            if (target != AssetGalleryCommand.None)
            {
                length = Mathf.Max(0f, distance - SurfaceDepth);
            }

            return target;
        }

        /// <summary>Releases the button meshes and materials.</summary>
        internal void Destroy()
        {
            Object.Destroy(this._root.gameObject);
            Object.Destroy(this._disc);
            Object.Destroy(this._rim);
            Object.Destroy(this._rest.Face);
            Object.Destroy(this._rest.Icon);
            Object.Destroy(this._aimed.Face);
            Object.Destroy(this._aimed.Icon);
            Object.Destroy(this._inactive.Face);
            Object.Destroy(this._inactive.Icon);
            foreach (Mesh mesh in this._symbols)
            {
                Object.Destroy(mesh);
            }
        }

        /// <summary>Layers one face or icon inside a button.</summary>
        /// <param name="parent">The button center.</param>
        /// <param name="mesh">The reusable face geometry.</param>
        /// <param name="material">The current surface material.</param>
        /// <param name="depth">Separation from the outside ring.</param>
        /// <returns>The layer's renderer.</returns>
        private static Renderer Layer(
            Transform parent,
            Mesh mesh,
            Material material,
            float depth
        )
        {
            GameObject layer = new(nameof(MeshRenderer));
            layer.transform.SetParent(parent, false);
            layer.transform.localPosition = new Vector3(0f, 0f, depth);
            layer.AddComponent<MeshFilter>().sharedMesh = mesh;
            Renderer renderer = layer.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine
                .Rendering
                .ShadowCastingMode
                .Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        /// <summary>Tests the round hit areas of the enabled buttons.</summary>
        /// <param name="point">A point in the local panel plane.</param>
        /// <returns>The action under the ray.</returns>
        private AssetGalleryCommand At(Vector2 point)
        {
            const float RadiusSquared = ButtonRadius * ButtonRadius;
            foreach ((AssetGalleryCommand action, float x, float y) in Layout)
            {
                Vector2 center = new(x * ButtonPitch, y * ButtonPitch);
                if (
                    (this._resizable || !IsScale(action))
                    && (point - center).sqrMagnitude <= RadiusSquared
                )
                {
                    return action;
                }
            }

            return AssetGalleryCommand.None;
        }

        /// <summary>Applies an available, highlighted or muted face.</summary>
        /// <param name="index">Index of the button in the grid.</param>
        /// <param name="available">Whether the action can be taken.</param>
        /// <param name="targeted">Whether a hand points at it.</param>
        private void Paint(int index, bool available, bool targeted)
        {
            (Material face, Material icon) = this._rest;
            if (!available)
            {
                (face, icon) = this._inactive;
            }
            else if (targeted)
            {
                (face, icon) = this._aimed;
            }

            (Renderer faceRenderer, Renderer iconRenderer) = this._buttons[
                index
            ];
            if (faceRenderer.sharedMaterial != face)
            {
                faceRenderer.sharedMaterial = face;
                iconRenderer.sharedMaterial = icon;
            }
        }
    }
}
