using System;

namespace Chronoblade.CombatSystem
{
    public static class CombatMath
    {
        public static int ScaleDamage(int damage, float scale)
        {
            if (damage <= 0) return 0;
            if (scale <= 0f || float.IsNaN(scale) || float.IsInfinity(scale))
                throw new ArgumentOutOfRangeException(nameof(scale));
            if (Math.Abs(scale - 1f) < 0.0001f) return damage;
            int hundredths = (int)Math.Round(scale * 100f, MidpointRounding.AwayFromZero);
            return Math.Max(1, (damage * hundredths + 50) / 100);
        }
    }
}
