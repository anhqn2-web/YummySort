using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using YummySort.Managers;

namespace YummySort.UI
{
    public class ShopPopup : MonoBehaviour
    {
        [Header("Coin Packs")]
        [SerializeField] private Button smallCoinPackButton;
        [SerializeField] private Button largeCoinPackButton;

        [Header("Boosters")]
        [SerializeField] private Button wandBoosterButton;
        [SerializeField] private Button hammerBoosterButton;

        [Header("Free Ad Button")]
        [SerializeField] private Button freeAdButton;

        [Header("Reward Popup UI")]
        [SerializeField] private GameObject rewardPopupPanel;
        [SerializeField] private Transform rewardCard;
        [SerializeField] private Image rewardIconImage;
        [SerializeField] private TextMeshProUGUI rewardAmountText;
        [SerializeField] private Button closeRewardButton;
        [SerializeField] private Transform rewardGlowAura;

        [Header("Reward Icons")]
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Sprite wandSprite;
        [SerializeField] private Sprite hammerSprite;

        [Header("Config")]
        [SerializeField] private int smallCoinPackAmount = 100;
        [SerializeField] private int largeCoinPackAmount = 1000;
        [SerializeField] private int freeAdCoinAmount = 50;
        [SerializeField] private int wandBoosterPrice = 100;
        [SerializeField] private int hammerBoosterPrice = 100;

        private const string COIN_KEY = "PlayerCoins";
        private const string HEART_KEY = "PlayerHearts";
        private const int MAX_HEARTS = 5;

        private Coroutine _bounceCoroutine;

        private void Awake()
        {
            if (smallCoinPackButton != null)
                smallCoinPackButton.onClick.AddListener(BuyCoins100);

            if (largeCoinPackButton != null)
                largeCoinPackButton.onClick.AddListener(BuyCoins1000);

            if (wandBoosterButton != null)
                wandBoosterButton.onClick.AddListener(BuyWandBooster);

            if (hammerBoosterButton != null)
                hammerBoosterButton.onClick.AddListener(BuyHammerBooster);

            if (freeAdButton != null)
                freeAdButton.onClick.AddListener(ClaimFreeCoins);

            if (closeRewardButton != null)
                closeRewardButton.onClick.AddListener(CloseRewardPopup);

            if (rewardPopupPanel != null)
                rewardPopupPanel.SetActive(false);
        }

        private void Update()
        {
            if (rewardPopupPanel != null && rewardPopupPanel.activeSelf && rewardGlowAura != null)
            {
                rewardGlowAura.Rotate(0f, 0f, -35f * Time.unscaledDeltaTime);
            }
        }

        public void BuyCoins100()
        {
            AddCoins(smallCoinPackAmount);
            PlayPurchaseFeedback();
            ShowRewardPopup(coinSprite, $"+{smallCoinPackAmount} Coins");
        }

        public void BuyCoins1000()
        {
            AddCoins(largeCoinPackAmount);
            PlayPurchaseFeedback();
            ShowRewardPopup(coinSprite, $"+{largeCoinPackAmount:N0} Coins");
        }

        public void BuyWandBooster()
        {
            if (!TrySpendCoins(wandBoosterPrice))
            {
                ShowRewardPopup(coinSprite, "Not enough Coins!");
                return;
            }

            PlayerPrefs.SetInt("Booster_0", PlayerPrefs.GetInt("Booster_0", 0) + 1);
            PlayerPrefs.Save();
            PlayPurchaseFeedback();
            ShowRewardPopup(wandSprite, "+1 Wand");
        }

        public void BuyHammerBooster()
        {
            if (!TrySpendCoins(hammerBoosterPrice))
            {
                ShowRewardPopup(coinSprite, "Not enough Coins!");
                return;
            }

            PlayerPrefs.SetInt("Booster_1", PlayerPrefs.GetInt("Booster_1", 0) + 1);
            PlayerPrefs.Save();
            PlayPurchaseFeedback();
            ShowRewardPopup(hammerSprite, "+1 Hammer");
        }

