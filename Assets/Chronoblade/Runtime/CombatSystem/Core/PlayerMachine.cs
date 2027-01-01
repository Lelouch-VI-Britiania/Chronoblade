using System;
using System.Collections.Generic;

namespace Chronoblade.CombatSystem
{
    public enum PlayerCommand { Dodge, Vertical, Light, Jump, Dash, Pull }
    public enum Contact { None, Floor, Ceiling }

    public interface IPlayerBody
    {
        Contact Move(PlayerAction action, float travel, float vertical);
        bool Sweep(PlayerAction action, AttackSpec attack);
        PullRefusal BeginPull();
        void AdvancePull(float elapsed, float duration);
        void EndPull();
    }

    // The input clock and simulation use the same unscaled time origin. Rendering can skip
    // frames without skipping a press, an active interval or the opening of a cancel window.
    public sealed class PlayerMachine
    {
        public const int Frequency = 120;
        private const float Dt = 1f / Frequency;
        private readonly PlayerTuning data;
        private readonly IPlayerBody body;
        private readonly List<Press> pending = new List<Press>(8);
        private double origin;
        private long tick;
        private float actionTime;
        private bool grounded;
        private bool connected;
        private float verticalSpeed;
        private float hitstunLeft;

        private struct Press
        {
            public PlayerCommand Command;
            public double Time;
        }

        public PlayerAction State { get; private set; }
        public float Elapsed => actionTime;
        public AttackSpec Attack => data.Attack(State);
        public bool CanChain =>
            (Attack != null && Elapsed >= Attack.chainStart && Elapsed < Attack.chainEnd &&
             (State != PlayerAction.Launcher || connected)) ||
            (State == PlayerAction.Pull && Elapsed >= data.pullChainStart && Elapsed < data.pullChainEnd);
        public bool CanDodge => !Stunned && (IsFree || (Attack != null && Elapsed >= Attack.dodgeFrom) ||
                                (State == PlayerAction.Pull && Elapsed >= data.pullDodgeFrom));
        public PullRefusal LastPull { get; private set; }
        public event Action<PullRefusal> PullResolved;
        public bool Invulnerable => State == PlayerAction.Dodge &&
            Elapsed >= data.invulnerableFrom && Elapsed < data.invulnerableUntil;
        public int Health { get; private set; }
        public int AttackSerial { get; private set; }
        public int BufferedCount => pending.Count;
        public bool Stunned => hitstunLeft > 0;
        public float HitstunLeft => hitstunLeft;
        public float VerticalSpeed => verticalSpeed;
        public bool Grounded => grounded;
        public float ActionScale { get; private set; } = 1f;
        public float MoveScale { get; private set; } = 1f;
        public float IncomingScale { get; private set; } = 1f;
        public event Action<PlayerAction> Entered;
        private bool IsFree => !Stunned && (State == PlayerAction.Grounded || State == PlayerAction.Airborne);

        public PlayerMachine(PlayerTuning data, IPlayerBody body, double startTime = 0, bool onFloor = true)
        {
            if (data == null || !data.Valid) throw new ArgumentException("Invalid player tuning", nameof(data));
            this.data = data;
            this.body = body ?? throw new ArgumentNullException(nameof(body));
            origin = startTime;
            grounded = onFloor;
            State = onFloor ? PlayerAction.Grounded : PlayerAction.Airborne;
            Health = data.maxHealth;
        }

        public void Enqueue(PlayerCommand command, double time)
        {
            pending.Add(new Press { Command = command, Time = time });
        }

        public void ResyncClock(double now)
        {
            pending.Clear();
            origin = now;
            tick = 0;
            if (State == PlayerAction.Pull)
            {
                body.EndPull();
                State = grounded ? PlayerAction.Grounded : PlayerAction.Airborne;
                actionTime = 0;
            }
        }

        public void SetTempo(float actionScale, float moveScale, float incomingScale)
        {
            if (!(actionScale > 0) || !(moveScale > 0) || !(incomingScale > 0) ||
                float.IsInfinity(actionScale) || float.IsInfinity(moveScale) || float.IsInfinity(incomingScale))
                throw new ArgumentOutOfRangeException(nameof(actionScale));
            ActionScale = actionScale;
            MoveScale = moveScale;
            IncomingScale = incomingScale;
        }

