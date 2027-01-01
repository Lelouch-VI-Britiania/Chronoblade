using System;
using System.Collections.Generic;

namespace Chronoblade.AbilitySystem
{
    public enum AbilityReject
    {
        None,
        AlreadyStopped,
        CoolingDown,
        InsufficientSand
    }

    // Owns sand, stop spend and refill rules. Combat reports confirmed events; this
    // ledger never reads collision counts or writes health.
    public sealed class AbilityLedger
    {
        private readonly HashSet<string> rewardedHits = new HashSet<string>();
        private readonly Dictionary<int, int> attackSand = new Dictionary<int, int>();
        private readonly HashSet<int> dodgeThreats = new HashSet<int>();
        private readonly HashSet<int> raisedRanks = new HashSet<int>();
        private readonly HashSet<int> brokenAnchors = new HashSet<int>();
        private float drainCarry;

        public AbilityTuning Tuning { get; }
        public int Sand { get; private set; }
        public bool StopActive { get; private set; }
        public float CooldownWait { get; private set; }
        public AbilityReject LastReject { get; private set; }
        public bool StopReady => !StopActive && CooldownWait <= 0f;
        public float OutgoingDamageScale => StopActive ? Tuning.stopDamageScale : 1f;

        public event Action SandChanged;

        public AbilityLedger(AbilityTuning tuning)
        {
            if (tuning == null || !tuning.Valid)
                throw new ArgumentException("Invalid ability tuning", nameof(tuning));
            Tuning = tuning;
            Sand = tuning.sandStart;
        }

        public void ResetEncounter()
        {
            Sand = Tuning.sandStart;
            StopActive = false;
            CooldownWait = 0f;
            LastReject = AbilityReject.None;
            rewardedHits.Clear();
            attackSand.Clear();
            dodgeThreats.Clear();
            raisedRanks.Clear();
            brokenAnchors.Clear();
            drainCarry = 0f;
            SandChanged?.Invoke();
        }

        public bool TryBeginStop()
        {
            if (StopActive)
            {
                LastReject = AbilityReject.AlreadyStopped;
                return false;
            }

            if (CooldownWait > 0f)
            {
                LastReject = AbilityReject.CoolingDown;
                return false;
            }

            if (Sand < Tuning.stopCost)
            {
                LastReject = AbilityReject.InsufficientSand;
                return false;
            }

            Sand -= Tuning.stopCost;
            StopActive = true;
            LastReject = AbilityReject.None;
            SandChanged?.Invoke();
            return true;
        }

        public void RefundFailedStop()
        {
            if (!StopActive) return;
            StopActive = false;
            Sand = Math.Min(Tuning.sandCap, Sand + Tuning.stopCost);
            SandChanged?.Invoke();
        }

        public void NotifyStopEnded()
        {
            if (!StopActive) return;
            StopActive = false;
            CooldownWait = Tuning.stopCooldown;
        }

        public bool TrySpend(int cost)
        {
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost));
            if (Sand < cost)
            {
                LastReject = AbilityReject.InsufficientSand;
                return false;
            }

            if (cost == 0) return true;
            Sand -= cost;
            LastReject = AbilityReject.None;
            SandChanged?.Invoke();
            return true;
        }

        public bool Drain(float perSecond, float realDelta)
        {
            if (perSecond < 0f || realDelta < 0f || float.IsNaN(realDelta) || float.IsInfinity(realDelta))
                throw new ArgumentOutOfRangeException(nameof(realDelta));
            drainCarry += perSecond * realDelta;
            int spend = (int)drainCarry;
            if (spend <= 0) return Sand > 0 || perSecond <= 0f;
            drainCarry -= spend;
            if (Sand < spend)
            {
                Sand = 0;
                SandChanged?.Invoke();
                return false;
            }

            Sand -= spend;
            SandChanged?.Invoke();
            return Sand > 0;
        }

        public void Advance(float realDelta)
        {
            if (realDelta < 0f || float.IsNaN(realDelta) || float.IsInfinity(realDelta))
                throw new ArgumentOutOfRangeException(nameof(realDelta));
            if (!StopActive)
                CooldownWait = Math.Max(0f, CooldownWait - realDelta);
        }

        public int GrantHit(int attackSerial, int targetId)
        {
            if (attackSerial <= 0) return 0;
            if (!rewardedHits.Add(attackSerial + ":" + targetId)) return 0;

            attackSand.TryGetValue(attackSerial, out int already);
            int room = Tuning.hitSandPerAttack - already;
            if (room <= 0) return 0;
            int gain = Math.Min(Tuning.hitSand, room);
            attackSand[attackSerial] = already + gain;
            return AddSand(gain);
        }

        public int GrantPerfectDodge(int threatId)
        {
            if (!dodgeThreats.Add(threatId)) return 0;
            return AddSand(Tuning.perfectDodgeSand);
        }

        public int GrantRankUp(int rank)
        {
            if (rank <= 0 || !raisedRanks.Add(rank)) return 0;
            return AddSand(Tuning.rankUpSand);
        }

        public int GrantAnchorBroken(int anchorId)
        {
            if (!brokenAnchors.Add(anchorId)) return 0;
            return AddSand(Tuning.anchorSand);
        }

        private int AddSand(int amount)
        {
            if (amount <= 0) return 0;
            int before = Sand;
            Sand = Math.Min(Tuning.sandCap, Sand + amount);
            int gained = Sand - before;
            if (gained > 0) SandChanged?.Invoke();
            return gained;
        }
    }
}
