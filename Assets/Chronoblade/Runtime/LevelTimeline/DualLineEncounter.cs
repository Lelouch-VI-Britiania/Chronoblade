using Chronoblade.CombatSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chronoblade.LevelTimeline
{
    // One shared space, two collision states. Switching is allowed only on the node.
    public sealed class DualLineEncounter : MonoBehaviour
    {
        private PlayerController player;
        private Transform node, pastAnchor, presentSeal, pastPath, presentShield;
        private StreetEnemy[] presentGuard;
        private bool past = true;
        private bool anchorBroken;
        private bool pathOpen;
        private Material lineMaterial;

        public bool Cleared => anchorBroken && pathOpen;
        public bool Past => past;
        public StreetEnemy[] PresentGuards => presentGuard;
        public string Hint => !anchorBroken
            ? (past ? "铸成侧节点按 T 切入崩解侧，打碎锚点" : "崩解侧打碎锚点，现在侧护盾才会消失")
            : !pathOpen
                ? (past ? "回到节点，切回现在侧击碎结构" : "现在侧击碎结构，过去侧才会出现通路")
                : "双线闭环完成，前往时锚守卫";

        public void Begin(PlayerController owner, Material material, StreetEnemy guardPrefab)
        {
            player = owner;
            lineMaterial = material;
            transform.position = new Vector3(0f, 0f, 118f);
            node = Marker("共用节点", new Vector3(0f, 0f, 118f), new Vector3(2.2f, .2f, 2.2f));
            pastAnchor = Marker("崩解锚点", new Vector3(-3.2f, 0f, 121f), new Vector3(.8f, 1.8f, .8f));
            presentSeal = Marker("现在结构", new Vector3(3.2f, 0f, 121f), new Vector3(1.1f, 2.2f, 1.1f));
            pastPath = Marker("过去通路", new Vector3(0f, 0f, 124.5f), new Vector3(4.5f, 2.4f, .4f));
            presentShield = Marker("现在护盾", new Vector3(0f, 1.2f, 120f), new Vector3(5.5f, 2.4f, .3f));
            presentGuard = new StreetEnemy[2];
            for (int i = 0; i < presentGuard.Length; i++)
            {
                presentGuard[i] = Instantiate(guardPrefab, new Vector3(i == 0 ? -1.6f : 1.6f, 0f, 120.5f), Quaternion.Euler(0f, 180f, 0f));
                presentGuard[i].Spawn(player, i);
                presentGuard[i].Engaged = true;
            }
            ApplyLine();
        }

        public void Tick(float deltaSeconds)
        {
            if (player == null) return;
            bool onNode = Mathf.Abs(player.transform.position.z - 118f) < 1.6f && Mathf.Abs(player.transform.position.x) < 1.8f;
            if (onNode && (Keyboard.current?.tKey.wasPressedThisFrame == true ||
                           Gamepad.current?.dpad.up.wasPressedThisFrame == true))
            {
                past = !past;
                ApplyLine();
            }

            if (past && !anchorBroken && Hit(pastAnchor))
            {
                anchorBroken = true;
                pastAnchor.gameObject.SetActive(false);
                ApplyLine();
            }

            if (!past && anchorBroken && !pathOpen && Hit(presentSeal))
            {
                pathOpen = true;
                presentSeal.gameObject.SetActive(false);
                ApplyLine();
            }

            if (!past && presentGuard != null)
            {
                foreach (StreetEnemy enemy in presentGuard)
                    if (enemy != null && enemy.Remaining > 0) enemy.Tick(deltaSeconds);
            }
        }

        public int LivingPresent
        {
            get
            {
                int living = 0;
                if (presentGuard == null) return 0;
                foreach (StreetEnemy enemy in presentGuard)
                    if (enemy != null && enemy.Remaining > 0) living++;
                return living;
            }
        }

        private bool Hit(Transform target)
        {
            if (target == null || !target.gameObject.activeSelf) return false;
            Vector3 offset = player.transform.position - target.position;
            offset.y = 0f;
            return offset.magnitude < 2.1f && player.Machine.Attack != null;
        }

        private void ApplyLine()
        {
            pastAnchor.gameObject.SetActive(past && !anchorBroken);
            presentSeal.gameObject.SetActive(!past && anchorBroken && !pathOpen);
            pastPath.gameObject.SetActive(past && !pathOpen);
            presentShield.gameObject.SetActive(!past && !anchorBroken);
            if (presentGuard == null) return;
            foreach (StreetEnemy enemy in presentGuard)
            {
                if (enemy == null) continue;
                enemy.gameObject.SetActive(!past);
                enemy.Engaged = !past && anchorBroken;
            }
        }

        private Transform Marker(string name, Vector3 position, Vector3 scale)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            marker.name = name;
            marker.position = position + Vector3.up * (scale.y * .5f);
            marker.localScale = scale;
            var renderer = marker.GetComponent<MeshRenderer>();
            if (lineMaterial != null) renderer.sharedMaterial = lineMaterial;
            var collider = marker.GetComponent<Collider>();
            if (collider != null) collider.enabled = false;
            return marker;
        }
    }
}
