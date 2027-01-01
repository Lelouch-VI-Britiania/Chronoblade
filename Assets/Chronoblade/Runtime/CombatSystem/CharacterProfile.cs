using UnityEngine;

namespace Chronoblade.CombatSystem
{
    [CreateAssetMenu(menuName = "Chronoblade/Playable Character")]
    public sealed class CharacterProfile : ScriptableObject
    {
        public string displayName;
        public CharacterView viewPrefab;
        public PlayerConfig controllerConfig;
        [Min(.5f)] public float height = 1.96f;
        [Min(.1f)] public float radius = .34f;
    }
}
