using System.Collections.Generic;
using UnityEngine;
using Whisperbough.Climate;
using Whisperbough.Hud;
using Whisperbough.Interaction;
using Whisperbough.Plants;

namespace Whisperbough.Core
{
    /// <summary>
    /// Wires the Whisperbough systems into the scene you already have: day/weather, HUD, interaction on the Player,
    /// a sleep spot on the house, and PlantCare on every plant that still uses the old 'Plant' script.
    /// Runs automatically when you press Play, and the menu Whisperbough > Set Up Current Scene runs it in the editor so it is saved in the scene.
    /// Safe to run repeatedly: it only adds what is missing.
    /// </summary>
    public static class SceneSetup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void RuntimeBoot()
        {
            // Only set up scenes that look like the game (a player or plants exist).
            if (Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include) == null
                && Object.FindAnyObjectByType<PlantCare>(FindObjectsInactive.Include) == null
                && FindLegacyPlantRoots().Count == 0)
            {
                return;
            }

            EnsureAll();
        }

        /// <summary>Adds anything missing. Returns a short human-readable report.</summary>
        public static string EnsureAll()
        {
            List<string> report = new List<string>();

            // Day and weather manager
            DayManager dayManager = Object.FindAnyObjectByType<DayManager>(FindObjectsInactive.Include);
            GameObject systemsObject;
            if (dayManager == null)
            {
                systemsObject = new GameObject("Whisperbough Systems");
                systemsObject.AddComponent<DayManager>();
                report.Add("added day/weather manager");
            }
            else
            {
                systemsObject = dayManager.gameObject;
            }

            // The HUD is built by hand in the editor (see the UI guide), so it is not created here.
            if (Object.FindAnyObjectByType<WhisperboughHud>(FindObjectsInactive.Include) == null)
            {
                report.Add("no WhisperboughHud in the scene: build the UI by hand (see the UI guide)");
            }

            if (systemsObject.GetComponent<WeatherVisuals>() == null)
            {
                systemsObject.AddComponent<WeatherVisuals>();
                report.Add("added weather visuals");
            }

            // Interaction on the player
            PlayerController player = Object.FindAnyObjectByType<PlayerController>(FindObjectsInactive.Include);
            if (player != null && player.GetComponent<PlayerInteractor>() == null)
            {
                player.gameObject.AddComponent<PlayerInteractor>();
                report.Add("added interaction to Player");
            }
            else if (player == null)
            {
                report.Add("no Player found (no PlayerController in scene)");
            }

            // Sleep spot on the house
            GameObject house = GameObject.Find("House_1");
            if (house != null && house.GetComponent<SleepSpot>() == null)
            {
                house.AddComponent<SleepSpot>();
                report.Add("added sleep spot to House_1");
            }
            else if (house == null)
            {
                report.Add("no object named House_1: add a SleepSpot to your house by hand");
            }

            // PlantCare on every old-style plant
            foreach (Transform plantRoot in FindLegacyPlantRoots())
            {
                bool alreadyHasCare = plantRoot.GetComponentInChildren<PlantCare>(true) != null
                    || plantRoot.GetComponentInParent<PlantCare>() != null;
                if (alreadyHasCare)
                {
                    continue;
                }

                PlantCare plantCare = plantRoot.gameObject.AddComponent<PlantCare>();
                plantCare.AutoDetectVisuals(); // saves the stage sprites into the component (matters in the editor)
                report.Add("added PlantCare to " + plantRoot.name);
            }

            return report.Count == 0 ? "Everything was already set up." : string.Join("\n", report);
        }

        /// <summary>Parents of the old click-to-water 'Plant' objects (or the plant itself if it has no parent).</summary>
        public static List<Transform> FindLegacyPlantRoots()
        {
            List<Transform> plantRoots = new List<Transform>();

            foreach (MonoBehaviour script in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
            {
                if (script == null || script.GetType().Name != "Plant")
                {
                    continue;
                }
                if (!script.gameObject.scene.IsValid())
                {
                    continue;
                }

                Transform root = script.transform.parent != null ? script.transform.parent : script.transform;
                if (!plantRoots.Contains(root))
                {
                    plantRoots.Add(root);
                }
            }

            return plantRoots;
        }
    }
}
