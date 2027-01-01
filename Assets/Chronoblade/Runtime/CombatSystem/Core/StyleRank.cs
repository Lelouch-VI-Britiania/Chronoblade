using System;

namespace Chronoblade.CombatSystem
{
    // Encounter style score. Live score can decay; the held grade only rises.
    // Burst and unused stances stay callable so a later card can feed them
    // without rewriting this table.
    public sealed class StyleRank
    {
        private readonly StyleTuning data;
        private readonly int[] recent;
        private readonly bool[] stanceNoted = new bool[3];
        private int recentCount;
        private int lastMove = int.MinValue;
        private int lastAttackSerial = int.MinValue;
        private int unhurtHits;
        private float idle;
        private float decayCarry;

        public StyleRank(StyleTuning tuning = null)
        {
            data = tuning ?? StyleTuning.Trial;
            if (!data.Valid) throw new ArgumentException("Invalid style tuning", nameof(tuning));
            recent = new int[data.recentWindow];
        }

        public int Score { get; private set; }
        public StyleGrade LiveGrade => data.GradeFor(Score);
        public StyleGrade HeldGrade { get; private set; }
        public int HighestRank => (int)HeldGrade;
        public int UnhurtHits => unhurtHits;
        public float Idle => idle;
        public bool LastHurt { get; private set; }
        public event Action<int> RankRaised;

        public void Reset()
        {
            Score = data.scoreMin;
            HeldGrade = StyleGrade.D;
            recentCount = 0;
            lastMove = int.MinValue;
            lastAttackSerial = int.MinValue;
            unhurtHits = 0;
            idle = 0f;
            decayCarry = 0f;
            Array.Clear(recent, 0, recent.Length);
            Array.Clear(stanceNoted, 0, stanceNoted.Length);
            LastHurt = false;
        }

        public bool NoteHit(int moveId) => NoteHit(moveId, lastAttackSerial + 1);

        public bool NoteHit(int moveId, int attackSerial)
        {
            if (attackSerial == lastAttackSerial) return false;
            lastAttackSerial = attackSerial;

            int gain;
            if (moveId == lastMove) gain = -data.repeatPenalty;
            else if (SeenRecently(moveId)) gain = data.seenGain;
            else gain = data.unseenGain;
            Remember(moveId);
            lastMove = moveId;
            unhurtHits++;
            if (unhurtHits % data.noHitEvery == 0) gain += data.noHitBonus;
            RefreshIdle();
            Apply(gain);
            return true;
        }

        public void NotePerfectDodge()
        {
            RefreshIdle();
            Apply(data.perfectDodgeGain);
        }

        public void NoteStopUsed() => NoteStance(TimeStance.Stop);

        public void NoteStance(TimeStance stance)
        {
            int index = (int)stance;
            if (index < 0 || index >= stanceNoted.Length || stanceNoted[index]) return;
            stanceNoted[index] = true;
            Apply(data.stanceGain);
        }

        public void NoteBurst()
        {
            RefreshIdle();
            Apply(data.burstGain);
        }

        public void NoteHurt()
        {
            unhurtHits = 0;
            LastHurt = true;
            Apply(-data.hurtPenalty);
        }

        public void Advance(float realDelta)
        {
            if (realDelta < 0f || float.IsNaN(realDelta) || float.IsInfinity(realDelta))
                throw new ArgumentOutOfRangeException(nameof(realDelta));
            float previous = idle;
            idle += realDelta;
            if (idle <= data.idleGrace || Score <= data.scoreMin) return;
            float started = Math.Max(0f, previous - data.idleGrace);
            float ended = idle - data.idleGrace;
            decayCarry += (ended - started) * data.decayPerSecond;
            int drop = (int)Math.Floor(decayCarry + 1e-4f);
            if (drop <= 0) return;
            decayCarry -= drop;
            Apply(-drop);
        }

        private void RefreshIdle()
        {
            idle = 0f;
            decayCarry = 0f;
        }

        private bool SeenRecently(int moveId)
        {
            for (int i = 0; i < recentCount; i++)
                if (recent[i] == moveId) return true;
            return false;
        }

        private void Remember(int moveId)
        {
            if (recentCount < recent.Length)
            {
                recent[recentCount++] = moveId;
                return;
            }

            for (int i = 1; i < recent.Length; i++)
                recent[i - 1] = recent[i];
            recent[recent.Length - 1] = moveId;
        }

        private void Apply(int delta)
        {
            if (delta == 0) return;
            Score = Math.Max(data.scoreMin, Math.Min(data.scoreMax, Score + delta));
            StyleGrade live = data.GradeFor(Score);
            while (HeldGrade < live)
            {
                HeldGrade++;
                RankRaised?.Invoke((int)HeldGrade);
            }
        }
    }
}
