using System.Collections.Generic;
using UnityEngine;
using Whisperbough.Core;

namespace Whisperbough.Plants
{
    /// <summary>Starter species so the prototype runs without creating any assets.</summary>
    public static class PlantDefaults
    {
        private static Dictionary<string, PlantData> speciesById;

        public static List<PlantData> CreateAll()
        {
            return new List<PlantData>
            {
                Make("camomile", "Camomile", "Camomile flower", Color.white, PlantTrait.Playful, Season.Summer, Season.Winter, false, 3, new[] { 2f, 4f, 30f }),
                Make("apple_tree", "Apple Tree", "Apple", new Color(1f, 1f, 1f), PlantTrait.Shy, Season.Autumn, Season.Winter, true, 3),
                Make("raspberry_bush", "Raspberry Bush", "Raspberry", new Color(1f, 0.82f, 0.9f), PlantTrait.Playful, Season.Summer, Season.Winter, false, 4),
                Make("blueberry_bush", "Blueberry Bush", "Blueberry", new Color(0.78f, 0.82f, 1f), PlantTrait.Melancholic | PlantTrait.Sensitive, Season.Spring, Season.Summer, false, 4),
                Make("plum_tree", "Plum Tree", "Plum", new Color(0.95f, 0.8f, 1f), PlantTrait.Sensitive, Season.Summer, Season.Winter, true, 3),
                Make("dandelion", "Dandelion", "Dandelion", new Color(1f, 0.97f, 0.6f), PlantTrait.Playful | PlantTrait.Hardy, Season.Spring, Season.Winter, false, 2),
                Make("pine_tree", "Pine Tree", "Pine cone", new Color(0.7f, 0.9f, 0.85f), PlantTrait.Melancholic | PlantTrait.Hardy, Season.Winter, Season.Summer, true, 2),
            };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            speciesById = null;
        }

        /// <summary>Looks up a built-in species by id (e.g. "camomile", "apple_tree"). Null if unknown.</summary>
        public static PlantData Get(string id)
        {
            // Build the lookup the first time it is needed.
            if (speciesById == null)
            {
                speciesById = new Dictionary<string, PlantData>();
                foreach (PlantData species in CreateAll())
                {
                    speciesById[species.id] = species;
                }
            }

            return speciesById.TryGetValue(id, out PlantData found) && found != null ? found : null;
        }

        private static PlantData Make(string id, string displayName, string fruitName, Color tint, PlantTrait traits,
            Season favouriteSeason, Season dislikedSeason, bool canBecomeAncient, int baseYield, float[] growthNeeded = null)
        {
            PlantData plantData = ScriptableObject.CreateInstance<PlantData>();
            plantData.name = "PlantData_" + id;
            plantData.id = id;
            plantData.displayName = displayName;
            plantData.fruitName = fruitName;
            plantData.tint = tint;
            plantData.traits = traits;
            plantData.favouriteSeason = favouriteSeason;
            plantData.dislikedSeason = dislikedSeason;
            plantData.canBecomeAncient = canBecomeAncient;
            plantData.baseYield = baseYield;
            plantData.ancientYield = 1;
            plantData.regrowDays = 3;
            plantData.stageGrowthNeeded = growthNeeded ?? new[] { 3f, 6f, 30f };
            return plantData;
        }
    }
}
