using UnityEngine;

namespace Chronoblade.CombatSystem
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerPose : MonoBehaviour
    {
        private PlayerController player;
        private CharacterView view;
        private Vector3 previous;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            previous = transform.position;
            if (player.Character != null && player.Character.viewPrefab != null)
                view = Instantiate(player.Character.viewPrefab, transform, false);
            else
                Debug.LogError("Assign a view prefab to the character profile.", this);
        }

        private void LateUpdate()
        {
            if (view == null || player.Machine == null) return;
            float dt = Time.unscaledDeltaTime;
            Vector3 step = transform.position - previous;
            step.y = 0;
            view.Present(player.Machine, step.magnitude / Mathf.Max(.001f, dt), dt);
            previous = transform.position;
        }
    }
}
