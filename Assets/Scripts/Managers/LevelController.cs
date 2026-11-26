using System;
using System.Linq;
using UnityEngine;
using YummySort.Data;
using YummySort.Gameplay;

namespace YummySort.Managers
{
    /// <summary>
    /// Controls the high-level flow and state of the level.
    /// Evaluates win/loss conditions.
    /// </summary>
    public class LevelController : MonoBehaviour
    {
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private TimerController timerController;
        
        public LevelManager LevelManager => levelManager;
        public TimerController TimerController => timerController;

        private LevelData _currentLevelData;
        private bool _isLevelActive;
        private GameState _currentGameState = GameState.Loading;

        public event Action<int> OnLevelWin; // stars count
        public event Action OnLevelLose;

        public void StartLevel(LevelData levelData, Func<string, FoodData> foodLookup)
        {
            _currentLevelData = levelData;
            levelManager.SetupLevel(levelData, foodLookup);
            
            timerController.Initialize(levelData.startTimeSeconds);
            timerController.OnTimeout += HandleTimeout;
            
            _isLevelActive = true;
            _currentGameState = GameState.Playing;
            timerController.StartTimer();
        }

        public void Pause()
        {
            if (!_isLevelActive) return;
            _currentGameState = GameState.Paused;
            timerController.StopTimer();
        }

        public void Resume()
        {
            if (!_isLevelActive) return;
            _currentGameState = GameState.Playing;
            timerController.StartTimer();
        }

        private void Update()
        {
            if (!_isLevelActive) return;
            
            EvaluateGameState();
        }

        private void EvaluateGameState()
        {
            if (_currentGameState != GameState.Playing) return;

            // Check Win
            if (levelManager.AllRuntimes.All(i => i.CurrentState == FoodState.Removed))
            {
                TriggerWin();
                return;
            }

            // Check Lose (Timeout)
            if (timerController.RemainingTime <= 0)
            {
                TriggerLose();
                return;
            }
        }

        private void TriggerWin()
        {
            if (!_isLevelActive) return;
            _isLevelActive = false;
            
            timerController.StopTimer();
            _currentGameState = GameState.Win;

            int stars = CalculateStars(timerController.RemainingTime);
            OnLevelWin?.Invoke(stars);
        }

        private void TriggerLose()
        {
            if (!_isLevelActive) return;
            _isLevelActive = false;

            timerController.StopTimer();
            _currentGameState = GameState.Lose;
            OnLevelLose?.Invoke();
        }

        private void HandleTimeout()
        {
            if (_isLevelActive) TriggerLose();
        }

        private int CalculateStars(float remainingTime)
        {
            if (remainingTime >= _currentLevelData.starTimeThresholds.x) return 3;
            if (remainingTime >= _currentLevelData.starTimeThresholds.y) return 2;
            return 1;
        }

        private void OnDestroy()
        {
        }
    }
}
