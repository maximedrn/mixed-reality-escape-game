namespace Project.Interface
{
    using System;
    using Project.Core.Constants;
    using Project.Interface.Constants;
    using Project.Spatial.Infrastructure;
    using UnityEngine;
    using static Project.Interface.Constants.WorkshopGalleryConstants;
    using Object = UnityEngine.Object;

    /// <summary>Displays and refits one model in the inspection bay.</summary>
    internal sealed class AssetGalleryExhibit
    {
        private readonly Transform _room;
        private Transform _pivot;
        private Transform _staging;
        private GameObject _asset;
        private GameObject _model;
        private Vector3 _anchorEye;
        private Quaternion _frame;
        private float _baseHeight;
        private Vector3Int _fitSteps;
        private float? _lookAwaySince;

        /// <summary>
        /// Initializes a new instance of the <see cref="AssetGalleryExhibit"/>
        /// class for an empty bay.
        /// </summary>
        /// <param name="room">World-space frame of the workshop.</param>
        internal AssetGalleryExhibit(Transform room)
        {
            this._room = room;
        }

        /// <summary>Gets the editable furniture dimensions.</summary>
        internal Vector3 Size { get; private set; }

        /// <summary>
        /// Gets the original dimensions used to limit the edit.
        /// </summary>
        internal Vector3 NativeSize { get; private set; }

        /// <summary>Gets the world-space center of the exhibit.</summary>
        internal Vector3 Center => this._pivot.position;

        /// <summary>Gets the fixed controls in front of the exhibit.</summary>
        internal Vector3 PanelPosition =>
            this._anchorEye
            + (this._frame * WorkshopGalleryControlsConstants.PanelOffset);

        /// <summary>Gets the orientation of the anchored controls.</summary>
        internal Quaternion ViewRotation => this._frame;

        /// <summary>Gets a value indicating whether the model fits.</summary>
        internal bool CanResize { get; private set; }

        /// <summary>
        /// Gets or sets the rotation around the exhibit center.
        /// </summary>
        internal Quaternion Rotation
        {
            get => this._pivot.rotation;
            set => this._pivot.rotation = value;
        }

        /// <summary>Displays a model at the current room anchor.</summary>
        /// <param name="asset">The original authored model.</param>
        /// <param name="eye">Viewpoint used for the initial placement.</param>
        internal void Show(GameObject asset, Transform eye)
        {
            bool first = !this._pivot;
            if (first)
            {
                this._pivot = new GameObject(
                    nameof(AssetGalleryExhibit)
                ).transform;
                this._pivot.SetParent(this._room, false);
                GameObject staging = new(nameof(ParametricFurniture));
                staging.SetActive(false);
                staging.transform.SetParent(this._room, false);
                this._staging = staging.transform;
                this._anchorEye = eye.position;
                this._frame = this._room.rotation;
                this._frame = this.LookFrame(eye);
            }

            this._asset = asset;
            GameObject model = this.StageModel();
            Bounds bounds = AssetGalleryBounds.Measure(model.transform);
            this.CanResize = model.TryGetComponent(
                out ParametricFurniture furniture
            );
            this.NativeSize = this.CanResize
                ? furniture.SourceSize
                : bounds.size;
            this._fitSteps = Vector3Int.zero;
            this.Size = this.NativeSize;
            this.Rotation = this._frame;
            this.SetBaseHeight();
            this.FrameModel();
            this.SwapModel(model, bounds);
        }

        /// <summary>Recenters after a long step or steady head turn.</summary>
        /// <param name="eye">The tracked headset pose.</param>
        /// <param name="now">The time of the headset sample.</param>
        /// <param name="aiming">Whether a hand points at a control.</param>
        /// <returns>Whether the exhibit has a new anchor.</returns>
        internal bool RecenterIfNeeded(Transform eye, float now, bool aiming)
        {
            Vector3 offset = Vector3.ProjectOnPlane(
                eye.position - this._anchorEye,
                Vector3.up
            );
            Quaternion look = this.LookFrame(eye);
            float angle = Quaternion.Angle(this._frame, look);
            float threshold = aiming ? RecenterWhileAimingAngle : RecenterAngle;
            this._lookAwaySince =
                angle >= threshold ? this._lookAwaySince ?? now : null;
            bool turned =
                this._lookAwaySince is float start
                && now - start >= RecenterDelay;
            if (
                !turned
                && offset.sqrMagnitude < RecenterDistance * RecenterDistance
            )
            {
                return false;
            }

            this._lookAwaySince = null;
            this._anchorEye = eye.position;
            this._frame = look;
            this.SetBaseHeight();
            this.FrameModel();
            return true;
        }

        /// <summary>Steps and rebuilds one dimension from a button.</summary>
        /// <param name="axis">The width, height or depth index.</param>
        /// <param name="direction">One step smaller or larger.</param>
        internal void StepSize(int axis, int direction)
        {
            const int Limit = WorkshopGalleryControlsConstants.ScaleLimit;
            int current = this._fitSteps[axis];
            int next = Mathf.Clamp(current + direction, -Limit, Limit);
            if (!this.CanResize || next == current)
            {
                return;
            }

            Vector3 size = this.Size;
            float factor = WorkshopGalleryControlsConstants.ScaleFactor;
            size[axis] = this.NativeSize[axis] * Mathf.Pow(factor, next);

            // Prepare the renderer offscreen while the current model stays
            // available. Only publish a mesh that fits the requested box.
            GameObject candidate = this.StageModel();
            MeshFilter filter = candidate.GetComponent<MeshFilter>();
            Mesh sourceMesh = filter.sharedMesh;
            try
            {
                candidate
                    .GetComponent<ParametricFurniture>()
                    .Resize(size, exactBounds: true);
                Mesh mesh = filter.sharedMesh;
                if (!mesh || mesh == sourceMesh || mesh.vertexCount == 0)
                {
                    return;
                }

                Bounds bounds = mesh.bounds;
                float error = (bounds.size - size).sqrMagnitude;
                if (
                    !float.IsFinite(error)
                    || error > FitTolerance * FitTolerance
                )
                {
                    return;
                }

                MeshRenderer renderer = candidate.GetComponent<MeshRenderer>();
                renderer.localBounds = bounds;
                renderer.allowOcclusionWhenDynamic = false;
                candidate.transform.localScale = Vector3.one;
                this._fitSteps[axis] = next;
                this.Size = bounds.size;
                this.FrameModel();
                this.SwapModel(candidate, bounds);
            }
            finally
            {
                if (candidate != this._model)
                {
                    // The staged object has never been active. Its OnDestroy
                    // cannot release the freshly generated mesh in that case.
                    Mesh mesh = filter.sharedMesh;
                    if (mesh && mesh != sourceMesh)
                    {
                        Dispose(mesh);
                    }

                    Dispose(candidate);
                }
            }
        }

        /// <summary>Releases a preview or a rejected generated mesh.</summary>
        /// <param name="preview">The temporary object.</param>
        private static void Dispose(Object preview)
        {
            if (Application.isPlaying)
            {
                Object.Destroy(preview);
            }
            else
            {
                Object.DestroyImmediate(preview);
            }
        }

        /// <summary>Freezes a sample before enabling its renderers.</summary>
        /// <param name="model">Inactive instance of a catalog entry.</param>
        private static void Freeze(GameObject model)
        {
            MonoBehaviour[] behaviours =
                model.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (MonoBehaviour behaviour in behaviours)
            {
                behaviour.enabled = false;
            }

            foreach (
                Collider shape in model.GetComponentsInChildren<Collider>(true)
            )
            {
                shape.enabled = false;
            }

            foreach (
                Rigidbody body in model.GetComponentsInChildren<Rigidbody>(true)
            )
            {
                body.isKinematic = true;
            }

            foreach (
                Animator animator in model.GetComponentsInChildren<Animator>(
                    true
                )
            )
            {
                RuntimeAnimatorController controller =
                    animator.runtimeAnimatorController;
                if (controller)
                {
                    AnimationClip idle = Array.Find(
                        controller.animationClips,
                        clip => clip.name == IdlePose
                    );
                    if (idle)
                    {
                        idle.SampleAnimation(animator.gameObject, 0f);
                    }
                }

                animator.enabled = false;
            }
        }

        /// <summary>Stages a frozen instance of the source model.</summary>
        /// <returns>The staged model.</returns>
        private GameObject StageModel()
        {
            GameObject model = Object.Instantiate(this._asset, this._staging);
            model.SetActive(false);
            Freeze(model);
            return model;
        }

        /// <summary>Publishes a centered, fully prepared model.</summary>
        /// <param name="model">Inactive source or rebuilt furniture.</param>
        /// <param name="bounds">Its bounds in model space.</param>
        private void SwapModel(GameObject model, Bounds bounds)
        {
            Transform root = model.transform;
            root.SetParent(this._pivot, false);
            Vector3 center = Vector3.Scale(bounds.center, root.localScale);
            root.localPosition = -(root.localRotation * center);
            if (this._model)
            {
                this._model.SetActive(false);
                Dispose(this._model);
            }

            this._model = model;
            model.SetActive(true);
        }

        /// <summary>Reads yaw, ignoring near-vertical views.</summary>
        /// <param name="eye">The tracked headset pose.</param>
        /// <returns>Horizontal view orientation.</returns>
        private Quaternion LookFrame(Transform eye)
        {
            Vector3 forward = Vector3.ProjectOnPlane(eye.forward, Vector3.up);
            float minimum = MinimumHorizontalLook * MinimumHorizontalLook;
            if (forward.sqrMagnitude < minimum)
            {
                return this._frame;
            }

            return Quaternion.LookRotation(forward);
        }

        /// <summary>Sets the exhibit base, clamped to the floor.</summary>
        private void SetBaseHeight()
        {
            float center = this._anchorEye.y - ExhibitDrop;
            float bottom = center - (this.Size.y * UnitConstants.Half);
            this._baseHeight = Mathf.Max(this._room.position.y, bottom);
        }

        /// <summary>Frames the exhibit and its controls.</summary>
        private void FrameModel()
        {
            Vector2 footprint = new(this.Size.x, this.Size.z);

            // Reserve enough room for every rotation of the model so that
            // turning it cannot bring the geometry through the controls.
            float radius = footprint.magnitude * UnitConstants.Half;
            float clearDepth =
                WorkshopGalleryControlsConstants.PanelOffset.z
                + WorkshopGalleryControlsConstants.PanelClearance
                + radius;
            float distance = Mathf.Max(
                MinimumDepth,
                this.Size.magnitude * FramingMargin,
                clearDepth
            );
            Vector3 center =
                this._anchorEye + (this._frame * Vector3.forward * distance);
            center.y = this._baseHeight + (this.Size.y * UnitConstants.Half);
            this._pivot.position = center;
        }
    }
}
