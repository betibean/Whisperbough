using System;
using UnityEngine;
using Whisperbough.Climate;
using Whisperbough.Core;

namespace Whisperbough.Ground
{
    /// <summary>
    /// One patch of orchard soil. Plain C# so it can later be attached to your existing tiles/plants.
    /// Fertility / Moisture / Magic are 0-100. Overwatering and over-harvesting hurt the soil.
    /// </summary>
    [Serializable]
    public class SoilPlot
    {
        public const float WaterloggedAt = 85f;
        public const float DryBelow = 15f;
        public const float IdealMoistureMin = 35f;
        public const float IdealMoistureMax = 75f;
        public const float HarvestStrainLimit = 3f;

        public float Fertility = 60f;
        public float Moisture = 40f;
        public float Magic = 10f;

        /// <summary>Per-season growth multiplier (0.6 - 1.4). Index = (int)Season. Slowly attunes to seasons with a plant on it.</summary>
        public float[] SeasonAffinity = { 1f, 1f, 1f, 1f };

        /// <summary>Consecutive nights the soil sat waterlogged. 2+ washes nutrients away.</summary>
        public int OverwaterDays;

        /// <summary>Rises with each harvest, fades slowly. At the limit the soil is "over-harvested".</summary>
        public float HarvestStrain;

        public bool IsWaterlogged => Moisture >= WaterloggedAt;
        public bool IsDry => Moisture < DryBelow;
        public bool Overharvested => HarvestStrain >= HarvestStrainLimit;

        public static SoilPlot CreateRandom(System.Random random)
        {
            SoilPlot soil = new SoilPlot();

            for (int season = 0; season < 4; season++)
            {
                soil.SeasonAffinity[season] = 0.8f + (float)random.NextDouble() * 0.4f;
            }

            soil.Fertility = 45f + (float)random.NextDouble() * 30f;
            soil.Moisture = 30f + (float)random.NextDouble() * 25f;
            soil.Magic = (float)random.NextDouble() * 25f;
            return soil;
        }

        public float AffinityFor(Season season)
        {
            return SeasonAffinity[(int)season];
        }

        // ---- Player actions

        public void Water(float amount = 25f)
        {
            Moisture = Mathf.Clamp(Moisture + amount, 0f, 100f);
        }

        public void Fertilize(float amount = 30f)
        {
            Fertility = Mathf.Clamp(Fertility + amount, 0f, 100f);
        }

        public void InfuseMagic(float amount = 25f)
        {
            Magic = Mathf.Clamp(Magic + amount, 0f, 100f);
        }

        public void OnHarvest()
        {
            Fertility = Mathf.Clamp(Fertility - (6f + HarvestStrain * 2f), 0f, 100f);
            HarvestStrain += 1f;
        }

        // ---- Time

        /// <summary>Applied when a new day starts (rain adds water, warm wind dries).</summary>
        public void ApplyWeather(WeatherModifiers weather)
        {
            Moisture = Mathf.Clamp(Moisture + weather.moistureChange, 0f, 100f);
        }

        /// <summary>Overall soil multiplier on plant growth for the given season.</summary>
        public float GrowthFactor(Season season)
        {
            float fertilityFactor = 0.6f + 0.6f * (Fertility / 100f);   // 0.6 .. 1.2
            float magicFactor = 1f + 0.15f * (Magic / 100f);            // up to +15%
            return MoistureFactor(Moisture) * fertilityFactor * magicFactor * AffinityFor(season);
        }

        public static float MoistureFactor(float moisture)
        {
            if (moisture < DryBelow)
            {
                return 0.2f;
            }
            if (moisture < IdealMoistureMin)
            {
                return Mathf.Lerp(0.2f, 1f, (moisture - DryBelow) / (IdealMoistureMin - DryBelow));
            }
            if (moisture <= IdealMoistureMax)
            {
                return 1f;
            }
            if (moisture <= WaterloggedAt)
            {
                return Mathf.Lerp(1f, 0.6f, (moisture - IdealMoistureMax) / (WaterloggedAt - IdealMoistureMax));
            }
            return Mathf.Lerp(0.6f, 0.3f, (moisture - WaterloggedAt) / (100f - WaterloggedAt));
        }

        /// <summary>Run once per night, AFTER the plant has used today's soil values.</summary>
        public void NightlyUpdate(WeatherModifiers weather, Season season, bool hasPlant)
        {
            // Count how many nights in a row the soil was waterlogged.
            if (Moisture >= WaterloggedAt)
            {
                OverwaterDays++;
            }
            else
            {
                OverwaterDays = Mathf.Max(0, OverwaterDays - 1);
            }

            if (OverwaterDays >= 2)
            {
                Fertility -= 6f;   // nutrients wash away
                Magic -= 2f;
            }

            Moisture -= 20f * weather.evaporationMult;

            if (HarvestStrain >= HarvestStrainLimit)
            {
                Fertility -= 3f;   // worn-out soil
            }
            else if (OverwaterDays == 0 && HarvestStrain < 1f)
            {
                Fertility += 1.5f; // resting soil recovers
            }

            Magic -= 1f;
            HarvestStrain = Mathf.Max(0f, HarvestStrain - 0.15f);

            if (hasPlant)
            {
                SeasonAffinity[(int)season] = Mathf.Min(1.4f, SeasonAffinity[(int)season] + 0.01f);
            }

            Fertility = Mathf.Clamp(Fertility, 0f, 100f);
            Moisture = Mathf.Clamp(Moisture, 0f, 100f);
            Magic = Mathf.Clamp(Magic, 0f, 100f);
        }
    }
}
