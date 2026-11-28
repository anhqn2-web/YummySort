using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using YummySort.Data;
using YummySort.Gameplay;

namespace YummySort.Editor
{
    public class YummySortLevelEditorWindow : EditorWindow
    {
        private LevelData _currentLevel;
        private List<FoodData> _foodPalette = new List<FoodData>();
        private FoodData _selectedFood;
        private int _selectedLayer = 0; // 0 = Front, 1 = Back
        private Vector2 _scrollPos;

        [MenuItem("YummySort/Level Editor")]
        public static void Open()
        {
            GetWindow<YummySortLevelEditorWindow>("YummySort Level Editor");
        }

        private void OnEnable()
        {
            LoadFoodPalette();
            // Try to load a default level if none selected
            if (_currentLevel == null)
            {
                _currentLevel = AssetDatabase.LoadAssetAtPath<LevelData>("Assets/Resources/Data/Levels/Level_1.asset");
            }
        }

        private void LoadFoodPalette()
        {
            _foodPalette.Clear();
            string[] guids = AssetDatabase.FindAssets("t:FoodData", new[] { "Assets/Resources/Data/Foods" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                _foodPalette.Add(AssetDatabase.LoadAssetAtPath<FoodData>(path));
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.BeginVertical();
            DrawTopBar();
            
            if (_currentLevel == null)
            {
                EditorGUILayout.HelpBox("Please select or create a LevelData asset.", MessageType.Warning);
                if (GUILayout.Button("Create New Level")) CreateNewLevel();
                EditorGUILayout.EndVertical();
                return;
            }

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            DrawLevelSettings();
            EditorGUILayout.Space();
            DrawFoodPalette();
            EditorGUILayout.Space();
            DrawLayerMode();
            EditorGUILayout.Space();
            DrawShelfGrid();
            EditorGUILayout.Space();
            DrawValidation();
            EditorGUILayout.EndScrollView();

            DrawBottomBar();
            EditorGUILayout.EndVertical();
        }

        private void DrawTopBar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            _currentLevel = (LevelData)EditorGUILayout.ObjectField("Level Asset", _currentLevel, typeof(LevelData), false);
            if (GUILayout.Button("Create New", EditorStyles.toolbarButton)) CreateNewLevel();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawLevelSettings()
        {
            EditorGUILayout.LabelField("Level Settings", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            int newId = EditorGUILayout.IntField("Level ID", _currentLevel.levelId);
            float newTime = EditorGUILayout.FloatField("Time Limit (s)", _currentLevel.startTimeSeconds);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(_currentLevel, "Edit Level Settings");
                _currentLevel.levelId = newId;
                _currentLevel.startTimeSeconds = newTime;
                EditorUtility.SetDirty(_currentLevel);
            }
        }

        private void DrawFoodPalette()
        {
            EditorGUILayout.LabelField("Food Palette", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            
            // Eraser tool
            GUI.color = (_selectedFood == null) ? Color.cyan : Color.white;
            if (GUILayout.Button("Eraser", GUILayout.Width(60), GUILayout.Height(60)))
            {
                _selectedFood = null;
            }
            GUI.color = Color.white;

            foreach (var food in _foodPalette)
            {
                GUI.color = (_selectedFood == food) ? Color.cyan : Color.white;
                if (GUILayout.Button(new GUIContent(food.icon != null ? food.icon.texture : null, food.foodId), GUILayout.Width(60), GUILayout.Height(60)))
                {
                    _selectedFood = food;
                }
            }
            GUI.color = Color.white;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawLayerMode()
        {
            EditorGUILayout.LabelField("Layer Mode", EditorStyles.boldLabel);
            string[] options = { "Front Layer (0)", "Hidden Back Layer (1)" };
            _selectedLayer = GUILayout.Toolbar(_selectedLayer, options);
        }

        private void DrawShelfGrid()
        {
            EditorGUILayout.LabelField("3x7 Shelf Grid", EditorStyles.boldLabel);
            
            for (int row = 0; row < 7; row++)
            {
                EditorGUILayout.BeginHorizontal();
                for (int col = 0; col < 3; col++)
                {
                    int plateIndex = row * 3 + col;
                    DrawPlate(plateIndex);
                }
                EditorGUILayout.EndHorizontal();
            }
        }

        private void DrawPlate(int plateIndex)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.Width(200));
            EditorGUILayout.LabelField($"Plate {plateIndex}", EditorStyles.miniLabel);
            
            EditorGUILayout.BeginHorizontal();
            for (int slot = 0; slot < 3; slot++)
            {
                DrawSlot(plateIndex, slot);
            }
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.EndVertical();
        }

        private void DrawSlot(int plateIndex, int slotIndex)
        {
            Rect rect = GUILayoutUtility.GetRect(60, 80);
            GUI.Box(rect, "");

            // Get items for this slot
            FoodSpawnData frontItem = _currentLevel.foodInstances?.FirstOrDefault(f => f.plateIndex == plateIndex && f.slotIndex == slotIndex && f.layer == 0);
            FoodSpawnData backItem = _currentLevel.foodInstances?.FirstOrDefault(f => f.plateIndex == plateIndex && f.slotIndex == slotIndex && f.layer == 1);

            // Draw Front Item
            if (frontItem != null)
            {
                FoodData data = GetFoodData(frontItem.foodId);
                if (data != null && data.icon != null)
                {
                    GUI.DrawTexture(rect, data.icon.texture, ScaleMode.ScaleToFit);
                }
            }

            // Draw Back Item Badge
            if (backItem != null)
            {
                Rect badgeRect = new Rect(rect.x + rect.width - 25, rect.y + 5, 20, 20);
                GUI.color = new Color(0.5f, 0.5f, 0.5f, 0.8f);
                GUI.Box(badgeRect, "");
                FoodData data = GetFoodData(backItem.foodId);
                if (data != null && data.icon != null)
                {
                    GUI.DrawTexture(badgeRect, data.icon.texture, ScaleMode.ScaleToFit);
                }
                GUI.color = Color.white;
            }

            // Click handling
            Event e = Event.current;
            if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition))
            {
                if (e.button == 0) // Left click: Place
                {
                    PlaceFood(plateIndex, slotIndex, _selectedLayer);
                }
                else if (e.button == 1) // Right click: Remove
                {
                    RemoveFood(plateIndex, slotIndex, _selectedLayer);
                }
                e.Use();
            }
        }

