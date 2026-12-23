using RoomGeneration.Events;
using UnityEngine;

namespace Tohannic.Core.Monster
{
    [DisallowMultipleComponent]
    public sealed class MonsterCombat : MonoBehaviour
    {
        private MonsterPerception _perception;
        private CharacterController _body;
        private GameObject _player;
        private Collider _playerBody;
        private double _nextAttackAt;

        public bool HasCapturedPlayer => GameEvents.HasCapturedPlayer(_player);
        internal bool HasPendingImpact { get; private set; }

        internal void Initialize(
            MonsterPerception perception,
            CharacterController body,
            Transform player,
            Collider playerBody
        )
        {
            _perception = perception;
            _body = body;
            _player = player.gameObject;
            _playerBody = playerBody;
        }

        internal bool TryBeginAttack(double now)
        {
            if (
                !isActiveAndEnabled
                || HasCapturedPlayer
                || HasPendingImpact
                || now < _nextAttackAt
                || !_perception.HasConfirmedAttackSight()
                || !CanPhysicallyHit()
            )
            {
                return false;
            }

            HasPendingImpact = true;
            _nextAttackAt = now + _perception.Difficulty.AttackCooldown;
            return true;
        }

        internal void CancelAttack() => HasPendingImpact = false;

        // The temporary timer calls this at the same point where an animation event will.
        internal void ApplyAttackImpact()
        {
            if (!HasPendingImpact)
            {
                return;
            }

            HasPendingImpact = false;
            if (HasCapturedPlayer || !CanPhysicallyHit())
            {
                return;
            }

            GameEvents.EmitPlayerCaptured(_player);
        }

        private void OnDisable() => CancelAttack();

        private bool CanPhysicallyHit()
        {
            if (
                !_player
                || !_playerBody
                || !_playerBody.enabled
                || _playerBody.isTrigger
                || !_playerBody.gameObject.activeInHierarchy
            )
            {
                return false;
            }

            Vector3 origin = transform.TransformPoint(_body.center);
            Vector3 toPlayer = _playerBody.bounds.center - origin;
            if (Vector3.Dot(transform.forward, toPlayer) <= 0f)
            {
                return false;
            }

            var ray = new Ray(origin, toPlayer);
            if (!_playerBody.Raycast(ray, out RaycastHit contact, _perception.Difficulty.AttackRange))
            {
                return false;
            }

            foreach (
                RaycastHit hit in Physics.RaycastAll(
                    ray,
                    contact.distance,
                    Physics.AllLayers,
                    QueryTriggerInteraction.Ignore
                )
            )
            {
                Transform obstruction = hit.collider.transform;
                if (!obstruction.IsChildOf(transform) && !obstruction.IsChildOf(_player.transform))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
