using System;

namespace Chronoblade.CombatSystem
{
    public enum StyleGrade { D, C, B, A, S, SSS }

    public enum TimeStance { Stop, Rewind, Haste }

    // Trial values from the GDD. Runtime score never writes back into this data.
    [Serializable]
    public sealed class StyleTuning
    {
        public int scoreMin = 0;
        public int scoreMax = 100;
        public int floorC = 15;
        public int floorB = 30;
        public int floorA = 50;
        public int floorS = 70;
        public int floorSss = 90;
        public int recentWindow = 4;
        public int unseenGain = 6;
        public int seenGain = 2;
        public int repeatPenalty = 3;
        public int noHitEvery = 5;
        public int noHitBonus = 5;
        public int perfectDodgeGain = 8;
        public int stanceGain = 4;
        public int burstGain = 8;
        public int hurtPenalty = 15;
        public float idleGrace = 3f;
        public float decayPerSecond = 5f;

        public static StyleTuning Trial => new StyleTuning();

        public bool Valid =>
            scoreMin == 0 && scoreMax > scoreMin &&
            0 < floorC && floorC < floorB && floorB < floorA &&
            floorA < floorS && floorS < floorSss && floorSss <= scoreMax &&
            recentWindow > 0 && unseenGain > 0 && seenGain >= 0 && repeatPenalty >= 0 &&
            noHitEvery > 0 && noHitBonus >= 0 && perfectDodgeGain >= 0 &&
            stanceGain >= 0 && burstGain >= 0 && hurtPenalty >= 0 &&
            idleGrace >= 0 && decayPerSecond >= 0;

        public int Floor(StyleGrade grade)
        {
            switch (grade)
            {
                case StyleGrade.C: return floorC;
                case StyleGrade.B: return floorB;
                case StyleGrade.A: return floorA;
                case StyleGrade.S: return floorS;
                case StyleGrade.SSS: return floorSss;
                default: return scoreMin;
            }
        }

        public StyleGrade GradeFor(int score)
        {
            if (score >= floorSss) return StyleGrade.SSS;
            if (score >= floorS) return StyleGrade.S;
            if (score >= floorA) return StyleGrade.A;
            if (score >= floorB) return StyleGrade.B;
            if (score >= floorC) return StyleGrade.C;
            return StyleGrade.D;
        }
    }
}
