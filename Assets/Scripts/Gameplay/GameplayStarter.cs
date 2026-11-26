using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using YummySort.Data;
using YummySort.Managers;
using YummySort.UI;
using YummySort.Gameplay;

namespace YummySort.Gameplay
{
    /// <summary>
    /// Simple entry point to kick off the gameplay loop.
    /// </summary>
    public class GameplayStarter : Singleton<GameplayStarter>
    {
        [Header("References")]
        [SerializeField] private LevelController levelController;
        [SerializeField] private LevelData levelData;
        [SerializeField] private List<FoodData> foodRegistry;

        [Header("UI References")]
        [SerializeField] private GameplayHUD hud;
        [SerializeField] private PopupController popupController;

        protected override void Awake()
        {
            base.Awake();
        }

        private void Start()
        {
            if (levelController == null || levelData == null)
            {
                Debug.LogError("GameplayStarter: Missing references!");
                return;
            }

            // Create the lookup function
            Dictionary<string, FoodData> lookupTable = new Dictionary<string, FoodData>();
            foreach (var food in foodRegistry)
            {
                if (food != null && !lookupTable.ContainsKey(food.foodId))
                {
                    lookupTable.Add(food.foodId, food);
                }
            }

            levelController.StartLevel(levelData, (id) => 
            {
                lookupTable.TryGetValue(id, out var data);
                return data;
            });

            // Initialize UI
            if (hud != null)
                hud.Initialize(levelData, levelController.TimerController, levelController.LevelManager.ProgressController, levelController);
            
            if (popupController != null)
                popupController.Initialize(levelController);
        }

        public void RestartCurrentLevel()
        {
            // Simple scene reload to reset all states
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
