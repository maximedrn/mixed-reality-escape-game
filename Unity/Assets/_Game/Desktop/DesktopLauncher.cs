using System.IO;
using RoomGeneration;
using RoomGeneration.Items.Interactions;
using Tohannic.Core.Monster;
using Tohannic.Desktop.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tohannic.Desktop
{
    public static class DesktopLauncher
    {
        public static void Initialize(DifficultyProfile monsterDifficulty)
        {
            RoomGeometry room = RoomJsonSource.Load(Path.Combine(Application.streamingAssetsPath, "room.json"));
            EnvironmentLighting.ConfigureDesktop();
            EnvironmentGenerator.Generate(room, desktopLighting: true);
            InteractionDemo.Create(room.Spawn + new Vector3(1.7f, 0f, 2.7f));

            GameObject player = new GameObject("Player");
            player.transform.position = room.Spawn + (Vector3.up * 0.05f);

            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, controller.height / 2f, 0f);
            controller.stepOffset = 0.3f;

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.6f, 0f);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.fieldOfView = 75f;
            cameraObject.AddComponent<AudioListener>();
            player.AddComponent<FPSController>();
            player.AddComponent<DesktopItemController>();

            MonsterController monster = MonsterController.Create(
                SceneManager.GetActiveScene(),
                room.Spawn + Vector3.right,
                player.transform,
                cameraObject.transform,
                controller,
                monsterDifficulty
            );
            if (monster)
            {
                var visualPrefab = Resources.Load<GameObject>("MonsterVisual");
                if (visualPrefab)
                {
                    Transform visual = Object.Instantiate(visualPrefab, monster.transform, false).transform;
                    // The imported rig faces +Z. Its feet are 0.4997 units below its pivot.
                    const float visualScale = 2.15f;
                    visual.localScale = Vector3.one * visualScale;
                    visual.localPosition = Vector3.up * (0.4997f * visualScale);
                }
                else
                {
                    Debug.LogError("Missing Resources/MonsterVisual.prefab.");
                }

                cameraObject.AddComponent<DesktopMonsterCommand>().Initialize(monster);
            }
        }
    }
}
