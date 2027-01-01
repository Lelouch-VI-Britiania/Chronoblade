using UnityEngine;

namespace Chronoblade.CombatSystem
{
    [CreateAssetMenu(menuName = "Chronoblade/Player Config")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [Tooltip("Timing in seconds. Hit end must precede chaining and dodge cancellation.")]
        public PlayerTuning tuning = new PlayerTuning();

        private void OnValidate()
        {
            if (tuning == null || !tuning.Valid)
                Debug.LogError("检查动作时长、无敌区间、判定结束与取消窗口的先后关系。", this);
        }
    }
}
