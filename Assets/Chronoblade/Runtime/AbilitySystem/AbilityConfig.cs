using UnityEngine;

namespace Chronoblade.AbilitySystem
{
    [CreateAssetMenu(menuName = "Chronoblade/Ability Config")]
    public sealed class AbilityConfig : ScriptableObject
    {
        [Tooltip("Sand, stop, rewind and haste values. Runtime state is never stored here.")]
        public AbilityTuning tuning = new AbilityTuning();

        private void OnValidate()
        {
            if (tuning == null || !tuning.Valid)
                Debug.LogError("检查时砂、停时、回溯和加速的配置。", this);
        }
    }
}
