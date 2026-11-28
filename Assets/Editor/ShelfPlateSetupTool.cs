using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using YummySort.Gameplay;
using YummySort.Data;
using System.Collections.Generic;
using YummySort.UI;

namespace YummySort.Editor
{
    public class ShelfPlateSetupTool : EditorWindow
    {
        [MenuItem("YummySort/Setup 3x7 Shelf Plates")]
        public static void SetupShelf()
        {
            GameObject shelfRootGo = GameObject.Find("ShelfRoot");
            if (shelfRootGo == null)
            {
                Debug.LogError("ShelfRoot not found in scene!");
                return;
            }

            // Clear old children (clones)
            for (int i = shelfRootGo.transform.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(shelfRootGo.transform.GetChild(i).gameObject);
            }

            // Setup GridLayoutGroup
            GridLayoutGroup grid = shelfRootGo.GetComponent<GridLayoutGroup>();
            if (grid == null) grid = shelfRootGo.AddComponent<GridLayoutGroup>();
            
            grid.cellSize = new Vector2(200, 100); // Approximate size for 3 items
            grid.spacing = new Vector2(10, 10);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.childAlignment = TextAnchor.MiddleCenter;

            // Load Disk sprite
            Sprite diskSprite = Resources.Load<Sprite>("Art/Disk 1");
            if (diskSprite == null)
            {
                Debug.LogWarning("Disk 1 sprite not found at Resources/Art/Disk 1");
            }

            // Create 21 plates
            for (int i = 0; i < 21; i++)
            {
                GameObject plateGo = new GameObject("Plate_" + i);
                plateGo.transform.SetParent(shelfRootGo.transform);
                plateGo.transform.localScale = Vector3.one;

                Image img = plateGo.AddComponent<Image>();
                img.sprite = diskSprite;
                img.preserveAspect = true;
                
                RectTransform rt = plateGo.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(180, 80);

                ShelfPlate shelfPlate = plateGo.AddComponent<ShelfPlate>();
                
                // Create 3 slots
                RectTransform[] slots = new RectTransform[3];
                float[] xOffsets = { -36, 0, 36 };
                float yOffset = 10;
                string[] slotNames = { "Left", "Center", "Right" };

                for (int s = 0; s < 3; s++)
                {
                    GameObject slotGo = new GameObject(slotNames[s]);
                    slotGo.transform.SetParent(plateGo.transform);
                    RectTransform srt = slotGo.AddComponent<RectTransform>();
                    srt.anchoredPosition = new Vector2(xOffsets[s], yOffset);
                    srt.sizeDelta = new Vector2(46, 46);
                    srt.localScale = Vector3.one;
                    slots[s] = srt;
                }

                // Assign slots to ShelfPlate via reflection because field is private serialized
                // Actually, let's make it public or use a serialized property approach if possible.
                // Since I can edit ShelfPlate.cs, I'll make it public for simplicity here.
                
                // Wait, I'll use SerializedObject for safety
                SerializedObject so = new SerializedObject(shelfPlate);
                SerializedProperty slotsProp = so.FindProperty("slots");
                slotsProp.arraySize = 3;
                for (int s = 0; s < 3; s++)
                {
                    slotsProp.GetArrayElementAtIndex(s).objectReferenceValue = slots[s];
                }
                so.ApplyModifiedProperties();
            }

            // Update Prefab Scale/Size
            UpdateFoodItemPrefab();

            Debug.Log("Successfully setup 3x7 Shelf Plates!");
            
            // Create Level_1 Sample
            CreateSampleLevel();
        }

        private static void UpdateFoodItemPrefab()
        {
            GameObject prefab = Resources.Load<GameObject>("Prefabs/FoodItemPrefab");
            if (prefab == null) return;

            RectTransform rt = prefab.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(72, 84);
                prefab.transform.localScale = Vector3.one;
            }
            
            Image img = prefab.GetComponent<Image>();
            if (img != null) img.preserveAspect = true;

            // Remove SpriteRenderer if exists
            SpriteRenderer sr = prefab.GetComponent<SpriteRenderer>();
            if (sr != null) DestroyImmediate(sr, true);

            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssets();
        }

        private static void CreateSampleLevel()
        {
            LevelData level1 = Resources.Load<LevelData>("Data/Levels/Level_1");
            if (level1 == null)
            {
                level1 = ScriptableObject.CreateInstance<LevelData>();
                AssetDatabase.CreateAsset(level1, "Assets/Resources/Data/Levels/Level_1.asset");
            }

            level1.levelId = 1;
            level1.startTimeSeconds = 120;
            level1.starTimeThresholds = new Vector2(80, 40);
            level1.coinReward = 100;
            level1.foodInstances = new List<FoodSpawnData>();

            // Sample layout: 
            // Plate 0: 2 BanhBao
            // Plate 1: 1 BanhBao (Player completes match by moving this to Plate 0)
            // Food IDs: BanhBaoData, BanhCuonData, ComCuonData

            string[] foods = { "BanhBaoData", "BanhCuonData", "ComCuonData" };
            
            // 3 matching BanhBao
            AddFood(level1, "BanhBaoData", 0, 0, 0);
            AddFood(level1, "BanhBaoData", 0, 1, 0);
            AddFood(level1, "BanhBaoData", 1, 0, 0);

            // 3 matching BanhCuon
            AddFood(level1, "BanhCuonData", 2, 0, 0);
            AddFood(level1, "BanhCuonData", 2, 1, 0);
            AddFood(level1, "BanhCuonData", 3, 0, 0);

            // 3 matching ComCuon (one in back layer)
            AddFood(level1, "ComCuonData", 4, 0, 0);
            AddFood(level1, "ComCuonData", 4, 1, 0);
            AddFood(level1, "ComCuonData", 4, 0, 1); // Back layer plate 4 slot 0

            EditorUtility.SetDirty(level1);
            AssetDatabase.SaveAssets();
        }

        private static void AddFood(LevelData level, string foodId, int plate, int slot, int layer)
        {
            level.foodInstances.Add(new FoodSpawnData()
            {
                instanceId = System.Guid.NewGuid().ToString(),
                foodId = foodId,
                plateIndex = plate,
                slotIndex = slot,
                layer = layer,
                blockerInstanceIds = new List<string>()
            });
        }
    }
}
