using System;
using System.Collections;
using UnityEngine;
using Whisperbough.Climate;
using Whisperbough.Hud;
using Whisperbough.Plants;

namespace Whisperbough.Core
{
    /// <summary>
    /// The orchard's calendar and weather. Sleeping (at the house) ends the day: every PlantCare grows,
    /// neglect is tallied, and the next day's weather is applied.
    /// </summary>
    public class DayManager : MonoBehaviour
    {
        public static DayManager Instance { get; private set; }

        [Tooltip("0 = random every run. Any other number = the same weather every run (handy for testing).")]
        [SerializeField] private int seed = 0;
        [Tooltip("Plants closer than this to an Ancient tree get a little magic and affection every night.")]
        [SerializeField] private float ancientAuraRadius = 2.5f;

        public GameClock Clock { get; private set; }
        public WeatherSystem Weather { get; private set; }
        public System.Random Rng { get; private set; }
        public bool IsSleeping { get; private set; }

        private void Awake()
        {
            // Only one DayManager is allowed.
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            Rng = seed == 0 ? new System.Random() : new System.Random(seed);
            Clock = new GameClock();
            Weather = new WeatherSystem(Rng, Clock.Season);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            StartDay();
        }

        public DayContext Ctx()
        {
            return new DayContext
            {
                Season = Clock.Season,
                Weather = Weather.Today,
                Mods = Weather.TodayMods,
                Rng = Rng,
                MagicalFruitBonus = 0f
            };
        }

        /// <summary>Applies today's weather to every plant's soil and rolls frost stuns.</summary>
        private void StartDay()
        {
            DayContext dayContext = Ctx();
            int stunnedCount = 0;

            foreach (PlantCare plant in PlantCare.All)
            {
                if (plant != null && plant.OnDayStart(dayContext))
                {
                    stunnedCount++;
                }
            }

            WhisperboughHud hud = WhisperboughHud.Instance;
            if (hud != null)
            {
                hud.Toast(Clock.Season + ", day " + Clock.DayOfSeason + ": " + WeatherTable.DisplayName(Weather.Today) + ". " + WeatherTable.Description(Weather.Today));

                if (stunnedCount > 0)
                {
                    hud.Toast("Frost! " + stunnedCount + " plant(s) were stunned.");
                }
            }
        }

        /// <summary>Everything that happens overnight. No fade, no UI.</summary>
        private void AdvanceNight()
        {
            DayContext dayContext = Ctx();
            PlantCare[] allPlants = PlantCare.All.ToArray();

            foreach (PlantCare plant in allPlants)
            {
                if (plant != null)
                {
                    plant.OnNight(dayContext);
                }
            }

            // Ancient trees quietly enrich the plants around them.
            foreach (PlantCare ancientTree in allPlants)
            {
                if (ancientTree == null || ancientTree.State.Stage != GrowthStage.Ancient)
                {
                    continue;
                }

                foreach (PlantCare nearbyPlant in allPlants)
                {
                    if (nearbyPlant == null || nearbyPlant == ancientTree)
                    {
                        continue;
                    }

                    float distance = Vector2.Distance(ancientTree.transform.position, nearbyPlant.transform.position);
                    if (distance > ancientAuraRadius)
                    {
                        continue;
                    }

                    nearbyPlant.Soil.InfuseMagic(3f);
                    nearbyPlant.State.Nudge(0.5f);
                }
            }

            Clock.AdvanceDay();
            Weather.Advance(Clock.Season);
        }

        public void Sleep()
        {
            if (!IsSleeping)
            {
                StartCoroutine(SleepRoutine());
            }
        }

        private IEnumerator SleepRoutine()
        {
            IsSleeping = true;
            WhisperboughHud hud = WhisperboughHud.Instance;

            if (hud != null)
            {
                yield return hud.FadeRoutine(1f, 0.8f);
            }

            AdvanceNight();
            yield return new WaitForSeconds(0.5f);
            StartDay();

            if (hud != null)
            {
                yield return hud.FadeRoutine(0f, 0.8f);
            }

            IsSleeping = false;
        }

        // ---------------- debug helpers (used by the F1 panel)

        public void DebugSkipDays(int days)
        {
            for (int day = 0; day < days; day++)
            {
                AdvanceNight();
            }
            StartDay();
        }

        public void DebugSetSeason(Season season)
        {
            Clock.SetSeason(season);
            DayContext dayContext = Ctx();

            foreach (PlantCare plant in PlantCare.All)
            {
                if (plant != null)
                {
                    plant.State.RefreshMood(plant.Soil, dayContext);
                }
            }
        }

        public void DebugForceTomorrow(WeatherType weather)
        {
            Weather.ForceTomorrow(weather);
        }
    }
}
