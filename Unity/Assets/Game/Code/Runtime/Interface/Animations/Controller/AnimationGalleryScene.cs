namespace Project.Interface
{
    using Project.Monster;
    using UnityEngine;

    /// <summary>Each test scene is also an independent entry point.</summary>
    public sealed class AnimationGalleryScene : MonoBehaviour
    {
        [SerializeField]
        private AnimationGalleryViewer _viewerPrefab;

        /// <summary>Set the shared headset and menu prefab.</summary>
        /// <param name="viewer">One viewer for the entire gallery.</param>
        public void Configure(AnimationGalleryViewer viewer) =>
            this._viewerPrefab = viewer;

        /// <summary>Bind the eye before the first placement update.</summary>
        private void Start()
        {
            int index = MonsterGallery.Index(this.gameObject.scene.name);
            AnimationGalleryViewer viewer =
                FindFirstObjectByType<AnimationGalleryViewer>();
            if (!viewer)
            {
                viewer = Instantiate(this._viewerPrefab);
            }

            Transform eye = viewer.Show(index);
            if (this.TryGetComponent(out MonsterTablePreview table))
            {
                table.BindEye(eye);
            }
            else
            {
                this.GetComponent<MonsterMotionPreview>().BindEye(eye);
            }
        }
    }
}
