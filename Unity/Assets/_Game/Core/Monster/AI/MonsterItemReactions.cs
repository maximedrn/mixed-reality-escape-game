using RoomGeneration.Events;
using RoomGeneration.Items;
using UnityEngine;

namespace Tohannic.Core.Monster
{
    [DisallowMultipleComponent]
    public sealed class MonsterItemReactions : MonoBehaviour
    {
        private MonsterController _monster;
        private double _slowUntil;

        public float SpeedMultiplier =>
            Time.timeAsDouble < _slowUntil ? _monster.Perception.Difficulty.SlowSpeedMultiplier : 1f;

        internal void Initialize(MonsterController monster) => _monster = monster;

        private void OnEnable() => GameEvents.Impact += OnImpact;

        private void OnDisable()
        {
            GameEvents.Impact -= OnImpact;
            _slowUntil = 0d;
        }

        private void OnImpact(ImpactEvent impact)
        {
            if (
                !_monster
                || (_monster.Brain.isActiveAndEnabled && _monster.Brain.State == MonsterState.Stunned)
                || !float.IsFinite(impact.ImpactStrength)
                || impact.ImpactStrength < 0f
                || !impact.Item
                || impact.Item.Definition is not ItemDefinition definition
                || !TouchesMonster(impact)
            )
            {
                return;
            }

            var difficulty = _monster.Perception.Difficulty;
            ImpactRule selected = null;
            foreach (ImpactRule rule in definition.ImpactRules)
            {
                if (
                    rule.Effect != ImpactEffect.None
                    && impact.ImpactStrength >= rule.MinImpactStrength * difficulty.ImpactThresholdMultiplier
                    && (
                        selected == null
                        || rule.Effect > selected.Effect
                        || (rule.Effect == selected.Effect && rule.MinImpactStrength > selected.MinImpactStrength)
                    )
                )
                {
                    selected = rule;
                }
            }

            switch (selected?.Effect)
            {
                case ImpactEffect.Reaction:
                    _monster.Brain.InterruptForImpact(0f);
                    break;
                case ImpactEffect.Slow:
                    // Keep the latest expiry so successive impacts never multiply the slowdown.
                    double slowEnd = Time.timeAsDouble + (selected.BaseDuration * difficulty.SlowDurationMultiplier);
                    _slowUntil = System.Math.Max(_slowUntil, slowEnd);
                    break;
                case ImpactEffect.Stun:
                    _monster.Brain.InterruptForImpact(selected.BaseDuration * difficulty.StunDurationMultiplier);
                    break;
            }
        }

        private bool TouchesMonster(ImpactEvent impact)
        {
            if (impact.TargetCollider)
            {
                return !impact.TargetCollider.isTrigger && impact.TargetCollider.transform.IsChildOf(transform);
            }

            return impact.Target && impact.Target.transform.IsChildOf(transform);
        }
    }
}
