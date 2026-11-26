using UnityEngine;

namespace YummySort.Data
{
    /// <summary>
    /// Static definition of a food type.
    /// </summary>
    [CreateAssetMenu(fileName = "NewFoodData", menuName = "YummySort/Food Data")]
    public class FoodData : ScriptableObject
    {
        public string foodId;
        public string displayName;
        public Sprite icon;
        public GameObject prefab;
        public string matchGroupId;
    }
}
