using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using YummySort.Managers;

namespace YummySort.UI
{
    public class MainMenuController : MonoBehaviour
    {
        private const string LEVEL_KEY = "CurrentLevelIndex";
        private const string COIN_KEY = "PlayerCoins";

        [Header("Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button closeSettingsButton;
        [SerializeField] private Button dailyButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button heartRefillButton;

        [Header("Texts")]
        [SerializeField] private TextMeshProUGUI playLevelText;
        [SerializeField] private TextMeshProUGUI coinText;
        [SerializeField] private TextMeshProUGUI heartText;
        [SerializeField] private TextMeshProUGUI heartTimerText;

        [Header("Panels")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject dailyPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private GameObject refillHeartPanel;

        [Header("Refill Heart Popup")]
        [SerializeField] private Button buyHeartsQuickButton;
        [SerializeField] private Button closeRefillHeartButton;

        private void Start()
        {
            if (HeartManager.Instance != null)
            {
                HeartManager.Instance.OnHeartsChanged += UpdateHeartUI;
            }

            RefreshUI();

            // Setup Listeners
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(() => OpenPanel(settingsPanel));
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(() => ClosePanel(settingsPanel));
            if (dailyButton != null) dailyButton.onClick.AddListener(() => OpenPanel(dailyPanel));
            if (shopButton != null) shopButton.onClick.AddListener(() => OpenPanel(shopPanel));
            if (heartRefillButton != null) heartRefillButton.onClick.AddListener(() => OpenPanel(refillHeartPanel));
            
            if (buyHeartsQuickButton != null) buyHeartsQuickButton.onClick.AddListener(BuyHeartsQuick);
            if (closeRefillHeartButton != null) closeRefillHeartButton.onClick.AddListener(() => ClosePanel(refillHeartPanel));

            // Initial State
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (dailyPanel != null) dailyPanel.SetActive(false);
            if (shopPanel != null) shopPanel.SetActive(false);
            if (refillHeartPanel != null) refillHeartPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (HeartManager.Instance != null)
            {
                HeartManager.Instance.OnHeartsChanged -= UpdateHeartUI;
            }
        }

        private void Update()
        {
            if (heartTimerText != null && HeartManager.Instance != null)
            {
                heartTimerText.text = HeartManager.Instance.GetFormattedTimer();
            }
        }

        public void RefreshUI()
        {
            int currentLevel = PlayerPrefs.GetInt(LEVEL_KEY, 1);
            if (playLevelText != null)
                playLevelText.text = $"LEVEL {currentLevel}";

            int coins = PlayerPrefs.GetInt(COIN_KEY, 100);
            if (coinText != null)
                coinText.text = coins.ToString();

            if (HeartManager.Instance != null)
            {
                UpdateHeartUI(HeartManager.Instance.CurrentHearts);
            }
        }

        private void UpdateHeartUI(int hearts)
        {
            if (heartText != null)
                heartText.text = hearts.ToString();
        }

        private void OnPlayClicked()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();

            if (HeartManager.Instance != null)
            {
                if (HeartManager.Instance.CurrentHearts > 0)
                {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene("LevelSelect");
                }
                else
                {
                    OpenPanel(refillHeartPanel);
                }
            }
            else
            {
                SceneManager.LoadScene("LevelSelect");
            }
        }

        private void BuyHeartsQuick()
        {
            int cost = 100;
            int coins = PlayerPrefs.GetInt(COIN_KEY, 0);

            if (coins >= cost)
            {
                PlayerPrefs.SetInt(COIN_KEY, coins - cost);
                if (HeartManager.Instance != null)
                {
                    HeartManager.Instance.AddHearts(5);
                }
                PlayerPrefs.Save();
                
                ClosePanel(refillHeartPanel);
                RefreshUI();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
            }
            else
            {
                Debug.Log("Not enough coins for hearts");
            }
        }

        private void OpenPanel(GameObject panel)
        {
            if (panel != null) panel.SetActive(true);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
        }

        private void ClosePanel(GameObject panel)
        {
            if (panel != null) panel.SetActive(false);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
        }
    }
}
