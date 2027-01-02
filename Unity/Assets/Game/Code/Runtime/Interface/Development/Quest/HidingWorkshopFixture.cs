namespace Project.Interface
{
    using Project.Monster;
    using Project.Spatial;
    using Project.Spatial.Infrastructure;
    using UnityEngine;

    /// <summary>Keeps the cover and its lights on the localized floor.</summary>
    public sealed class HidingWorkshopFixture : MonoBehaviour
    {
        private const float PreferredDistance = 1.35f;

        [SerializeField]
        private HidingSpot _cover;

        [SerializeField]
        private Transform _practiceWall;

        [SerializeField]
        private MeshCollider _editorFloor;

        [SerializeField]
        private Transform[] _candles;

        [SerializeField]
        private WorkshopCrypt _crypt;

        [SerializeField]
        private PlayerShadow _shadow;

        /// <summary>Gets the same cover used in the production session.</summary>
        internal HidingSpot Cover => this._cover;
        internal MeshCollider PreviewFloor => this._editorFloor;
        internal bool IsCrossingPractice => this._practiceWall;
        private Transform Fixture =>
            this._cover ? this._cover.transform : this._practiceWall;

        /// <summary>Wires the station's shared prefab and ground lights.</summary>
        /// <param name="cover">Production hiding fixture.</param>
        /// <param name="previewFloor">Authored floor for the desktop preview.</param>
        /// <param name="candles">The authored pair of game candles.</param>
        /// <param name="crypt">The fitted Salon-style room, when used.</param>
        /// <param name="shadow">The shared player-shadow presentation.</param>
        /// <param name="practiceWall">Optional virtual crossing obstacle.</param>
        public void Configure(
            HidingSpot cover,
            MeshCollider previewFloor,
            Transform[] candles,
            WorkshopCrypt crypt = null,
            PlayerShadow shadow = null,
            Transform practiceWall = null
        )
        {
            this._cover = cover;
            this._practiceWall = practiceWall;
            this._editorFloor = previewFloor;
            this._candles = candles;
            this._crypt = crypt;
            this._shadow = shadow;
        }

        internal void RequireTrackedFloor()
        {
            this._editorFloor.gameObject.SetActive(false);
            this.gameObject.SetActive(false);
        }

        internal void PreparePreview()
        {
            if (this._crypt)
            {
                this._crypt.Fit(
                    this._editorFloor,
                    this.Fixture,
                    this._practiceWall
                );
            }
        }

        internal void PlaceShadow(Transform eye)
        {
            if (this._shadow)
            {
                this._shadow.Place(eye);
            }
        }

        internal bool Fit(
            MeshCollider floor,
            Transform eye,
            WorkshopRoomScan scan
        )
        {
            this.gameObject.SetActive(false);
            Physics.SyncTransforms();
            if (this._practiceWall)
            {
                return this.FitCrossing(floor, eye, scan);
            }

            Vector3 route = Vector3
                .ProjectOnPlane(eye.forward, Vector3.up)
                .normalized;
            Vector3 preferred = eye.position + route * PreferredDistance;
            Pose? pose = RoomHidingPlacement.FindWorkshopPose(
                floor,
                this._cover is CurtainHidingSpot,
                preferred,
                scan.Walls,
                this._crypt
                    ? candidate => WorkshopCrypt.CanFit(floor, candidate)
                    : null
            );
            if (!pose.HasValue)
            {
                return false;
            }

            Transform cover = this.Fixture;
            cover.SetPositionAndRotation(
                pose.Value.position,
                pose.Value.rotation
            );
            if (this._crypt && !this._crypt.Fit(floor, cover))
            {
                return false;
            }

            if (this._shadow)
            {
                this._shadow.UseFloor(floor);
            }

            Vector3? other = null;
            for (int i = 0; i < this._candles.Length; i++)
            {
                Transform candle = this._candles[i];
                float side = i == 0 ? -1f : 1f;
                bool clear =
                    RoomHidingPlacement.TryFindCandle(
                        floor,
                        cover,
                        side,
                        other,
                        out Vector3 point
                    )
                    || RoomHidingPlacement.TryFindCandle(
                        floor,
                        cover,
                        -side,
                        other,
                        out point
                    );
                candle.gameObject.SetActive(clear);
                if (clear)
                {
                    candle.position = point;
                    other = point;
                }
            }

            this.gameObject.SetActive(true);
            return true;
        }

        private bool FitCrossing(
            MeshCollider floor,
            Transform eye,
            WorkshopRoomScan scan
        )
        {
            this._practiceWall.gameObject.SetActive(false);
            this._crypt.FitTracked(floor, scan);
            if (this._shadow)
            {
                this._shadow.UseFloor(floor);
            }

            BoxCollider wall =
                this._practiceWall.GetComponentInChildren<BoxCollider>(true);
            Vector3 scale = wall.transform.lossyScale;
            Vector2 size = new(wall.size.x * scale.x, wall.size.z * scale.z);
            Pose? pose = WorkshopCrossingPlacement.Find(floor, eye, size, scan);
            if (pose.HasValue)
            {
                this._practiceWall.SetPositionAndRotation(
                    pose.Value.position,
                    pose.Value.rotation
                );
                this._practiceWall.gameObject.SetActive(true);
            }

            // Even when the lane is blocked, the tracked boundaries stay visible.
            this.gameObject.SetActive(true);
            return pose.HasValue;
        }
    }
}
