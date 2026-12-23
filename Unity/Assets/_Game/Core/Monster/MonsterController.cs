using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tohannic.Core.Monster
{
    public sealed class MonsterController : MonoBehaviour
    {
        public enum MoveStatus
        {
            Idle,
            Moving,
            Arrived,
            Unreachable,
            Blocked,
        }

        private const float Radius = 0.26f;
        private const float Height = 1.65f;

        [SerializeField]
        [Min(0.1f)]
        private float _speed = 2f;

        [SerializeField]
        [Min(0f)]
        private float _turnSpeed = 360f;

        private MonsterNavigation _navigation;
        private MonsterMovement _movement;
        private MonsterItemReactions _itemReactions;
        private float? _moveSpeed;

        public MoveStatus Status { get; private set; }
        public MonsterPerception Perception { get; private set; }
        public MonsterMemory Memory { get; private set; }
        public MonsterBrain Brain { get; private set; }
        public MonsterCombat Combat { get; private set; }

        public static MonsterController Create(
            Scene scene,
            Vector3 preferredSpawn,
            Transform player,
            Transform playerPoint,
            Collider playerBody,
            DifficultyProfile difficulty
        )
        {
            if (difficulty == null)
            {
                return null;
            }

            const float bakeClearance = 0.06f;
            MonsterNavigation navigation = MonsterNavigation.Bake(scene, Radius + bakeClearance, Height);
            if (navigation == null || !navigation.Graph.TryProject(preferredSpawn, 1f, 0.2f, out _, out Vector3 spawn))
            {
                Debug.LogWarning("Monster has no navigable spawn in this room.");
                return null;
            }

            var root = new GameObject("Monster");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = spawn;
            var body = root.AddComponent<CharacterController>();
            body.radius = Radius;
            body.height = Height;
            body.center = new Vector3(0f, Height / 2f, 0f);
            body.stepOffset = 0.1f;
            body.skinWidth = 0.025f;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Capsule";
            Collider visualCollider = visual.GetComponent<Collider>();
            visualCollider.enabled = false;
            Destroy(visualCollider);
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = body.center;
            visual.transform.localScale = new Vector3(2f * Radius, Height / 2f, 2f * Radius);

            var monster = root.AddComponent<MonsterController>();
            monster._movement = new MonsterMovement(body);
            monster._navigation = navigation;

            var eye = new GameObject("Monster Eye").transform;
            eye.SetParent(root.transform, false);
            eye.localPosition = Vector3.up * (Height - 0.15f);
            monster.Perception = root.AddComponent<MonsterPerception>();
            monster.Perception.Initialize(eye, player, playerPoint, difficulty);
            monster.Memory = root.AddComponent<MonsterMemory>();
            monster.Memory.Initialize(navigation);
            monster.Combat = root.AddComponent<MonsterCombat>();
            monster.Combat.Initialize(monster.Perception, body, player, playerBody);
            monster.Brain = root.AddComponent<MonsterBrain>();
            monster.Brain.Initialize(monster, navigation);
            monster._itemReactions = root.AddComponent<MonsterItemReactions>();
            monster._itemReactions.Initialize(monster);
            return monster;
        }

        public bool SetDestination(Vector3 destination) => SetDestination(destination, null);

        internal bool SetDestination(Vector3 destination, float? speed)
        {
            if (Brain && Brain.InterruptsMovement)
            {
                return false;
            }

            if (!_navigation.TryFindPath(transform.position, destination))
            {
                Status = MoveStatus.Unreachable;
                return false;
            }

            _moveSpeed = speed;
            _movement.Begin();
            Status = MoveStatus.Moving;
            return true;
        }

        internal void StopMoving() => Status = MoveStatus.Idle;

        internal void LookAlong(Vector3 direction) => _movement.TurnTowards(direction, _turnSpeed, Time.deltaTime);

        private void Update()
        {
            if (Status == MoveStatus.Moving)
            {
                float effectiveSpeed = (_moveSpeed ?? _speed) * _itemReactions.SpeedMultiplier;
                Status = _movement.Follow(_navigation.Path, effectiveSpeed, _turnSpeed, Time.deltaTime);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_navigation == null)
            {
                return;
            }

            var triangles = _navigation.Graph.Triangles;
            Gizmos.color = new Color(0.1f, 0.8f, 1f, 0.4f);
            foreach (var triangle in triangles)
            {
                DrawTriangle(triangle, 0.025f);
            }

            Gizmos.color = new Color(1f, 0.65f, 0.1f);
            foreach (int index in _navigation.Corridor)
            {
                DrawTriangle(triangles[index], 0.045f);
            }

            Gizmos.color = Color.green;
            var path = _navigation.Path;
            Vector3 lift = Vector3.up * 0.07f;
            for (int i = 0; i < path.Count; i++)
            {
                Gizmos.DrawSphere(path[i] + lift, 0.035f);
                if (i > 0)
                {
                    Gizmos.DrawLine(path[i - 1] + lift, path[i] + lift);
                }
            }
        }

        private static void DrawTriangle(NavMeshGraph.Triangle triangle, float height)
        {
            Vector3 lift = Vector3.up * height;
            Gizmos.DrawLine(triangle.A + lift, triangle.B + lift);
            Gizmos.DrawLine(triangle.B + lift, triangle.C + lift);
            Gizmos.DrawLine(triangle.C + lift, triangle.A + lift);
        }
    }
}
