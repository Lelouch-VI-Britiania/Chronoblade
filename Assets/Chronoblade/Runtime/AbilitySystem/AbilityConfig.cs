using UnityEngine;

namespace Chronoblade.AbilitySystem
{
    [CreateAssetMenu(menuName = "Chronoblade/Ability Config")]
    public sealed class AbilityConfig : ScriptableObject
    {
        [Tooltip("Sand, stop cost, lag stacks and refill values. Runtime state is never stored here.")]
        public AbilityTuning tuning = new AbilityTuning();

        private void OnValidate()
        {
            if (tuning == null || !tuning.Valid)
                Debug.LogError("检查时砂上限、停时消耗、伤害倍率和时滞层数。", this);
        }
    }
}
