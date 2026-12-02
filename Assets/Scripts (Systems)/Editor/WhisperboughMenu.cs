using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Whisperbough.Core;
using Whisperbough.Plants;

namespace Whisperbough.EditorTools
{
    public static class WhisperboughMenu
    {
        private const string PlantDataFolder = "Assets/Data/Plants";

        [MenuItem("Whisperbough/Set Up Current Scene")]
        public static void SetUpScene()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[Whisperbough] Stop Play mode first.");
                return;
            }

            string report = Whisperbough.Core.SceneSetup.EnsureAll();
            UnityEngine.SceneManagement.Scene activeScene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            Debug.Log("[Whisperbough] Scene set up:\n" + report + "\nSave the scene (Ctrl+S) to keep it.");
        }

        [MenuItem("Whisperbough/Add Plant Care To Selected Object")]
        public static void AddPlantCareToSelection()
        {
            foreach (GameObject selectedObject in Selection.gameObjects)
            {
                PlantCare plantCare = selectedObject.GetComponent<PlantCare>();
                if (plantCare == null)
                {
                    plantCare = Undo.AddComponent<PlantCare>(selectedObject);
                }

                plantCare.AutoDetectVisuals();
                EditorUtility.SetDirty(plantCare);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        [MenuItem("Whisperbough/Data/Create Default Plant Data Assets")]
        public static void CreateDefaultPlantData()
        {
            Directory.CreateDirectory(PlantDataFolder);
            AssetDatabase.Refresh();

            int createdCount = 0;
            foreach (PlantData plantData in PlantDefaults.CreateAll())
            {
                string assetPath = PlantDataFolder + "/" + plantData.name + ".asset";

                // Never overwrite the user's edits.
                if (File.Exists(assetPath))
                {
                    Object.DestroyImmediate(plantData);
                    continue;
                }

                AssetDatabase.CreateAsset(plantData, assetPath);
                createdCount++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Whisperbough] Created " + createdCount + " PlantData asset(s) in " + PlantDataFolder +
                      ". Drag one into the 'Data' slot of a PlantCare component to customise that species.");
        }
    }
}
