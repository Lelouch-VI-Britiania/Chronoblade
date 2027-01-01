using UnityEngine;

namespace Chronoblade.AbilitySystem
{
    [CreateAssetMenu(menuName = "Chronoblade/Ability Config")]
    public sealed class AbilityConfig : ScriptableObject
    {
        public AbilityTuning tuning = new AbilityTuning();

        private void OnValidate()
        {
            if (tuning == null || !tuning.Valid)
                Debug.LogError("检查加速时长、倍率、承伤和回溯回看窗口。", this);
        }
    }
}
