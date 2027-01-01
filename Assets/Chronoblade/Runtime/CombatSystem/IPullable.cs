using UnityEngine;

namespace Chronoblade.CombatSystem
{
    // Combat bodies the player may try to reel in. Anchored street guards and a
    // later boss report Anchored so the pull refuses instead of moving them.
    public interface IPullable
    {
        bool Alive { get; }
        bool Anchored { get; }
        bool Boss { get; }
        bool Airborne { get; }
        Vector3 PullPosition { get; }
        void BeginPull();
        void MovePull(Vector3 world);
        void EndPull();
    }
}
