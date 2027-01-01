using System;

namespace Chronoblade.CombatSystem
{
    // Encounter score used only to raise ranks for sand refunds. No HUD is owned here.
    public sealed class StyleRank
    {
        private static readonly int[] Floors = { 0, 15, 30, 50, 70, 90 };
        private readonly int[] recent = new int[4];
        private int recentCount;
        private int lastMove = int.MinValue;
        private int unhurtHits;
        private float idle;
        private float decayCarry;
        private bool stopNoted;

        public int Score { get; private set; }
        public int HighestRank { get; private set; }
        public event Action<int> RankRaised;

        public void Reset()
        {
            Score = 0;
            HighestRank = 0;
            recentCount = 0;
            lastMove = int.MinValue;
            unhurtHits = 0;
            idle = 0f;
            decayCarry = 0f;
            stopNoted = false;
            Array.Clear(recent, 0, recent.Length);
        }

        public void NoteHit(int moveId)
        {
            int gain;
            if (moveId == lastMove) gain = -3;
            else if (SeenRecently(moveId)) gain = 2;
            else gain = 6;
            Remember(moveId);
            lastMove = moveId;
            unhurtHits++;
            if (unhurtHits % 5 == 0) gain += 5;
            idle = 0f;
            decayCarry = 0f;
            Apply(gain);
        }

        public void NotePerfectDodge()
        {
            idle = 0f;
            decayCarry = 0f;
            Apply(8);
        }

        public void NoteStopUsed()
        {
            if (stopNoted) return;
            stopNoted = true;
            Apply(4);
        }

        public void NoteBurst()
        {
            idle = 0f;
            decayCarry = 0f;
            Apply(8);
        }

        public void NoteHurt()
        {
            unhurtHits = 0;
            Apply(-15);
        }

        public void Advance(float realDelta)
        {
            if (realDelta < 0f || float.IsNaN(realDelta) || float.IsInfinity(realDelta))
                throw new ArgumentOutOfRangeException(nameof(realDelta));
            float previous = idle;
            idle += realDelta;
            if (idle <= 3f || Score <= 0) return;
            float started = Math.Max(0f, previous - 3f);
            float ended = idle - 3f;
            decayCarry += (ended - started) * 5f;
            int drop = (int)Math.Floor(decayCarry + 1e-4f);
            if (drop <= 0) return;
            decayCarry -= drop;
            Apply(-drop);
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
            Score = Math.Max(0, Math.Min(100, Score + delta));
            int rank = RankFor(Score);
            while (HighestRank < rank)
            {
                HighestRank++;
                RankRaised?.Invoke(HighestRank);
            }
        }

        private static int RankFor(int score)
        {
            int rank = 0;
            for (int i = 1; i < Floors.Length; i++)
                if (score >= Floors[i]) rank = i;
            return rank;
        }
    }
}