        private void PlaceFood(int plateIndex, int slotIndex, int layer)
        {
            if (_selectedFood == null)
            {
                RemoveFood(plateIndex, slotIndex, layer);
                return;
            }

            Undo.RecordObject(_currentLevel, "Place Food");
            if (_currentLevel.foodInstances == null) _currentLevel.foodInstances = new List<FoodSpawnData>();

            // Remove existing in same layer/slot
            _currentLevel.foodInstances.RemoveAll(f => f.plateIndex == plateIndex && f.slotIndex == slotIndex && f.layer == layer);

            _currentLevel.foodInstances.Add(new FoodSpawnData
            {
                instanceId = System.Guid.NewGuid().ToString(),
                foodId = _selectedFood.foodId,
                plateIndex = plateIndex,
                slotIndex = slotIndex,
                layer = layer
            });

            EditorUtility.SetDirty(_currentLevel);
        }

        private void RemoveFood(int plateIndex, int slotIndex, int layer)
        {
            Undo.RecordObject(_currentLevel, "Remove Food");
            _currentLevel.foodInstances?.RemoveAll(f => f.plateIndex == plateIndex && f.slotIndex == slotIndex && f.layer == layer);
            EditorUtility.SetDirty(_currentLevel);
        }

        private FoodData GetFoodData(string foodId)
        {
            return _foodPalette.FirstOrDefault(f => f.foodId == foodId);
        }

        private void DrawValidation()
        {
            EditorGUILayout.LabelField("Validation", EditorStyles.boldLabel);
            if (_currentLevel.foodInstances == null || _currentLevel.foodInstances.Count == 0)
            {
                EditorGUILayout.HelpBox("Level is empty.", MessageType.Info);
                return;
            }

            Dictionary<string, int> counts = new Dictionary<string, int>();
            foreach (var item in _currentLevel.foodInstances)
            {
                if (!counts.ContainsKey(item.foodId)) counts[item.foodId] = 0;
                counts[item.foodId]++;
            }

            bool allValid = true;
            foreach (var kvp in counts)
            {
                bool isValid = kvp.Value % 3 == 0;
                if (!isValid)
                {
                    allValid = false;
                    GUI.color = Color.red;
                    EditorGUILayout.LabelField($"{kvp.Key}: {kvp.Value} (Not divisible by 3!)");
                    GUI.color = Color.white;
                }
                else
                {
                    EditorGUILayout.LabelField($"{kvp.Key}: {kvp.Value}");
                }
            }

            if (allValid)
            {
                EditorGUILayout.HelpBox("All food counts are valid (divisible by 3).", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox("Some food counts are invalid. Levels must have items in triples to be solvable.", MessageType.Error);
            }
        }

        private void DrawBottomBar()
        {
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Save Level", GUILayout.Height(30)))
            {
                SaveLevel();
            }
            if (GUILayout.Button("Test Level in Play Mode", GUILayout.Height(30)))
            {
                TestLevel();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void SaveLevel()
        {
            EditorUtility.SetDirty(_currentLevel);
            AssetDatabase.SaveAssets();
            Debug.Log($"Level '{_currentLevel.name}' saved.");
        }

        private void TestLevel()
        {
            SaveLevel();
            GameplayStarter starter = FindFirstObjectByType<GameplayStarter>();
            if (starter == null)
            {
                Debug.LogError("Could not find GameplayStarter in the scene. Please open PlayScreen scene.");
                return;
            }

            SerializedObject so = new SerializedObject(starter);
            so.FindProperty("levelData").objectReferenceValue = _currentLevel;
            so.ApplyModifiedProperties();

            EditorApplication.isPlaying = true;
        }

        private void CreateNewLevel()
        {
            string path = EditorUtility.SaveFilePanelInProject("Create New Level", "NewLevel", "asset", "Select location for new level data", "Assets/Resources/Data/Levels");
            if (string.IsNullOrEmpty(path)) return;

            LevelData newLevel = CreateInstance<LevelData>();
            newLevel.foodInstances = new List<FoodSpawnData>();
            AssetDatabase.CreateAsset(newLevel, path);
            AssetDatabase.SaveAssets();
            _currentLevel = newLevel;
        }
    }
}
