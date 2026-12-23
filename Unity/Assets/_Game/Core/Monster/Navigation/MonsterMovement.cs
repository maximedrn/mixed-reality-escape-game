using System.Collections.Generic;
using UnityEngine;

namespace Tohannic.Core.Monster
{
    internal sealed class MonsterMovement
    {
        private const float ArrivalDistance = 0.015f;
        private const float StallTimeout = 0.75f;

        private readonly CharacterController _body;
        private int _waypoint;
        private float _bestDistance;
        private float _stalledTime;

        public MonsterMovement(CharacterController body) => _body = body;

        public void Begin()
        {
            _waypoint = 0;
            ResetProgress();
        }

        public MonsterController.MoveStatus Follow(
            IReadOnlyList<Vector3> path,
            float speed,
            float turnSpeed,
            float deltaTime
        )
        {
            Vector3 position = _body.transform.position;
            while (
                _waypoint < path.Count && (path[_waypoint] - position).sqrMagnitude <= ArrivalDistance * ArrivalDistance
            )
            {
                _waypoint++;
                ResetProgress();
            }

            if (_waypoint == path.Count)
            {
                return MonsterController.MoveStatus.Arrived;
            }

            Vector3 offset = path[_waypoint] - position;
            float distance = offset.magnitude;
            if (distance < _bestDistance - 0.002f)
            {
                _bestDistance = distance;
                _stalledTime = 0f;
            }
            else
            {
                _stalledTime += deltaTime;
                if (_stalledTime >= StallTimeout)
                {
                    return MonsterController.MoveStatus.Blocked;
                }
            }

            TurnTowards(offset, turnSpeed, deltaTime);
            _body.Move(Vector3.ClampMagnitude(offset, speed * deltaTime));
            return MonsterController.MoveStatus.Moving;
        }

        public void TurnTowards(Vector3 direction, float turnSpeed, float deltaTime)
        {
            Vector3 heading = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (heading.sqrMagnitude > 0.0001f)
            {
                _body.transform.rotation = Quaternion.RotateTowards(
                    _body.transform.rotation,
                    Quaternion.LookRotation(heading),
                    turnSpeed * deltaTime
                );
            }
        }

        private void ResetProgress()
        {
            _bestDistance = float.PositiveInfinity;
            _stalledTime = 0f;
        }
    }
}
