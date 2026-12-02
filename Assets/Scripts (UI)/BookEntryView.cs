using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Whisperbough.Core;
using Whisperbough.Ground;
using Whisperbough.Plants;

namespace Whisperbough.Hud
{
    /// <summary>
    /// One plant card in the orchard book. Put this on the root of the "BookEntry" prefab you build by hand
    /// and drag the child objects into the slots. BookPanel makes one copy per plant and calls Init/Refresh.
    /// Any slot you leave empty is simply skipped.
    /// </summary>
    public class BookEntryView : MonoBehaviour
    {
        [Header("Mood column")]
        [SerializeField] private Image moodIcon;
        [SerializeField] private TMP_Text moodName;

        [Header("Info column")]
        [SerializeField] private TMP_Text plantName;
        [SerializeField] private TMP_Text stage;
        [SerializeField] private TMP_Text traits;
        [SerializeField] private TMP_Text seasons;
        [Tooltip("Parent holding exactly 10 heart Images as direct children.")]
        [SerializeField] private Transform heartRow;
        [SerializeField] private TMP_Text affection;
        [SerializeField] private TMP_Text care;
        [SerializeField] private TMP_Text fruit;

        [Header("Soil column")]
        [SerializeField] private Image fertilityIcon;
        [SerializeField] private Image fertilityFill;
        [SerializeField] private TMP_Text fertilityValue;
        [SerializeField] private Image moistureIcon;
        [SerializeField] private Image moistureFill;
        [SerializeField] private TMP_Text moistureValue;
        [SerializeField] private Image magicIcon;
        [SerializeField] private Image magicFill;
        [SerializeField] private TMP_Text magicValue;
        [SerializeField] private TMP_Text warn;

        [System.NonSerialized] public PlantCare plant;
        private Image[] hearts = new Image[10];

        public void Init(PlantCare plantCare)
        {
            plant = plantCare;

            // Grab the heart images from the heart row (a missing heart stays null).
            for (int i = 0; i < hearts.Length; i++)
            {
                bool heartExists = heartRow != null && i < heartRow.childCount;
                hearts[i] = heartExists ? heartRow.GetChild(i).GetComponent<Image>() : null;
            }

            if (fertilityIcon != null)
            {
                fertilityIcon.sprite = SpriteLibrary.GetSprite(ArtPaths.SoilFertility);
            }
            if (moistureIcon != null)
            {
                moistureIcon.sprite = SpriteLibrary.GetSprite(ArtPaths.SoilMoisture);
            }
            if (magicIcon != null)
            {
                magicIcon.sprite = SpriteLibrary.GetSprite(ArtPaths.SoilMagic);
            }
        }

        public void Refresh(Season season)
        {
            if (plant == null)
            {
                return;
            }

            PlantInstance state = plant.State;
            SoilPlot soil = plant.Soil;

            // Mood and name
            if (moodIcon != null)
            {
                moodIcon.sprite = SpriteLibrary.GetSprite(ArtPaths.Mood(state.Mood));
            }
            SetText(moodName, state.Mood.ToString());
            SetText(plantName, state.Name);

            // Growth stage, with percent progress until the final stage
            int growthPercent = Mathf.RoundToInt(100f * state.GrowthPoints / Mathf.Max(0.01f, state.GrowthNeeded));
            SetText(stage, state.Stage + (state.IsFinalStage ? "" : "  (" + growthPercent + "%)"));

            SetText(traits, "Traits: " + TraitsToText(state.Data.traits) + "   |   " + PlantMoodInfo.Describe(state.Mood));
            SetText(seasons, "Likes " + state.Data.favouriteSeason + ", dislikes " + state.Data.dislikedSeason + "   |   now: " + season + " (soil x" + soil.AffinityFor(season).ToString("0.00") + ")");

            // Affection hearts, one full heart per 10 points
            int fullHearts = Mathf.RoundToInt(state.Affection / 10f);
            for (int i = 0; i < hearts.Length; i++)
            {
                if (hearts[i] != null)
                {
                    hearts[i].sprite = SpriteLibrary.GetSprite(i < fullHearts ? ArtPaths.HeartFull : ArtPaths.HeartEmpty);
                }
            }
            SetText(affection, Mathf.RoundToInt(state.Affection) + " / 100");

            SetText(care, (state.DaysSinceCare == 0 ? "Cared for today" : state.DaysSinceCare + " day(s) without care") + "   |   grudge " + Mathf.RoundToInt(state.Grudge));
            SetText(fruit, state.Stage < GrowthStage.Mature ? "No fruit yet" : state.FruitsReady > 0 ? "Ripe " + state.Data.fruitName + ": " + state.FruitsReady : "Fruit is regrowing...");

            // Soil bars
            UiKit.SetFill(fertilityFill, soil.Fertility / 100f);
            SetText(fertilityValue, Mathf.RoundToInt(soil.Fertility).ToString());
            UiKit.SetFill(moistureFill, soil.Moisture / 100f);
            SetText(moistureValue, Mathf.RoundToInt(soil.Moisture).ToString());
            UiKit.SetFill(magicFill, soil.Magic / 100f);
            SetText(magicValue, Mathf.RoundToInt(soil.Magic).ToString());

            // Soil warning, only the most important one is shown
            string warning = "";
            if (soil.OverwaterDays >= 2) warning = "Waterlogged: nutrients washing away!";
            else if (soil.IsWaterlogged) warning = "Very wet. Easy on the water.";
            else if (soil.IsDry) warning = "Too dry.";
            else if (soil.Overharvested) warning = "Worn-out soil: let it rest.";
            else if (soil.HarvestStrain >= 2f) warning = "Soil is getting tired of harvesting.";
            SetText(warn, warning);
        }

        private static void SetText(TMP_Text textObject, string newText)
        {
            if (textObject != null)
            {
                textObject.text = newText;
            }
        }

        private static string TraitsToText(PlantTrait plantTraits)
        {
            if (plantTraits == PlantTrait.None)
            {
                return "none";
            }

            List<string> traitNames = new List<string>();
            foreach (PlantTrait trait in PlantTraits.All)
            {
                if ((plantTraits & trait) != 0)
                {
                    traitNames.Add(trait.ToString());
                }
            }
            return string.Join(", ", traitNames);
        }
    }
}
