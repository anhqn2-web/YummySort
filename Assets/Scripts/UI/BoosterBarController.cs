using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using YummySort.Managers;
using YummySort.Gameplay;
using YummySort.Data;

namespace YummySort.UI
{
    public class BoosterBarController : MonoBehaviour
    {
        [Header("2 Booster Buttons (0: Đũa thần, 1: Búa)")]
        [SerializeField] private Button[] boosterButtons = new Button[2];
        [SerializeField] private TextMeshProUGUI[] countTexts = new TextMeshProUGUI[2];
        [SerializeField] private GameObject[] lockIcons = new GameObject[2];

        [Header("References")]
        [SerializeField] private LevelController levelController;
        [SerializeField] private Transform shelfRoot;

        [Header("Settings")]
        [SerializeField] private bool requireLevel1WinToUnlock = true;
        [SerializeField] private int quickBuyCost = 100;

        private const string COIN_KEY = "PlayerCoins";
        private const string UNLOCK_KEY = "BoostersUnlocked_v1";

        private bool isHammerTargeting = false;
        private bool isWandTargeting = false;
        private Coroutine pulseCoroutine;

        private void Awake()
        {
            if (levelController == null)
                levelController = FindFirstObjectByType<LevelController>();

            for (int i = 0; i < boosterButtons.Length; i++)
            {
                int index = i;
                if (boosterButtons[index] != null)
                {
                    boosterButtons[index].onClick.RemoveAllListeners();
                    boosterButtons[index].onClick.AddListener(() => OnBoosterClicked(index));
                }
            }
        }

        private void OnEnable()
        {
            FoodItem.OnFoodSelected += HandleFoodSelected;
            ShelfPlate.OnPlateSelected += HandlePlateSelected;
            RefreshUI();
        }

        private void OnDisable()
        {
            FoodItem.OnFoodSelected -= HandleFoodSelected;
            ShelfPlate.OnPlateSelected -= HandlePlateSelected;
            CancelTargeting();
        }

        private void HandleFoodSelected(FoodItem item)
        {
            if (!isHammerTargeting) return;
            StartCoroutine(ExecuteHammer(item));
        }

        private void HandlePlateSelected(ShelfPlate plate)
        {
            if (!isWandTargeting) return;
            if (!plate.HasBackLayerItems())
            {
                StartCoroutine(ShakeFeedback(plate.transform));
                return;
            }
            StartCoroutine(ExecuteWand(plate));
        }

        private IEnumerator ShakeFeedback(Transform target)
        {
            Vector3 originalPos = target.localPosition;
            float elapsed = 0;
            while (elapsed < 0.2f)
            {
                elapsed += Time.deltaTime;
                float x = UnityEngine.Random.Range(-5f, 5f);
                target.localPosition = originalPos + new Vector3(x, 0, 0);
                yield return null;
            }
            target.localPosition = originalPos;
        }

        public bool IsUnlocked()
        {
            if (!requireLevel1WinToUnlock) return true;
            return PlayerPrefs.GetInt(UNLOCK_KEY, 0) == 1 || PlayerPrefs.GetInt("CurrentLevelIndex", 1) > 1;
        }

        public void RefreshUI()
        {
            bool unlocked = IsUnlocked();
            int coins = PlayerPrefs.GetInt(COIN_KEY, 100);

            for (int i = 0; i < boosterButtons.Length; i++)
            {
                if (i < lockIcons.Length && lockIcons[i] != null)
                    lockIcons[i].SetActive(!unlocked);

                int count = PlayerPrefs.GetInt($"Booster_{i}", 0);
                if (i < countTexts.Length && countTexts[i] != null)
                {
                    countTexts[i].gameObject.SetActive(unlocked);
                    if (countTexts[i].transform.parent != boosterButtons[i].transform)
                        countTexts[i].transform.parent.gameObject.SetActive(unlocked);
                    countTexts[i].text = count > 0 ? count.ToString() : "+";
                }

                if (boosterButtons[i] != null)
                {
                    boosterButtons[i].interactable = unlocked && (count > 0 || coins >= quickBuyCost);
                }
            }
        }

        public void OnBoosterClicked(int index)
        {
            if (Time.timeScale == 0f || !IsUnlocked()) return;

            string key = $"Booster_{index}";
            int count = PlayerPrefs.GetInt(key, 0);

            if (count <= 0)
            {
                int coins = PlayerPrefs.GetInt(COIN_KEY, 100);
                if (coins < quickBuyCost) return;

                PlayerPrefs.SetInt(COIN_KEY, coins - quickBuyCost);
                PlayerPrefs.SetInt(key, 1);
                PlayerPrefs.Save();
                AudioManager.Instance?.PlayButtonClick();
                RefreshUI();
                return;
            }

            if (index == 0) // Wand
            {
                if (isWandTargeting) CancelTargeting();
                else SetWandTargeting(true);
            }
            else if (index == 1) // Hammer
            {
                if (isHammerTargeting) CancelTargeting();
                else SetHammerTargeting(true);
            }
        }