        public bool TryTakeDamage(int amount)
        {
            if (Invulnerable || amount <= 0 || Health == 0) return false;
            int taken = IncomingScale == 1f ? amount : Math.Max(1, (int)Math.Round(amount * IncomingScale));
            Health = Math.Max(0, Health - taken);
            hitstunLeft = data.hitstun;
            if (Attack != null)
                Enter(grounded ? PlayerAction.Grounded : PlayerAction.Airborne);
            return true;
        }

        public bool TryRestore(int health, float vertical, bool onFloor)
        {
            if (Health <= 0 || health <= 0) return false;
            pending.Clear();
            Health = Math.Min(health, data.maxHealth);
            verticalSpeed = vertical;
            grounded = onFloor;
            hitstunLeft = 0;
            Enter(onFloor ? PlayerAction.Grounded : PlayerAction.Airborne);
            return true;
        }

        public void AdvanceTo(double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now)) throw new ArgumentOutOfRangeException(nameof(now));
            long end = (long)Math.Floor((now - origin) * Frequency + 1e-7);
            while (tick < end)
            {
                tick++;
                ConsumeInput(origin + tick / (double)Frequency);
                SimulateStep();
            }
        }

        private void ConsumeInput(double now)
        {
            if (!Stunned)
            {
                for (int i = pending.Count - 1; i >= 0; i--)
                    if (now - pending[i].Time > Math.Max(Dt, data.inputBuffer) + 1e-8)
                        pending.RemoveAt(i);
            }

            // Earliest executable press wins. A defensive cancel takes precedence, even
            // when a previous attack is still waiting. Never spend future timestamped input.
            int best = -1;
            for (int i = 0; i < pending.Count; i++)
            {
                Press press = pending[i];
                if (press.Time > now + 1e-8 || !Allowed(press.Command)) continue;
                if (best < 0 || Preferred(press, pending[best])) best = i;
            }
            if (best < 0) return;
            Press selected = pending[best];
            pending.RemoveAt(best);
            if (selected.Command == PlayerCommand.Dodge)
                for (int i = pending.Count - 1; i >= 0; i--)
                    if (pending[i].Time <= selected.Time) pending.RemoveAt(i);
            Execute(selected.Command);
        }

        private static bool Preferred(Press a, Press b)
        {
            if (a.Command == PlayerCommand.Dodge || b.Command == PlayerCommand.Dodge || a.Time == b.Time)
                return a.Command < b.Command;
            return a.Time < b.Time;
        }

        private bool Allowed(PlayerCommand command)
        {
            switch (command)
            {
                case PlayerCommand.Dodge: return CanDodge;
                case PlayerCommand.Dash: return IsFree;
                case PlayerCommand.Jump:
                    return State == PlayerAction.Grounded || (State == PlayerAction.Launcher && CanChain);
                case PlayerCommand.Vertical:
                    return IsFree || (CanChain && State != PlayerAction.Launcher && State != PlayerAction.Impact);
                case PlayerCommand.Light:
                    return IsFree || (CanChain && (State == PlayerAction.Ground1 || State == PlayerAction.Ground2 ||
                                                   State == PlayerAction.Air1 || State == PlayerAction.Air2 ||
                                                   State == PlayerAction.Pull));
                case PlayerCommand.Pull: return State == PlayerAction.Grounded;
                default: return false;
            }
        }

        private void Execute(PlayerCommand command)
        {
            switch (command)
            {
                case PlayerCommand.Jump:
                    grounded = false;
                    verticalSpeed = data.jumpSpeed;
                    Enter(PlayerAction.Airborne);
                    break;
                case PlayerCommand.Dodge:
                    ReleasePull();
                    Enter(PlayerAction.Dodge);
                    break;
                case PlayerCommand.Dash: Enter(PlayerAction.Dash); break;
                case PlayerCommand.Vertical:
                    ReleasePull();
                    Enter(grounded ? PlayerAction.Launcher : PlayerAction.Plunge);
                    break;
                case PlayerCommand.Pull:
                    LastPull = body.BeginPull();
                    PullResolved?.Invoke(LastPull);
                    if (LastPull == PullRefusal.None) Enter(PlayerAction.Pull);
                    break;
                case PlayerCommand.Light:
                    ReleasePull();
                    if (IsFree || State == PlayerAction.Pull) Enter(grounded ? PlayerAction.Ground1 : PlayerAction.Air1);
                    else if (State == PlayerAction.Ground1) Enter(PlayerAction.Ground2);
                    else if (State == PlayerAction.Ground2) Enter(PlayerAction.Ground3);
                    else if (State == PlayerAction.Air1) Enter(PlayerAction.Air2);
                    else Enter(PlayerAction.Air3);
                    break;
            }
        }

        private void Enter(PlayerAction state)
        {
            State = state;
            actionTime = 0;
            connected = false;
            if (data.Attack(state) != null) AttackSerial++;
            Entered?.Invoke(state);
        }

        private void SimulateStep()
        {
            AttackSpec attack = Attack;
            float start = Elapsed;
            float step = Dt * (attack != null ? ActionScale : 1f);
            float end = start + step;
            float travel = 0;
            if (Stunned && State != PlayerAction.Dodge && State != PlayerAction.Dash) travel = 0;
            else if (IsFree) travel = data.moveSpeed * MoveScale * Dt;
            else if (State == PlayerAction.Dodge) travel = data.dodgeSpeed * MoveScale * Dt;
            else if (State == PlayerAction.Dash) travel = data.dashSpeed * MoveScale * Dt;
            else if (State == PlayerAction.Pull) travel = 0;
            else if (attack != null && start < attack.hitEnd)
                travel = attack.stepDistance * (Math.Min(end, attack.hitEnd) - start) / attack.hitEnd;

            verticalSpeed = grounded ? -2f : verticalSpeed - data.gravity * Dt;
            bool airStrike = State == PlayerAction.Air1 || State == PlayerAction.Air2 || State == PlayerAction.Air3;
            if (airStrike) verticalSpeed = Math.Max(verticalSpeed, -data.airFallLimit);
            if (State == PlayerAction.Plunge) verticalSpeed = -data.plungeSpeed;

            Contact contact = body.Move(State, travel, verticalSpeed * Dt);
            if (!grounded && contact == Contact.Floor)
            {
                // A buffered aerial finisher must not accidentally become a new launcher.
                double landingTime = origin + tick / (double)Frequency;
                for (int i = pending.Count - 1; i >= 0; i--)
                    if (pending[i].Command == PlayerCommand.Vertical && pending[i].Time <= landingTime)
                        pending.RemoveAt(i);
            }
            grounded = contact == Contact.Floor;
            if (contact != Contact.None) verticalSpeed = 0;
            if (!Stunned && attack != null && start < attack.hitEnd && end > attack.hitStart)
                connected |= body.Sweep(State, attack);
            if (State == PlayerAction.Pull)
                body.AdvancePull(end, data.pullDuration);

            if (hitstunLeft > 0) hitstunLeft = Math.Max(0, hitstunLeft - Dt);
            actionTime = end;
            if (grounded && State == PlayerAction.Plunge)
                Enter(PlayerAction.Impact);
            else if ((grounded && airStrike) || (attack != null && Elapsed >= attack.duration) ||
                     (State == PlayerAction.Dodge && Elapsed >= data.dodgeDuration) ||
                     (State == PlayerAction.Dash && Elapsed >= data.dashDuration) ||
                     (State == PlayerAction.Pull && Elapsed >= data.pullDuration) ||
                     (IsFree && grounded != (State == PlayerAction.Grounded)))
            {
                ReleasePull();
                Enter(grounded ? PlayerAction.Grounded : PlayerAction.Airborne);
            }
        }

        private void ReleasePull()
        {
            if (State == PlayerAction.Pull) body.EndPull();
        }
    }
}
