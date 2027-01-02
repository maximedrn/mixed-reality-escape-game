namespace Project.Interface
{
    using Project.Core.Configuration;
    using Project.Interactions;
    using Project.Monster;
    using Project.Spatial.Infrastructure;
    using TMPro;
    using UnityEngine;

    /// <summary>Runs a single cover with the normal monster and defeat rules.</summary>
    public sealed class HidingWorkshopSession : MonoBehaviour
    {
        private const float CompactPlacementRetry = .18f;

        [SerializeField]
        private QuestWorkshopRig _viewer;

        [SerializeField]
        private Transform _room;

        [SerializeField]
        private MonsterSessionBridge _combat;

        [SerializeField]
        private GrimoireDeathOverlay _death;

        [SerializeField]
        private TMP_FontAsset _font;

        [SerializeField]
        private HidingWorkshopFixture _fixture;

        [SerializeField]
        private WorkshopRoomScan _scan;
        private RoomHidingSession _hiding;
        private InteractionAudio _roomSound;
        private bool _defeated;
        private bool _ready;
        private bool _suspended;
        private int _placedRevision = -1;
        private int _checkedRevision = -1;
        private Vector3 _checkedPosition;

        /// <summary>Links the scene to the production rig, fixture and actor.</summary>
        public void Configure(
            QuestWorkshopRig viewer,
            Transform room,
            MonsterSessionBridge combat,
            GrimoireDeathOverlay death,
            TMP_FontAsset font,
            HidingWorkshopFixture fixture,
            WorkshopRoomScan scan
        )
        {
            this._viewer = viewer;
            this._room = room;
            this._combat = combat;
            this._death = death;
            this._font = font;
            this._fixture = fixture;
            this._scan = scan;
        }

        private void OnEnable()
        {
            this.TryGetComponent(out this._roomSound);
            if (this._combat)
            {
                this._combat.EncounterLost += this.Defeat;
            }
        }

        private void OnDisable()
        {
            if (this._combat)
            {
                this._combat.EncounterLost -= this.Defeat;
            }
        }

        private void Start()
        {
            QuestInteractionSource.DisableGameInteractions();
            this._hiding = new RoomHidingSession(
                this._room,
                this._fixture.Cover
                    ? new[] { this._fixture.Cover }
                    : System.Array.Empty<HidingSpot>(),
                this._font
            );
            this._hiding.UseFloor(this._fixture.PreviewFloor);
            if (this._viewer.Tracked)
            {
                this._fixture.RequireTrackedFloor();
            }
        }

        private void Update()
        {
            if (
                this._suspended
                || !Application.isEditor && !GameConfiguration.DatabaseReady
            )
            {
                return;
            }

            if (this._viewer.Tracked && !this._viewer.HasPosition)
            {
                this.HideForTracking();
                return;
            }

            if (!this.PrepareRoom())
            {
                return;
            }

            this._fixture.PlaceShadow(this._viewer.Eye);
            if (this._defeated)
            {
                this._roomSound?.Tick(this._viewer.Eye, false);
                if (this._death.Advance(Time.unscaledDeltaTime))
                {
                    this._defeated = false;
                    this._hiding.Reset();
                    this.StartEncounter();
                }

                return;
            }

            if (this._viewer.Tracked)
            {
                this._viewer.Poll(Oculus.Interaction.Input.HandFinger.Middle);
            }

            this._roomSound?.Tick(this._viewer.Eye, true);
            if (
                this._hiding.Tick(
                    this._viewer.Eye,
                    this._viewer.Left,
                    this._viewer.Right,
                    Time.deltaTime
                )
            )
            {
                this.Defeat();
            }
        }

        private void StartEncounter() =>
            this._combat?.StartEncounter(
                this._room,
                this._viewer.Eye,
                Difficulty.Normal,
                this._fixture.Cover as CurtainHidingSpot
            );

        private bool PrepareRoom()
        {
            if (!this._viewer.Tracked)
            {
                if (!this._ready)
                {
                    this._fixture.PreparePreview();
                    this._ready = true;
                    this.StartEncounter();
                }

                return true;
            }

            Transform eye = this._viewer.Eye;
            if (!eye)
            {
                return false;
            }

            MeshCollider floor = this._scan.FindFloor(this._room, eye.position);
            if (!floor)
            {
                this.HideForTracking();
                if (!this._defeated)
                {
                    this._hiding.ShowSetup(
                        eye,
                        this._scan.HasPermission
                            ? TextId.Hiding_RoomWaiting
                            : TextId.Hiding_RoomPermission
                    );
                }

                return false;
            }

            int revision = this._scan.Revision;
            if (this._placedRevision == revision)
            {
                if (!this._fixture.gameObject.activeSelf)
                {
                    this._fixture.gameObject.SetActive(true);
                    this._hiding.ClearFeedback();
                    this._combat?.SetEncounterPlaying(!this._defeated);
                }

                return true;
            }

            Vector3 moved = eye.position - this._checkedPosition;
            moved.y = 0f;
            bool retry =
                this._fixture.IsCrossingPractice
                && moved.sqrMagnitude
                    > CompactPlacementRetry * CompactPlacementRetry;
            if (this._checkedRevision != revision || retry)
            {
                this._checkedRevision = revision;
                this._checkedPosition = eye.position;
                this._combat?.ClearMonster();
                if (this._fixture.Fit(floor, eye, this._scan))
                {
                    this._placedRevision = revision;
                    this._roomSound?.SetFloor(floor);
                    this._hiding.UseFloor(floor);
                    this._hiding.Reset();
                    this._defeated = false;
                    this._death.Hide();
                    this.StartEncounter();
                    Debug.Log(GameConfiguration.Text(TextId.Hiding_RoomPlaced));
                    return true;
                }
            }

            this._hiding.ShowSetup(
                eye,
                this._fixture.IsCrossingPractice
                    ? TextId.Hiding_CrossingNoSpace
                    : TextId.Hiding_RoomNoSpace
            );
            return false;
        }

        private void HideForTracking()
        {
            if (this._fixture.gameObject.activeSelf)
            {
                this._fixture.gameObject.SetActive(false);
                this._combat?.SetEncounterPlaying(false);
                this._roomSound?.Tick(this._viewer.Eye, false);
                this._hiding.ClearFeedback();
            }
        }

        private void Defeat()
        {
            this._defeated = true;
            this._combat?.ClearMonster();
            this._hiding.ClearFeedback();
            this._death.Play(this._viewer.Eye, false);
        }

        private void OnApplicationPause(bool paused)
        {
            this._suspended = paused;
            if (paused && this._viewer.Tracked && this._hiding != null)
            {
                this.HideForTracking();
            }
            else if (!this._viewer.Tracked)
            {
                this._combat?.SetEncounterPlaying(!paused && !this._defeated);
            }
        }

        private void OnDestroy() => this._hiding?.Dispose();
    }
}
