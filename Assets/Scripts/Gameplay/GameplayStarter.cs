using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using YummySort.Data;
using YummySort.Managers;
using YummySort.UI;

namespace YummySort.Gameplay
{
    /// <summary>
    /// Simple entry point to kick off the gameplay loop per scene load.
    /// </summary>
    public class GameplayStarter : MonoBehaviour
    {
        public static GameplayStarter Instance { get; private set; }

        [Header("References")]
        [SerializeField] private LevelController levelController;
        [SerializeField] private LevelData levelData;
        [SerializeField] private List<FoodData> foodRegistry;

        [Header("UI References")]
        [SerializeField] private GameplayHUD hud;
        [SerializeField] private PopupController popupController;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (levelController == null)
            {
                Debug.LogError("GameplayStarter: Missing LevelController reference!");
                return;
            }

            int currentLevelIndex = PlayerPrefs.GetInt("CurrentLevelIndex", 1);
            LevelData loadedLevel = Resources.Load<LevelData>($"Data/Levels/Level_{currentLevelIndex}");

            if (loadedLevel != null)
            {
                levelData = loadedLevel;
            }
            else if (levelData == null)
            {
                levelData = Resources.Load<LevelData>("Data/Levels/Level_1");
            }

            if (levelData == null)
            {
                Debug.LogError("GameplayStarter: No LevelData found!");
                return;
            }

            int finalLevelId = levelData.levelId;
            if (finalLevelId <= 0)
            {
                string n = levelData.name;
                if (n.Contains("_"))
                {
                    string suffix = n.Substring(n.LastIndexOf('_') + 1);
                    int.TryParse(suffix, out finalLevelId);
                }
            }
            if (finalLevelId <= 0) finalLevelId = currentLevelIndex;

            PlayerPrefs.SetInt("CurrentLevelIndex", finalLevelId > 0 ? finalLevelId : 1);
            PlayerPrefs.Save();

            Dictionary<string, FoodData> lookupTable = new Dictionary<string, FoodData>();
            if (foodRegistry != null)
            {
                foreach (var food in foodRegistry)
                {
                    if (food != null && !string.IsNullOrEmpty(food.foodId) && !lookupTable.ContainsKey(food.foodId))
                    {
                        lookupTable.Add(food.foodId, food);
                    }
                }
            }

            FoodData[] resourceFoods = Resources.LoadAll<FoodData>("Data/Foods");
            if (resourceFoods != null)
            {
                foreach (var food in resourceFoods)
                {
                    if (food != null && !string.IsNullOrEmpty(food.foodId) && !lookupTable.ContainsKey(food.foodId))
                    {
                        lookupTable.Add(food.foodId, food);
                    }
                }
            }

            levelController.StartLevel(levelData, (id) =>
            {
                if (string.IsNullOrEmpty(id)) return null;
                lookupTable.TryGetValue(id, out var data);
                return data;
            });

            if (hud != null)
                hud.Initialize(levelData, levelController.TimerController, levelController.LevelManager.ProgressController, levelController);

            if (popupController != null)
                popupController.Initialize(levelController);
        }

        public void RestartCurrentLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}