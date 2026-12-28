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
        private float _health;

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
            this.ClearMonster();
            this._health = 1f;
            this._grimoire.SetPlayerVitals(this._health, null);
            if (!DifficultyProfile.AllowsMonster((int)difficulty))
            {
                return;
            }

            if (
                !this._alignment
                || !this._alignment.IsLocalized
                || !this._prefab
                || !this._rig
            )
            {
                return;
            }

            Transform room = this._alignment.ContentTransform;
            Transform player =
                Application.isEditor && Camera.main
                    ? Camera.main.transform
                    : this._rig.centerEyeAnchor;
            MonsterRoomContacts.Bind(room);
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

            this._monster = Instantiate(this._prefab, room, false);
            this._monster.name = MonsterSessionBridgeConstants.Monstre;
            this._monster.transform.localPosition = spawn;
            Vector3 away = spawn - head;
            away.y = 0f;
            this._monster.transform.localRotation =
                away.sqrMagnitude
                > GameConfiguration.Float(SettingId.Monster_Spawn_FacingEpsilon)
                    ? Quaternion.LookRotation(away)
                    : Quaternion.identity;
            this._monster.LethalHit =
                this._health
                <= GameConfiguration.Float(SettingId.Monster_Combat_Damage);
            this._monster.PlayerHit += this.OnHit;
            this._monster.StateChanged += this.OnState;
            this._monster.Initialize(
                room,
                player,
                navigation,
                DifficultyProfile.Create((int)difficulty)
            );
            this._grimoire.SetPlayerVitals(this._health, this._monster.Threat);
            Debug.Log(
                GameConfiguration.Format(
                    TextId.Monster_Spawned,
                    difficulty,
                    spawn,
                    navigation.Count
                )
            );
        }

        /// <summary>Computes session changed.</summary>
        /// <param name="state">The state.</param>
        private void SessionChanged(GameState state)
        {
            if (this._monster)
            {
                this._monster.SetPlaying(state == GameState.Playing);
            }

            if (state is GameState.Ready or GameState.Won or GameState.Lost)
            {
                this.ClearMonster();
            }
        }

        /// <summary>Handles hit.</summary>
        private void OnHit()
        {
            if (this._grimoire.State != GameState.Playing)
            {
                return;
            }

            float maxInput =
                this._health
                - GameConfiguration.Float(SettingId.Monster_Combat_Damage);
            this._health = Mathf.Max(0f, maxInput);
            this._monster.LethalHit =
                this._health
                <= GameConfiguration.Float(SettingId.Monster_Combat_Damage);
            this._grimoire.SetPlayerVitals(
                this._health,
                this._monster ? this._monster.Threat : null
            );
            Debug.Log(
                GameConfiguration.Format(TextId.Monster_PlayerHit, this._health)
            );
            if (this._health <= 0f)
            {
                this._grimoire.FinishGame(
                    false,
                    GameConfiguration.Text(TextId.Monster_CaughtPlayer)
                );
            }
        }

        /// <summary>Handles state.</summary>
        /// <param name="state">The state.</param>
        private void OnState(MonsterState state)
        {
            if (this._monster)
            {
                this._grimoire.SetPlayerVitals(
                    this._health,
                    this._monster.Threat
                );
            }
        }

        /// <summary>Clears monster.</summary>
        private void ClearMonster()
        {
            if (!this._monster)
            {
                return;
            }

            this._monster.PlayerHit -= this.OnHit;
            this._monster.StateChanged -= this.OnState;
            this._monster.SetPlaying(false);
            this._monster.gameObject.SetActive(false);
            Destroy(this._monster.gameObject);
            this._monster = null;
        }
    }
}
