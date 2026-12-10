using System;
using UnityEngine;

namespace YummySort.Managers
{
    public static class DailyTaskTracker
    {
        private const string DATE_KEY = "DailyTask_Date";
        private const string PROGRESS_KEY = "DailyTask_Progress";
        private const string CLAIMED_KEY = "DailyTask_Claimed";

        public static int Progress
        {
            get
            {
                CheckAndResetDaily();
                return PlayerPrefs.GetInt(PROGRESS_KEY, 0);
            }
        }

        public static bool IsClaimed
        {
            get
            {
                CheckAndResetDaily();
                return PlayerPrefs.GetInt(CLAIMED_KEY, 0) == 1;
            }
        }

        public static void RecordPlateServed(int count = 1)
        {
            CheckAndResetDaily();
            int current = PlayerPrefs.GetInt(PROGRESS_KEY, 0);
            PlayerPrefs.SetInt(PROGRESS_KEY, current + count);
            PlayerPrefs.Save();
        }

        public static void MarkClaimed()
        {
            PlayerPrefs.SetInt(CLAIMED_KEY, 1);
            PlayerPrefs.Save();
        }

        private static void CheckAndResetDaily()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            string savedDate = PlayerPrefs.GetString(DATE_KEY, "");

            if (today != savedDate)
            {
                PlayerPrefs.SetString(DATE_KEY, today);
                PlayerPrefs.SetInt(PROGRESS_KEY, 0);
                PlayerPrefs.SetInt(CLAIMED_KEY, 0);
                PlayerPrefs.Save();
            }
        }
    }
}
