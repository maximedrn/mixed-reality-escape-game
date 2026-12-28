namespace Project.Interface
{
    using Project.Core.Configuration;
    using Project.Interface.Constants;
    using UnityEngine;
    using UnityEngine.Rendering;
    using UnityEngine.Rendering.Universal;
    using static Project.Core.Configuration.SettingId;
    using static Project.Interface.Constants.GrimoirePageCaptureConstants;

    /// <summary>
    /// Renders both faces of the moving sheet once from the actual live page
    /// controls.
    /// </summary>
    internal sealed class GrimoirePageCapture
    {
        private Camera _camera;
        private RenderTexture _front;
        private RenderTexture _back;

        /// <summary>Gets the front.</summary>
        public Texture Front => this._front;

        /// <summary>Gets the back.</summary>
        public Texture Back => this._back;

        /// <summary>Captures.</summary>
        /// <param name="view">The view.</param>
        /// <param name="oldPage">The old page.</param>
        /// <param name="newPage">The new page.</param>
        /// <param name="reverse">Whether the operation runs in reverse.</param>
        /// <param name="parchment">The parchment.</param>
        /// <returns>Whether the stated condition holds.</returns>
        public bool Capture(
            GrimoireView view,
            RectTransform oldPage,
            RectTransform newPage,
            bool reverse,
            Material parchment
        )
        {
            this.EnsureResources();

            // Right-to-left uses the old right face and the incoming left face,
            // and vice versa.
            return this.Render(
                    view,
                    oldPage,
                    reverse ? -1 : 1,
                    this._front,
                    parchment
                )
                && this.Render(
                    view,
                    newPage,
                    reverse ? 1 : -1,
                    this._back,
                    parchment
                );
        }

        /// <summary>Releases the resources owned by this instance.</summary>
        public void Dispose()
        {
            if (this._front)
            {
                this._front.Release();
                Object.Destroy(this._front);
            }

            if (this._back)
            {
                this._back.Release();
                Object.Destroy(this._back);
            }

            if (this._camera)
            {
                Object.Destroy(this._camera.gameObject);
            }
        }

        /// <summary>Creates texture.</summary>
        /// <param name="name">The name associated with the entry.</param>
        /// <returns>The resulting render texture.</returns>
        private static RenderTexture CreateTexture(string name)
        {
            RenderTexture target = new RenderTexture(
                GameConfiguration.Integer(Ui_PageCapture_Texture_Target),
                GameConfiguration.Integer(Ui_PageCapture_Texture_Target2),
                GameConfiguration.Integer(Ui_PageCapture_Texture_Target3),
                RenderTextureFormat.ARGB32
            )
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
            };
            target.Create();
            return target;
        }

        /// <summary>Ensures resources.</summary>
        private void EnsureResources()
        {
            if (this._camera)
            {
                return;
            }

            GameObject go = new GameObject(
                GrimoirePageCaptureConstants.GrimoirePageOverlayCamera
            );
            this._camera = go.AddComponent<Camera>();
            this._camera.enabled = false;
            this._camera.orthographic = true;
            this._camera.clearFlags = CameraClearFlags.SolidColor;
            this._camera.backgroundColor = Color.clear;
            this._camera.cullingMask = 1 << CaptureLayer;
            this._camera.nearClipPlane = GameConfiguration.Float(
                Ui_PageCapture_Resources_NearClipPlane
            );
            this._camera.farClipPlane = GameConfiguration.Float(
                Ui_PageCapture_Resources_FarClipPlane
            );
            this._camera.allowHDR = false;
            this._camera.allowMSAA = false;
            this._camera.allowDynamicResolution = false;
            UniversalAdditionalCameraData urp =
                this._camera.GetUniversalAdditionalCameraData();
            urp.allowXRRendering = false;
            urp.renderPostProcessing = false;
            urp.renderShadows = false;
            this._front = CreateTexture(
                GrimoirePageCaptureConstants.OutgoingPageFace
            );
            this._back = CreateTexture(
                GrimoirePageCaptureConstants.IncomingPageFace
            );
        }

        /// <summary>Renders.</summary>
        /// <param name="view">The view.</param>
        /// <param name="source">The input to read or transform.</param>
        /// <param name="side">The side.</param>
        /// <param name="target">The destination of the operation.</param>
        /// <param name="parchment">The parchment.</param>
        /// <returns>Whether the stated condition holds.</returns>
        private bool Render(
            GrimoireView view,
            RectTransform source,
            int side,
            RenderTexture target,
            Material parchment
        )
        {
            // The temporary canvas only exists while the synchronous request is
            // rendered.
            // It has its own layer and no raycasters or hand interactions.
            GameObject cloneRoot = new GameObject(
                GrimoirePageCaptureConstants.PageFaceCapture,
                typeof(RectTransform),
                typeof(Canvas)
            );
            RectTransform root = (RectTransform)cloneRoot.transform;
            root.SetPositionAndRotation(
                view.transform.position,
                view.transform.rotation
            );
            root.localScale = view.transform.lossyScale;
            root.sizeDelta = ((RectTransform)view.transform).rect.size;
            Canvas canvas = cloneRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = this._camera;
            canvas.sortingOrder = GameConfiguration.Integer(
                Ui_PageCapture_Render_SortingOrder
            );
            GameObject sheet = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sheet.name = GrimoirePageCaptureConstants.VellumBackground;
            sheet.transform.SetParent(root, false);
            sheet.transform.localPosition = new Vector3(
                side * PageCenter,
                0,
                GameConfiguration.Float(Ui_PageCapture_Render_LocalPosition_Z)
            );
            sheet.transform.localScale = new Vector3(PageWidth, PageHeight, 1f);
            Object.Destroy(sheet.GetComponent<Collider>());
            sheet.GetComponent<MeshRenderer>().sharedMaterial = parchment;
            RectTransform copy = Object.Instantiate(source, root, false);
            foreach (Transform child in copy)
            {
                if (
                    child is RectTransform rect
                    && ResponsiveRectLayout.PageSide(rect) != side
                )
                {
                    child.gameObject.SetActive(false);
                }
            }

            foreach (
                Transform child in cloneRoot.GetComponentsInChildren<Transform>(
                    true
                )
            )
            {
                child.gameObject.layer = CaptureLayer;
            }

            float pointZ = -GameConfiguration.Integer(
                Ui_PageCapture_Render_TransformPointArgument3_Z
            );
            this._camera.transform.SetPositionAndRotation(
                view.transform.TransformPoint(
                    new Vector3(side * PageCenter, 0, pointZ)
                ),
                view.transform.rotation
            );
            this._camera.orthographicSize =
                PageHeight
                * root.lossyScale.y
                * GameConfiguration.Float(
                    Ui_PageCapture_Render_OrthographicSize
                );
            this._camera.aspect = PageWidth / PageHeight;
            this._camera.targetTexture = target;
            try
            {
                Canvas.ForceUpdateCanvases();
                UniversalRenderPipeline.SingleCameraRequest request =
                    new UniversalRenderPipeline.SingleCameraRequest
                    {
                        destination = target,
                    };
                if (
                    !RenderPipeline.SupportsRenderRequest(this._camera, request)
                )
                {
                    return false;
                }

                RenderPipeline.SubmitRenderRequest(this._camera, request);
                return true;
            }
            finally
            {
                cloneRoot.SetActive(false);
                Object.Destroy(cloneRoot);
                this._camera.targetTexture = null;
            }
        }
    }
}
