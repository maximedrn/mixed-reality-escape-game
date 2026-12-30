namespace Project.Interface
{
    using Project.Core.Configuration;
    using Project.Monster;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;
#if UNITY_EDITOR
    using UnityEditor.SceneManagement;
#endif

    /// <summary>
    /// Keeps the same tracking origin and gesture history during a change
    /// of action. Only one actor and one set of props are loaded at a time.
    /// </summary>
    public sealed class AnimationGalleryViewer : MonoBehaviour
    {
        [SerializeField]
        private GameObject _rig;

        [SerializeField]
        private Transform _eye;

        [SerializeField]
        private Camera _desktop;

        [SerializeField]
        private GrimoireHandInput _left;

        [SerializeField]
        private GrimoireHandInput _right;

        [SerializeField]
        private Canvas _strip;

        [SerializeField]
        private Text _title;

        [SerializeField]
        private Text _hint;

        private int _index;
        private AsyncOperation _loading;

        /// <summary>
        /// Wire the shared viewer once during scene creation.
        /// </summary>
        /// <param name="rig">Initially inactive Quest rig.</param>
        /// <param name="desktop">Fallback camera for desktop Play Mode.</param>
        /// <param name="left">Previous action input.</param>
        /// <param name="right">Next action input.</param>
        /// <param name="strip">World-space caption.</param>
        /// <param name="title">Current action.</param>
        /// <param name="hint">Input instructions.</param>
        public void Configure(
            OVRCameraRig rig,
            Camera desktop,
            GrimoireHandInput left,
            GrimoireHandInput right,
            Canvas strip,
            Text title,
            Text hint
        )
        {
            this._rig = rig.gameObject;
            this._eye = rig.centerEyeAnchor;
            this._desktop = desktop;
            this._left = left;
            this._right = right;
            this._strip = strip;
            this._title = title;
            this._hint = hint;
        }

        /// <summary>
        /// Set the caption only when the selected scene changes.
        /// </summary>
        /// <param name="index">Index of the loaded action.</param>
        /// <returns>Active viewer in floor space.</returns>
        public Transform Show(int index)
        {
            this._index = index;
            this._title.text = GameConfiguration.Format(
                TextId.Gallery_Title,
                index + 1,
                MonsterGallery.Count,
                GameConfiguration.Text(MonsterGallery.Label(index))
            );
            return this._eye;
        }

        /// <summary>Move by one action, wrapping around both ends.</summary>
        /// <param name="next">Go forward instead of backward.</param>
        public void Step(bool next)
        {
            if (this._loading != null && !this._loading.isDone)
            {
                return;
            }

            int count = MonsterGallery.Count;
            int destination = (this._index + (next ? 1 : -1) + count) % count;
            string path = MonsterGallery.Path(destination);
#if UNITY_EDITOR
            this._loading = EditorSceneManager.LoadSceneAsyncInPlayMode(
                path,
                new LoadSceneParameters(LoadSceneMode.Single)
            );
#else
            this._loading = SceneManager.LoadSceneAsync(path);
#endif
        }

        /// <summary>
        /// Start a single XR rig, or a desktop camera in tests.
        /// </summary>
        private void Awake()
        {
            DontDestroyOnLoad(this.gameObject);
            bool desktop =
                Application.isEditor
                && !UnityEngine.XR.XRSettings.isDeviceActive;
            this._rig.SetActive(!desktop);
            this._desktop.gameObject.SetActive(desktop);
            if (desktop)
            {
                this._eye = this._desktop.transform;
                this._eye.position =
                    Vector3.up
                    * GameConfiguration.Float(SettingId.Gallery_EyeLevel);
            }

            this._strip.transform.SetParent(this._eye, false);
            this._hint.text = GameConfiguration.Text(
                desktop ? TextId.Gallery_Keyboard : TextId.Gallery_Hands
            );
            SceneManager.activeSceneChanged += this.OnSceneChanged;
        }

        /// <summary>Keep the test rig out of unrelated scenes.</summary>
        /// <param name="previous">Scene being left.</param>
        /// <param name="current">New active scene.</param>
        private void OnSceneChanged(Scene previous, Scene current)
        {
            if (MonsterGallery.Index(current.name) < 0)
            {
                Destroy(this.gameObject);
            }
        }

        /// <summary>Release the scene hook on exit.</summary>
        private void OnDestroy() =>
            SceneManager.activeSceneChanged -= this.OnSceneChanged;

        /// <summary>
        /// Process one confirmed gesture edge, ignoring ties.
        /// </summary>
        private void Update()
        {
            if (!this._rig.activeSelf)
            {
                return;
            }

            float hold = GameConfiguration.Float(SettingId.Gallery_Hold);
            this._left.Poll(true, this._eye, holdSeconds: hold);
            this._right.Poll(false, this._eye, holdSeconds: hold);
            if (this._left.MenuPinched != this._right.MenuPinched)
            {
                this.Step(this._right.MenuPinched);
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Test actions from the Game view without a headset.
        /// </summary>
        private void OnGUI()
        {
            Event input = Event.current;
            if (
                input.type == EventType.KeyDown
                && input.keyCode is KeyCode.LeftArrow or KeyCode.RightArrow
            )
            {
                this.Step(input.keyCode == KeyCode.RightArrow);
                input.Use();
            }
        }
#endif
    }
}
