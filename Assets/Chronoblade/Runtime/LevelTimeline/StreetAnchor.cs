using Chronoblade.CombatSystem;
using UnityEngine;

namespace Chronoblade.LevelTimeline
{
    // A stationary time seal. Breaking it is a sand source; it is not an encounter kill.
    public sealed class StreetAnchor : MonoBehaviour, IHitTarget
    {
        private Mesh mesh;
        private int health;
        public int Remaining { get; private set; }
        public int AnchorId { get; private set; }
        public bool Broken => Remaining <= 0;
        public event System.Action<StreetAnchor> Shattered;

        public void Spawn(int id, int hitPoints, Material material)
        {
            AnchorId = id;
            health = Mathf.Max(1, hitPoints);
            Remaining = health;
            mesh = BuildShard();
            var filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var body = gameObject.AddComponent<CapsuleCollider>();
            body.radius = .42f;
            body.height = 1.7f;
            body.center = Vector3.up * .85f;
        }

        public bool TryHit(PlayerAction action, int amount) => TryHit(action, amount, 0f);

        public bool TryHit(PlayerAction action, int amount, float hitstun)
        {
            if (Remaining <= 0 || amount <= 0) return false;
            Remaining = Mathf.Max(0, Remaining - amount);
            transform.localScale = Vector3.one * Mathf.Lerp(.72f, 1f, Remaining / (float)health);
            if (Remaining > 0) return true;
            Shattered?.Invoke(this);
            gameObject.SetActive(false);
            return true;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        private static Mesh BuildShard()
        {
            var built = new Mesh { name = "Time seal" };
            built.vertices = new[]
            {
                new Vector3(0, 1.72f, 0),
                new Vector3(.38f, .92f, 0),
                new Vector3(0, .92f, .38f),
                new Vector3(-.38f, .92f, 0),
                new Vector3(0, .92f, -.38f),
                new Vector3(.22f, .08f, .22f),
                new Vector3(-.22f, .08f, .22f),
                new Vector3(-.22f, .08f, -.22f),
                new Vector3(.22f, .08f, -.22f)
            };
            built.triangles = new[]
            {
                0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4,
                1, 2, 5, 2, 6, 5, 2, 3, 6, 3, 7, 6,
                3, 4, 7, 4, 8, 7, 4, 1, 8, 1, 5, 8,
                5, 6, 7, 5, 7, 8
            };
            built.RecalculateNormals();
            built.RecalculateBounds();
            return built;
        }
    }
}
