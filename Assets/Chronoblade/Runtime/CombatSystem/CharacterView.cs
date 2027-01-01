using UnityEngine;

namespace Chronoblade.CombatSystem
{
    // A skin owns its hierarchy. An Animator-backed character can implement this same
    // contract without knowing about input, physics, the level, or another skin's joints.
    public abstract class CharacterView : MonoBehaviour
    {
        public abstract void Present(PlayerMachine machine, float planarSpeed, float deltaSeconds);
    }
}
