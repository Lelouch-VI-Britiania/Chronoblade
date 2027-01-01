using System;

namespace Chronoblade.AbilitySystem
{
    // Trial values. Runtime sand, cooldown and stance state live on the ledger and clocks.
    [Serializable]
    public sealed class AbilityTuning
    {
        public int sandCap = 100;
        public int sandStart = 60;
        public int stopCost = 15;
        public float stopDrainPerSecond = 20f;
        public float stopSeconds = 2.4f;
        public float stopCooldown = 5.5f;
        public float stopDamageScale = 0.60f;
        public int hitSand = 3;
        public int hitSandPerAttack = 6;
        public int perfectDodgeSand = 12;
        public int rankUpSand = 8;
        public int anchorSand = 25;
        public int maxLagStacks = 5;
        public int burstPerStack = 7;
        public int anchorHealth = 28;
        public float hasteSeconds = 4f;
        public float hasteCooldown = 7f;
        public float hasteActionScale = 1.35f;
        public float hasteMoveScale = 1.35f;
        public float hasteDamageTaken = 1.25f;
        public float hasteDrainPerSecond = 10f;
        public float rewindCooldown = 6f;
        public float rewindLookback = 2.5f;
        public float rewindMinLookback = 2f;
        public float rewindHurtSeconds = 1f;
        public float rewindHurtScale = 1.3f;
        public int rewindSandCost = 30;
        public int hasteSandCost = 10;

        public static AbilityTuning Trial => new AbilityTuning();

        public bool Valid =>
            sandCap > 0 && sandStart >= 0 && sandStart <= sandCap &&
            stopCost > 0 && stopCost <= sandCap &&
            stopDrainPerSecond >= 0 && !float.IsInfinity(stopDrainPerSecond) &&
            stopSeconds > 0 && !float.IsInfinity(stopSeconds) &&
            stopCooldown >= 0 && !float.IsInfinity(stopCooldown) &&
            stopDamageScale > 0 && stopDamageScale <= 1 && !float.IsInfinity(stopDamageScale) &&
            hitSand > 0 && hitSandPerAttack >= hitSand &&
            perfectDodgeSand > 0 && rankUpSand > 0 && anchorSand > 0 &&
            maxLagStacks > 0 && burstPerStack > 0 && anchorHealth > 0 &&
            hasteSeconds > 0 && hasteCooldown >= 0 &&
            hasteActionScale > 0 && hasteMoveScale > 0 && hasteDamageTaken > 0 &&
            hasteDrainPerSecond >= 0 && !float.IsInfinity(hasteDrainPerSecond) &&
            rewindCooldown >= 0 && rewindLookback > 0 &&
            rewindMinLookback > 0 && rewindMinLookback <= rewindLookback &&
            rewindHurtSeconds >= 0 && rewindHurtScale >= 1 &&
            rewindSandCost >= 0 && hasteSandCost >= 0;
    }
}
