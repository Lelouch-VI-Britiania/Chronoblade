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
        [SerializeField] private float stopSeconds = 2.4f;
        [SerializeField] private float stopCooldown = 5.5f;
        private readonly List<StreetEnemy> squad = new List<StreetEnemy>();
        private readonly LocalTimeDomain enemyTime = new LocalTimeDomain();
        private StopClock stop;
        private AbilityHost abilities;
        private int encounterSerial;
        private bool stopReleased;
        public PlayerController Player => player;
        public StreetRoute Route { get; private set; }
        public IReadOnlyList<StreetEnemy> Squad => squad;
        public int Alive { get; private set; }
        public int Kills { get; private set; }
        public bool Stopped => enemyTime.IsStopped;
        public bool StopReady => stop != null && stop.Ready;
        public float StopRemaining => (float)enemyTime.StopRemaining;
        public float StopWait => stop == null ? 0 : stop.Wait;
        public int EncounterId => encounterSerial;
        public int TimelineId => 0;
        public AbilityHost Abilities => abilities;

        private void Awake()
        {
            stop = new StopClock(stopSeconds, stopCooldown);
            Route = new StreetRoute(sites, exitZ);
            exitBeacon.position = Vector3.forward * exitZ;
            abilities = player != null ? player.GetComponent<AbilityHost>() : null;
            LoadEncounter();
        }

        public bool TryBeginStop()
        {
            if (stop == null || enemyTime.IsStopped || !stop.Ready) return false;
            return enemyTime.TryStop(stop.Duration);
        }

        public void ReleaseStop()
        {
            if (!enemyTime.IsStopped) return;
            enemyTime.Resume();
            stopReleased = true;
        }

        private void Update()
        {
            if (Route == null || Route.Finished) return;
            abilities ??= player != null ? player.GetComponent<AbilityHost>() : null;
            if (Keyboard.current?.qKey.wasPressedThisFrame == true ||
                Gamepad.current?.leftShoulder.wasPressedThisFrame == true)
            {
                if (enemyTime.IsStopped) ReleaseStop();
                else if (abilities != null) abilities.TryBeginStopFromBridge();
                else TryBeginStop();
            }
        }

        private void LoadEncounter()
        {
            foreach (StreetEnemy enemy in squad) Destroy(enemy.gameObject);
            squad.Clear();
            encounterSerial++;
            abilities?.ResetEncounter(encounterSerial, 0);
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
                squad.Add(enemy);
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
            bool stoppedBefore = enemyTime.IsStopped || stopReleased;
            stopReleased = false;

            bool engaged = Route.Phase == RoutePhase.Combat;
            foreach (StreetEnemy enemy in squad) enemy.Engaged = engaged;
            if (squad.Count > 0) enemyTime.Advance(dt, squad);
            stop.Advance(dt, stoppedBefore, enemyTime.IsStopped);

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
    }
}
