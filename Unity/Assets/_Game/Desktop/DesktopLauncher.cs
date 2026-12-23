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
            EnvironmentGenerator.Generate(room);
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
                cameraObject.AddComponent<DesktopMonsterCommand>().Initialize(monster);
            }
        }
    }
}
