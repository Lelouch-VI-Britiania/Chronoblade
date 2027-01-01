using System.Collections.Generic;
using Chronoblade.CombatSystem;
using Chronoblade.Timing;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Chronoblade.LevelTimeline
{
    public sealed class DistrictRun : MonoBehaviour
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
        public PlayerController Player => player;
        public StreetRoute Route { get; private set; }
        public IReadOnlyList<StreetEnemy> Squad => squad;
        public int Alive { get; private set; }
        public int Kills { get; private set; }
        public bool Stopped => enemyTime.IsStopped;
        public float StopRemaining => (float)enemyTime.StopRemaining;
        public float StopWait => stop == null ? 0 : stop.Wait;

        private void Awake()
        {
            stop = new StopClock(stopSeconds, stopCooldown);
            Route = new StreetRoute(sites, exitZ);
            exitBeacon.position = Vector3.forward * exitZ;
            LoadEncounter();
        }

        private void LoadEncounter()
        {
            foreach (StreetEnemy enemy in squad) Destroy(enemy.gameObject);
            squad.Clear();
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
            bool stoppedBefore = enemyTime.IsStopped;
            if (Keyboard.current?.qKey.wasPressedThisFrame == true ||
                Gamepad.current?.leftShoulder.wasPressedThisFrame == true)
                stop.Toggle(enemyTime);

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
