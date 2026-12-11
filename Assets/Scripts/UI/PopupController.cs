using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using YummySort.Data;
using YummySort.Gameplay;
using YummySort.Managers;

namespace YummySort.UI
{
    public class PopupController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject losePanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject unlockBoosterPanel;

        [Header("Win Elements")]
        [SerializeField] private GameObject[] stars;
        [SerializeField] private Button winRestartButton;
        [SerializeField] private Button nextLevelButton;

        [Header("Unlock Booster Elements")]
        [SerializeField] private Button closeUnlockBoosterButton;
        [SerializeField] private Transform unlockGlowAura;

        [Header("Lose Elements")]
        [SerializeField] private Button loseRestartButton;
        [SerializeField] private float reviveBonusSeconds = 60f;

        [Header("Pause Elements")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;

        [Header("References")]
        [SerializeField] private LevelController _levelController;

        private const string UNLOCK_KEY = "BoostersUnlocked_v1";
        private int _startedLevelIndex = 1;
        private bool _hasHandledWin = false;
        private bool _hasHandledLose = false;
        private bool _isTransitioning = false;

        private void Awake()
        {
            _startedLevelIndex = Mathf.Max(1, PlayerPrefs.GetInt("CurrentLevelIndex", 1));
            _hasHandledWin = false;
            _hasHandledLose = false;
            _isTransitioning = false;

            if (unlockBoosterPanel == null)
            {
                Transform found = transform.Find("UnlockBoosterPanel");
                if (found != null) unlockBoosterPanel = found.gameObject;
            }

            if (unlockBoosterPanel != null && closeUnlockBoosterButton == null)
                closeUnlockBoosterButton = unlockBoosterPanel.GetComponentInChildren<Button>(true);

            if (closeUnlockBoosterButton != null)
            {
                closeUnlockBoosterButton.onClick.RemoveAllListeners();
                closeUnlockBoosterButton.onClick.AddListener(CloseUnlockBooster);
            }

            if (unlockBoosterPanel != null)
                unlockBoosterPanel.SetActive(false);
        }

        private void Update()
        {
            if (unlockBoosterPanel != null && unlockBoosterPanel.activeSelf && unlockGlowAura != null)
                unlockGlowAura.Rotate(0f, 0f, -35f * Time.unscaledDeltaTime);
        }

        public void Initialize(LevelController levelController)
        {
            _startedLevelIndex = Mathf.Max(1, PlayerPrefs.GetInt("CurrentLevelIndex", 1));
            _hasHandledWin = false;
            _hasHandledLose = false;
            _isTransitioning = false;

            if (_levelController != null)
            {
                _levelController.OnLevelWin -= HandleWin;
                _levelController.OnLevelLose -= HandleLose;
            }

            if (levelController != null)
                _levelController = levelController;

            if (_levelController == null) return;

            _levelController.OnLevelWin += HandleWin;
            _levelController.OnLevelLose += HandleLose;

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners();
                resumeButton.onClick.AddListener(ResumeGame);
            }

            if (winRestartButton != null)
            {
                winRestartButton.onClick.RemoveAllListeners();
                winRestartButton.onClick.AddListener(RestartLevel);
            }

            if (loseRestartButton != null)
            {
                loseRestartButton.onClick.RemoveAllListeners();
                loseRestartButton.onClick.AddListener(RestartLevel);
            }

            if (pauseRestartButton != null)
            {
                pauseRestartButton.onClick.RemoveAllListeners();
                pauseRestartButton.onClick.AddListener(RestartLevel);
            }

            if (nextLevelButton != null)
            {
                nextLevelButton.onClick.RemoveAllListeners();
                nextLevelButton.onClick.AddListener(NextLevel);
            }
        }

        private void OnDestroy()
        {
            if (_levelController != null)
            {
                _levelController.OnLevelWin -= HandleWin;
                _levelController.OnLevelLose -= HandleLose;
            }
        }

