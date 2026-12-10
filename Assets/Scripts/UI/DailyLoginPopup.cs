using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using YummySort.Managers;

namespace YummySort.UI
{
    public class DailyLoginPopup : MonoBehaviour
    {
        [Header("Daily Login (7 Days)")]
        [SerializeField] private Button[] dayButtons = new Button[7];
        [SerializeField] private Image[] dayCardImages = new Image[7];
        [SerializeField] private Transform glowAura;
        [SerializeField] private GameObject[] claimedBadges = new GameObject[7];

        [Header("Visual States")]
        [SerializeField] private Color activeTint = Color.white;
        [SerializeField] private Color claimedDarkTint = new Color(0.35f, 0.35f, 0.35f, 1f);
        [SerializeField] private Color lockedTint = new Color(0.85f, 0.85f, 0.85f, 1f);
        [SerializeField] private float glowRotateSpeed = 35f;

        [Header("Daily Tasks")]
        [SerializeField] private TextMeshProUGUI taskTitleText;
        [SerializeField] private Image taskProgressFill;
        [SerializeField] private Button taskClaimButton;
        [SerializeField] private Image taskClaimButtonImage;
        [SerializeField] private Sprite claimActiveSprite;
        [SerializeField] private Sprite claimDisabledSprite;

        private static readonly int[] DAY_REWARDS = { 50, 50, 50, 50, 50, 50, 100 };
        private const int TASK_TARGET_PLATES = 10;
        private const int TASK_REWARD_COINS = 100;

        private const string COIN_KEY = "PlayerCoins";
        private const string CLAIMED_DAY_KEY = "DailyClaimedDay";
        private const string LAST_CLAIM_DATE_KEY = "DailyLastClaimDate";

        private const string TASK_DATE_KEY = "DailyTask_Date";
        private const string TASK_PROGRESS_KEY = "DailyTask_Progress";
        private const string TASK_CLAIMED_KEY = "DailyTask_Claimed";

        private int _activeTodayIndex = -1;

        private void OnEnable()
        {
            RefreshUI();
        }

        private void Update()
        {
            if (_activeTodayIndex < 0 || _activeTodayIndex >= dayButtons.Length) return;

            Button activeBtn = dayButtons[_activeTodayIndex];
            if (activeBtn == null) return;

            if (glowAura != null)
            {
                glowAura.position = activeBtn.transform.position;
                glowAura.Rotate(0f, 0f, -glowRotateSpeed * Time.unscaledDeltaTime);
            }

            float pulse = 1f + 0.035f * Mathf.Sin(Time.unscaledTime * 4f);
            activeBtn.transform.localScale = new Vector3(pulse, pulse, 1f);
        }

        public void RefreshUI()
        {
            RefreshDailyLoginUI();
            RefreshDailyTaskUI();
        }

        private void RefreshDailyLoginUI()
        {
            int claimedDays = PlayerPrefs.GetInt(CLAIMED_DAY_KEY, 0);
            string lastDate = PlayerPrefs.GetString(LAST_CLAIM_DATE_KEY, string.Empty);
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");

            if (claimedDays >= 7 && lastDate != today)
            {
                claimedDays = 0;
                PlayerPrefs.SetInt(CLAIMED_DAY_KEY, 0);
                PlayerPrefs.Save();
            }

            bool canClaimToday = (lastDate != today) && (claimedDays < 7);
            _activeTodayIndex = canClaimToday ? claimedDays : -1;

            for (int i = 0; i < dayButtons.Length; i++)
            {
                bool isClaimed = i < claimedDays;
                bool isTodaySlot = canClaimToday && (i == claimedDays);

                if (dayButtons[i] != null)
                {
                    dayButtons[i].interactable = isTodaySlot;
                    if (!isTodaySlot)
                    {
                        dayButtons[i].transform.localScale = Vector3.one;
                    }
                }

                GameObject badge = (claimedBadges != null && i < claimedBadges.Length) ? claimedBadges[i] : null;
                if (badge != null)
                {
                    badge.SetActive(isClaimed);
                }

                Color targetTint = isClaimed ? claimedDarkTint : (isTodaySlot ? activeTint : lockedTint);
                GameObject slotRoot = dayButtons[i] != null
                    ? dayButtons[i].gameObject
                    : (dayCardImages != null && i < dayCardImages.Length && dayCardImages[i] != null ? dayCardImages[i].gameObject : null);

                if (slotRoot != null)
                {
                    ApplySlotTint(slotRoot, targetTint, badge);
                }
            }

            if (glowAura != null)
            {
                bool showGlow = _activeTodayIndex >= 0 && _activeTodayIndex < dayButtons.Length && dayButtons[_activeTodayIndex] != null;
                glowAura.gameObject.SetActive(showGlow);
                if (showGlow)
                {
                    glowAura.position = dayButtons[_activeTodayIndex].transform.position;
                }
            }
        }

