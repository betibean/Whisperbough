using UnityEngine;
using Whisperbough.Core;

namespace Whisperbough.Plants
{
    /// <summary>Static definition of a plant species. Create via Assets > Create > Whisperbough > Plant Data.</summary>
    [CreateAssetMenu(menuName = "Whisperbough/Plant Data", fileName = "PlantData_New")]
    public class PlantData : ScriptableObject
    {
        public string id = "plant";
        public string displayName = "Plant";
        public string fruitName = "Fruit";

        [Tooltip("Tints the placeholder plant sprite so species are distinguishable. Set to white when you have real art.")]
        public Color tint = Color.white;

        public PlantTrait traits;
        public Season favouriteSeason = Season.Spring;
        public Season dislikedSeason = Season.Winter;

        [Tooltip("Growth points needed to leave Seedling, Sapling, Mature (in that order). Mature -> Ancient is the long one.")]
        public float[] stageGrowthNeeded = { 3f, 6f, 30f };
        public bool canBecomeAncient = true;

        [Min(1)] public int baseYield = 2;
        [Min(1)] public int ancientYield = 1;
        [Min(1)] public int regrowDays = 3;

        /// <summary>Growth points to advance out of this stage. 0 = final stage.</summary>
        public float GrowthNeededFor(GrowthStage stage)
        {
            if (stage == GrowthStage.Ancient)
            {
                return 0f;
            }
            if (stage == GrowthStage.Mature && !canBecomeAncient)
            {
                return 0f;
            }

            int stageIndex = (int)stage;
            if (stageGrowthNeeded == null || stageIndex >= stageGrowthNeeded.Length)
            {
                return 0f;
            }

            return Mathf.Max(0.5f, stageGrowthNeeded[stageIndex]);
        }
    }
}
