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
        public int StopCost => tuning == null ? 40 : tuning.stopCost;
        public bool SandShort => sand != null && !sand.StopActive && sand.Sand < sand.Tuning.stopCost;
        public bool StopRefused => Time.unscaledTime < refuseUntil;
        public int LastBurstTargets { get; private set; }
        public float BurstFlashUntil { get; private set; }
        public string LastRankNote { get; private set; } = "";
        public float RankNoteUntil { get; private set; }
        public int EncounterId => encounterSerial;
        public int TimelineId => 0;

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
                enemy.PerfectDodge -= OnPerfectDodge;
                Destroy(enemy.gameObject);
            }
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
            Rank.Advance(dt);

            bool engaged = Route.Phase == RoutePhase.Combat;
            foreach (StreetEnemy enemy in squad) enemy.Engaged = engaged;

            bool expiring = enemyTime.IsStopped && enemyTime.StopRemaining <= dt;
            if (expiring) Detonate();

            if (squad.Count > 0) enemyTime.Advance(dt, squad);
            if (stoppedBefore && !enemyTime.IsStopped) sand.NotifyStopEnded();

            int living = 0;
            float nearest = float.MaxValue;
            player.NearbyTarget = null;
            foreach (var enemy in squad)
            {
                if (enemy.Remaining <= 0) continue;
                living++;
                float distance = (enemy.transform.position - player.transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                player.NearbyTarget = enemy.transform;
            }

            Kills += Alive - living;
            Alive = living;
            int before = Route.Cleared;
            Route.Advance(player.transform.position.z, player.Machine.Health, Alive);
            if (before != Route.Cleared) LoadEncounter();
            if (Route.Finished) player.enabled = false;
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
                rewindCooldown = source.rewindCooldown,
                rewindLookback = source.rewindLookback,
                rewindMinLookback = source.rewindMinLookback,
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
