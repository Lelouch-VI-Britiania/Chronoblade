using UnityEngine;

namespace Chronoblade.CombatSystem
{
    [CreateAssetMenu(menuName = "Chronoblade/Style Rank")]
    public sealed class StyleConfig : ScriptableObject
    {
        public StyleTuning tuning = new StyleTuning();

        private void OnValidate()
        {
            if (tuning == null || !tuning.Valid)
                Debug.LogError("检查风格评分的档位下限、去重窗口与衰减。", this);
        }
    }
}
