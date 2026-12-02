using System.Collections.Generic;
using UnityEngine;

namespace Whisperbough.Interaction
{
    /// <summary>Anything the player can walk up to and press E on.</summary>
    public interface IInteractable
    {
        /// <summary>World point the on-screen prompt/panel is anchored to.</summary>
        Vector3 PromptPoint { get; }
        /// <summary>How close (world units) the player must be.</summary>
        float Radius { get; }
        float DistanceFrom(Vector3 playerPos);
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact(PlayerInteractor who);
    }

    public static class InteractableRegistry
    {
        public static readonly List<IInteractable> All = new List<IInteractable>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();
    }
}
