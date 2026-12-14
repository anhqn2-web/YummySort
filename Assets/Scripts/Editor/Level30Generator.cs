using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YummySort.Data;

namespace YummySort.EditorTools
{
    public static class Level30Generator
    {
        private struct LevelSpec
        {
            public int level, totalItems, variety, star3Remaining, star2Remaining, coinReward;
            public float backRatio, timeLimit;

            public LevelSpec(int lv, int total, int var, float back, float time, int s3, int s2, int coin)
            {
                level = lv; totalItems = total; variety = var; backRatio = back;
                timeLimit = time; star3Remaining = s3; star2Remaining = s2; coinReward = coin;
            }
        }

        private static readonly LevelSpec[] Specs = new LevelSpec[]
        {
            new LevelSpec(1,  18, 4,  0.00f, 120f, 75, 40, 50),
            new LevelSpec(2,  21, 5,  0.14f, 120f, 70, 35, 50),
            new LevelSpec(3,  24, 5,  0.25f, 115f, 65, 30, 55),
            new LevelSpec(4,  27, 6,  0.30f, 115f, 60, 30, 55),
            new LevelSpec(5,  24, 6,  0.25f, 115f, 65, 30, 60),
            new LevelSpec(6,  30, 6,  0.33f, 110f, 55, 25, 60),
            new LevelSpec(7,  33, 7,  0.36f, 110f, 55, 25, 60),
            new LevelSpec(8,  36, 7,  0.39f, 105f, 50, 22, 65),
            new LevelSpec(9,  36, 8,  0.42f, 105f, 50, 22, 65),
            new LevelSpec(10, 33, 7,  0.36f, 110f, 55, 25, 70),
            new LevelSpec(11, 39, 8,  0.44f, 100f, 45, 20, 70),
            new LevelSpec(12, 42, 8,  0.45f, 100f, 45, 20, 70),
            new LevelSpec(13, 45, 9,  0.47f, 95f,  40, 18, 75),
            new LevelSpec(14, 48, 9,  0.48f, 95f,  40, 18, 75),
            new LevelSpec(15, 42, 9,  0.45f, 100f, 45, 20, 85),
            new LevelSpec(16, 48, 9,  0.48f, 95f,  40, 18, 75),
            new LevelSpec(17, 51, 10, 0.49f, 95f,  40, 18, 75),
            new LevelSpec(18, 54, 10, 0.50f, 95f,  38, 16, 80),
            new LevelSpec(19, 54, 10, 0.50f, 90f,  35, 15, 80),
            new LevelSpec(20, 48, 9,  0.46f, 100f, 42, 20, 85),
            new LevelSpec(21, 54, 11, 0.50f, 90f,  35, 15, 80),
            new LevelSpec(22, 57, 11, 0.51f, 90f,  35, 15, 85),
            new LevelSpec(23, 60, 11, 0.52f, 90f,  34, 14, 85),
            new LevelSpec(24, 60, 11, 0.52f, 85f,  32, 14, 85),
            new LevelSpec(25, 54, 10, 0.48f, 95f,  38, 16, 90),
            new LevelSpec(26, 60, 12, 0.52f, 85f,  32, 14, 90),
            new LevelSpec(27, 63, 12, 0.52f, 85f,  30, 12, 90),
            new LevelSpec(28, 63, 12, 0.54f, 85f,  30, 12, 95),
            new LevelSpec(29, 66, 12, 0.55f, 85f,  30, 12, 95),
            new LevelSpec(30, 66, 12, 0.55f, 80f,  28, 10, 120),
        };