        public void ShowPause()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (pausePanel != null) pausePanel.SetActive(true);
        }

        public void ResumeGame()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (pausePanel != null) pausePanel.SetActive(false);

            if (_levelController != null)
                _levelController.Resume();
            else
                Time.timeScale = 1f;
        }

        public void CloseUnlockBooster()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (unlockBoosterPanel != null)
                unlockBoosterPanel.SetActive(false);

            FindFirstObjectByType<BoosterBarController>()?.RefreshUI();
        }

        public void Revive()
        {
            AudioManager.Instance?.PlayButtonClick();
            _hasHandledLose = false;

            if (losePanel != null)
                losePanel.SetActive(false);

            float bonusTime = reviveBonusSeconds > 0f ? reviveBonusSeconds : 60f;
            Time.timeScale = 1f;

            if (_levelController != null)
            {
                ResetAndSetTimer(_levelController.TimerController, bonusTime);
                UnlockPlayingState(_levelController);

                if (_levelController.LevelManager != null)
                    UnlockPlayingState(_levelController.LevelManager);

                _levelController.Resume();
            }
        }

        public void RestartLevel()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            AudioManager.Instance?.PlayButtonClick();
            Time.timeScale = 1f;

            PlayerPrefs.SetInt("CurrentLevelIndex", _startedLevelIndex);
            PlayerPrefs.Save();

            if (GameplayStarter.Instance != null)
                GameplayStarter.Instance.RestartCurrentLevel();
            else
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void NextLevel()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            AudioManager.Instance?.PlayButtonClick();
            Time.timeScale = 1f;

            int nextIdx = _startedLevelIndex + 1;
            if (Resources.Load<LevelData>($"Data/Levels/Level_{nextIdx}") != null)
            {
                PlayerPrefs.SetInt("CurrentLevelIndex", nextIdx);
                PlayerPrefs.Save();

                if (GameplayStarter.Instance != null)
                    GameplayStarter.Instance.RestartCurrentLevel();
                else
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            else
            {
                SceneManager.LoadScene("LevelSelect");
            }
        }

        public void GoHome()
        {
            if (_isTransitioning) return;
            _isTransitioning = true;

            AudioManager.Instance?.PlayButtonClick();
            Time.timeScale = 1f;
            SceneManager.LoadScene("LevelSelect");
        }

        private void HandleWin(int starCount)
        {
            if (_hasHandledWin) return;
            _hasHandledWin = true;

            AudioManager.Instance?.PlayWin();

            int validStars = Mathf.Clamp(starCount, 1, 3);

            int prevBest = PlayerPrefs.GetInt($"LevelStars_{_startedLevelIndex}", 0);
            if (validStars > prevBest)
                PlayerPrefs.SetInt($"LevelStars_{_startedLevelIndex}", validStars);

            int currentUnlocked = PlayerPrefs.GetInt("UnlockedLevel", 1);
            if (_startedLevelIndex >= currentUnlocked)
                PlayerPrefs.SetInt("UnlockedLevel", _startedLevelIndex + 1);

            PlayerPrefs.SetInt("CurrentLevelIndex", _startedLevelIndex);
            PlayerPrefs.Save();

            if (winPanel != null) winPanel.SetActive(true);
            if (stars != null)
            {
                for (int i = 0; i < stars.Length; i++)
                {
                    if (stars[i] != null) stars[i].SetActive(i < validStars);
                }
            }

            if (PlayerPrefs.GetInt(UNLOCK_KEY, 0) == 0)
            {
                PlayerPrefs.SetInt(UNLOCK_KEY, 1);
                PlayerPrefs.SetInt("Booster_0", PlayerPrefs.GetInt("Booster_0", 0) + 2);
                PlayerPrefs.SetInt("Booster_1", PlayerPrefs.GetInt("Booster_1", 0) + 2);
                PlayerPrefs.Save();

                FindFirstObjectByType<BoosterBarController>()?.RefreshUI();

                if (unlockBoosterPanel != null)
                    StartCoroutine(ShowUnlockBoosterDelayed(0.35f));
            }
        }

        private IEnumerator ShowUnlockBoosterDelayed(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (unlockBoosterPanel != null)
            {
                unlockBoosterPanel.transform.SetAsLastSibling();
                unlockBoosterPanel.SetActive(true);
            }
        }

        private void HandleLose()
        {
            if (_hasHandledLose) return;
            _hasHandledLose = true;

            AudioManager.Instance?.PlayLose();
            if (losePanel != null) losePanel.SetActive(true);
        }

        private void UnlockPlayingState(object controllerObj)
        {
            if (controllerObj == null) return;

            var type = controllerObj.GetType();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            foreach (var field in type.GetFields(flags))
            {
                string lower = field.Name.ToLower();
                if (field.FieldType == typeof(bool))
                {
                    if (lower.Contains("gameover") || lower.Contains("ended") || lower.Contains("lose") || lower.Contains("lost") || lower.Contains("stop") || lower.Contains("pause"))
                        field.SetValue(controllerObj, false);
                    else if (lower.Contains("play") || lower.Contains("active") || lower.Contains("running"))
                        field.SetValue(controllerObj, true);
                }
                else if (field.FieldType.IsEnum)
                {
                    SetPlayingEnumValue(controllerObj, field.FieldType, val => field.SetValue(controllerObj, val));
                }
            }

            foreach (var prop in type.GetProperties(flags))
            {
                if (prop.CanWrite && prop.PropertyType.IsEnum)
                    SetPlayingEnumValue(controllerObj, prop.PropertyType, val => prop.SetValue(controllerObj, val));
            }
        }

        private void SetPlayingEnumValue(object target, Type enumType, Action<object> setter)
        {
            string[] candidates = { "Playing", "InGame", "Running", "Active" };
            foreach (string candidate in candidates)
            {
                foreach (string name in Enum.GetNames(enumType))
                {
                    if (string.Equals(name, candidate, StringComparison.OrdinalIgnoreCase))
                    {
                        setter(Enum.Parse(enumType, name));
                        return;
                    }
                }
            }
        }

        private void ResetAndSetTimer(object timerObj, float seconds)
        {
            if (timerObj == null) return;

            var type = timerObj.GetType();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            var resetMethod = type.GetMethod("StartTimer", flags)
                           ?? type.GetMethod("ResetTimer", flags)
                           ?? type.GetMethod("SetTime", flags);
            if (resetMethod != null && resetMethod.GetParameters().Length == 1 && resetMethod.GetParameters()[0].ParameterType == typeof(float))
                resetMethod.Invoke(timerObj, new object[] { seconds });

            foreach (var field in type.GetFields(flags))
            {
                string lower = field.Name.ToLower();
                if (field.FieldType == typeof(float))
                {
                    if (lower.Contains("tick") || lower.Contains("accum")) continue;
                    if (lower.Contains("remain") || lower.Contains("left")) field.SetValue(timerObj, seconds);
                    else if (lower.Contains("elapsed") || lower.Contains("pass")) field.SetValue(timerObj, 0f);
                    else if (lower.Contains("duration") || lower.Contains("total") || lower.Contains("max"))
                    {
                        if ((float)field.GetValue(timerObj) < seconds)
                            field.SetValue(timerObj, seconds);
                    }
                }
                else if (field.FieldType == typeof(bool))
                {
                    if (lower.Contains("expire") || lower.Contains("timeup") || lower.Contains("finish") || lower.Contains("end") || lower.Contains("stop") || lower.Contains("pause"))
                        field.SetValue(timerObj, false);
                    else if (lower.Contains("run") || lower.Contains("active") || lower.Contains("count"))
                        field.SetValue(timerObj, true);
                }
            }

            var updateUiMethod = type.GetMethod("UpdateDisplay", flags)
                              ?? type.GetMethod("UpdateUI", flags)
                              ?? type.GetMethod("RefreshUI", flags);
            if (updateUiMethod != null && updateUiMethod.GetParameters().Length == 0)
                updateUiMethod.Invoke(timerObj, null);
        }
    }
}