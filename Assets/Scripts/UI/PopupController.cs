using UnityEngine;
using UnityEngine.UI;
using TMPro;
using YummySort.Gameplay;
using YummySort.Managers;

namespace YummySort.UI
{
    /// <summary>
    /// Manages the visibility of Win, Lose, and Pause panels.
    /// </summary>
    public class PopupController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject losePanel;
        [SerializeField] private GameObject pausePanel;

        [Header("Win Elements")]
        [SerializeField] private GameObject[] stars;
        [SerializeField] private Button winRestartButton;
        [SerializeField] private Button nextLevelButton;

        [Header("Lose Elements")]
        [SerializeField] private Button loseRestartButton;

        [Header("Pause Elements")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;

        [Header("References")]
        [SerializeField] private LevelController _levelController;

        public void Initialize(LevelController levelController)
        {
            if (levelController != null) _levelController = levelController;
            if (_levelController == null) return;

            _levelController.OnLevelWin += HandleWin;
            _levelController.OnLevelLose += HandleLose;

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners();
                resumeButton.onClick.AddListener(() => {
                    if (pausePanel != null) pausePanel.SetActive(false);
                    _levelController.Resume();
                });
            }

            if (winRestartButton != null)
            {
                winRestartButton.onClick.RemoveAllListeners();
                winRestartButton.onClick.AddListener(() => GameplayStarter.Instance?.RestartCurrentLevel());
            }

            if (loseRestartButton != null)
            {
                loseRestartButton.onClick.RemoveAllListeners();
                loseRestartButton.onClick.AddListener(() => GameplayStarter.Instance?.RestartCurrentLevel());
            }

            if (pauseRestartButton != null)
            {
                pauseRestartButton.onClick.RemoveAllListeners();
                pauseRestartButton.onClick.AddListener(() => GameplayStarter.Instance?.RestartCurrentLevel());
            }
        }

        public void ShowPause()
        {
            if (pausePanel != null) pausePanel.SetActive(true);
        }

        private void HandleWin(int starCount)
        {
            if (winPanel != null) winPanel.SetActive(true);
            if (stars != null)
            {
                for (int i = 0; i < stars.Length; i++)
                {
                    if (stars[i] != null) stars[i].SetActive(i < starCount);
                }
            }
        }

        private void HandleLose()
        {
            if (losePanel != null) losePanel.SetActive(true);
        }
    }
}