        [MenuItem("YummySort/Generate 30 Balanced Levels")]
        public static void GenerateAll30Levels()
        {
            List<FoodData> allFoods = LoadAllFoodData();
            if (allFoods.Count == 0)
            {
                Debug.LogError("[Level30Generator] Không tìm thấy FoodData nào!");
                return;
            }

            List<string> targetFolders = new List<string>();
            if (AssetDatabase.IsValidFolder("Assets/Resources/Data/Levels")) targetFolders.Add("Assets/Resources/Data/Levels");
            if (AssetDatabase.IsValidFolder("Assets/Resources/Levels")) targetFolders.Add("Assets/Resources/Levels");

            if (targetFolders.Count == 0)
            {
                Debug.LogError("[Level30Generator] Không tìm thấy thư mục Levels trong Resources!");
                return;
            }

            foreach (string folderPath in targetFolders)
            {
                LevelData template = AssetDatabase.LoadAssetAtPath<LevelData>($"{folderPath}/Level_1.asset");
                System.Random rng = new System.Random(2026);

                foreach (var spec in Specs)
                {
                    string assetPath = $"{folderPath}/Level_{spec.level}.asset";
                    LevelData levelAsset = AssetDatabase.LoadAssetAtPath<LevelData>(assetPath);

                    if (levelAsset == null)
                    {
                        levelAsset = template != null
                            ? UnityEngine.Object.Instantiate(template)
                            : ScriptableObject.CreateInstance<LevelData>();
                        AssetDatabase.CreateAsset(levelAsset, assetPath);
                    }

                    ApplySpecToLevel(levelAsset, spec, allFoods, rng);
                    EditorUtility.SetDirty(levelAsset);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#58B947>[Level30Generator] HOÀN TẤT!</color> Đã đồng bộ 30 màn chơi vào: {string.Join(" & ", targetFolders)}");
        }

        [MenuItem("YummySort/Number 30 Level Nodes on Map")]
        public static void NumberLevelNodesOnMap()
        {
            var allBehaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var nodes = allBehaviours
                .Where(b => b != null && (b.GetType().Name.Contains("LevelNode") || b.GetType().Name.Contains("LevelMapNode")))
                .OrderByDescending(b => b.transform.position.y)
                .ToList();

            if (nodes.Count == 0)
            {
                Debug.LogWarning("[Level30Generator] Không tìm thấy nút LevelNode nào trong Scene hiện tại!");
                return;
            }

            for (int i = 0; i < nodes.Count; i++)
            {
                int lv = i + 1;
                var node = nodes[i];
                Undo.RecordObject(node.gameObject, "Rename Level Node");
                Undo.RecordObject(node, "Set Level Index");

                node.gameObject.name = $"LevelNode_{lv}";
                var idxField = GetAllFields(node.GetType()).FirstOrDefault(f =>
                    f.FieldType == typeof(int) &&
                    (f.Name.ToLower().Contains("level") || f.Name.ToLower().Contains("index") || f.Name.ToLower() == "id"));
                if (idxField != null) idxField.SetValue(node, lv);

                // Cập nhật số hiển thị trên Text con nếu có
                foreach (var comp in node.GetComponentsInChildren<Component>(true))
                {
                    if (comp == null) continue;
                    var textProp = comp.GetType().GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
                    if (textProp != null && textProp.PropertyType == typeof(string) && textProp.CanWrite)
                    {
                        string cur = (string)textProp.GetValue(comp);
                        if (int.TryParse(cur?.Trim(), out _))
                        {
                            Undo.RecordObject(comp, "Update Node Text");
                            textProp.SetValue(comp, lv.ToString());
                        }
                    }
                }
                EditorUtility.SetDirty(node);
            }

            // Cập nhật giới hạn tổng số màn từ 18 -> 30 trong LevelSelectController
            foreach (var b in allBehaviours)
            {
                if (b == null || !b.GetType().Name.Contains("LevelSelect")) continue;
                foreach (var f in GetAllFields(b.GetType()).Where(x => x.FieldType == typeof(int)))
                {
                    int val = (int)f.GetValue(b);
                    if (val == 18 || f.Name.ToLower().Contains("total") || f.Name.ToLower().Contains("max"))
                    {
                        Undo.RecordObject(b, "Update Total Levels");
                        f.SetValue(b, nodes.Count);
                        EditorUtility.SetDirty(b);
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"<color=#58B947>[Level30Generator] ĐÃ ĐÁNH SỐ XONG {nodes.Count} NÚT (1 -> {nodes.Count})!</color> Nhấn Ctrl+S để lưu Scene.");
        }

        private static List<FoodData> LoadAllFoodData()
        {
            var foods = Resources.LoadAll<FoodData>("Data/Foods").ToList();
            if (foods.Count == 0)
            {
                foreach (string guid in AssetDatabase.FindAssets("t:FoodData"))
                {
                    var fd = AssetDatabase.LoadAssetAtPath<FoodData>(AssetDatabase.GUIDToAssetPath(guid));
                    if (fd != null) foods.Add(fd);
                }
            }
            return foods.Where(f => f != null).Distinct().ToList();
        }

        private static void ApplySpecToLevel(LevelData levelData, LevelSpec spec, List<FoodData> allFoods, System.Random rng)
        {
            var fields = GetAllFields(levelData.GetType()).ToList();

            foreach (var f in fields)
            {
                string lower = f.Name.ToLower();
                if (f.FieldType == typeof(Vector2))
                    f.SetValue(levelData, new Vector2(spec.star3Remaining, spec.star2Remaining));
                else if (f.FieldType == typeof(Vector2Int))
                    f.SetValue(levelData, new Vector2Int(spec.star3Remaining, spec.star2Remaining));
                else if (f.FieldType == typeof(int) || f.FieldType == typeof(float))
                {
                    if (lower.Contains("time") || lower.Contains("duration") || lower.Contains("second"))
                        SetNum(levelData, f, spec.timeLimit);
                    else if (lower.Contains("coin") || lower.Contains("reward"))
                        SetNum(levelData, f, spec.coinReward);
                    else if (lower.Contains("level") || lower == "id" || lower == "index")
                        SetNum(levelData, f, spec.level);
                }
                else if (typeof(IList).IsAssignableFrom(f.FieldType) && lower.Contains("booster"))
                {
                    PopulateBoosters(levelData, f);
                }
            }

            int totalTriples = spec.totalItems / 3;
            int activeVariety = Mathf.Clamp(spec.variety, 1, allFoods.Count);
            List<FoodData> chosenPool = allFoods.OrderBy(_ => rng.Next()).Take(activeVariety).ToList();

            List<FoodData> itemBag = new List<FoodData>(spec.totalItems);
            for (int t = 0; t < totalTriples; t++)
            {
                FoodData food = chosenPool[t % activeVariety];
                itemBag.Add(food); itemBag.Add(food); itemBag.Add(food);
            }
            itemBag = itemBag.OrderBy(_ => rng.Next()).ToList();

            int backCount = Mathf.RoundToInt(spec.totalItems * spec.backRatio);
            int frontCount = spec.totalItems - backCount;

            FoodData[,] l0Slots = new FoodData[21, 3];
            FoodData[,] l1Slots = new FoodData[21, 3];

            int cursor = 0;
            List<int> plateOrder = Enumerable.Range(0, 21).OrderBy(_ => rng.Next()).ToList();

            while (cursor < frontCount)
            {
                bool placed = false;
                foreach (int p in plateOrder)
                {
                    if (cursor >= frontCount) break;
                    int slot = FindEmptySlot(l0Slots, p, 2);
                    if (slot != -1) { l0Slots[p, slot] = itemBag[cursor++]; placed = true; }
                }
                if (!placed) break;
            }

            while (cursor < spec.totalItems)
            {
                plateOrder = plateOrder.OrderBy(_ => rng.Next()).ToList();
                bool placed = false;
                foreach (int p in plateOrder)
                {
                    if (cursor >= spec.totalItems) break;
                    int slot = FindEmptySlot(l1Slots, p, 2);
                    if (slot != -1) { l1Slots[p, slot] = itemBag[cursor++]; placed = true; }
                }
                if (!placed)
                {
                    for (int p = 0; p < 21; p++)
                    {
                        int slot = FindEmptySlot(l1Slots, p, 3);
                        if (slot != -1) { l1Slots[p, slot] = itemBag[cursor++]; break; }
                    }
                }
            }

            var spawnListField = fields.FirstOrDefault(f =>
                typeof(IList).IsAssignableFrom(f.FieldType) && f.FieldType != typeof(string) &&
                (f.Name.ToLower().Contains("spawn") || f.Name.ToLower().Contains("instance")));

            Type spawnType = GetElementType(spawnListField.FieldType);
            var spawnFields = GetAllFields(spawnType).ToList();

            FieldInfo foodRefField = spawnFields.FirstOrDefault(f => typeof(FoodData).IsAssignableFrom(f.FieldType));
            FieldInfo instanceIdField = spawnFields.FirstOrDefault(f => f.FieldType == typeof(string) && f.Name.ToLower().Contains("instance"));
            FieldInfo foodIdField = spawnFields.FirstOrDefault(f => f.FieldType == typeof(string) && !f.Name.ToLower().Contains("instance"));

            var intFields = spawnFields.Where(f => f.FieldType == typeof(int)).ToList();
            FieldInfo plateField = intFields.FirstOrDefault(f => f.Name.ToLower().Contains("plate"));
            FieldInfo layerField = intFields.FirstOrDefault(f => f.Name.ToLower().Contains("layer"));
            FieldInfo slotField = intFields.FirstOrDefault(f => f.Name.ToLower().Contains("slot"));

            List<object> generatedSpawns = new List<object>();
            for (int p = 0; p < 21; p++)
            {
                for (int s = 0; s < 3; s++)
                {
                    if (l0Slots[p, s] != null)
                        generatedSpawns.Add(CreateSpawnEntry(spawnType, foodRefField, foodIdField, instanceIdField, plateField, layerField, slotField, l0Slots[p, s], p, 0, s));
                    if (l1Slots[p, s] != null)
                        generatedSpawns.Add(CreateSpawnEntry(spawnType, foodRefField, foodIdField, instanceIdField, plateField, layerField, slotField, l1Slots[p, s], p, 1, s));
                }
            }

            IList list = CreateCollection(spawnListField.FieldType, spawnType, generatedSpawns.Count);
            for (int i = 0; i < generatedSpawns.Count; i++) SetCollectionItem(list, i, generatedSpawns[i]);
            spawnListField.SetValue(levelData, list);
        }

        private static void PopulateBoosters(LevelData levelData, FieldInfo f)
        {
            Type elemType = GetElementType(f.FieldType);
            if (elemType == null) return;

            if (elemType.IsEnum)
            {
                Array vals = Enum.GetValues(elemType);
                IList col = CreateCollection(f.FieldType, elemType, vals.Length);
                for (int i = 0; i < vals.Length; i++) SetCollectionItem(col, i, vals.GetValue(i));
                f.SetValue(levelData, col);
            }
            else if (elemType == typeof(string))
            {
                string[] names = { "wand", "hammer", "shuffle", "chefBear" };
                IList col = CreateCollection(f.FieldType, elemType, names.Length);
                for (int i = 0; i < names.Length; i++) SetCollectionItem(col, i, names[i]);
                f.SetValue(levelData, col);
            }
            else if (typeof(UnityEngine.Object).IsAssignableFrom(elemType))
            {
                var assets = AssetDatabase.FindAssets($"t:{elemType.Name}")
                    .Select(g => AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(g), elemType))
                    .Where(a => a != null).ToList();
                if (assets.Count > 0)
                {
                    IList col = CreateCollection(f.FieldType, elemType, assets.Count);
                    for (int i = 0; i < assets.Count; i++) SetCollectionItem(col, i, assets[i]);
                    f.SetValue(levelData, col);
                }
            }
        }

        private static object CreateSpawnEntry(Type spawnType, FieldInfo foodRef, FieldInfo foodId, FieldInfo instanceId, FieldInfo plateF, FieldInfo layerF, FieldInfo slotF, FoodData food, int plate, int layer, int slot)
        {
            object entry = Activator.CreateInstance(spawnType);
            if (foodRef != null) foodRef.SetValue(entry, food);
            if (foodId != null) foodId.SetValue(entry, ExtractFoodId(food));
            if (instanceId != null) instanceId.SetValue(entry, Guid.NewGuid().ToString("N"));
            if (plateF != null) plateF.SetValue(entry, plate);
            if (layerF != null) layerF.SetValue(entry, layer);
            if (slotF != null) slotF.SetValue(entry, slot);
            return entry;
        }

        private static string ExtractFoodId(FoodData food)
        {
            var f = GetAllFields(food.GetType()).FirstOrDefault(x => x.Name == "foodId");
            string raw = f != null ? (string)f.GetValue(food) : "";
            if (!string.IsNullOrWhiteSpace(raw)) return raw.Trim();

            string clean = food.name.Replace("Data", "").Trim();
            string[] words = clean.Split(new[] { ' ', '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return "";
            return words[0].ToLower() + string.Concat(words.Skip(1).Select(w => char.ToUpper(w[0]) + w.Substring(1).ToLower()));
        }

        private static int FindEmptySlot(FoodData[,] grid, int plateIdx, int maxPerPlate)
        {
            for (int s = 0; s < maxPerPlate; s++)
                if (grid[plateIdx, s] == null) return s;
            return -1;
        }

        private static IList CreateCollection(Type colType, Type elemType, int size)
        {
            return colType.IsArray ? Array.CreateInstance(elemType, size) : (IList)Activator.CreateInstance(colType);
        }

        private static void SetCollectionItem(IList col, int index, object value)
        {
            if (col.GetType().IsArray) col[index] = value;
            else col.Add(value);
        }

        private static Type GetElementType(Type t)
        {
            if (t.IsArray) return t.GetElementType();
            if (t.IsGenericType) return t.GetGenericArguments()[0];
            return null;
        }

        private static IEnumerable<FieldInfo> GetAllFields(Type t)
        {
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            while (t != null && t != typeof(ScriptableObject) && t != typeof(object))
            {
                foreach (var f in t.GetFields(flags)) yield return f;
                t = t.BaseType;
            }
        }

        private static void SetNum(object target, FieldInfo f, float val)
        {
            if (f.FieldType == typeof(int)) f.SetValue(target, Mathf.RoundToInt(val));
            else if (f.FieldType == typeof(float)) f.SetValue(target, val);
        }
    }
}