namespace Project.Interface
{
    using Project.Core;
    using Project.Core.Configuration;
    using Project.Interface.Constants;
    using Project.Monster;
    using Project.Spatial.Infrastructure;
    using UnityEngine;

    /// <summary>
    /// Connects the fixed room and gameplay session to the autonomous monster.
    /// </summary>
    public sealed class MonsterSessionBridge : MonoBehaviour
    {
        [SerializeField]
        private GrimoireController _grimoire;

        [SerializeField]
        private FixedRoomAlignment _alignment;

        [SerializeField]
        private OVRCameraRig _rig;

        [SerializeField]
        private MonsterBrain _prefab;
        private MonsterBrain _monster;
        private Transform _player;
        private PlayerConditionView _condition;
        private MonsterProximityAudio _proximity;
        private PlayerCombatAudio _playerAudio;
        private int _hearts;
        private bool _playing;

        internal event System.Action EncounterLost;

        /// <summary>
        /// Assigns the dependencies and settings used by the monster session
        /// bridge.
        /// </summary>
        /// <param name="controller">The controller.</param>
        /// <param name="room">
        /// The room whose geometry or state is being processed.
        /// </param>
        /// <param name="cameraRig">The camera rig.</param>
        /// <param name="monsterPrefab">The monster prefab.</param>
        public void Configure(
            GrimoireController controller,
            FixedRoomAlignment room,
            OVRCameraRig cameraRig,
            MonsterBrain monsterPrefab
        )
        {
            this._grimoire = controller;
            this._alignment = room;
            this._rig = cameraRig;
            this._prefab = monsterPrefab;
        }

        /// <summary>
        /// Registers the component with its runtime dependencies.
        /// </summary>
        private void OnEnable()
        {
            this.TryGetComponent(out this._condition);
            this.TryGetComponent(out this._proximity);
            this.TryGetComponent(out this._playerAudio);
            if (!this._grimoire)
            {
                return;
            }

            this._grimoire.WhenSessionStarted += this.StartMonster;
            this._grimoire.WhenSessionStateChanged += this.SessionChanged;
            this._grimoire.WhenSessionReset += this.ClearMonster;
            this._grimoire.WhenSessionAbandoned += this.ClearMonster;
        }

        /// <summary>
        /// Releases the component&apos;s active subscriptions or resources.
        /// </summary>
        private void OnDisable()
        {
            if (this._grimoire)
            {
                this._grimoire.WhenSessionStarted -= this.StartMonster;
                this._grimoire.WhenSessionStateChanged -= this.SessionChanged;
                this._grimoire.WhenSessionReset -= this.ClearMonster;
                this._grimoire.WhenSessionAbandoned -= this.ClearMonster;
            }

            this.ClearMonster();
        }

        /// <summary>Starts monster.</summary>
        /// <param name="difficulty">The difficulty.</param>
        private void StartMonster(Difficulty difficulty)
        {
            if (!this._alignment || !this._alignment.IsLocalized || !this._rig)
            {
                this.ClearMonster();
                return;
            }

            Transform room = this._alignment.ContentTransform;
            Transform player =
                this._grimoire.ObservationTarget
                ?? (
                    Application.isEditor && Camera.main
                        ? Camera.main.transform
                        : this._rig.centerEyeAnchor
                );
            this.StartEncounter(room, player, difficulty);
        }

        /// <summary>Assigns the production actor in a standalone workshop.</summary>
        public void ConfigureWorkshop(MonsterBrain prefab) =>
            this._prefab = prefab;

