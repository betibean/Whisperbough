using UnityEngine;
using Whisperbough.Core;

namespace Whisperbough.Interaction
{
    /// <summary>Put on the house (or any sprite). Walk up, press E, and sleep until the next morning.</summary>
    public class SleepSpot : MonoBehaviour, IInteractable
    {
        [SerializeField] private float radius = 0.6f;

        private SpriteRenderer spriteRenderer;

        private void OnEnable()
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            InteractableRegistry.All.Add(this);
        }

        private void OnDisable()
        {
            InteractableRegistry.All.Remove(this);
        }

        public Vector3 PromptPoint => spriteRenderer != null
            ? new Vector3(spriteRenderer.bounds.center.x, spriteRenderer.bounds.min.y + 0.6f, 0f)
            : transform.position;

        public float Radius => radius;
        public string Prompt => "E Sleep until morning";
        public bool CanInteract => DayManager.Instance != null && !DayManager.Instance.IsSleeping;

        public float DistanceFrom(Vector3 playerPosition)
        {
            if (spriteRenderer == null)
            {
                return Vector2.Distance(playerPosition, transform.position);
            }

            // Measure to the closest point on the sprite's edge, not its centre.
            Bounds bounds = spriteRenderer.bounds;
            Vector2 closestPoint = new Vector2(
                Mathf.Clamp(playerPosition.x, bounds.min.x, bounds.max.x),
                Mathf.Clamp(playerPosition.y, bounds.min.y, bounds.max.y));
            return Vector2.Distance(closestPoint, playerPosition);
        }

        public void Interact(PlayerInteractor who)
        {
            DayManager dayManager = DayManager.Instance;
            if (dayManager == null)
            {
                return;
            }

            if (ConfirmDialog.Instance != null)
            {
                ConfirmDialog.Instance.Show("Go to sleep and start the next day?", dayManager.Sleep);
            }
            else
            {
                dayManager.Sleep();
            }
        }
    }
}
