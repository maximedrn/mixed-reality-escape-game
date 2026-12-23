using Tohannic.Core.Monster;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tohannic.Desktop.Player
{
    internal sealed class DesktopMonsterCommand : MonoBehaviour
    {
        private MonsterController _monster;

        public void Initialize(MonsterController monster) => _monster = monster;

        private void Update()
        {
            if (
                !_monster
                || _monster.Brain.isActiveAndEnabled
                || Cursor.lockState != CursorLockMode.Locked
                || Keyboard.current?.gKey.wasPressedThisFrame != true
            )
            {
                return;
            }

            if (
                Physics.Raycast(
                    transform.position,
                    transform.forward,
                    out RaycastHit hit,
                    30f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                )
            )
            {
                _monster.SetDestination(hit.point);
            }
        }
    }
}
