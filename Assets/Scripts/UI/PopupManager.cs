using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using YummySort.Gameplay;
using YummySort.Managers;

namespace YummySort.UI
{
    public class PopupManager : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject winPanel;
        public GameObject losePanel;
        public GameObject pausePanel;

        [Header("Texts")]
        public TextMeshProUGUI winTimeText;
        public TextMeshProUGUI loseMessageText;

        [Header("References")]
        private LevelController _levelController;
        private TimerController _timerController;

        private const string LEVEL_KEY = "CurrentLevelIndex";

        public void Initialize(LevelController levelController, TimerController timerController)
        {
            _levelController = levelController;
            _timerController = timerController;

            if (_levelController != null)
            {
                _levelController.OnLevelWin += HandleWin;
                _levelController.OnLevelLose += HandleLose;
            }

            // Hide all by default
            if (winPanel) winPanel.SetActive(false);
            if (losePanel) losePanel.SetActive(false);
            if (pausePanel) pausePanel.SetActive(false);
        }

        private void Start()
        {
            // Auto-initialize if refs found in scene
            if (_levelController == null) _levelController = FindFirstObjectByType<LevelController>();
            if (_timerController == null) _timerController = FindFirstObjectByType<TimerController>();
            
            if (_levelController != null && _timerController != null)
            {
                Initialize(_levelController, _timerController);
            }
        }

        #region Pause Flow
        public void OpenPause()
        {
            if (pausePanel) pausePanel.SetActive(true);
            Time.timeScale = 0f;
            if (_levelController) _levelController.Pause();
        }

        public void ResumeGame()
        {
            if (pausePanel) pausePanel.SetActive(false);
            Time.timeScale = 1f;
            if (_levelController) _levelController.Resume();
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        #endregion

        #region Win/Lose Logic
        private void HandleWin(int stars)
        {
            if (winPanel) winPanel.SetActive(true);
            if (_timerController != null && winTimeText != null)
            {
                int remaining = Mathf.FloorToInt(_timerController.RemainingTime);
                winTimeText.text = $"Time Bonus: {remaining}s";
            }
        }

        private void HandleLose()
        {
            if (losePanel) losePanel.SetActive(true);
            if (loseMessageText) loseMessageText.text = "TIME'S UP!";
        }

        public void NextLevel()
        {
            int currentIndex = PlayerPrefs.GetInt(LEVEL_KEY, 1);
            int nextIndex = currentIndex + 1;
            
            // Try loading next level to see if it exists
            var nextLevel = Resources.Load<Data.LevelData>($"Data/Levels/Level_{nextIndex}");
            if (nextLevel == null)
            {
                // Loop back to level 1
                nextIndex = 1;
            }

            PlayerPrefs.SetInt(LEVEL_KEY, nextIndex);
            PlayerPrefs.Save();

            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            // Check if MainMenu scene exists
            bool hasMenu = false;
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (path.Contains("MainMenu") || path.Contains("Home"))
                {
                    hasMenu = true;
                    SceneManager.LoadScene(i);
                    break;
                }
            }

            if (!hasMenu)
            {
                // Fallback to Level 1
                PlayerPrefs.SetInt(LEVEL_KEY, 1);
                PlayerPrefs.Save();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
        #endregion
    }
}
