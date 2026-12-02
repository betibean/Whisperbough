using UnityEngine;
using UnityEngine.InputSystem;
using Whisperbough.Core;
using Whisperbough.Hud;
using Whisperbough.Plants;

namespace Whisperbough.Interaction
{
    /// <summary>Goes on the Player. Finds the nearest interactable in range and reacts to E.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public static PlayerInteractor Instance { get; private set; }
        public IInteractable Current { get; private set; }

        private Collider2D bodyCollider;

        /// <summary>The point used to measure distances: the centre of the player's body collider.
        /// (The Player object's own pivot sits well above the character, so it can't be used.)</summary>
        public Vector3 Anchor => bodyCollider != null ? bodyCollider.bounds.center : transform.position;

        private void Awake()
        {
            Instance = this;
            bodyCollider = GetComponent<Collider2D>();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            DayManager dayManager = DayManager.Instance;
            if (dayManager != null && dayManager.IsSleeping)
            {
                Current = null;
                return;
            }

            // No tending while the book is open.
            BookPanel bookPanel = BookPanel.Instance;
            if (bookPanel != null && bookPanel.IsOpen)
            {
                Current = null;
                return;
            }

            Current = FindNearestInteractable();

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || Current == null || !Current.CanInteract)
            {
                return;
            }

            // Plants have extra care keys besides E (water).
            if (Current is PlantCare plant)
            {
                if (keyboard.tKey.wasPressedThisFrame) plant.Perform(CareAction.Talk);
                else if (keyboard.fKey.wasPressedThisFrame) plant.Perform(CareAction.Fertilize);
                else if (keyboard.gKey.wasPressedThisFrame) plant.Perform(CareAction.Magic);
                else if (keyboard.rKey.wasPressedThisFrame) plant.Perform(CareAction.Prune);
                else if (keyboard.hKey.wasPressedThisFrame) plant.Perform(CareAction.Harvest);
            }

            if (keyboard.eKey.wasPressedThisFrame)
            {
                Current.Interact(this);
            }
        }

        private IInteractable FindNearestInteractable()
        {
            IInteractable nearest = null;
            float nearestDistance = float.MaxValue;

            foreach (IInteractable candidate in InteractableRegistry.All)
            {
                if (candidate == null || !candidate.CanInteract)
                {
                    continue;
                }

                float distance = candidate.DistanceFrom(Anchor);
                if (distance <= candidate.Radius && distance < nearestDistance)
                {
                    nearest = candidate;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }
    }
}
