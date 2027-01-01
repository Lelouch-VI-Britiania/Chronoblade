using System;
using System.Collections.Generic;

namespace Chronoblade.CombatSystem
{
    public struct BurstHit
    {
        public readonly int TargetId;
        public readonly int Stacks;
        public readonly int Damage;

        public BurstHit(int targetId, int stacks, int damage)
        {
            TargetId = targetId;
            Stacks = stacks;
            Damage = damage;
        }
    }

    // Stop-time lag belongs to one stop instance. Burst happens once, before motion
    // resumes, and never writes new stacks or hit rewards.
    public sealed class LagBoard
    {
        private readonly Dictionary<int, int> stacks = new Dictionary<int, int>();
        private readonly int maxStacks;
        private readonly int damagePerStack;
        private bool released = true;

        public bool Active { get; private set; }
        public int StopSerial { get; private set; }

        public LagBoard(int maxStacks, int damagePerStack)
        {
            if (maxStacks <= 0) throw new ArgumentOutOfRangeException(nameof(maxStacks));
            if (damagePerStack <= 0) throw new ArgumentOutOfRangeException(nameof(damagePerStack));
            this.maxStacks = maxStacks;
            this.damagePerStack = damagePerStack;
        }

        public void Begin()
        {
            stacks.Clear();
            Active = true;
            released = false;
            StopSerial++;
        }

        public int StacksOn(int targetId)
        {
            return stacks.TryGetValue(targetId, out int value) ? value : 0;
        }

        public bool TryStack(int targetId, bool frozen, bool immune, bool alive)
        {
            if (!Active || released || !frozen || immune || !alive) return false;
            int next = Math.Min(maxStacks, StacksOn(targetId) + 1);
            stacks[targetId] = next;
            return true;
        }

        public BurstHit[] Release(Func<int, bool> stillAlive)
        {
            if (stillAlive == null) throw new ArgumentNullException(nameof(stillAlive));
            if (!Active || released)
                return Array.Empty<BurstHit>();

            released = true;
            Active = false;
            var bursts = new List<BurstHit>(stacks.Count);
            foreach (KeyValuePair<int, int> pair in stacks)
            {
                if (pair.Value <= 0 || !stillAlive(pair.Key)) continue;
                bursts.Add(new BurstHit(pair.Key, pair.Value, pair.Value * damagePerStack));
            }

            stacks.Clear();
            return bursts.ToArray();
        }

        public void Discard()
        {
            stacks.Clear();
            Active = false;
            released = true;
        }
    }
}