        internal void StartEncounter(
            Transform room,
            Transform player,
            Difficulty difficulty,
            CurtainHidingSpot inspection = null
        )
        {
            this.ClearMonster();
            this._hearts = GameConfiguration.Integer(
                SettingId.Monster_Combat_HitsToKill
            );
            if (
                !room
                || !player
                || !this._prefab
                || !DifficultyProfile.AllowsMonster((int)difficulty)
            )
            {
                return;
            }

            this._player = player;
            MonsterRoomContacts.Bind(room);
            Physics.SyncTransforms();
            MonsterNavigation navigation = MonsterNavMeshBuilder.Build(room);
            if (navigation == null || navigation.MainRegion.Count == 0)
            {
                Debug.LogError(
                    GameConfiguration.Text(TextId.Monster_NoWalkableSpace)
                );
                return;
            }

            Vector3 head = room.InverseTransformPoint(player.position);
            Vector3 look = room.InverseTransformDirection(player.forward);
            look.y = 0;
            Vector3 spawn = navigation.MainRegion[0];
            float best = float.NegativeInfinity;
            foreach (Vector3 candidate in navigation.MainRegion)
            {
                Vector3 delta = candidate - head;
                delta.y = 0f;
                float score =
                    delta.magnitude
                    - (
                        GameConfiguration.Float(
                            SettingId.Monster_Spawn_DistanceWeight
                        ) * Vector3.Dot(delta.normalized, look.normalized)
                    );
                if (score <= best)
                {
                    continue;
                }

                best = score;
                spawn = candidate;
            }

            Vector3 approach = default;
            bool demonstrates =
                inspection
                && ChooseInspectionSpawn(
                    navigation,
                    room,
                    inspection,
                    head,
                    ref spawn,
                    out approach
                );
            this._monster = Instantiate(this._prefab, room, false);
            this._monster.name = MonsterSessionBridgeConstants.Monstre;
            this._monster.transform.localPosition = spawn;
            Vector3 away = demonstrates ? approach - spawn : spawn - head;
            away.y = 0f;
            this._monster.transform.localRotation =
                away.sqrMagnitude
                > GameConfiguration.Float(SettingId.Monster_Spawn_FacingEpsilon)
                    ? Quaternion.LookRotation(away)
                    : Quaternion.identity;
            this._monster.LethalHit =
                this._hearts == PlayerConditionConstants.CriticalHearts;
            this._monster.PlayerHit += this.OnHit;
            this._monster.PlayerContact += this.OnContact;
            this._monster.Initialize(
                room,
                player,
                navigation,
                DifficultyProfile.Create((int)difficulty)
            );
            if (demonstrates)
            {
                this._monster.QueueWorkshopInspection(inspection);
            }

            this.SetEncounterPlaying(true);
#if UNITY_EDITOR
            if (this._grimoire && this._grimoire.ObservationTarget)
            {
                GameObject actor = this._monster.gameObject;
                actor
                    .AddComponent<MonsterObservationOverlay>()
                    .Bind(this._monster);
            }
#endif
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Monster_Spawned,
                    difficulty,
                    spawn,
                    navigation.Count
                )
            );
        }

        private static bool ChooseInspectionSpawn(
            MonsterNavigation navigation,
            Transform room,
            CurtainHidingSpot inspection,
            Vector3 head,
            ref Vector3 spawn,
            out Vector3 approach
        )
        {
            approach = room.InverseTransformPoint(inspection.Approach);
            var path = new System.Collections.Generic.List<Vector3>();
            float best = float.NegativeInfinity;
            float clearance = GameConfiguration.Float(
                SettingId.Monster_Perception_Clearance_BlockingRadius
            );
            bool safePathFound = false;
            foreach (Vector3 candidate in navigation.Centers)
            {
                if (!navigation.TryPath(candidate, approach, path))
                {
                    continue;
                }

                bool clear = PathClearsPlayer(candidate, path, head, clearance);
                if (!clear && safePathFound)
                {
                    continue;
                }

                float score = Mathf.Min(
                    (candidate - head).sqrMagnitude,
                    (candidate - approach).sqrMagnitude
                );
                if (score > best || (clear && !safePathFound))
                {
                    spawn = candidate;
                    best = score;
                    safePathFound = clear;
                }
            }

            return best > float.NegativeInfinity;
        }

        private static bool PathClearsPlayer(
            Vector3 start,
            System.Collections.Generic.List<Vector3> waypoints,
            Vector3 player,
            float radius
        )
        {
            foreach (Vector3 end in waypoints)
            {
                Vector2 line = new(end.x - start.x, end.z - start.z);
                Vector2 toPlayer = new(player.x - start.x, player.z - start.z);
                float length = line.sqrMagnitude;
                float along =
                    length > 0f
                        ? Mathf.Clamp01(Vector2.Dot(line, toPlayer) / length)
                        : 0f;
                if ((toPlayer - line * along).sqrMagnitude < radius * radius)
                {
                    return false;
                }

                start = end;
            }

            return true;
        }

        /// <summary>Updates proximity feedback during play.</summary>
        private void Update()
        {
            if (
                this._proximity
                && this._monster
                && this._player
                && this._playing
            )
            {
                this._proximity.Sample(
                    this._player.position,
                    this._monster.transform.position
                );
            }
        }

        /// <summary>Updates the creature and player's feedback.</summary>
        /// <param name="state">The new session state.</param>
        private void SessionChanged(GameState state)
        {
            if (state is GameState.Ready or GameState.Won or GameState.Lost)
            {
                this.ClearMonster();
                return;
            }

            this.SetEncounterPlaying(state == GameState.Playing);
        }

        internal void SetEncounterPlaying(bool playing)
        {
            this._playing = playing && this._monster;
            if (this._monster)
            {
                this._monster.SetPlaying(this._playing);
            }

            if (!this._playing && this._proximity)
            {
                this._proximity.Silence();
            }

            this.ShowCondition(this._playing ? this._hearts : 0);
        }

        /// <summary>Plays the first-person reaction at confirmed contact.</summary>
        /// <param name="final">Whether the monster caught the player.</param>
        private void OnContact(bool final)
        {
            if (this._playerAudio && this._playing)
            {
                this._playerAudio.Hit(final);
            }
        }

        /// <summary>Applies exactly one heart for an accepted hit.</summary>
        private void OnHit()
        {
            if (!this._monster || !this._playing || this._hearts <= 0)
            {
                return;
            }

            this._hearts--;
            this._monster.LethalHit =
                this._hearts == PlayerConditionConstants.CriticalHearts;
            this.ShowCondition(this._hearts);
            Debug.Log(
                GameConfiguration.Format(TextId.Monster_PlayerHit, this._hearts)
            );
            if (this._hearts == 0)
            {
                if (this._grimoire)
                {
                    this._grimoire.FinishGame(
                        false,
                        GameConfiguration.Text(TextId.Monster_CaughtPlayer)
                    );
                }

                this.EncounterLost?.Invoke();
            }
        }

        /// <summary>Updates the injury effect on the gameplay camera.</summary>
        /// <param name="hearts">The remaining hearts.</param>
        private void ShowCondition(int hearts)
        {
            if (this._condition)
            {
                Camera view = this._player
                    ? this._player.GetComponent<Camera>()
                    : null;
                this._condition.Show(view ? view : Camera.main, hearts);
            }
        }

        /// <summary>Clears monster.</summary>
        internal void ClearMonster()
        {
            this._playing = false;
            this.ShowCondition(0);
            if (this._proximity)
            {
                this._proximity.ResetCue();
            }

            this._player = null;
            if (!this._monster)
            {
                return;
            }

            this._monster.PlayerHit -= this.OnHit;
            this._monster.PlayerContact -= this.OnContact;
            this._monster.SetPlaying(false);
            this._monster.gameObject.SetActive(false);
            Destroy(this._monster.gameObject);
            this._monster = null;
        }
    }
}
