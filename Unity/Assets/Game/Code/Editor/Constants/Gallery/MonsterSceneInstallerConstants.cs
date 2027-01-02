namespace Project.Editor.Constants
{
    /// <summary>Technical literals owned by MonsterSceneInstaller.</summary>
    internal static class MonsterSceneInstallerConstants
    {
        /// <summary>Bundled cue for proximity feedback.</summary>
        internal const string ProximityCueAsset =
            "Assets/Game/Art/Audio/Monster/Vocals/MonsterAlert.wav";

        /// <summary>
        /// Anisotropic filtering level for the monster's textures.
        /// </summary>
        internal const int TextureAnisotropy = 4;

        /// <summary>Remote test triangle coordinate.</summary>
        internal const int ValidationRemoteCoordinate = 4;

        /// <summary>Fourth indexed test vertex.</summary>
        internal const int ValidationFourthVertex = 4;

        /// <summary>Sixth indexed test vertex.</summary>
        internal const int ValidationSixthVertex = 6;

        /// <summary>Value used by MonsterSceneInstaller.Model.</summary>
        internal const string ModelsMonsterMonsterFbx =
            "/Monster/Models/Monster.fbx";

        /// <summary>Animation-only overrides for the original model.</summary>
        internal const string Performance =
            "/Monster/Animation/Clips/MonsterPerformance.fbx";

        /// <summary>Four variants directed for the right arm.</summary>
        internal const string Attacks =
            "/Monster/Animation/Clips/MonsterAttacks.fbx";

        /// <summary>Five movements for articulated scenery.</summary>
        internal const string Openings =
            "/Monster/Animation/Clips/MonsterOpenings.fbx";

        /// <summary>Value used by MonsterSceneInstaller.Prefab.</summary>
        internal const string MonsterMonsterPrefab = "/Monster/Monster.prefab";

        /// <summary>Looping animation in the directed library.</summary>
        internal const string Idle = "idle";

        /// <summary>Looping animation in the directed library.</summary>
        internal const string LimpWalk = "limp_walk";

        /// <summary>Looping animation in the directed library.</summary>
        internal const string DoorWalk = "door_walk";

        /// <summary>Looping animation in the directed library.</summary>
        internal const string Stunned = "stunned";

        /// <summary>
        /// Value used by MonsterSceneInstaller.InstallCurrent.
        /// </summary>
        internal const string MenuItemTohannicRoomsInstallMonster =
            "Tohannic/Rooms/Install Monster";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const string Value = "|";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const string AnimationsMonsterMonsterAnimatorController =
            "/Monster/Animation/Clips/MonsterAnimator.controller";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const string Monster = "Monster";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const string BaseLayerIdle = "Base Layer.idle";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabValue = .5f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabValue2 = 1.3f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabValue3 = 1.5f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabScale = 2.85f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabScale2 = .01f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabScale3 = 2.08f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const string LeftToeBase = "LeftToeBase";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const string LeftFoot = "LeftFoot";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabLocalRotation = 180f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const int PreparePrefabValue4 = 2;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabSetLODsArgument1 = .46f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabFadeTransitionWidth = .15f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const string PerceptionEyes = "Perception eyes";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabLocalPosition = 2.17f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabLocalPosition2 = .86f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabLocalPosition3 = .13f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabMaxDistance = 8f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabVolume = .9f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabMaxDistance2 = 7f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const float PreparePrefabVolume2 = .58f;

        /// <summary>Local volume of the positional breathing source.</summary>
        internal const float BreathSourceVolume = .34f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PreparePrefab.
        /// </summary>
        internal const string VocalsMonsterAlert = "Vocals/MonsterAlert";

        /// <summary>Sound of the creature winding up a blow.</summary>
        internal const string ChargeEffort = "Combat/ChargeEffort";

        /// <summary>First-person sound at the creature's final grip.</summary>
        internal const string BoneFracture = "Combat/BoneFracture";

        /// <summary>Prefab child that plays contact Foley.</summary>
        internal const string ContactAudioObject = "Furniture audio";

        /// <summary>Base level of furniture Foley.</summary>
        internal const float ContactAudioVolume = .64f;

        /// <summary>Foley for the palm landing on the tabletop.</summary>
        internal const string PalmOnWood = "Furniture/PalmOnWood";

        /// <summary>Foley for the start of the locker opening.</summary>
        internal const string LockerLatch = "Furniture/LockerLatch";

        /// <summary>Air cut off by a blow to the monster.</summary>
        internal const string BreathCutoff = "Vocals/Reactions/BreathCutoff";

        /// <summary>Breath drawn while recovering balance.</summary>
        internal const string StunBreath = "Vocals/Reactions/StunBreath";

        /// <summary>Breath after listening for the lost player.</summary>
        internal const string ListeningBreath =
            "Vocals/Reactions/ListeningBreath";

        /// <summary>Value used by MonsterSceneInstaller.LoadSound.</summary>
        internal const string LoadSoundFormat =
            "Assets/Game/Art/Audio/Monster/{0}.wav";

        /// <summary>
        /// Value used by MonsterSceneInstaller.LoadAudioClip.
        /// </summary>
        internal const float LoadAudioClipValue = .85f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.PrepareMaterial.
        /// </summary>
        internal const string MonsterBaseColorPng = "MonsterSkin.png";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PrepareMaterial.
        /// </summary>
        internal const string MonsterMetallicSmoothnessPng =
            "MonsterSurface.png";

        /// <summary>Tangent-space detail for pores and raised scars.</summary>
        internal const string MonsterNormalPng = "MonsterNormal.png";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PrepareMaterial.
        /// </summary>
        internal const string MaterialsMonsterMonsterBodyMat =
            "/Monster/Materials/MonsterBody.mat";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PrepareMaterial.
        /// </summary>
        internal const string UniversalRenderPipelineLit =
            "Universal Render Pipeline/Lit";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PrepareMaterial.
        /// </summary>
        internal const string BaseMap = "_BaseMap";

        /// <summary>URP Lit's tangent-space normal map slot.</summary>
        internal const string BumpMap = "_BumpMap";

        /// <summary>Enables sampling the normal atlas on the body.</summary>
        internal const string NormalMapKeyword = "_NORMALMAP";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PrepareMaterial.
        /// </summary>
        internal const string MetallicGlossMap = "_MetallicGlossMap";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PrepareMaterial.
        /// </summary>
        internal const string Metallic = "_Metallic";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PrepareMaterial.
        /// </summary>
        internal const string Smoothness = "_Smoothness";

        /// <summary>
        /// Value used by MonsterSceneInstaller.PrepareMaterial.
        /// </summary>
        internal const string METALLICSPECGLOSSMAP = "_METALLICSPECGLOSSMAP";

        /// <summary>
        /// Value used by MonsterSceneInstaller.ImportTexture.
        /// </summary>
        internal const string TexturesMonster = "/Monster/Textures/";

        /// <summary>
        /// Value used by MonsterSceneInstaller.ImportTexture.
        /// </summary>
        internal const int ImportTextureMaxTextureSize = 1024;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ImportTexture.
        /// </summary>
        internal const string Android = "Android";

        /// <summary>
        /// Value used by MonsterSceneInstaller.ImportTexture.
        /// </summary>
        internal const int ImportTextureCompressionQuality = 100;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const int ValidateAStarCorridorGraph = 5;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const int ValidateAStarCorridorGraph2 = 3;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const int ValidateAStarCorridorGraph3 = 7;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const int ValidateAStarCorridorGraph4 = 8;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const int ValidateAStarCorridorGraph5 = 9;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const int ValidateAStarCorridorGraph6 = 10;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const int ValidateAStarCorridorGraph7 = 11;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const int ValidateAStarCorridorGraph8 = 12;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const int ValidateAStarCorridorGraph9 = 13;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const int ValidateAStarCorridorGraph10 = 14;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const float ValidateAStarCorridorFrom = .2f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const float ValidateAStarCorridorFrom2 = .8f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const float ValidateAStarCorridorVArgument1 = 1.2f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const float ValidateAStarCorridorVArgument2 = 1.8f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateAStarCorridor.
        /// </summary>
        internal const float ValidateAStarCorridorVArgument12 = 4.2f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateSegments.
        /// </summary>
        internal const float ValidateSegmentsSamples = .025f;

        /// <summary>
        /// Value used by MonsterSceneInstaller.ValidateSegments.
        /// </summary>
        internal const float ValidateSegmentsTryProjectArgument2 = .015f;

        /// <summary>Separator for a list of imported animation clips.</summary>
        internal const string ClipListSeparator = ", ";

        /// <summary>Stores the model.</summary>
        internal const string Model =
            ArtAssetPathsConstants.Art + ModelsMonsterMonsterFbx;

        /// <summary>Stores the prefab.</summary>
        internal const string Prefab =
            ArtAssetPathsConstants.Prefabs + MonsterMonsterPrefab;

        /// <summary>Regular left-foot strikes on the stone floor.</summary>
        internal static readonly string[] FootstepClips =
        {
            "Footsteps/Stone/StonePlant",
            "Footsteps/Stone/StoneTread",
        };

        /// <summary>The right boot drags on the floor with each limp.</summary>
        internal static readonly string[] HeavyFootstepClips =
        {
            "Footsteps/Stone/StoneDrag",
            "Footsteps/Stone/StoneScrape",
        };

        /// <summary>Scuffs for the right foot turning on stone.</summary>
        internal static readonly string[] PivotClips =
        {
            "Footsteps/Pivot/PivotScuff",
            "Footsteps/Pivot/PivotDrag",
        };

        /// <summary>Short breaths with varied intensity.</summary>
        internal static readonly string[] BreathClips =
        {
            "Vocals/Breaths/Restrained",
            "Vocals/Breaths/Labored",
            "Vocals/Breaths/Rattle",
            "Vocals/Breaths/Exhausted",
        };

        /// <summary>Arm and leather sounds before the hit window.</summary>
        internal static readonly string[] AttackClips =
        {
            "Combat/HeavySwing",
            "Combat/TightSwing",
        };

        /// <summary>Forceful contact Foley for ordinary hits.</summary>
        internal static readonly string[] StrikeImpactClips =
        {
            "Combat/Impact/HeavyBlow",
            "Combat/Impact/BluntBlow",
        };

        /// <summary>First-person reactions layered with the monster impact.</summary>
        internal static readonly string[] PlayerHitClips =
        {
            "Combat/Player/HitBreath",
            "Combat/Player/HitGasp",
        };
    }
}
