using UnityEngine;
using UnityEngine.UI;
using TMPro;
using YummySort.Data;
using YummySort.Gameplay;
using YummySort.Managers;

namespace YummySort.UI
{
    /// <summary>
    /// Manages the in-game heads-up display.
    /// </summary>
    public class GameplayHUD : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private Slider progressSlider;
        [SerializeField] private Button pauseButton;

        [Header("References")]
        [SerializeField] private TimerController _timer;
        [SerializeField] private LevelController _levelController;

        private ProgressController _progress;

        public void Initialize(LevelData levelData, TimerController timer, ProgressController progress, LevelController controller)
        {
            if (timer != null) _timer = timer;
            if (controller != null) _levelController = controller;
            _progress = progress;

            if (levelText != null && levelData != null)
                levelText.text = $"Level {levelData.levelId}";
            
            if (_timer != null)
                _timer.OnTick += UpdateTimerUI;
            
            if (_progress != null)
                _progress.OnProgressChanged += UpdateProgressUI;
            
            if (pauseButton != null && _levelController != null)
            {
                pauseButton.onClick.RemoveAllListeners();
                pauseButton.onClick.AddListener(_levelController.Pause);
            }
        }

        private void OnDestroy()
        {
            if (_timer != null) _timer.OnTick -= UpdateTimerUI;
            if (_progress != null) _progress.OnProgressChanged -= UpdateProgressUI;
        }

        private void UpdateTimerUI(float remainingTime)
        {
            if (timerText == null) return;

            int minutes = Mathf.FloorToInt(remainingTime / 60);
            int seconds = Mathf.FloorToInt(remainingTime % 60);
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);
            
            if (remainingTime <= 10f)
                timerText.color = Color.red;
            else
                timerText.color = Color.white;
        }

        private void UpdateProgressUI(float progress, int current, int total)
        {
            if (progressSlider != null)
                progressSlider.value = progress;
        }
    }
}
