using UnityEngine;

namespace Chronoblade.CombatSystem
{
    // Receive volume for a combat body. Attack windows stay on the attacker;
    // this only answers whether a confirmed overlap belongs to a live target.
    [DisallowMultipleComponent]
    public sealed class Hurtbox : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour owner;

        public IHitTarget Target
        {
            get
            {
                if (owner is IHitTarget assigned) return assigned;
                return GetComponent<IHitTarget>() ?? GetComponentInParent<IHitTarget>();
            }
        }

        public bool Open => isActiveAndEnabled && Target != null;

        public bool Covers(Vector3 point, float radius)
        {
            if (!Open) return false;
            Collider volume = GetComponent<CapsuleCollider>();
            if (volume == null) volume = GetComponent<Collider>();
            if (volume == null || !volume.enabled) return false;
            Vector3 closest = volume.ClosestPoint(point);
            float reach = Mathf.Max(0f, radius);
            return (closest - point).sqrMagnitude <= reach * reach;
        }
    }
}
