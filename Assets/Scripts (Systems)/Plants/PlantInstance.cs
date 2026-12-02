using System;
using UnityEngine;
using Whisperbough.Climate;
using Whisperbough.Core;
using Whisperbough.Ground;

namespace Whisperbough.Plants
{
    public enum GrowthStage { Seedling, Sapling, Mature, Ancient }

    public struct HarvestResult
    {
        public string Fruit;
        public int Count;
        public FlavourModifier Flavour;

        public override string ToString()
        {
            string flavourText = Flavour == FlavourModifier.None ? "" : Flavour + " ";
            return Count + "x " + flavourText + Fruit;
        }
    }

    /// <summary>
    /// A living plant: stage, mood, traits and affection (0-100). Plain C#, driven by whatever
    /// calls NightlyUpdate / OnDayStart (see Prototype/OrchardPrototype.cs).
    /// </summary>
    public class PlantInstance
    {
        public PlantData Data { get; }
        public TraitEffects Traits { get; }

        public GrowthStage Stage { get; private set; }
        public float GrowthPoints { get; private set; }
        public float Affection { get; private set; }
        public float Grudge { get; private set; }          // 0-100, builds from neglect/over-harvest, drives Angry
        public int DaysSinceCare { get; private set; }
        public PlantMood Mood { get; private set; } = PlantMood.Calm;
        public bool StunnedToday { get; private set; }
        public int FruitsReady { get; private set; }

        private int regrowDaysLeft;
        private bool caredForToday;
        private bool prunedToday;
        private int talksToday;
        private float pruneGrowthBonus;

        private static readonly string[] CalmLines = { "A soft rustle of leaves.", "It sways gently.", "Everything feels peaceful." };
        private static readonly string[] AngryLines = { "It rattles its branches at you.", "A grumpy creak. You've been away too long.", "It turns its leaves away." };
        private static readonly string[] LonelyLines = { "It leans toward you hopefully.", "A tiny, relieved rustle.", "It missed you." };
        private static readonly string[] DreamyLines = { "It hums something half-remembered.", "Petals drift as it daydreams.", "It whispers about the clouds." };
        private static readonly string[] BloomingLines = { "It glows with happiness!", "Blossoms open as you talk.", "It giggles in the breeze." };
        private static readonly string[] StunnedLines = { "It is frozen and cannot answer.", "Only a faint shiver." };
        private static readonly string[] ThirstyLines = { "It whispers: 'water, please...'", "The leaves droop dryly." };
        private static readonly string[] SoggyLines = { "It squelches miserably.", "'Too much... too much...'" };

        public PlantInstance(PlantData data, GrowthStage startStage = GrowthStage.Seedling, float startAffection = 20f)
        {
            Data = data;
            Traits = PlantTraits.Resolve(data.traits);
            Stage = startStage;
            Affection = Mathf.Clamp(startAffection, 0f, 100f);

            if (Stage >= GrowthStage.Mature)
            {
                FruitsReady = YieldForStage();
            }
        }

        public float GrowthNeeded => Data.GrowthNeededFor(Stage);
        public bool IsFinalStage => GrowthNeeded <= 0f;
        public string Name => Data.displayName;

        // ------------------------------------------------------------ affection helpers

        // How much today's weather and the plant's mood change the affection it gains.
        private float AffectionMultiplier(DayContext dayContext)
        {
            float multiplier = dayContext.Mods.affectionGainMult;

            if (dayContext.Weather == WeatherType.SoftRain || dayContext.Weather == WeatherType.Fog)
            {
                multiplier *= Traits.rainAffection;
            }

            switch (Mood)
            {
                case PlantMood.Angry: multiplier *= 0.4f; break;
                case PlantMood.Stunned: multiplier *= 0.5f; break;
                case PlantMood.Lonely: multiplier *= 1.3f; break;
                case PlantMood.Blooming: multiplier *= 1.1f; break;
            }

            return multiplier;
        }

        private void GainAffection(float amount)
        {
            Affection = Mathf.Clamp(Affection + amount, 0f, 100f);
        }