        private void ApplySlotTint(GameObject slotRoot, Color tint, GameObject ignoreBadge)
        {
            Graphic[] graphics = slotRoot.GetComponentsInChildren<Graphic>(true);
            foreach (Graphic g in graphics)
            {
                if (ignoreBadge != null && g.transform.IsChildOf(ignoreBadge.transform)) continue;

                float originalAlpha = g.color.a;
                g.color = new Color(tint.r, tint.g, tint.b, originalAlpha);
            }
        }

        private void EnsureTodayTaskState()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (PlayerPrefs.GetString(TASK_DATE_KEY, string.Empty) != today)
            {
                PlayerPrefs.SetString(TASK_DATE_KEY, today);
                PlayerPrefs.SetInt(TASK_PROGRESS_KEY, 0);
                PlayerPrefs.SetInt(TASK_CLAIMED_KEY, 0);
                PlayerPrefs.Save();
            }
        }

        private void RefreshDailyTaskUI()
        {
            EnsureTodayTaskState();
            int progress = PlayerPrefs.GetInt(TASK_PROGRESS_KEY, 0);
            bool claimed = PlayerPrefs.GetInt(TASK_CLAIMED_KEY, 0) == 1;

            if (taskTitleText != null)
            {
                taskTitleText.text = $"Serve {TASK_TARGET_PLATES} sushi plates ({Mathf.Min(progress, TASK_TARGET_PLATES)}/{TASK_TARGET_PLATES})";
            }

            if (taskProgressFill != null)
            {
                taskProgressFill.fillAmount = Mathf.Clamp01((float)progress / TASK_TARGET_PLATES);
            }

            bool canClaimTask = (progress >= TASK_TARGET_PLATES) && !claimed;

            if (taskClaimButton != null)
            {
                taskClaimButton.interactable = canClaimTask;
            }

            if (taskClaimButtonImage != null)
            {
                if (canClaimTask && claimActiveSprite != null)
                    taskClaimButtonImage.sprite = claimActiveSprite;
                else if (!canClaimTask && claimDisabledSprite != null)
                    taskClaimButtonImage.sprite = claimDisabledSprite;
            }
        }

        public void ClaimDay(int dayIndex)
        {
            int claimedDays = PlayerPrefs.GetInt(CLAIMED_DAY_KEY, 0);
            string lastDate = PlayerPrefs.GetString(LAST_CLAIM_DATE_KEY, string.Empty);
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");

            if (lastDate == today || dayIndex != claimedDays || dayIndex < 0 || dayIndex >= DAY_REWARDS.Length)
                return;

            int reward = DAY_REWARDS[dayIndex];
            int currentCoins = PlayerPrefs.GetInt(COIN_KEY, 100);
            PlayerPrefs.SetInt(COIN_KEY, currentCoins + reward);
            PlayerPrefs.SetInt(CLAIMED_DAY_KEY, claimedDays + 1);
            PlayerPrefs.SetString(LAST_CLAIM_DATE_KEY, today);
            PlayerPrefs.Save();

            AudioManager.Instance?.PlayButtonClick();
            FindFirstObjectByType<MainMenuController>()?.RefreshUI();
            RefreshUI();
        }

        public void ClaimTodayReward()
        {
            int claimedDays = PlayerPrefs.GetInt(CLAIMED_DAY_KEY, 0);
            ClaimDay(claimedDays);
        }

        public void ClaimTaskReward()
        {
            EnsureTodayTaskState();
            int progress = PlayerPrefs.GetInt(TASK_PROGRESS_KEY, 0);
            bool claimed = PlayerPrefs.GetInt(TASK_CLAIMED_KEY, 0) == 1;

            if (claimed || progress < TASK_TARGET_PLATES)
                return;

            PlayerPrefs.SetInt(TASK_CLAIMED_KEY, 1);
            int currentCoins = PlayerPrefs.GetInt(COIN_KEY, 100);
            PlayerPrefs.SetInt(COIN_KEY, currentCoins + TASK_REWARD_COINS);
            PlayerPrefs.Save();

            AudioManager.Instance?.PlayButtonClick();
            FindFirstObjectByType<MainMenuController>()?.RefreshUI();
            RefreshUI();
        }
    }
}