namespace Project.Spatial.Infrastructure
{
    using Meta.XR.MRUtilityKit;
    using UnityEngine;

    /// <summary>
    /// Recreates atmospheric effects when a locally imported Quest capture is
    /// played.
    /// </summary>
    public sealed class RoomSnapshotPreview : MonoBehaviour
    {
        [SerializeField]
        private Bounds _roomBounds;

        [SerializeField]
        private Material _mist;

        [SerializeField]
        private Material _dust;
        private MRUKRoom _localizedRoom;
        private bool _boundsAreLocal;

        /// <summary>Gets the room bounds.</summary>
        public Bounds RoomBounds => this._roomBounds;

        /// <summary>
        /// Assigns the dependencies and settings used by the room snapshot
        /// preview.
        /// </summary>
        /// <param name="bounds">The spatial bounds of the geometry.</param>
        /// <param name="mistMaterial">The mist material.</param>
        /// <param name="dustMaterial">The dust material.</param>
        public void Configure(
            Bounds bounds,
            Material mistMaterial,
            Material dustMaterial
        )
        {
            this._roomBounds = bounds;
            this._mist = mistMaterial;
            this._dust = dustMaterial;
        }

        /// <summary>Sets localized room.</summary>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        internal void SetLocalizedRoom(MRUKRoom room) =>
            this._localizedRoom = room;

        /// <summary>Samples an oriented box in this room's local frame.</summary>
        internal void UseLocalBounds() => this._boundsAreLocal = true;

        /// <summary>
        /// Starts the room snapshot preview after initialization.
        /// </summary>
        private void Start()
        {
            RenderSettings.fog = false;
            RoomAtmosphere atmosphere = RoomLightFog.Attach(this.transform);
            if (atmosphere && this._mist && this._dust)
            {
                if (this._localizedRoom)
                {
                    atmosphere.Configure(
                        this._localizedRoom,
                        this._mist,
                        this._dust
                    );
                }
                else
                {
                    atmosphere.Configure(
                        this._roomBounds,
                        this._mist,
                        this._dust,
                        this._boundsAreLocal ? this.transform : null
                    );
                }
            }
        }
    }
}