        // Used by things like the ancient-tree aura.
        public void Nudge(float amount)
        {
            GainAffection(amount);
        }

        private void MarkAsCaredFor()
        {
            caredForToday = true;
            DaysSinceCare = 0;
        }

        // ------------------------------------------------------------ player actions (each returns a message for the log)

        public string Water(SoilPlot soil, DayContext dayContext)
        {
            bool wasAlreadySoggy = soil.Moisture >= Traits.soggyThreshold;
            soil.Water(25f);

            if (wasAlreadySoggy)
            {
                GainAffection(-2f);
                Grudge = Mathf.Min(100f, Grudge + 6f);
                RefreshMood(soil, dayContext);
                return Name + " is already soggy... that was too much water. (-2 affection)";
            }

            MarkAsCaredFor();
            float affectionGained = 3f * Traits.careMult * AffectionMultiplier(dayContext);
            GainAffection(affectionGained);
            RefreshMood(soil, dayContext);
            return "You water " + Name + ". (+" + affectionGained.ToString("0.0") + " affection)";
        }

        public string Fertilize(SoilPlot soil, DayContext dayContext)
        {
            if (soil.Fertility >= 90f)
            {
                return "The soil is already rich enough.";
            }

            soil.Fertilize(30f);
            MarkAsCaredFor();
            float affectionGained = 2f * Traits.careMult * AffectionMultiplier(dayContext);
            GainAffection(affectionGained);
            RefreshMood(soil, dayContext);
            return "You fertilize the soil. (+" + affectionGained.ToString("0.0") + " affection)";
        }

        public string InfuseMagic(SoilPlot soil, DayContext dayContext)
        {
            soil.InfuseMagic(25f);
            MarkAsCaredFor();
            float affectionGained = (1f + 2f * (Traits.magicResponse - 1f)) * AffectionMultiplier(dayContext);
            GainAffection(affectionGained);
            RefreshMood(soil, dayContext);
            return "Magic dust sparkles into the soil. (+" + affectionGained.ToString("0.0") + " affection)";
        }

        public string Talk(SoilPlot soil, DayContext dayContext)
        {
            talksToday++;

            // Each extra chat in one day is worth less, until the plant has heard enough.
            float diminishingReturns = talksToday == 1 ? 1f : talksToday == 2 ? 0.5f : talksToday == 3 ? 0.25f : 0f;
            float affectionGained = 4f * Traits.talkMult * AffectionMultiplier(dayContext) * diminishingReturns;

            if (diminishingReturns > 0f)
            {
                MarkAsCaredFor();
                GainAffection(affectionGained);
            }

            RefreshMood(soil, dayContext);
            string reply = PickReplyLine(dayContext.Rng);

            if (diminishingReturns > 0f)
            {
                return "You talk to " + Name + ". " + reply + " (+" + affectionGained.ToString("0.0") + ")";
            }
            return Name + " has heard enough for today.";
        }

        public string Prune(SoilPlot soil, DayContext dayContext)
        {
            if (prunedToday)
            {
                return "Already trimmed today.";
            }

            prunedToday = true;
            pruneGrowthBonus += 0.75f;
            MarkAsCaredFor();
            float affectionGained = 2f * Traits.careMult * AffectionMultiplier(dayContext);
            GainAffection(affectionGained);
            RefreshMood(soil, dayContext);
            return "You prune " + Name + " carefully. (+" + affectionGained.ToString("0.0") + " affection, growth boost)";
        }

