using System;

namespace Chronoblade.CombatSystem
{
    public enum PlayerAction
    {
        Grounded, Airborne, Dash, Dodge, Ground1, Ground2, Ground3, Launcher,
        Air1, Air2, Air3, Plunge, Impact, Pull
    }

    [Serializable]
    public sealed class AttackSpec
    {
        public float duration;
        public float hitStart, hitEnd;
        public float chainStart, chainEnd;
        public float dodgeFrom;
        public float stepDistance;
        public float reach = 1.25f;
        public float radius = 1.2f;
        public int damage;
        public float hitstun = 0.22f;

        public AttackSpec(float duration, float hitStart, float hitEnd, float chainStart,
                          float chainEnd, float dodgeFrom, float stepDistance, int damage)
        {
            this.duration = duration;
            this.hitStart = hitStart;
            this.hitEnd = hitEnd;
            this.chainStart = chainStart;
            this.chainEnd = chainEnd;
            this.dodgeFrom = dodgeFrom;
            this.stepDistance = stepDistance;
            this.damage = damage;
        }

        public bool Valid =>
            0 <= hitStart && hitStart < hitEnd && hitEnd <= chainStart &&
            chainStart <= chainEnd && chainEnd <= duration &&
            hitEnd <= dodgeFrom && dodgeFrom <= duration &&
            stepDistance >= 0 && reach >= 0 && radius > 0 && damage > 0 && hitstun >= 0;
    }

    // Seconds, metres and metres/second. Runtime state must never be stored in this data.
    [Serializable]
    public sealed class PlayerTuning
    {
        public float inputBuffer = 0.15f;
        public float moveSpeed = 6.2f;
        public float jumpSpeed = 10f;
        public float gravity = 25f;
        public float airFallLimit = 1.2f;
        public float plungeSpeed = 19f;
        public float dashDuration = 0.16f;
        public float dashSpeed = 20f;
        public float dodgeDuration = 0.30f;
        public float dodgeSpeed = 11f;
        public float invulnerableFrom = 0.02f;
        public float invulnerableUntil = 0.20f;
        public int maxHealth = 100;
        public float hitstun = 0.22f;
        public float pullDuration = 0.32f;
        public float pullRange = 12f;
        public float pullLand = 1.55f;
        public float pullMinDot = 0.22f;
        public float pullDodgeFrom = 0.18f;
        public float pullChainStart = 0.20f;
        public float pullChainEnd = 0.32f;

        // Duration | active | follow-up | dodge | step | damage.
        public AttackSpec ground1 = new AttackSpec(.40f, .05f, .12f, .15f, .36f, .12f, .30f, 10) { hitstun = .22f };
        public AttackSpec ground2 = new AttackSpec(.42f, .06f, .14f, .17f, .38f, .14f, .26f, 12) { hitstun = .24f };
        public AttackSpec ground3 = new AttackSpec(.52f, .09f, .20f, .26f, .46f, .20f, .34f, 18) { hitstun = .32f };
        public AttackSpec launcher = new AttackSpec(.48f, .08f, .16f, .18f, .42f, .16f, .18f, 14) { hitstun = .30f };
        public AttackSpec air1 = new AttackSpec(.36f, .05f, .12f, .14f, .33f, .12f, .10f, 9) { hitstun = .20f };
        public AttackSpec air2 = new AttackSpec(.38f, .06f, .13f, .15f, .35f, .13f, .10f, 11) { hitstun = .22f };
        public AttackSpec air3 = new AttackSpec(.46f, .08f, .17f, .21f, .42f, .17f, .10f, 16) { hitstun = .28f };
        public AttackSpec impact = new AttackSpec(.40f, 0, .09f, .40f, .40f, .12f, 0, 22)
        {
            reach = 0, radius = 2.4f, hitstun = .34f
        };

        public bool Valid =>
            inputBuffer >= 0 && moveSpeed > 0 && jumpSpeed > 0 && gravity > 0 &&
            airFallLimit > 0 && plungeSpeed > 0 && dashDuration > 0 && dashSpeed > 0 &&
            dodgeSpeed > 0 && invulnerableFrom >= 0 && invulnerableFrom < invulnerableUntil &&
            invulnerableUntil <= dodgeDuration && maxHealth > 0 && hitstun >= 0 &&
            pullDuration > 0 && pullRange > pullLand && pullLand > 0 &&
            pullMinDot >= 0 && pullMinDot < 1 &&
            pullDodgeFrom >= 0 && pullDodgeFrom <= pullDuration &&
            pullChainStart >= 0 && pullChainStart <= pullChainEnd && pullChainEnd <= pullDuration &&
            ground1?.Valid == true && ground2?.Valid == true && ground3?.Valid == true &&
            launcher?.Valid == true && air1?.Valid == true && air2?.Valid == true &&
            air3?.Valid == true && impact?.Valid == true;

        public AttackSpec Attack(PlayerAction action)
        {
            switch (action)
            {
                case PlayerAction.Ground1: return ground1;
                case PlayerAction.Ground2: return ground2;
                case PlayerAction.Ground3: return ground3;
                case PlayerAction.Launcher: return launcher;
                case PlayerAction.Air1: return air1;
                case PlayerAction.Air2: return air2;
                case PlayerAction.Air3: return air3;
                case PlayerAction.Impact: return impact;
                default: return null;
            }
        }
    }
}
