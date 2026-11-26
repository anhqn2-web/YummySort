using System;
using System.Collections.Generic;
using UnityEngine;
using YummySort.Data;
using YummySort.Gameplay;
using YummySort.UI;

namespace YummySort.Managers
{
    /// <summary>
    /// Responsible for loading level data and instantiating the gameplay environment.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject foodItemPrefab;
        [SerializeField] private Transform shelfRoot;

        public ProgressController ProgressController { get; private set; }
        
        private readonly List<FoodItem> _spawnedViews = new List<FoodItem>();
        private readonly List<FoodRuntime> _allRuntimes = new List<FoodRuntime>();
        private readonly Dictionary<FoodRuntime, FoodItem> _runtimeToView = new Dictionary<FoodRuntime, FoodItem>();
        private ShelfPlate[] _plates;

        public IReadOnlyList<FoodRuntime> AllRuntimes => _allRuntimes;

        public FoodItem GetViewForRuntime(FoodRuntime runtime)
        {
            _runtimeToView.TryGetValue(runtime, out var view);
            return view;
        }

        public void SetupLevel(LevelData levelData, Func<string, FoodData> foodLookup)
        {
            // Clear previous
            foreach (var view in _spawnedViews) if(view != null) Destroy(view.gameObject);
            _spawnedViews.Clear();
            _allRuntimes.Clear();
            _runtimeToView.Clear();

            // Initialize logic
            ProgressController = new ProgressController();
            ProgressController.Initialize(levelData.foodInstances.Count);

            _plates = shelfRoot.GetComponentsInChildren<ShelfPlate>();
            for (int i = 0; i < _plates.Length; i++)
            {
                _plates[i].Initialize(i);
            }

            ShelfPlate.OnRequestPromotion += HandleRequestPromotion;

            // Instantiate Views
            foreach (var spawnData in levelData.foodInstances)
            {
                var foodData = foodLookup(spawnData.foodId);
                var runtime = new FoodRuntime(spawnData, foodData);
                _allRuntimes.Add(runtime);

                var go = Instantiate(foodItemPrefab, shelfRoot);
                var view = go.GetComponent<FoodItem>();
                view.LinkRuntime(runtime);
                _spawnedViews.Add(view);
                _runtimeToView.Add(runtime, view);

                // Track removal for progress
                runtime.OnStateChanged += (r, state) => {
                    if (state == FoodState.Removed) ProgressController.IncrementRemoved();
                };

                // Place in plate
                if (spawnData.plateIndex >= 0 && spawnData.plateIndex < _plates.Length)
                {
                    var plate = _plates[spawnData.plateIndex];
                    if (spawnData.layer == 0) // Front
                    {
                        plate.PlaceItem(view, spawnData.slotIndex);
                    }
                    else // Back
                    {
                        plate.AddFoodToBackLayer(runtime);
                        view.gameObject.SetActive(false); // Hide until promoted
                        view.SetPlate(plate, spawnData.slotIndex);
                    }
                }
            }
        }

        private void OnDestroy()
        {
            ShelfPlate.OnRequestPromotion -= HandleRequestPromotion;
        }

        private void HandleRequestPromotion(ShelfPlate plate, FoodRuntime runtime, int slotIndex)
        {
            var view = GetViewForRuntime(runtime);
            if (view != null)
            {
                view.gameObject.SetActive(true);
                plate.PlaceItem(view, slotIndex);
            }
        }
    }
}
