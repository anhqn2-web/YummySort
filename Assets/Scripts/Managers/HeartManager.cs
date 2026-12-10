using System;
using UnityEngine;

namespace YummySort.Managers
{
    public class HeartManager : MonoBehaviour
    {
        public static HeartManager Instance { get; private set; }

        public const int MAX_HEARTS = 10;
        public const float REGEN_SECONDS = 300f; // 5 phút = 300 giây

        private const string HEART_KEY = "PlayerHearts";
        private const string LAST_REGEN_KEY = "LastHeartRegenUtcTicks";

        public event Action<int> OnHeartsChanged;

        private int _currentHearts;
        private DateTime _lastRegenUtc;

        public int CurrentHearts => _currentHearts;
        public bool IsFull => _currentHearts >= MAX_HEARTS;
        public bool HasHearts => _currentHearts > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("HeartManager");
            go.AddComponent<HeartManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadState();
            RecalculateRegen();
        }

        private void Update()
        {
            if (!IsFull)
            {
                RecalculateRegen();
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus)
            {
                RecalculateRegen();
            }
        }

        private void LoadState()
        {
            _currentHearts = Mathf.Clamp(PlayerPrefs.GetInt(HEART_KEY, MAX_HEARTS), 0, MAX_HEARTS);

            string savedTicks = PlayerPrefs.GetString(LAST_REGEN_KEY, string.Empty);
            if (!string.IsNullOrEmpty(savedTicks) && long.TryParse(savedTicks, out long ticks))
            {
                _lastRegenUtc = new DateTime(ticks, DateTimeKind.Utc);
            }
            else
            {
                _lastRegenUtc = DateTime.UtcNow;
            }
        }

        private void SaveState()
        {
            PlayerPrefs.SetInt(HEART_KEY, _currentHearts);
            PlayerPrefs.SetString(LAST_REGEN_KEY, IsFull ? string.Empty : _lastRegenUtc.Ticks.ToString());
            PlayerPrefs.Save();
        }

        public void RecalculateRegen()
        {
            if (IsFull) return;

            double elapsedSeconds = (DateTime.UtcNow - _lastRegenUtc).TotalSeconds;
            if (elapsedSeconds < REGEN_SECONDS) return;

            int heartsToRestore = Mathf.FloorToInt((float)(elapsedSeconds / REGEN_SECONDS));
            if (heartsToRestore <= 0) return;

            _currentHearts = Mathf.Min(MAX_HEARTS, _currentHearts + heartsToRestore);

            if (IsFull)
            {
                _lastRegenUtc = DateTime.UtcNow;
            }
            else
            {
                _lastRegenUtc = _lastRegenUtc.AddSeconds(heartsToRestore * REGEN_SECONDS);
            }

            SaveState();
            OnHeartsChanged?.Invoke(_currentHearts);
        }

        public bool TryConsumeHeart()
        {
            RecalculateRegen();

            if (_currentHearts <= 0)
                return false;

            bool wasFull = IsFull;
            _currentHearts--;

            // Bắt đầu tính mốc 5 phút ngay khi tim giảm từ 5 xuống 4
            if (wasFull)
            {
                _lastRegenUtc = DateTime.UtcNow;
            }

            SaveState();
            OnHeartsChanged?.Invoke(_currentHearts);
            return true;
        }

        public void AddHearts(int amount)
        {
            if (amount <= 0) return;
            _currentHearts = Mathf.Clamp(_currentHearts + amount, 0, MAX_HEARTS);
            SaveState();
            OnHeartsChanged?.Invoke(_currentHearts);
        }

        public float GetSecondsUntilNextHeart()
        {
            if (IsFull) return 0f;
            double elapsed = (DateTime.UtcNow - _lastRegenUtc).TotalSeconds;
            return Mathf.Max(0f, REGEN_SECONDS - (float)elapsed);
        }

        public string GetFormattedTimer()
        {
            if (IsFull) return "FULL";
            float remaining = GetSecondsUntilNextHeart();
            int minutes = Mathf.FloorToInt(remaining / 60f);
            int seconds = Mathf.FloorToInt(remaining % 60f);
            return $"{minutes:00}:{seconds:00}";
        }
    }
}