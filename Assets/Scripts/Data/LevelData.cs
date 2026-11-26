using System;
using System.Collections.Generic;
using UnityEngine;

namespace YummySort.Data
{
    /// <summary>
    /// Data required to spawn a specific food instance in a level.
    /// </summary>
    [Serializable]
    public class FoodSpawnData
    {
        public string instanceId;
        public string foodId;
        public int plateIndex; // 0..20 for 3x7 shelf
        public int slotIndex;  // 0..2
        public int layer;      // 0 = front, 1 = back
        public List<string> blockerInstanceIds;
    }

    /// <summary>
    /// Definition of a game level.
    /// </summary>
    [CreateAssetMenu(fileName = "NewLevelData", menuName = "YummySort/Level Data")]
    public class LevelData : ScriptableObject
    {
        public int levelId;
        public List<FoodSpawnData> foodInstances;
        public float startTimeSeconds;
        public Vector2 starTimeThresholds; // x: 3-star time left, y: 2-star time left
        public List<string> enabledBoosters;
        public int coinReward;
    }
}
