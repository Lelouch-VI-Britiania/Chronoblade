using System.Collections.Generic;
using Chronoblade.AbilitySystem;
using Chronoblade.CombatSystem;
using Chronoblade.Timing;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Chronoblade.LevelTimeline
{
    [DefaultExecutionOrder(-40)]
    public sealed class DistrictRun : MonoBehaviour, IStopBridge
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Encounter[] sites;
        [SerializeField] private float exitZ = 132;
        [SerializeField] private StreetEnemy scout, guard;
        [SerializeField] private Transform barrier, exitBeacon;
        [SerializeField] private AbilityConfig abilities;
        [SerializeField] private Material anchorMaterial;
        [SerializeField] private float stopSeconds = 2.4f;
        [SerializeField] private float stopCooldown = 5.5f;
        [SerializeField] private StyleConfig style;
        private readonly List<StreetEnemy> squad = new List<StreetEnemy>();
        private readonly List<StreetAnchor> seals = new List<StreetAnchor>();
        private readonly Dictionary<int, StreetEnemy> bodies = new Dictionary<int, StreetEnemy>();
        private readonly LocalTimeDomain enemyTime = new LocalTimeDomain();
        private AbilityLedger sand;
        private LagBoard lag;
        private AbilityTuning tuning;
        private AbilityHost host;
        private int nextAnchorId = 1;
        private int encounterSerial;
        private float refuseUntil;
        private readonly List<RewindHunter> hunters = new List<RewindHunter>();
        private DualLineEncounter dual;
        private AnchorWarden boss;
        private bool sliceOpen;
        private readonly LockCandidate[] lockBodies = new LockCandidate[24];
        private readonly Transform[] lockMarks = new Transform[24];
        private int lockCount;
        private float lockNoticeUntil;
        private string lockNotice = "";
        public PlayerController Player => player;
        public StreetRoute Route { get; private set; }
        public IReadOnlyList<StreetEnemy> Squad => squad;
        public StyleRank Rank { get; private set; }
        public AbilityHost Abilities => host;
        public int Alive { get; private set; }
        public int Kills { get; private set; }
        public bool Stopped => enemyTime.IsStopped;
        public bool StopReady => sand != null && sand.StopReady;
        public float StopRemaining => (float)enemyTime.StopRemaining;
        public float StopWait => sand == null ? 0 : sand.CooldownWait;
        public int Sand => sand == null ? 0 : sand.Sand;
        public int SandCap => tuning == null ? 100 : tuning.sandCap;
        public int StopCost => tuning == null ? 15 : tuning.stopCost;
        public bool SandShort => sand != null && !sand.StopActive && sand.Sand < sand.Tuning.stopCost;
        public bool StopRefused => Time.unscaledTime < refuseUntil;
        public int LastBurstTargets { get; private set; }
        public float BurstFlashUntil { get; private set; }
        public string LastRankNote { get; private set; } = "";
        public float RankNoteUntil { get; private set; }
        public int EncounterId => encounterSerial;
        public int TimelineId => 0;
        public string LockNotice => Time.unscaledTime < lockNoticeUntil ? lockNotice : "";
        public AnchorWarden Boss => boss;

        private void Awake()
        {
            tuning = CopyTuning(abilities != null && abilities.tuning != null && abilities.tuning.Valid
                ? abilities.tuning
                : AbilityTuning.Trial);
            if (stopSeconds > 0) tuning.stopSeconds = stopSeconds;
            if (stopCooldown >= 0) tuning.stopCooldown = stopCooldown;
            sand = new AbilityLedger(tuning);
            lag = new LagBoard(tuning.maxLagStacks, tuning.burstPerStack);
            StyleTuning styleTuning = style != null && style.tuning != null && style.tuning.Valid
                ? style.tuning
                : StyleTuning.Trial;
            Rank = new StyleRank(styleTuning);
            Rank.RankRaised += OnRankRaised;
            Route = new StreetRoute(sites, exitZ);
            exitBeacon.position = Vector3.forward * exitZ;
            host = player != null ? player.GetComponent<AbilityHost>() : null;
            if (host != null)
            {
                host.SpendSand = cost => sand.TrySpend(cost);
                host.Rewound += OnRewound;
            }
            LoadEncounter();
        }

        private void OnEnable()
        {
            if (player == null) return;
            player.HitLanded += OnHitLanded;
            player.Harmed += OnHarmed;
        }

        private void OnDisable()
        {
            if (player == null) return;
            player.HitLanded -= OnHitLanded;
            player.Harmed -= OnHarmed;
            if (host != null) host.Rewound -= OnRewound;
        }

        public bool TryBeginStop()
        {
            if (enemyTime.IsStopped || sand == null) return false;
            if (!sand.TryBeginStop())
            {
                refuseUntil = Time.unscaledTime + 1.1f;
                return false;
            }

            if (!enemyTime.TryStop(tuning.stopSeconds))
            {
                sand.RefundFailedStop();
                return false;
            }

            lag.Begin();
            Rank.NoteStopUsed();
            Note("停时");
            return true;
        }

        public void ReleaseStop()
        {
            if (!enemyTime.IsStopped) return;
            Detonate();
            enemyTime.Resume();
            sand.NotifyStopEnded();
        }

        private void LoadEncounter()
        {
            if (enemyTime.IsStopped) enemyTime.Resume();
            lag.Discard();
            sand.ResetEncounter();
            Rank?.Reset();
            LastBurstTargets = 0;
            BurstFlashUntil = 0;
            LastRankNote = "";
            RankNoteUntil = 0;
            encounterSerial++;
            host ??= player != null ? player.GetComponent<AbilityHost>() : null;
            host?.ResetEncounter(encounterSerial, 0);

            foreach (StreetEnemy enemy in squad)
            {
                if (enemy == null) continue;
                enemy.PerfectDodge -= OnPerfectDodge;
                Destroy(enemy.gameObject);
            }
            foreach (RewindHunter hunter in hunters)
                if (hunter != null) Destroy(hunter.gameObject);
            hunters.Clear();
            squad.Clear();
            bodies.Clear();
            foreach (StreetAnchor seal in seals)
                if (seal != null) Destroy(seal.gameObject);
            seals.Clear();

            var site = Route.Current;
            barrier.gameObject.SetActive(site != null);
            if (site == null) return;
            barrier.position = Vector3.forward * (site.position + 7);

            Alive = site.scouts + site.guards;
            for (int i = 0; i < Alive; i++)
            {
                float x = (i - (Alive - 1) * .5f) * 2.6f;
                Vector3 spawn = new Vector3(x, 0, site.position + (i % 2) * 1.8f);
                var enemy = Instantiate(i < site.scouts ? scout : guard, spawn, Quaternion.Euler(0, 180, 0));
                enemy.Spawn(player, i);
                enemy.PerfectDodge += OnPerfectDodge;
                squad.Add(enemy);
                bodies[enemy.GetInstanceID()] = enemy;
                if (i < site.scouts)
                {
                    var mark = enemy.gameObject.AddComponent<Chronoblade.RewindSystem.MarkedRewindActor>();
                    mark.Configure(true, true, enemy.GetInstanceID());
                }
            }

            if (Route.Cleared >= 1 && scout != null)
            {
                var hunter = new GameObject("Rewind hunter").AddComponent<RewindHunter>();
                hunter.transform.position = new Vector3(0f, 0f, site.position + 3.2f);
                hunter.Spawn(player, anchorMaterial);
                hunters.Add(hunter);
                squad.Add(null);
            }

            if (anchorMaterial != null)
            {
                var seal = new GameObject("Time seal").AddComponent<StreetAnchor>();
                seal.transform.position = new Vector3(4.6f, 0, site.position - 1.4f);
                seal.Spawn(nextAnchorId++, tuning.anchorHealth, anchorMaterial);
                seal.Shattered += OnAnchorBroken;
                seals.Add(seal);
            }
        }

        private void LateUpdate()
        {
            if (Route.Finished)
            {
                if (Keyboard.current?.enterKey.wasPressedThisFrame == true ||
                    Gamepad.current?.startButton.wasPressedThisFrame == true)
                    SceneManager.LoadScene(gameObject.scene.name);
                return;
            }

            float dt = Time.unscaledDeltaTime;
            bool stoppedBefore = enemyTime.IsStopped;
            host ??= player != null ? player.GetComponent<AbilityHost>() : null;
            if (Keyboard.current?.qKey.wasPressedThisFrame == true ||
                Gamepad.current?.leftShoulder.wasPressedThisFrame == true)
            {
                if (enemyTime.IsStopped) ReleaseStop();
                else if (host != null) host.TryBeginStopFromBridge();
                else TryBeginStop();
            }

            player.OutgoingScale = sand.OutgoingDamageScale;
            sand.Advance(dt);
            if (enemyTime.IsStopped && !sand.Drain(tuning.stopDrainPerSecond, dt))
                ReleaseStop();
            if (host != null && host.HasteActive && !sand.Drain(tuning.hasteDrainPerSecond, dt))
                host.ToggleHaste();
            Rank.Advance(dt);

            bool engaged = Route.Phase == RoutePhase.Combat;
            foreach (StreetEnemy enemy in squad) if (enemy != null) enemy.Engaged = engaged;
            foreach (RewindHunter hunter in hunters) if (hunter != null) hunter.Engaged = engaged;

            bool expiring = enemyTime.IsStopped && enemyTime.StopRemaining <= dt;
            if (expiring) Detonate();

            bool held = player.HitstopLeft > 0f;
            var ticking = new List<ITimeAffected>();
            foreach (StreetEnemy enemy in squad) if (enemy != null) ticking.Add(enemy);
            foreach (RewindHunter hunter in hunters) if (hunter != null) ticking.Add(hunter);
            if (held) enemyTime.AdvanceClock(dt);
            else if (ticking.Count > 0) enemyTime.Advance(dt, ticking);
            if (!held && dual != null) dual.Tick(dt);
            if (boss != null)
            {
                boss.StopHeld = enemyTime.IsStopped;
                if (!held) boss.Tick(enemyTime.IsStopped && boss.IsStopImmune ? 0f : dt);
            }
            if (stoppedBefore && !enemyTime.IsStopped) sand.NotifyStopEnded();

            int living = 0;
            float nearest = float.MaxValue;
            player.NearbyTarget = null;
            foreach (var enemy in squad)
            {
                if (enemy == null || enemy.Remaining <= 0) continue;
                living++;
                float distance = (enemy.transform.position - player.transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                player.NearbyTarget = enemy.transform;
            }
            foreach (RewindHunter hunter in hunters)
            {
                if (hunter == null || hunter.Remaining <= 0) continue;
                living++;
                float hunterDistance = (hunter.transform.position - player.transform.position).sqrMagnitude;
                if (hunterDistance >= nearest) continue;
                nearest = hunterDistance;
                player.NearbyTarget = hunter.transform;
            }
            if (dual != null && dual.PresentGuards != null)
            {
                foreach (StreetEnemy enemy in dual.PresentGuards)
                {
                    if (enemy == null || !enemy.gameObject.activeInHierarchy || enemy.Remaining <= 0) continue;
                    float guardDistance = (enemy.transform.position - player.transform.position).sqrMagnitude;
                    if (guardDistance >= nearest) continue;
                    nearest = guardDistance;
                    player.NearbyTarget = enemy.transform;
                }
            }
            if (boss != null && boss.Alive)
            {
                float bossDistance = (boss.transform.position - player.transform.position).sqrMagnitude;
                if (bossDistance < nearest) player.NearbyTarget = boss.transform;
            }
            UpdateLock();

            Kills += Alive - living;
            Alive = living;
            int before = Route.Cleared;
            bool holdExit = Route.Cleared == Route.Count && !sliceOpen;
            if (!holdExit || Route.Phase != RoutePhase.Exit)
                Route.Advance(player.transform.position.z, player.Machine.Health, Alive);
            else if (player.Machine.Health <= 0)
                Route.Advance(player.transform.position.z, player.Machine.Health, Alive);
            if (before != Route.Cleared) LoadEncounter();
            if (Route.Cleared == Route.Count) AdvanceSlice();
            if (Route.Finished) player.enabled = false;
        }

        public string SliceHint =>
            dual != null && !dual.Cleared ? dual.Hint :
            boss != null && boss.Alive ? $"时锚守卫  阶段 {boss.Phase}" :
            sliceOpen ? "封锁已解除    /    前往路尽头的光环，离开暮桥区" : "";

        private void AdvanceSlice()
        {
            if (dual == null)
            {
                dual = new GameObject("Dual line").AddComponent<DualLineEncounter>();
                dual.Begin(player, anchorMaterial, guard != null ? guard : scout);
                barrier.gameObject.SetActive(true);
                barrier.position = Vector3.forward * 116f;
                return;
            }

            if (!dual.Cleared) return;
            if (boss == null)
            {
                boss = new GameObject("Anchor warden").AddComponent<AnchorWarden>();
                boss.transform.position = new Vector3(0f, 0f, 126f);
                boss.Spawn(player, anchorMaterial);
                barrier.position = Vector3.forward * 124f;
                return;
            }

            if (!boss.Alive)
            {
                sliceOpen = true;
                barrier.gameObject.SetActive(false);
            }
        }

        private void UpdateLock()
        {
            CollectLocks();
            ValidateLock();
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            if (mouse?.middleButton.wasPressedThisFrame == true || pad?.rightStickButton.wasPressedThisFrame == true)
                ToggleLock();
            if (player.LockedTarget == null) return;
            int step = 0;
            if (mouse != null)
            {
                float scroll = mouse.scroll.y.ReadValue();
                if (scroll > .1f) step = -1;
                else if (scroll < -.1f) step = 1;
            }
            if (pad != null)
            {
                if (pad.dpad.left.wasPressedThisFrame) step = -1;
                else if (pad.dpad.right.wasPressedThisFrame) step = 1;
            }
            if (step == 0) return;
            int current = IndexOfLock(player.LockedTarget);
            int next = LockSelect.Cycle(player.transform.position.x, player.transform.position.z,
                lockBodies, lockCount, current, step);
            if (next >= 0) player.LockedTarget = lockMarks[next];
        }

        private void ToggleLock()
        {
            if (player.LockedTarget != null)
            {
                player.LockedTarget = null;
                NoteLock("解除锁定");
                return;
            }

            int chosen = LockSelect.Choose(
                player.transform.position.x, player.transform.position.z,
                player.transform.forward.x, player.transform.forward.z,
                lockBodies, lockCount, LockSelect.Range);
            if (chosen < 0)
            {
                NoteLock("没有可锁目标");
                return;
            }
            player.LockedTarget = lockMarks[chosen];
            NoteLock("已锁定");
        }

        private void ValidateLock()
        {
            Transform mark = player.LockedTarget;
            if (mark == null) return;
            if (!LockAlive(mark) ||
                (mark.position - player.transform.position).sqrMagnitude > 18f * 18f)
                player.LockedTarget = null;
        }

        private void CollectLocks()
        {
            lockCount = 0;
            foreach (StreetEnemy enemy in squad) AddLock(enemy != null ? enemy.transform : null, enemy != null && enemy.Alive);
            foreach (RewindHunter hunter in hunters) AddLock(hunter != null ? hunter.transform : null, hunter != null && hunter.Alive);
            if (dual != null && dual.PresentGuards != null)
                foreach (StreetEnemy enemy in dual.PresentGuards)
                    AddLock(enemy != null ? enemy.transform : null,
                        enemy != null && enemy.gameObject.activeInHierarchy && enemy.Alive);
            if (boss != null) AddLock(boss.transform, boss.Alive);
        }

        private void AddLock(Transform mark, bool alive)
        {
            if (mark == null || lockCount >= lockMarks.Length) return;
            lockMarks[lockCount] = mark;
            lockBodies[lockCount] = new LockCandidate
            {
                Id = lockCount,
                X = mark.position.x,
                Z = mark.position.z,
                Alive = alive
            };
            lockCount++;
        }

        private int IndexOfLock(Transform mark)
        {
            for (int i = 0; i < lockCount; i++)
                if (lockMarks[i] == mark) return i;
            return -1;
        }

        private bool LockAlive(Transform mark)
        {
            var enemy = mark.GetComponent<StreetEnemy>();
            if (enemy != null) return enemy.Alive && mark.gameObject.activeInHierarchy;
            var hunter = mark.GetComponent<RewindHunter>();
            if (hunter != null) return hunter.Alive;
            var warden = mark.GetComponent<AnchorWarden>();
            return warden == null || warden.Alive;
        }

        private void NoteLock(string text)
        {
            lockNotice = text;
            lockNoticeUntil = Time.unscaledTime + 1.1f;
        }

        private void OnRewound()
        {
            Vector3 landing = player.transform.position;
            foreach (RewindHunter hunter in hunters)
                if (hunter != null) hunter.NoteRewind(landing);
        }

        public int LagOn(StreetEnemy enemy) =>
            enemy == null ? 0 : lag.StacksOn(enemy.GetInstanceID());

        private void Detonate()
        {
            BurstHit[] bursts = lag.Release(id => bodies.TryGetValue(id, out StreetEnemy body) && body.Remaining > 0);
            LastBurstTargets = bursts.Length;
            if (bursts.Length == 0) return;
            BurstFlashUntil = Time.unscaledTime + .7f;
            foreach (BurstHit burst in bursts)
            {
                if (!bodies.TryGetValue(burst.TargetId, out StreetEnemy body)) continue;
                body.ApplyBurst(burst.Damage);
            }
            Rank.NoteBurst();
            Note("时爆");
        }

        private void OnHitLanded(Vector3 point, IHitTarget target, PlayerAction action, int damage, int attackSerial)
        {
            sand.GrantHit(attackSerial, TargetId(target));
            if (Route.Phase == RoutePhase.Combat)
            {
                int before = Rank.Score;
                if (Rank.NoteHit((int)action, attackSerial))
                {
                    int delta = Rank.Score - before;
                    Note(delta < 0 ? "重复" : Rank.UnhurtHits > 0 && Rank.UnhurtHits % 5 == 0 ? "无伤" : "换式");
                }
            }

            if (!enemyTime.IsStopped || !(target is StreetEnemy enemy)) return;
            lag.TryStack(enemy.GetInstanceID(), frozen: !enemy.IsStopImmune, enemy.IsStopImmune, enemy.Remaining > 0);
        }

        private void OnPerfectDodge(StreetEnemy enemy, int strikeSerial)
        {
            int threat = enemy.GetInstanceID() * 397 ^ strikeSerial;
            sand.GrantPerfectDodge(threat);
            Rank.NotePerfectDodge();
            Note("闪避得手");
        }

        private void OnAnchorBroken(StreetAnchor seal) => sand.GrantAnchorBroken(seal.AnchorId);

        private void OnRankRaised(int next) => sand.GrantRankUp(next);

        private void OnHarmed(int damage)
        {
            Rank.NoteHurt();
            Note("受伤");
        }

        private void Note(string text)
        {
            LastRankNote = text;
            RankNoteUntil = Time.unscaledTime + .85f;
        }

        private static AbilityTuning CopyTuning(AbilityTuning source)
        {
            return new AbilityTuning
            {
                sandCap = source.sandCap,
                sandStart = source.sandStart,
                stopCost = source.stopCost,
                stopDrainPerSecond = source.stopDrainPerSecond,
                stopSeconds = source.stopSeconds,
                stopCooldown = source.stopCooldown,
                stopDamageScale = source.stopDamageScale,
                hitSand = source.hitSand,
                hitSandPerAttack = source.hitSandPerAttack,
                perfectDodgeSand = source.perfectDodgeSand,
                rankUpSand = source.rankUpSand,
                anchorSand = source.anchorSand,
                maxLagStacks = source.maxLagStacks,
                burstPerStack = source.burstPerStack,
                anchorHealth = source.anchorHealth,
                hasteSeconds = source.hasteSeconds,
                hasteCooldown = source.hasteCooldown,
                hasteActionScale = source.hasteActionScale,
                hasteMoveScale = source.hasteMoveScale,
                hasteDamageTaken = source.hasteDamageTaken,
                hasteDrainPerSecond = source.hasteDrainPerSecond,
                rewindCooldown = source.rewindCooldown,
                rewindLookback = source.rewindLookback,
                rewindMinLookback = source.rewindMinLookback,
                rewindHurtSeconds = source.rewindHurtSeconds,
                rewindHurtScale = source.rewindHurtScale,
                rewindSandCost = source.rewindSandCost,
                hasteSandCost = source.hasteSandCost
            };
        }

        private static int TargetId(IHitTarget target)
        {
            if (target is StreetEnemy enemy) return enemy.GetInstanceID();
            if (target is StreetAnchor seal) return seal.GetInstanceID();
            return target.GetHashCode();
        }
    }
}
