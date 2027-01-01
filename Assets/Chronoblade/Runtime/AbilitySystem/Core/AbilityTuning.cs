using System;

namespace Chronoblade.AbilitySystem
{
    // Trial values from the GDD. Sand costs stay documented here, but this card
    // does not spend sand because main has no sand ledger.
    [Serializable]
    public sealed class AbilityTuning
    {
        public float hasteSeconds = 4f;
        public float hasteCooldown = 7f;
        public float hasteActionScale = 1.25f;
        public float hasteMoveScale = 1.25f;
        public float hasteDamageTaken = 1.3f;
        public float rewindCooldown = 10f;
        public float rewindLookback = 2.5f;
        public float rewindMinLookback = 2f;
        public int rewindSandCost = 30;
        public int hasteSandCost = 25;

        public bool Valid =>
            hasteSeconds > 0 && hasteCooldown >= 0 &&
            hasteActionScale > 0 && hasteMoveScale > 0 && hasteDamageTaken > 0 &&
            rewindCooldown >= 0 && rewindLookback > 0 &&
            rewindMinLookback > 0 && rewindMinLookback <= rewindLookback &&
            rewindSandCost >= 0 && hasteSandCost >= 0;
    }
}
