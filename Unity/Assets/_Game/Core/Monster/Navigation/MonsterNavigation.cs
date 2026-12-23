using System.Collections.Generic;
using RoomGeneration.Items;
using RoomGeneration.Items.Interactions;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Tohannic.Core.Monster
{
    internal sealed class MonsterNavigation
    {
        private const float StartTolerance = 0.25f;
        private const float GoalTolerance = 0.12f;
        private const float HeightTolerance = 0.17f;

        private readonly List<int> _corridor = new();
        private readonly List<int> _probeCorridor = new();
        private readonly List<NavMeshGraph.Portal> _portals = new();
        private readonly List<Vector3> _path = new();

        private MonsterNavigation(NavMeshGraph graph) => Graph = graph;

        public NavMeshGraph Graph { get; }
        public IReadOnlyList<int> Corridor => _corridor;
        public IReadOnlyList<Vector3> Path => _path;

        public static MonsterNavigation Bake(Scene scene, float radius, float height)
        {
            Physics.SyncTransforms();
            var sources = new List<NavMeshBuildSource>();
            NavMeshBuilder.CollectSources(
                null,
                Physics.AllLayers,
                NavMeshCollectGeometry.PhysicsColliders,
                0,
                new List<NavMeshBuildMarkup>(),
                sources
            );

            sources.RemoveAll(source => !IsFixedCollider(source.component, scene));
            if (sources.Count == 0)
            {
                return null;
            }

            var bounds = ((Collider)sources[0].component).bounds;
            foreach (NavMeshBuildSource source in sources)
            {
                bounds.Encapsulate(((Collider)source.component).bounds);
            }

            bounds.Expand(1f);
            var settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = radius;
            settings.agentHeight = height;
            settings.agentClimb = 0.1f;
            settings.agentSlope = 40f;
            settings.minRegionArea = 0f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.06f;

            // Anchor the tile grid at the room bounds to keep this room inside a single tile.
            Vector3 origin = bounds.min;
            var localBounds = new Bounds(bounds.center - origin, bounds.size);
            NavMeshData data = NavMeshBuilder.BuildNavMeshData(
                settings,
                sources,
                localBounds,
                origin,
                Quaternion.identity
            );
            if (!data)
            {
                return null;
            }

            // Registration is only needed to read the triangulation. Searches use the room graph.
            NavMeshDataInstance instance = NavMesh.AddNavMeshData(data);
            try
            {
                var graph = new NavMeshGraph(NavMesh.CalculateTriangulation());
                return graph.Triangles.Count == 0 ? null : new MonsterNavigation(graph);
            }
            finally
            {
                instance.Remove();
                Object.Destroy(data);
            }
        }

        public bool TryProjectReachable(Vector3 start, Vector3 candidate, out Vector3 destination)
        {
            destination = default;
            if (
                !Graph.TryProject(start, StartTolerance, HeightTolerance, out int from, out _)
                || !Graph.TryProject(candidate, GoalTolerance, HeightTolerance, out int to, out Vector3 projected)
                || !AStar.TryFind(Graph, from, to, _probeCorridor)
            )
            {
                return false;
            }

            destination = projected;
            return true;
        }

        public bool TryFindPath(Vector3 start, Vector3 goal)
        {
            _corridor.Clear();
            _path.Clear();
            _portals.Clear();
            if (
                !Graph.TryProject(start, StartTolerance, HeightTolerance, out int from, out Vector3 projectedStart)
                || !Graph.TryProject(goal, GoalTolerance, HeightTolerance, out int to, out Vector3 projectedGoal)
                || !AStar.TryFind(Graph, from, to, _corridor)
            )
            {
                return false;
            }

            for (int i = 1; i < _corridor.Count; i++)
            {
                foreach (NavMeshGraph.Link link in Graph.Triangles[_corridor[i - 1]].Links)
                {
                    if (link.Neighbor == _corridor[i])
                    {
                        _portals.Add(link.Portal);
                        break;
                    }
                }
            }

            Funnel.Build(projectedStart, projectedGoal, _portals, _path);
            return true;
        }

        private static bool IsFixedCollider(Component component, Scene scene)
        {
            if (
                component is not Collider collider
                || collider is CharacterController
                || collider.gameObject.scene != scene
                || !collider.enabled
                || collider.isTrigger
                || collider.attachedRigidbody
            )
            {
                return false;
            }

            var item = collider.GetComponentInParent<ItemInstance>();
            if (!item)
            {
                return true;
            }

            if (item.Definition?.Capabilities.HasFlag(ItemCapabilities.Grabbable) == true)
            {
                return false;
            }

            foreach (InteractionPoint point in item.GetComponentsInChildren<InteractionPoint>())
            {
                if (
                    point.Primitive != InteractionPrimitive.Press
                    && point.IsConfigured
                    && collider.transform.IsChildOf(point.Target)
                )
                {
                    return false;
                }
            }

            return true;
        }
    }
}
