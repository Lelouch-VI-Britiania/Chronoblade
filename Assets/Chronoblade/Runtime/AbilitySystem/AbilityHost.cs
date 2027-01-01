using Chronoblade.CombatSystem;
using Chronoblade.RewindSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chronoblade.AbilitySystem
{
    [DefaultExecutionOrder(-30)]
    [RequireComponent(typeof(PlayerController))]
    [DisallowMultipleComponent]
    public sealed class AbilityHost : MonoBehaviour
    {
        [SerializeField] private AbilityConfig config;

        private readonly RewindBoard board = new RewindBoard();
        private PlayerController player;
        private PlayerRewindActor self;
        private LandingProbe landing;
        private StanceGate gate;
        private AbilityTuning tuning;
        private IStopBridge stop;
        private bool rewindHeld;
        private float rewindHurtUntil;
        private string notice = "";
        private float noticeUntil;

        public bool HasteActive => gate != null && gate.Haste.Active;
        public float HasteRemaining => gate == null ? 0f : gate.Haste.Remaining;
        public float HasteWait => gate == null ? 0f : gate.Haste.Wait;
        public float RewindWait => gate == null ? 0f : gate.Rewind.Wait;
        public bool RewindReady => gate != null && gate.Rewind.Ready;
        public string Notice => Time.unscaledTime < noticeUntil ? notice : "";
        public RewindBoard Board => board;
        public AbilityTuning Tuning => tuning;
        public System.Func<int, bool> SpendSand;
        public System.Action Rewound;

        private void OnEnable()
        {
            player = GetComponent<PlayerController>();
            tuning = config != null && config.tuning != null && config.tuning.Valid
                ? config.tuning : new AbilityTuning();
            gate = new StanceGate(new HasteClock(tuning.hasteSeconds, tuning.hasteCooldown),
                                  new RewindClock(tuning.rewindCooldown));
        }

        private void OnDisable()
        {
            player?.SetTempo(1f, 1f, 1f);
        }

        public void ResetEncounter(int encounterId, int timelineId)
        {
            EnsureBound();
            board.SetScope(encounterId, timelineId);
            self?.BumpGeneration();
        }

        public bool TryBeginStopFromBridge()
        {
            if (stop == null) stop = FindStopBridge();
            if (stop == null || gate == null) return false;
            bool started = gate.TryBeginStop(() => stop.StopReady, stop.TryBeginStop);
            if (!started) Flash("停时未就绪");
            ApplyTempo();
            return started;
        }

        public bool ToggleHaste()
        {
            if (gate == null) return false;
            if (!gate.Haste.Active && SpendSand != null && !SpendSand(tuning.hasteSandCost))
            {
                Flash("时砂不足");
                return false;
            }

            bool changed = gate.TryToggleHaste(() => stop?.ReleaseStop());
            if (!changed)
            {
                Flash("加速冷却");
                return false;
            }
            Flash(gate.Haste.Active ? "加速" : "加速结束");
            ApplyTempo();
            return true;
        }

        public bool TryRewind()
        {
            EnsureBound();
            if (player?.Machine == null) return false;
            if (!gate.Rewind.Ready)
            {
                Flash("回溯冷却");
                return false;
            }

            double now = Time.unscaledTimeAsDouble;
            RewindPlan plan = board.PlanPlayerRestore(now, player.Machine.Health, tuning.rewindLookback,
                                                      tuning.rewindMinLookback, landing);
            if (!plan.Accepted)
            {
                Flash(RefuseText(plan.Reason));
                return false;
            }

            if (SpendSand != null && !SpendSand(tuning.rewindSandCost))
            {
                Flash("时砂不足");
                return false;
            }

            if (!board.CommitPlayerRestore(plan))
            {
                Flash("回溯拒绝");
                return false;
            }

            gate.Rewind.CommitSuccess();
            rewindHurtUntil = Time.unscaledTime + tuning.rewindHurtSeconds;
            Flash("回溯");
            Rewound?.Invoke();
            return true;
        }

        private void Update()
        {
            if (player == null || player.Machine == null || gate == null) return;
            EnsureBound();
            stop ??= FindStopBridge();
            gate.SyncStop(stop != null && stop.Stopped);
            if (stop != null) board.SetScope(stop.EncounterId, stop.TimelineId);

            gate.Advance(Time.unscaledDeltaTime);

            if (ReadRewindPress()) TryRewind();
            if (ReadHastePress()) ToggleHaste();
            ApplyTempo();
        }

        private void LateUpdate()
        {
            if (player == null || player.Machine == null) return;
            EnsureBound();
            RegisterMarkedActors();
            board.Advance(Time.unscaledTimeAsDouble);
        }

        private void EnsureBound()
        {
            if (player == null) player = GetComponent<PlayerController>();
            if (player == null || player.Machine == null || self != null) return;
            self = new PlayerRewindActor(player);
            board.Register(self, true);
            float radius = player.Character != null ? player.Character.radius : .34f;
            float height = player.Character != null ? player.Character.height : 1.96f;
            landing = new LandingProbe(transform, radius, height);
        }

        private void RegisterMarkedActors()
        {
            MarkedRewindActor[] marks = FindObjectsByType<MarkedRewindActor>(FindObjectsSortMode.None);
            for (int i = 0; i < marks.Length; i++)
            {
                if (marks[i] == null || !marks[i].CanRecord) continue;
                board.Register(marks[i]);
            }
        }

        private void ApplyTempo()
        {
            if (player == null) return;
            float incoming = gate.Haste.Active ? tuning.hasteDamageTaken : 1f;
            if (Time.unscaledTime < rewindHurtUntil) incoming *= tuning.rewindHurtScale;
            if (gate.Haste.Active)
                player.SetTempo(tuning.hasteActionScale, tuning.hasteMoveScale, incoming);
            else
                player.SetTempo(1f, 1f, incoming);
        }

        private bool ReadRewindPress()
        {
            bool pressed = Keyboard.current?.rKey.wasPressedThisFrame == true;
            if (Gamepad.current != null)
            {
                bool down = Gamepad.current.leftTrigger.ReadValue() >= .55f;
                pressed |= down && !rewindHeld;
                rewindHeld = down;
            }
            return pressed;
        }

        private static bool ReadHastePress() =>
            Keyboard.current?.fKey.wasPressedThisFrame == true ||
            Gamepad.current?.rightShoulder.wasPressedThisFrame == true;

        private static IStopBridge FindStopBridge()
        {
            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < behaviours.Length; i++)
                if (behaviours[i] is IStopBridge bridge) return bridge;
            return null;
        }

        private void Flash(string text)
        {
            notice = text;
            noticeUntil = Time.unscaledTime + 1.4f;
        }

        private static string RefuseText(RewindRefuse reason)
        {
            switch (reason)
            {
                case RewindRefuse.Dead: return "无法复活";
                case RewindRefuse.HistoryShort: return "历史不足";
                case RewindRefuse.NoSafePoint: return "落点被占";
                case RewindRefuse.EncounterChanged: return "战点已变";
                default: return "回溯拒绝";
            }
        }
    }
}
