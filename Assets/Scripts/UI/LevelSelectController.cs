using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using YummySort.Data;
using YummySort.Managers;

namespace YummySort.UI
{
    public class LevelSelectController : MonoBehaviour
    {
        [Header("Top Bar")]
        [SerializeField] private TextMeshProUGUI coinText;
        [SerializeField] private TextMeshProUGUI heartText;
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private Image progressBarFill;
        [SerializeField] private Button homeButton;

        [Header("Map Settings")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform content;
        [SerializeField] private LevelMapNode nodePrefab;
        [SerializeField] private float nodeSpacingY = 250f;
        [SerializeField] private float windingAmplitude = 150f;

        private readonly List<LevelMapNode> _nodes = new List<LevelMapNode>();

        private void Start()
        {
            Time.timeScale = 1f;

            if (homeButton != null)
            {
                homeButton.onClick.RemoveAllListeners();
                homeButton.onClick.AddListener(OnHomeClicked);
            }

            RefreshTopResources();
            BuildMap();
        }

        [ContextMenu("Reset Level Progress")]
        public void ResetLevelProgress()
        {
            PlayerPrefs.SetInt("UnlockedLevel", 1);
            PlayerPrefs.SetInt("CurrentLevelIndex", 1);
            for (int i = 1; i <= 50; i++)
                PlayerPrefs.DeleteKey($"LevelStars_{i}");
            PlayerPrefs.Save();
            BuildMap();
        }

        private void RefreshTopResources()
        {
            if (coinText != null)
                coinText.text = PlayerPrefs.GetInt("PlayerCoins", PlayerPrefs.GetInt("Coins", 100)).ToString();

            if (heartText != null)
                heartText.text = PlayerPrefs.GetInt("PlayerHearts", PlayerPrefs.GetInt("Hearts", 5)).ToString();
        }

        private void BuildMap()
        {
            _nodes.Clear();

            int unlockedLevel = Mathf.Max(1, PlayerPrefs.GetInt("UnlockedLevel", 1));
            LevelData[] levelAssets = Resources.LoadAll<LevelData>("Data/Levels");
            int availableLevelCount = levelAssets != null && levelAssets.Length > 0 ? levelAssets.Length : 1;

            LevelMapNode[] existingNodes = content != null
                ? content.GetComponentsInChildren<LevelMapNode>(true)
                : new LevelMapNode[0];

            int totalNodes = existingNodes.Length > 0
                ? existingNodes.Length
                : Mathf.Max(18, availableLevelCount);

            int maxPlayableLevel = 1;
            for (int i = 1; i <= totalNodes; i++)
            {
                if (Resources.Load<LevelData>($"Data/Levels/Level_{i}") != null)
                    maxPlayableLevel = i;
            }

            int effectiveCurrent = Mathf.Min(unlockedLevel, maxPlayableLevel);
            int completedCount = 0;
            LevelMapNode currentNode = null;

            for (int i = 0; i < totalNodes; i++)
            {
                int levelNum = i + 1;
                LevelMapNode node;

                if (existingNodes.Length > 0)
                {
                    node = existingNodes[i];
                    node.gameObject.name = $"LevelNode_{levelNum}";
                }
                else
                {
                    if (nodePrefab == null || content == null) break;
                    node = Instantiate(nodePrefab, content);
                    node.gameObject.name = $"LevelNode_{levelNum}";
                    RectTransform rt = node.GetComponent<RectTransform>();
                    float x = Mathf.Sin(i * 0.85f) * windingAmplitude;
                    float y = 200f + i * nodeSpacingY;
                    rt.anchoredPosition = new Vector2(x, y);
                }

                bool hasLevelData = Resources.Load<LevelData>($"Data/Levels/Level_{levelNum}") != null;
                int savedStars = Mathf.Clamp(PlayerPrefs.GetInt($"LevelStars_{levelNum}", 0), 0, 3);

                bool isCompleted = hasLevelData && levelNum < unlockedLevel && savedStars > 0;
                bool isCurrent = hasLevelData && !isCompleted && levelNum == effectiveCurrent;

                if (isCompleted) completedCount++;
                if (isCurrent) currentNode = node;

                node.Setup(levelNum, isCompleted, isCurrent, savedStars, OnLevelNodeSelected);
                _nodes.Add(node);
            }

            UpdateChapterProgress(completedCount, totalNodes);

            if (currentNode != null && scrollRect != null && content != null)
                StartCoroutine(FocusNodeNextFrame(currentNode.GetComponent<RectTransform>()));
        }

        private void UpdateChapterProgress(int completed, int total)
        {
            if (progressText != null)
                progressText.text = $"{completed} / {total}";

            float ratio = total > 0 ? Mathf.Clamp01((float)completed / total) : 0f;

            if (progressBarFill != null)
            {
                progressBarFill.fillAmount = ratio;
                Slider parentSlider = progressBarFill.GetComponentInParent<Slider>();
                if (parentSlider != null)
                {
                    parentSlider.minValue = 0f;
                    parentSlider.maxValue = 1f;
                    parentSlider.value = ratio;
                }
            }
        }

        private IEnumerator FocusNodeNextFrame(RectTransform targetNode)
        {
            yield return null;
            if (targetNode == null || scrollRect == null || content == null) yield break;

            Canvas.ForceUpdateCanvases();
            RectTransform viewport = scrollRect.viewport != null ? scrollRect.viewport : scrollRect.GetComponent<RectTransform>();
            float contentHeight = content.rect.height;
            float viewportHeight = viewport.rect.height;

            if (contentHeight <= viewportHeight) yield break;

            Vector3 localPos = content.InverseTransformPoint(targetNode.position);
            float distanceFromBottom = localPos.y + content.pivot.y * contentHeight;
            float normalizedY = Mathf.Clamp01((distanceFromBottom - viewportHeight * 0.5f) / (contentHeight - viewportHeight));
            scrollRect.verticalNormalizedPosition = normalizedY;
        }

        private void OnLevelNodeSelected(int levelNumber)
        {
            if (Resources.Load<LevelData>($"Data/Levels/Level_{levelNumber}") == null)
                return;

            PlayerPrefs.SetInt("CurrentLevelIndex", levelNumber);
            PlayerPrefs.Save();
            SceneManager.LoadScene("PlayScreen");
        }

        private void OnHomeClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            SceneManager.LoadScene("MainMenu");
        }
    }
}