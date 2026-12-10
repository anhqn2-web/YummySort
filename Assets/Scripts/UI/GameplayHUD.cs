using System.Collections.Generic;
using System.Linq;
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

        [Header("Level Selector")]
        [SerializeField] private Button levelBadgeButton;
        [SerializeField] private GameObject levelSelectorOverlay;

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
            {
                int displayLevel = levelData.levelId;
                if (displayLevel <= 0)
                {
                    // Fallback 1: Try parse from name (e.g. Level_5)
                    string name = levelData.name;
                    if (name.Contains("_"))
                    {
                        string suffix = name.Substring(name.LastIndexOf('_') + 1);
                        int.TryParse(suffix, out displayLevel);
                    }
                    
                    // Fallback 2: PlayerPrefs
                    if (displayLevel <= 0)
                        displayLevel = PlayerPrefs.GetInt("CurrentLevelIndex", 1);
                }
                levelText.text = $"Level {displayLevel}";
            }
            
            if (_timer != null)
                _timer.OnTick += UpdateTimerUI;
            
            if (_progress != null)
                _progress.OnProgressChanged += UpdateProgressUI;
            
            if (pauseButton != null && _levelController != null)
            {
                pauseButton.onClick.RemoveAllListeners();
                pauseButton.onClick.AddListener(_levelController.Pause);
            }

            // Quick Level Selector Setup
            SetupLevelSelector();
        }

        private void SetupLevelSelector()
        {
            // If button not assigned, try to find it on levelText or its parent (LevFrame)
            if (levelBadgeButton == null && levelText != null)
            {
                levelBadgeButton = levelText.GetComponent<Button>();
                if (levelBadgeButton == null && levelText.transform.parent != null)
                    levelBadgeButton = levelText.transform.parent.GetComponent<Button>();
                
                // If still null, add one to the parent if it has an image (LevFrame usually does)
                if (levelBadgeButton == null && levelText.transform.parent != null)
                {
                    var parent = levelText.transform.parent;
                    if (parent.GetComponent<Image>() != null)
                        levelBadgeButton = parent.gameObject.AddComponent<Button>();
                }
            }

            if (levelBadgeButton != null)
            {
                levelBadgeButton.onClick.RemoveAllListeners();
                levelBadgeButton.onClick.AddListener(ToggleLevelSelector);
            }
        }

        private void ToggleLevelSelector()
        {
            if (levelSelectorOverlay == null)
            {
                CreateLevelSelectorOverlay();
            }
            else
            {
                levelSelectorOverlay.SetActive(!levelSelectorOverlay.activeSelf);
                if (levelSelectorOverlay.activeSelf)
                {
                    if (_levelController != null) _levelController.Pause();
                    else Time.timeScale = 0f;
                }
                else
                {
                    if (_levelController != null) _levelController.Resume();
                    else Time.timeScale = 1f;
                }
            }
        }

        private void CreateLevelSelectorOverlay()
        {
            // Create a simple full-screen overlay programmatically
            GameObject overlay = new GameObject("LevelSelectorOverlay");
            overlay.transform.SetParent(transform.root, false);
            levelSelectorOverlay = overlay;

            RectTransform rt = overlay.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            Image bg = overlay.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.85f);

            // Scroll View
            GameObject scrollGo = new GameObject("ScrollView");
            scrollGo.transform.SetParent(overlay.transform, false);
            RectTransform scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.sizeDelta = new Vector2(600, 800);
            scrollGo.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 1f);
            ScrollRect sr = scrollGo.AddComponent<ScrollRect>();

            // Viewport
            GameObject viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(scrollGo.transform, false);
            RectTransform viewRt = viewportGo.AddComponent<RectTransform>();
            viewRt.anchorMin = Vector2.zero;
            viewRt.anchorMax = Vector2.one;
            viewRt.sizeDelta = Vector2.zero;
            viewportGo.AddComponent<RectMask2D>();
            sr.viewport = viewRt;

            // Content
            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportGo.transform, false);
            RectTransform contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0, 1);
            contentRt.anchorMax = new Vector2(1, 1);
            contentRt.pivot = new Vector2(0.5f, 1);
            contentRt.sizeDelta = new Vector2(0, 0);
            sr.content = contentRt;

            VerticalLayoutGroup vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 20, 20);
            vlg.spacing = 10;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;
            vlg.childAlignment = TextAnchor.UpperCenter;

            ContentSizeFitter csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Load all LevelData from Resources/Data/Levels
            LevelData[] levels = Resources.LoadAll<LevelData>("Data/Levels");
            // Sort them by ID or Name
            var sortedLevels = levels.OrderBy(l => {
                int id = l.levelId;
                if (id <= 0)
                {
                    string n = l.name;
                    if (n.Contains("_")) int.TryParse(n.Substring(n.LastIndexOf('_') + 1), out id);
                }
                return id;
            }).ToList();

            foreach (var level in sortedLevels)
            {
                int id = level.levelId;
                if (id <= 0)
                {
                    string n = level.name;
                    if (n.Contains("_")) int.TryParse(n.Substring(n.LastIndexOf('_') + 1), out id);
                }
                if (id <= 0) id = 1;

                GameObject btnGo = new GameObject($"Level_{id}_Btn");
                btnGo.transform.SetParent(contentRt, false);
                RectTransform btnRt = btnGo.AddComponent<RectTransform>();
                btnRt.sizeDelta = new Vector2(500, 80);

                Image btnImg = btnGo.AddComponent<Image>();
                btnImg.color = new Color(0.4f, 0.4f, 0.4f, 1f);
                Button btn = btnGo.AddComponent<Button>();

                GameObject txtGo = new GameObject("Text");
                txtGo.transform.SetParent(btnGo.transform, false);
                TextMeshProUGUI txt = txtGo.AddComponent<TextMeshProUGUI>();
                txt.text = $"Play Level {id}";
                txt.alignment = TextAlignmentOptions.Center;
                txt.fontSize = 32;
                txt.color = Color.white;
                RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.sizeDelta = Vector2.zero;

                int selectedId = id;
                btn.onClick.AddListener(() => SelectLevel(selectedId));
            }

            // Close button
            GameObject closeGo = new GameObject("CloseBtn");
            closeGo.transform.SetParent(overlay.transform, false);
            RectTransform closeRt = closeGo.AddComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1, 1);
            closeRt.anchorMax = new Vector2(1, 1);
            closeRt.anchoredPosition = new Vector2(-50, -50);
            closeRt.sizeDelta = new Vector2(80, 80);
            closeGo.AddComponent<Image>().color = Color.red;
            closeGo.AddComponent<Button>().onClick.AddListener(ToggleLevelSelector);

            if (_levelController != null) _levelController.Pause();
            else Time.timeScale = 0f;
        }

        private void SelectLevel(int levelNumber)
        {
            PlayerPrefs.SetInt("CurrentLevelIndex", levelNumber);
            PlayerPrefs.Save();
            
            if (GameplayStarter.Instance != null)
                GameplayStarter.Instance.RestartCurrentLevel();
            else
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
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
