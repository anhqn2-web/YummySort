using UnityEngine;

namespace YummySort.Managers
{
    public static class LevelProgressManager
    {
        private const string UNLOCKED_LEVEL_KEY = "UnlockedLevel";
        private const string LEVEL_STARS_KEY_PREFIX = "LevelStars_";

        public static int GetUnlockedLevel()
        {
            return PlayerPrefs.GetInt(UNLOCKED_LEVEL_KEY, 1);
        }

        public static void UnlockLevel(int level)
        {
            int currentUnlocked = GetUnlockedLevel();
            if (level > currentUnlocked)
            {
                PlayerPrefs.SetInt(UNLOCKED_LEVEL_KEY, level);
                PlayerPrefs.Save();
            }
        }

        public static int GetLevelStars(int level)
        {
            return PlayerPrefs.GetInt(LEVEL_STARS_KEY_PREFIX + level, 0);
        }

        public static void SaveLevelStars(int level, int stars)
        {
            int currentStars = GetLevelStars(level);
            if (stars > currentStars)
            {
                PlayerPrefs.SetInt(LEVEL_STARS_KEY_PREFIX + level, Mathf.Clamp(stars, 0, 3));
                PlayerPrefs.Save();
            }
        }

        public static void CompleteLevel(int level, int stars)
        {
            SaveLevelStars(level, stars);
            UnlockLevel(level + 1);
        }
    }
}
