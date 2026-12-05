using System;
using System.IO;
using RoomGeneration;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace EnvironmentSandbox
{
    internal sealed class RoomSandbox : MonoBehaviour
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const string RoomFile = "rectangle.json";
        private readonly ProceduralGenerator generator = new();
        private EnvironmentSpawner spawner;
        private SandboxFps player;
        private GameObject lightingRoot;
        private Light daylight;
        private Color originalDaylightColor;
        private float originalDaylightIntensity;
        private string roomName;
        private string loadError;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) Install(SceneManager.GetSceneAt(i));
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Install(scene);

        private static void Install(Scene scene)
        {
            if (!scene.isLoaded || scene.path != ScenePath) return;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out RoomSandbox _)) return;

            var sandbox = new GameObject("Environment Sandbox");
            SceneManager.MoveGameObjectToScene(sandbox, scene);
            sandbox.AddComponent<RoomSandbox>();
        }

        private void Awake()
        {
            var playerObject = new GameObject("Sandbox Player");
            playerObject.transform.SetParent(transform, false);
            player = playerObject.AddComponent<SandboxFps>();
            Camera camera = null;
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                if (root.CompareTag("MainCamera") && root.TryGetComponent(out Camera sceneCamera))
                    camera = sceneCamera;
                if (root.TryGetComponent(out Light light) && light.type == LightType.Directional)
                    daylight = light;
            }
            if (!camera)
            {
                var fallback = new GameObject("Sandbox Camera");
                fallback.AddComponent<AudioListener>();
                camera = fallback.AddComponent<Camera>();
            }
            player.Configure(camera);
            if (daylight)
            {
                originalDaylightColor = daylight.color;
                originalDaylightIntensity = daylight.intensity;
                daylight.color = Database.Preview.DaylightColor;
                daylight.intensity = Database.Preview.DaylightIntensity;
            }
            spawner = new EnvironmentSpawner(transform);
            LoadRoom();
        }

        private void Update()
        {
            if (Keyboard.current?.f1Key.wasPressedThisFrame == true) LoadRoom();
        }

        private void LoadRoom()
        {
            RoomData room;
            try
            {
                room = RoomLoader.Load(Path.Combine(Application.streamingAssetsPath, "Rooms", RoomFile));
                spawner.Spawn(generator.Generate(room));
            }
            catch (Exception error) when (error is IOException or FormatException or RoomValidationException)
            {
                loadError = error.Message;
                Debug.LogError(loadError, this);
                return;
            }

            roomName = room.Name;
            loadError = null;
            Vector3 center = (room.Floor.Contour[0] + room.Floor.Contour[2]) * 0.5f;
            Vector3 forward = room.Floor.Contour[0] - room.Floor.Contour[3];
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            player.ResetPose((room.PlayerStart ?? center) + Vector3.up * Database.Preview.SpawnLift, yaw);
            SetPreviewLighting(room, center);
        }

        private void SetPreviewLighting(RoomData room, Vector3 center)
        {
            if (lightingRoot)
            {
                lightingRoot.SetActive(false);
                Destroy(lightingRoot);
            }

            lightingRoot = new GameObject("Preview Lights");
            lightingRoot.transform.SetParent(transform, false);
            foreach (WallData wall in room.Walls)
            {
                Vector3 normal = Vector3.Cross((wall.End - wall.Start).normalized, Vector3.up);
                if (Vector3.Dot(normal, center - wall.Start) < 0) normal = -normal;
                var lamp = new GameObject("Wall Light").AddComponent<Light>();
                lamp.transform.SetParent(lightingRoot.transform, false);
                lamp.transform.localPosition = Vector3.Lerp(wall.Start, wall.End, Database.Preview.WallLightOffset)
                    + normal * Database.Preview.WallLightInset + Vector3.up * (wall.Height * Database.Preview.WallLightHeight);
                lamp.type = LightType.Point;
                lamp.range = Database.Preview.WallLightRange;
                lamp.intensity = Database.Preview.WallLightIntensity;
                lamp.color = Database.Preview.WallLightColor;
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(14, 14, Screen.width - 28, 110));
            GUILayout.Label(roomName ?? "Room unavailable");
            GUILayout.Label("Click to look   •   WASD / ZQSD / arrows to move   •   Esc to release   •   F1 regenerate");
            if (!string.IsNullOrEmpty(loadError)) GUILayout.Label(loadError);
            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            if (daylight)
            {
                daylight.color = originalDaylightColor;
                daylight.intensity = originalDaylightIntensity;
            }
            spawner?.Clear();
        }
    }
}