        public string Harvest(SoilPlot soil, DayContext dayContext, out HarvestResult result)
        {
            result = default;

            if (Stage < GrowthStage.Mature)
            {
                return Name + " isn't old enough to bear fruit yet.";
            }
            if (FruitsReady <= 0)
            {
                return "Nothing is ripe right now.";
            }

            // Worn-out soil gives half the fruit.
            bool soilIsStrained = soil.Overharvested;
            int fruitCount = Mathf.Max(1, Mathf.RoundToInt(FruitsReady * (soilIsStrained ? 0.5f : 1f)));
            FlavourModifier flavour = DetermineFlavour(soil, dayContext);

            soil.OnHarvest();
            FruitsReady = 0;
            regrowDaysLeft = Data.regrowDays;

            if (Affection < 50f)
            {
                GainAffection(-1f);
            }
            if (soil.Overharvested)
            {
                Grudge = Mathf.Min(100f, Grudge + 15f);
            }

            result = new HarvestResult { Fruit = Data.fruitName, Count = fruitCount, Flavour = flavour };
            RefreshMood(soil, dayContext);
            return "Harvested " + result + "." + (soilIsStrained ? " (Worn-out soil: half the yield!)" : "");
        }

        // ------------------------------------------------------------ time

        /// <summary>Call when a new day begins, after the soil received the weather. Rolls frost stun.</summary>
        public void OnDayStart(SoilPlot soil, DayContext dayContext)
        {
            StunnedToday = false;

            float stunChance = dayContext.Mods.frostStunChance * Traits.frostStunMult;
            if (stunChance > 0f && dayContext.Rng.NextDouble() < stunChance)
            {
                StunnedToday = true;
                GainAffection(-2f);
            }

            RefreshMood(soil, dayContext);
        }

        /// <summary>Call once per night BEFORE the soil's own nightly update.</summary>
        public void NightlyUpdate(SoilPlot soil, DayContext dayContext)
        {
            // --- neglect
            if (!caredForToday)
            {
                DaysSinceCare++;
            }

            if (caredForToday)
            {
                Grudge = Mathf.Max(0f, Grudge - 8f);
            }
            else if (DaysSinceCare > Traits.neglectTolerance)
            {
                int daysOverTolerance = DaysSinceCare - Traits.neglectTolerance;
                GainAffection(-1.5f * daysOverTolerance);
                Grudge = Mathf.Min(100f, Grudge + 4f * daysOverTolerance);
            }

            // --- soil stress
            if (soil.OverwaterDays >= 2)
            {
                GainAffection(-3f);
                Grudge = Mathf.Min(100f, Grudge + 5f);
            }
            if (soil.Moisture < 10f)
            {
                GainAffection(-2f);
            }

            // --- growth
            if (!StunnedToday && !IsFinalStage)
            {
                float seasonMultiplier = dayContext.Season == Data.favouriteSeason ? 1.25f
                    : dayContext.Season == Data.dislikedSeason ? 0.5f
                    : 1f;
                float affectionMultiplier = Affection >= 50f ? 1.1f : Affection < 20f ? 0.7f : 1f;

                float growthToday = 1f * seasonMultiplier * soil.GrowthFactor(dayContext.Season) * dayContext.Mods.growthMult * affectionMultiplier + pruneGrowthBonus;
                GrowthPoints += growthToday;

                // Move up a stage whenever there are enough growth points (can skip more than one).
                while (!IsFinalStage && GrowthPoints >= GrowthNeeded)
                {
                    GrowthPoints -= GrowthNeeded;
                    Stage = (GrowthStage)((int)Stage + 1);

                    if (Stage >= GrowthStage.Mature)
                    {
                        FruitsReady = YieldForStage();
                    }
                    regrowDaysLeft = 0;
                }

                if (IsFinalStage)
                {
                    GrowthPoints = 0f;
                }
            }
            pruneGrowthBonus = 0f;

            // --- fruit regrowth
            if (Stage >= GrowthStage.Mature && FruitsReady == 0 && !StunnedToday)
            {
                regrowDaysLeft--;
                if (regrowDaysLeft <= 0)
                {
                    FruitsReady = YieldForStage();
                }
            }

            Affection = Mathf.Clamp(Affection, 0f, 100f);

            // --- reset daily flags
            caredForToday = false;
            prunedToday = false;
            talksToday = 0;
            StunnedToday = false;
        }

        private int YieldForStage()
        {
            return Stage == GrowthStage.Ancient ? Data.ancientYield : Data.baseYield;
        }

