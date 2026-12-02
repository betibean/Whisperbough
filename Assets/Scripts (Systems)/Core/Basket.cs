using System;
using System.Collections.Generic;
using Whisperbough.Plants;

namespace Whisperbough.Core
{
    /// <summary>Very simple harvest storage until a real inventory/potion system exists.</summary>
    public static class Basket
    {
        public static readonly Dictionary<string, int> Items = new Dictionary<string, int>();
        public static int Total { get; private set; }
        public static event Action Changed;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Items.Clear();
            Total = 0;
            Changed = null;
        }

        public static void Add(HarvestResult harvest)
        {
            // Flavoured fruit is stored under its own name, like "Sweet Apple".
            string flavourPrefix = harvest.Flavour == FlavourModifier.None ? "" : harvest.Flavour + " ";
            string itemName = flavourPrefix + harvest.Fruit;

            Items.TryGetValue(itemName, out int currentCount);
            Items[itemName] = currentCount + harvest.Count;
            Total += harvest.Count;
            Changed?.Invoke();
        }
    }
}