        public void ClaimFreeCoins()
        {
            AddCoins(freeAdCoinAmount);
            PlayPurchaseFeedback();
            ShowRewardPopup(coinSprite, $"+{freeAdCoinAmount} Coins");
        }

        public void ShowRewardPopup(Sprite icon, string message)
        {
            if (rewardPopupPanel == null) return;

            if (rewardIconImage != null && icon != null)
                rewardIconImage.sprite = icon;

            if (rewardAmountText != null)
                rewardAmountText.text = message;

            rewardPopupPanel.SetActive(true);

            // Tự lấy Card bên trong RewardPopupPanel nếu chưa kéo tay vào Inspector
            Transform targetCard = rewardCard != null
                ? rewardCard
                : (rewardPopupPanel.transform.childCount > 0 ? rewardPopupPanel.transform.GetChild(0) : rewardPopupPanel.transform);

            if (_bounceCoroutine != null)
                StopCoroutine(_bounceCoroutine);

            _bounceCoroutine = StartCoroutine(AnimatePopupBounce(targetCard));
        }

        private IEnumerator AnimatePopupBounce(Transform target)
        {
            // Nhịp 1: Bật nảy từ 0.2 lên 1.12 (0.14s)
            float phase1Duration = 0.14f;
            float elapsed = 0f;
            while (elapsed < phase1Duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / phase1Duration);
                float eased = 1f - (1f - t) * (1f - t);
                float scale = Mathf.Lerp(0.2f, 1.12f, eased);
                target.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            // Nhịp 2: Nhún nhẹ xuống 0.95 (0.07s)
            float phase2Duration = 0.07f;
            elapsed = 0f;
            while (elapsed < phase2Duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / phase2Duration);
                float scale = Mathf.Lerp(1.12f, 0.95f, t);
                target.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            // Nhịp 3: Ổn định về đúng kích thước 1.0 (0.07s)
            float phase3Duration = 0.07f;
            elapsed = 0f;
            while (elapsed < phase3Duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / phase3Duration);
                float scale = Mathf.Lerp(0.95f, 1.0f, t);
                target.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            target.localScale = Vector3.one;
            _bounceCoroutine = null;
        }

        public void CloseRewardPopup()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (_bounceCoroutine != null)
            {
                StopCoroutine(_bounceCoroutine);
                _bounceCoroutine = null;
            }

            if (rewardPopupPanel != null)
                rewardPopupPanel.SetActive(false);
        }

        public void BuyFullHearts()
        {
            if (PlayerPrefs.GetInt(HEART_KEY, MAX_HEARTS) >= MAX_HEARTS) return;
            if (!TrySpendCoins(100)) return;
            PlayerPrefs.SetInt(HEART_KEY, MAX_HEARTS);
            PlayerPrefs.Save();
            PlayPurchaseFeedback();
        }

        public void BuyBoosterBundle()
        {
            if (!TrySpendCoins(150)) return;
            for (int i = 0; i < 4; i++)
                PlayerPrefs.SetInt($"Booster_{i}", PlayerPrefs.GetInt($"Booster_{i}", 0) + 1);
            PlayerPrefs.Save();
            PlayPurchaseFeedback();
        }

        private void AddCoins(int amount)
        {
            PlayerPrefs.SetInt(COIN_KEY, PlayerPrefs.GetInt(COIN_KEY, 100) + amount);
            PlayerPrefs.Save();
        }

        private bool TrySpendCoins(int cost)
        {
            int current = PlayerPrefs.GetInt(COIN_KEY, 100);
            if (current < cost) return false;
            PlayerPrefs.SetInt(COIN_KEY, current - cost);
            PlayerPrefs.Save();
            return true;
        }

        private void PlayPurchaseFeedback()
        {
            AudioManager.Instance?.PlayButtonClick();
            FindFirstObjectByType<MainMenuController>()?.RefreshUI();
        }
    }
}