        // ------------------------------------------------------------ mood

        public void RefreshMood(SoilPlot soil, DayContext dayContext)
        {
            Mood = ResolveMood(soil, dayContext);
        }

        private PlantMood ResolveMood(SoilPlot soil, DayContext dayContext)
        {
            if (StunnedToday) return PlantMood.Stunned;
            if (soil.Moisture >= Traits.soggyThreshold) return PlantMood.Soggy;
            if (soil.IsDry) return PlantMood.Thirsty;
            if (Grudge >= 50f || (Affection < 20f && DaysSinceCare > Traits.neglectTolerance)) return PlantMood.Angry;
            if (DaysSinceCare >= Traits.neglectTolerance) return PlantMood.Lonely;

            bool hasIdealMoisture = soil.Moisture >= SoilPlot.IdealMoistureMin && soil.Moisture <= SoilPlot.IdealMoistureMax;
            if (Affection >= 70f && dayContext.Season == Data.favouriteSeason && hasIdealMoisture && soil.Fertility >= 40f)
            {
                return PlantMood.Blooming;
            }
            if (Affection >= 90f && hasIdealMoisture)
            {
                return PlantMood.Blooming;
            }

            float dreamyMagicLevel = 60f / Mathf.Max(0.5f, Traits.magicResponse);
            bool isMelancholicInRain = (Data.traits & PlantTrait.Melancholic) != 0 && dayContext.Weather == WeatherType.SoftRain;
            if (soil.Magic >= dreamyMagicLevel || (dayContext.Weather == WeatherType.Fog && Affection >= 30f) || isMelancholicInRain)
            {
                return PlantMood.Dreamy;
            }

            return PlantMood.Calm;
        }

        // ------------------------------------------------------------ fruit quality

        private FlavourModifier DetermineFlavour(SoilPlot soil, DayContext dayContext)
        {
            System.Random random = dayContext.Rng;

            // Neglect makes the fruit go bad.
            if (Affection < 10f || Grudge >= 80f)
            {
                return random.NextDouble() < 0.6 ? FlavourModifier.Poisonous : FlavourModifier.Bitter;
            }
            if (Affection < 25f || DaysSinceCare > Traits.neglectTolerance + 2)
            {
                return FlavourModifier.Bitter;
            }
            if (soil.OverwaterDays >= 1 || soil.IsWaterlogged)
            {
                return FlavourModifier.Sour;
            }

            // Good conditions can make good flavours.
            float magicalChance = 0.03f + 0.4f * (soil.Magic / 100f) + (Stage == GrowthStage.Ancient ? 0.25f : 0f) + dayContext.MagicalFruitBonus;
            if (random.NextDouble() < magicalChance)
            {
                return FlavourModifier.Magical;
            }
            if (Affection >= 70f && dayContext.Season == Data.favouriteSeason && random.NextDouble() < 0.5)
            {
                return FlavourModifier.Sweet;
            }

            // Otherwise the season sometimes adds its own flavour.
            if (random.NextDouble() < 0.35)
            {
                switch (dayContext.Season)
                {
                    case Season.Spring: return FlavourModifier.Tart;
                    case Season.Summer: return FlavourModifier.Sweet;
                    case Season.Autumn: return FlavourModifier.Nutty;
                    default: return FlavourModifier.Spicy;
                }
            }

            return FlavourModifier.None;
        }

        private string PickReplyLine(System.Random random)
        {
            string[] lines;
            switch (Mood)
            {
                case PlantMood.Angry: lines = AngryLines; break;
                case PlantMood.Lonely: lines = LonelyLines; break;
                case PlantMood.Dreamy: lines = DreamyLines; break;
                case PlantMood.Blooming: lines = BloomingLines; break;
                case PlantMood.Stunned: lines = StunnedLines; break;
                case PlantMood.Thirsty: lines = ThirstyLines; break;
                case PlantMood.Soggy: lines = SoggyLines; break;
                default: lines = CalmLines; break;
            }

            return lines[random.Next(lines.Length)];
        }
    }
}