        private void SetWandTargeting(bool active)
        {
            CancelTargeting();
            isWandTargeting = active;
            FoodItem.IsWandTargeting = active;
            if (active)
            {
                pulseCoroutine = StartCoroutine(PulseButtonRoutine(boosterButtons[0].transform));
            }
        }

        private void SetHammerTargeting(bool active)
        {
            CancelTargeting();
            isHammerTargeting = active;
            FoodItem.IsHammerTargeting = active;
            if (active)
            {
                pulseCoroutine = StartCoroutine(PulseButtonRoutine(boosterButtons[1].transform));
            }
        }

        private void CancelTargeting()
        {
            isWandTargeting = false;
            isHammerTargeting = false;
            FoodItem.IsWandTargeting = false;
            FoodItem.IsHammerTargeting = false;

            if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
            foreach (var btn in boosterButtons)
            {
                if (btn != null) btn.transform.localScale = Vector3.one;
            }
        }

        private IEnumerator ExecuteWand(ShelfPlate plate)
        {
            SetWandTargeting(false);

            yield return StartCoroutine(plate.SwapLayersRoutine(0.2f));

            // Deduct charge
            int count = PlayerPrefs.GetInt("Booster_0", 0);
            PlayerPrefs.SetInt("Booster_0", count - 1);
            PlayerPrefs.Save();
            RefreshUI();

            AudioManager.Instance?.PlayButtonClick();
            if (boosterButtons[0] != null) StartCoroutine(PunchButton(boosterButtons[0].transform));
        }

        private IEnumerator ExecuteHammer(FoodItem targetItem)
        {
            SetHammerTargeting(false);

            string targetFoodId = targetItem.CurrentRuntime.Data.matchGroupId;
            var allPlates = shelfRoot.GetComponentsInChildren<ShelfPlate>();
            List<FoodItem> itemsToRemove = new List<FoodItem> { targetItem };

            // 1. Search Front Layer (excluding targetItem)
            foreach (var plate in allPlates)
            {
                foreach (var item in plate.FrontLayerItems)
                {
                    if (item != null && item != targetItem && item.CurrentRuntime.Data.matchGroupId == targetFoodId)
                    {
                        itemsToRemove.Add(item);
                        if (itemsToRemove.Count >= 3) break;
                    }
                }
                if (itemsToRemove.Count >= 3) break;
            }

            // 2. Search Back Layer if needed
            if (itemsToRemove.Count < 3)
            {
                foreach (var plate in allPlates)
                {
                    foreach (var item in plate.BackLayerQueue)
                    {
                        if (item != null && item.CurrentRuntime.Data.matchGroupId == targetFoodId)
                        {
                            itemsToRemove.Add(item);
                            if (itemsToRemove.Count >= 3) break;
                        }
                    }
                    if (itemsToRemove.Count >= 3) break;
                }
            }

            // Animate and remove
            List<Coroutine> anims = new List<Coroutine>();
            foreach (var item in itemsToRemove)
            {
                var plate = item.GetComponentInParent<ShelfPlate>();
                if (plate != null) plate.RemoveItem(item);
                
                anims.Add(StartCoroutine(item.PlayDestroyAnimation(0.15f)));
                item.CurrentRuntime.CurrentState = FoodState.Removed;
            }

            foreach (var anim in anims) yield return anim;

            foreach (var item in itemsToRemove)
            {
                if (item != null) Destroy(item.gameObject);
            }

            // Deduct charge
            int count = PlayerPrefs.GetInt("Booster_1", 0);
            PlayerPrefs.SetInt("Booster_1", count - 1);
            PlayerPrefs.Save();
            RefreshUI();

            AudioManager.Instance?.PlayButtonClick();
            if (boosterButtons[1] != null) StartCoroutine(PunchButton(boosterButtons[1].transform));
        }

        private IEnumerator PulseButtonRoutine(Transform target)
        {
            while (true)
            {
                float s = 1f + Mathf.PingPong(Time.time * 2f, 0.15f);
                target.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
        }

        private IEnumerator PunchButton(Transform target)
        {
            Vector3 baseScale = target.localScale;
            target.localScale = baseScale * 1.18f;
            yield return new WaitForSecondsRealtime(0.12f);
            target.localScale = baseScale;
        }
    }
}