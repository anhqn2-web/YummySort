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

        [Header("Buttons")]
        public Button pauseButton;
        public Button resumeButton;
        public Button nextLevelButton;
        public Button reviveButton;
        public Button[] restartButtons;
        public Button[] homeButtons;

        [Header("Texts")]
        public TextMeshProUGUI winTimeText;
        public TextMeshProUGUI loseMessageText;

        [Header("Settings")]
        public float reviveBonusSeconds = 30f;

        private LevelController _levelController;
        private TimerController _timerController;
        private bool _buttonsBound;

        private const string LEVEL_KEY = "CurrentLevelIndex";

        public void Initialize(LevelController levelController, TimerController timerController)
        {
            _levelController = levelController;
            _timerController = timerController;

            if (_levelController != null)
            {
                _levelController.OnLevelWin -= HandleWin;
                _levelController.OnLevelLose -= HandleLose;
                _levelController.OnLevelWin += HandleWin;
                _levelController.OnLevelLose += HandleLose;
            }

            if (winPanel) winPanel.SetActive(false);
            if (losePanel) losePanel.SetActive(false);
            if (pausePanel) pausePanel.SetActive(false);
        }

        private void Start()
        {
            if (_levelController == null) _levelController = FindFirstObjectByType<LevelController>();
            if (_timerController == null) _timerController = FindFirstObjectByType<TimerController>();

            if (_levelController != null && _timerController != null)
            {
                Initialize(_levelController, _timerController);
            }

            BindButtons();
        }

        private void BindButtons()
        {
            if (_buttonsBound) return;
            _buttonsBound = true;

            BindSingleButton(pauseButton, OpenPause);
            BindSingleButton(resumeButton, ResumeGame);
            BindSingleButton(nextLevelButton, NextLevel);
            BindSingleButton(reviveButton, Revive);

            if (restartButtons != null)
            {
                foreach (var btn in restartButtons)
                    BindSingleButton(btn, RestartLevel);
            }

            if (homeButtons != null)
            {
                foreach (var btn in homeButtons)
                    BindSingleButton(btn, GoToMainMenu);
            }
        }

        private void BindSingleButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            if (btn == null) return;
            if (btn.onClick.GetPersistentEventCount() == 0)
            {
                btn.onClick.AddListener(action);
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
            if (HeartManager.Instance != null && !HeartManager.Instance.TryConsumeHeart())
            {
                // Hết tim thì đưa về MainMenu để chờ hồi tim
                GoToMainMenu();
                return;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        #endregion

        #region Win / Lose / Revive Flow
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

        public void Revive()
        {
            if (losePanel) losePanel.SetActive(false);
            Time.timeScale = 1f;
            if (_levelController) _levelController.Resume();
            if (_timerController != null)
            {
                _timerController.Initialize(reviveBonusSeconds);
                _timerController.StartTimer();
            }
        }

        public void NextLevel()
        {
            int currentIndex = PlayerPrefs.GetInt(LEVEL_KEY, 1);
            int nextIndex = currentIndex + 1;

            var nextLevel = Resources.Load<Data.LevelData>($"Data/Levels/Level_{nextIndex}");
            if (nextLevel == null)
            {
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
                PlayerPrefs.SetInt(LEVEL_KEY, 1);
                PlayerPrefs.Save();
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }
        #endregion
    }
}