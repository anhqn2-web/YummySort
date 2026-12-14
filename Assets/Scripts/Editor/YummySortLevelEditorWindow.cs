using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YummySort.EditorTools
{
    public class YummySortLevelEditorWindow : EditorWindow
    {
        private class FoodPaletteEntry
        {
            public string foodId;
            public string displayName;
            public Sprite icon;
        }

        private class CellItemView
        {
            public int arrayIndex;
            public string foodId;
            public int plateIndex;
            public int slotIndex;
            public int layer;
        }

        private const int ROWS = 7;
        private const int COLS = 3;
        private const int TOTAL_PLATES = ROWS * COLS;
        private const int SLOTS_PER_PLATE = 3;
        private const string LEVELS_FOLDER = "Assets/Resources/Data/Levels";
        private const string FOODS_FOLDER = "Assets/Resources/Data/Foods";
        private const string PLAY_SCENE_PATH = "Assets/Scenes/PlayScreen.unity";

        private List<ScriptableObject> _levelAssets = new List<ScriptableObject>();
        private List<FoodPaletteEntry> _foodPalette = new List<FoodPaletteEntry>();
        private int _selectedLevelIndex = 0;
        private SerializedObject _serializedLevel;
        private string _itemsPropertyName;

        private string _selectedFoodId = "";
        private bool _isEraserMode = false;
        private int _activeLayer = 0;
        private int _maxLayerInLevel = 1;

        // Auto-generator settings
        private int _genTripleSets = 15;
        private int _genDistinctFoods = 5;
        private int _genMaxLayers = 3;

        private Vector2 _leftScroll;
        private Vector2 _rightScroll;

        [MenuItem("YummySort/Visual Level Editor")]
        public static void OpenWindow()
        {
            var window = GetWindow<YummySortLevelEditorWindow>("Level Designer");
            window.minSize = new Vector2(1040f, 720f);
            window.Show();
        }

        private void OnEnable()
        {
            RefreshAssets();
        }

        private void RefreshAssets()
        {
            _foodPalette.Clear();
            if (AssetDatabase.IsValidFolder(FOODS_FOLDER))
            {
                string[] foodGuids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { FOODS_FOLDER });
                foreach (string guid in foodGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                    if (so == null) continue;

                    var serializedFood = new SerializedObject(so);
                    string id = ReadStringProp(serializedFood, "foodId", "FoodId", "id", "Id");
                    if (string.IsNullOrEmpty(id)) id = so.name;

                    string dispName = ReadStringProp(serializedFood, "foodName", "displayName", "name");
                    if (string.IsNullOrEmpty(dispName)) dispName = id;

                    Sprite sprite = ReadSpriteProp(serializedFood, "icon", "sprite", "foodSprite", "artwork", "image");

                    _foodPalette.Add(new FoodPaletteEntry
                    {
                        foodId = id,
                        displayName = dispName,
                        icon = sprite
                    });
                }
            }

            _foodPalette = _foodPalette.OrderBy(f => f.foodId).ToList();
            if (string.IsNullOrEmpty(_selectedFoodId) && _foodPalette.Count > 0)
                _selectedFoodId = _foodPalette[0].foodId;

            _levelAssets.Clear();
            if (AssetDatabase.IsValidFolder(LEVELS_FOLDER))
            {
                string[] levelGuids = AssetDatabase.FindAssets("t:ScriptableObject", new[] { LEVELS_FOLDER });
                foreach (string guid in levelGuids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                    if (so != null)
                    {
                        var tempSo = new SerializedObject(so);
                        if (AutoFixLevelNumber(tempSo, so.name))
                        {
                            tempSo.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(so);
                        }
                        _levelAssets.Add(so);
                    }
                }
            }

            _levelAssets = _levelAssets.OrderBy(l => ExtractTrailingNumber(l.name)).ThenBy(l => l.name).ToList();
            if (_selectedLevelIndex >= _levelAssets.Count)
                _selectedLevelIndex = Mathf.Max(0, _levelAssets.Count - 1);

            BindSelectedLevel();
        }

        private void BindSelectedLevel()
        {
            if (_levelAssets.Count == 0 || _selectedLevelIndex < 0 || _selectedLevelIndex >= _levelAssets.Count)
            {
                _serializedLevel = null;
                _itemsPropertyName = null;
                return;
            }

            var target = _levelAssets[_selectedLevelIndex];
            _serializedLevel = new SerializedObject(target);
            if (AutoFixLevelNumber(_serializedLevel, target.name))
            {
                _serializedLevel.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }

            _itemsPropertyName = DetectItemsArrayPropertyName(_serializedLevel);

            RecalculateMaxLayer();
            _activeLayer = Mathf.Clamp(_activeLayer, 0, _maxLayerInLevel);
        }

        private void RecalculateMaxLayer()
        {
            _maxLayerInLevel = 1;
            if (_serializedLevel == null || string.IsNullOrEmpty(_itemsPropertyName)) return;

            var itemsProp = _serializedLevel.FindProperty(_itemsPropertyName);
            for (int i = 0; i < itemsProp.arraySize; i++)
            {
                int l = GetIntField(itemsProp.GetArrayElementAtIndex(i), "layer", "Layer");
                if (l > _maxLayerInLevel) _maxLayerInLevel = l;
            }
        }

        private void OnGUI()
        {
            DrawTopToolbar();

            if (_serializedLevel == null || string.IsNullOrEmpty(_itemsPropertyName))
            {
                EditorGUILayout.HelpBox("Chưa tìm thấy file LevelData trong Assets/Resources/Data/Levels. Bấm '+ Tạo Level Mới' ở thanh trên để bắt đầu.", MessageType.Info);
                return;
            }

            _serializedLevel.Update();

            EditorGUILayout.BeginHorizontal();

            // LEFT PANE: Visual 7x3 Shelf Grid
            EditorGUILayout.BeginVertical(GUILayout.Width(position.width * 0.59f));
            _leftScroll = EditorGUILayout.BeginScrollView(_leftScroll);
            DrawShelfBoard();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            // RIGHT PANE: Level Config, Food Palette & Validator
            EditorGUILayout.BeginVertical("box", GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            _rightScroll = EditorGUILayout.BeginScrollView(_rightScroll);
            DrawRightInspector();
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();

            if (_serializedLevel.ApplyModifiedProperties())
            {
                EditorUtility.SetDirty(_serializedLevel.targetObject);
            }
        }

        private void DrawTopToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            GUILayout.Label("Level:", GUILayout.Width(42));
            if (_levelAssets.Count > 0)
            {
                string[] names = _levelAssets.Select(l => l.name).ToArray();
                int newIdx = EditorGUILayout.Popup(_selectedLevelIndex, names, EditorStyles.toolbarPopup, GUILayout.Width(130));
                if (newIdx != _selectedLevelIndex)
                {
                    _selectedLevelIndex = newIdx;
                    BindSelectedLevel();
                }
            }

            if (GUILayout.Button("+ Tạo Level Mới", EditorStyles.toolbarButton, GUILayout.Width(105)))
            {
                CreateNewLevelAsset();
            }

            if (GUILayout.Button("Làm mới", EditorStyles.toolbarButton, GUILayout.Width(65)))
            {
                RefreshAssets();
            }

            GUILayout.FlexibleSpace();

            if (_serializedLevel != null)
            {
                if (GUILayout.Button("Chọn file", EditorStyles.toolbarButton, GUILayout.Width(72)))
                {
                    Selection.activeObject = _serializedLevel.targetObject;
                    EditorGUIUtility.PingObject(_serializedLevel.targetObject);
                }

                GUI.backgroundColor = new Color(0.45f, 0.9f, 0.5f);
                if (GUILayout.Button("Lưu Level (Save)", EditorStyles.toolbarButton, GUILayout.Width(115)))
                {
                    SaveCurrentLevel(showToast: true);
                }

                GUI.backgroundColor = new Color(0.35f, 0.8f, 1f);
                if (GUILayout.Button("▶ Chơi thử màn này", EditorStyles.toolbarButton, GUILayout.Width(135)))
                {
                    PlaySelectedLevelNow();
                }
                GUI.backgroundColor = Color.white;
            }

            EditorGUILayout.EndHorizontal();
        }

        private void SaveCurrentLevel(bool showToast)
        {
            if (_serializedLevel == null) return;

            var itemsProp = _serializedLevel.FindProperty(_itemsPropertyName);
            int shifted = NormalizePlateLayers(itemsProp);
            AutoFixLevelNumber(_serializedLevel, _serializedLevel.targetObject.name);
            RecalculateMaxLayer();
            _activeLayer = Mathf.Clamp(_activeLayer, 0, _maxLayerInLevel);

            _serializedLevel.ApplyModifiedProperties();
            EditorUtility.SetDirty(_serializedLevel.targetObject);
            AssetDatabase.SaveAssets();

            if (showToast)
            {
                string msg = shifted > 0
                    ? $"Đã dồn {shifted} món hổng tầng lên trước và lưu {_serializedLevel.targetObject.name}!"
                    : $"Đã lưu {_serializedLevel.targetObject.name}!";
                ShowNotification(new GUIContent(msg));
            }
        }

        private void PlaySelectedLevelNow()
        {
            if (_serializedLevel == null) return;

            SaveCurrentLevel(showToast: false);

            int levelNum = ExtractTrailingNumber(_serializedLevel.targetObject.name);
            if (levelNum == int.MaxValue || levelNum <= 0)
                levelNum = _selectedLevelIndex + 1;

            PlayerPrefs.SetInt("CurrentLevelIndex", levelNum);
            PlayerPrefs.SetInt("SelectedLevel", levelNum);
            PlayerPrefs.Save();

            if (EditorApplication.isPlaying)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                return;
            }

            if (File.Exists(PLAY_SCENE_PATH) && SceneManager.GetActiveScene().path != PLAY_SCENE_PATH)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                EditorSceneManager.OpenScene(PLAY_SCENE_PATH);
            }

            EditorApplication.isPlaying = true;
        }

        private void DrawShelfBoard()
        {
            EditorGUILayout.Space(6);

            var itemsProp = _serializedLevel.FindProperty(_itemsPropertyName);
            var cellLookup = new Dictionary<(int plate, int slot, int layer), CellItemView>();

            for (int i = 0; i < itemsProp.arraySize; i++)
            {
                var el = itemsProp.GetArrayElementAtIndex(i);
                int p = GetIntField(el, "plateIndex", "PlateIndex");
                int s = GetIntField(el, "slotIndex", "SlotIndex");
                int l = GetIntField(el, "layer", "Layer");
                string fId = GetStringField(el, "foodId", "FoodId");

                if (l > _maxLayerInLevel) _maxLayerInLevel = l;

                cellLookup[(p, s, l)] = new CellItemView
                {
                    arrayIndex = i,
                    foodId = fId,
                    plateIndex = p,
                    slotIndex = s,
                    layer = l
                };
            }

            // Dynamic Multi-Layer Switcher Bar
            EditorGUILayout.BeginHorizontal("box");
            GUILayout.Label("Tầng:", EditorStyles.boldLabel, GUILayout.Width(42));

            for (int l = 0; l <= _maxLayerInLevel; l++)
            {
                bool isSelected = !_isEraserMode && _activeLayer == l;
                GUI.backgroundColor = isSelected ? GetLayerAccentColor(l) : Color.white;
                string label = l == 0 ? "L0 (Trước)" : $"L{l}";
                if (GUILayout.Button(label, GUILayout.Height(26), GUILayout.MinWidth(52)))
                {
                    _activeLayer = l;
                    _isEraserMode = false;
                }
            }

            GUI.backgroundColor = new Color(0.75f, 0.95f, 0.75f);
            if (GUILayout.Button("+ Thêm Layer", GUILayout.Height(26), GUILayout.Width(92)))
            {
                _maxLayerInLevel++;
                _activeLayer = _maxLayerInLevel;
                _isEraserMode = false;
            }

            GUI.backgroundColor = _isEraserMode ? new Color(1f, 0.45f, 0.45f) : Color.white;
            if (GUILayout.Button("Tẩy Xóa", GUILayout.Width(68), GUILayout.Height(26)))
            {
                _isEraserMode = !_isEraserMode;
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();

            // Draw 7x3 Wooden Shelf Grid
            GUI.backgroundColor = new Color(0.58f, 0.38f, 0.22f, 0.35f);
            EditorGUILayout.BeginVertical("box");
            GUI.backgroundColor = Color.white;

            for (int r = 0; r < ROWS; r++)
            {
                EditorGUILayout.BeginHorizontal();
                for (int c = 0; c < COLS; c++)
                {
                    int plateIdx = r * COLS + c;
                    DrawPlateCard(plateIdx, cellLookup, itemsProp);
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.Space(4);
            }

            EditorGUILayout.EndVertical();

            // Quick Board Actions
            EditorGUILayout.BeginHorizontal();
            GUI.backgroundColor = new Color(0.55f, 0.85f, 1f);
            if (GUILayout.Button("Dồn tầng trống lên trước", GUILayout.Height(28)))
            {
                int shifted = NormalizePlateLayers(itemsProp);
                RecalculateMaxLayer();
                _activeLayer = Mathf.Clamp(_activeLayer, 0, _maxLayerInLevel);
                ShowNotification(new GUIContent(shifted > 0
                    ? $"Đã dồn {shifted} món lên các tầng phía trước!"
                    : "Các tầng trên mọi đĩa đều đã liền mạch!"));
            }
            GUI.backgroundColor = Color.white;

            GUI.backgroundColor = Color.Lerp(Color.white, GetLayerAccentColor(_activeLayer), 0.35f);
            if (GUILayout.Button($"Đảo tầng L{_activeLayer}", GUILayout.Height(28)))
            {
                ShuffleSingleLayer(itemsProp, _activeLayer);
            }
            GUI.backgroundColor = Color.white;

            if (GUILayout.Button("Đảo toàn bộ kệ", GUILayout.Height(28)))
            {
                ShuffleExistingItems(itemsProp);
                NormalizePlateLayers(itemsProp);
            }

            GUI.backgroundColor = new Color(1f, 0.6f, 0.6f);
            if (GUILayout.Button("Xóa sạch kệ", GUILayout.Width(105), GUILayout.Height(28)))
            {
                if (EditorUtility.DisplayDialog("Xóa toàn bộ", "Xóa hết tất cả món ăn trên kệ của màn này?", "Xóa", "Hủy"))
                {
                    itemsProp.ClearArray();
                }
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawPlateCard(int plateIndex, Dictionary<(int, int, int), CellItemView> lookup, SerializedProperty itemsProp)
        {
            EditorGUILayout.BeginVertical("box", GUILayout.MinWidth(168));

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label($"Đĩa #{plateIndex}", EditorStyles.miniBoldLabel);
            GUILayout.FlexibleSpace();

            GUI.contentColor = GetLayerAccentColor(_activeLayer);
            GUILayout.Label($"[Đang xếp L{_activeLayer}]", EditorStyles.miniBoldLabel);
            GUI.contentColor = Color.white;

            if (GUILayout.Button("×", EditorStyles.miniButton, GUILayout.Width(20)))
            {
                ClearPlate(itemsProp, plateIndex);
            }
            EditorGUILayout.EndHorizontal();

            for (int l = _maxLayerInLevel; l >= 0; l--)
            {
                if (l == _activeLayer) continue;

                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button($"L{l}", EditorStyles.miniLabel, GUILayout.Width(22), GUILayout.Height(18)))
                {
                    _activeLayer = l;
                    _isEraserMode = false;
                }

                for (int s = 0; s < SLOTS_PER_PLATE; s++)
                {
                    lookup.TryGetValue((plateIndex, s, l), out var miniItem);
                    DrawMiniSlotPreview(miniItem, l);
                }
                EditorGUILayout.EndHorizontal();
            }

            GUILayout.Space(2);

            EditorGUILayout.BeginHorizontal();
            for (int s = 0; s < SLOTS_PER_PLATE; s++)
            {
                lookup.TryGetValue((plateIndex, s, _activeLayer), out var activeItem);
                DrawSlotButton(plateIndex, s, _activeLayer, activeItem, itemsProp, 46f);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawMiniSlotPreview(CellItemView item, int layer)
        {
            Rect rect = GUILayoutUtility.GetRect(36f, 18f, GUILayout.ExpandWidth(true));
            Color bg = item != null
                ? Color.Lerp(new Color(0.25f, 0.25f, 0.28f, 0.85f), GetLayerAccentColor(layer), 0.35f)
                : new Color(0.2f, 0.2f, 0.2f, 0.35f);
            EditorGUI.DrawRect(rect, bg);

            if (item != null)
            {
                var foodEntry = _foodPalette.FirstOrDefault(f => f.foodId == item.foodId);
                if (foodEntry != null && foodEntry.icon != null)
                {
                    Rect iconRect = new Rect(rect.x + (rect.width - 16f) * 0.5f, rect.y + 1f, 16f, 16f);
                    DrawSprite(iconRect, foodEntry.icon, new Color(0.9f, 0.9f, 0.9f, 0.9f));
                }
            }
        }

        private void DrawSlotButton(int plateIndex, int slotIndex, int layer, CellItemView item, SerializedProperty itemsProp, float height)
        {
            Rect rect = GUILayoutUtility.GetRect(46f, height, GUILayout.ExpandWidth(true));

            Color baseBg = new Color(0.88f, 0.92f, 0.96f, 0.92f);
            Color bg = Color.Lerp(baseBg, GetLayerAccentColor(layer), 0.25f);
            EditorGUI.DrawRect(rect, bg);

            if (item != null)
            {
                var foodEntry = _foodPalette.FirstOrDefault(f => f.foodId == item.foodId);
                if (foodEntry != null && foodEntry.icon != null)
                {
                    Rect iconRect = new Rect(rect.x + 4, rect.y + 2, rect.width - 8, rect.height - 14);
                    DrawSprite(iconRect, foodEntry.icon, Color.white);
                }

                GUIStyle labelStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.LowerCenter,
                    fontSize = 9,
                    normal = { textColor = Color.black }
                };
                GUI.Label(rect, item.foodId, labelStyle);
            }
            else
            {
                GUIStyle emptyStyle = new GUIStyle(EditorStyles.centeredGreyMiniLabel) { fontSize = 9 };
                GUI.Label(rect, $"L{layer}-S{slotIndex}", emptyStyle);
            }

            Event e = Event.current;
            if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition))
            {
                if (e.button == 1 || _isEraserMode)
                {
                    if (item != null)
                    {
                        itemsProp.DeleteArrayElementAtIndex(item.arrayIndex);
                        e.Use();
                    }
                }
                else if (e.button == 0 && !string.IsNullOrEmpty(_selectedFoodId))
                {
                    if (item != null)
                    {
                        SetStringField(itemsProp.GetArrayElementAtIndex(item.arrayIndex), _selectedFoodId, "foodId", "FoodId");
                    }
                    else
                    {
                        AddItemToArray(itemsProp, _selectedFoodId, plateIndex, slotIndex, layer);
                    }
                    e.Use();
                }
            }
        }

        private void DrawRightInspector()
        {
            GUILayout.Label("1. Thông số màn chơi", EditorStyles.boldLabel);
            DrawPropertyIfExists("levelNumber", "Số thứ tự Level (HUD)");
            DrawPropertyIfExists("levelIndex", "Số thứ tự Level (Index)");
            DrawPropertyIfExists("startTimeSeconds", "Thời gian (giây)");
            DrawPropertyIfExists("starTimeThresholds", "Mốc sao (X: 3 sao, Y: 2 sao)");
            DrawPropertyIfExists("coinReward", "Thưởng Coin");
            DrawPropertyIfExists("enabledBoosters", "Booster cho phép");

            EditorGUILayout.Space(10);
            GUILayout.Label("2. Chọn món ăn để đặt lên đĩa", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Chọn tầng L0, L1, L2... bên trái → chuột trái vào ô để đặt món, chuột phải để xóa.", MessageType.None);

            if (_foodPalette.Count == 0)
            {
                EditorGUILayout.HelpBox("Không tìm thấy FoodData trong Assets/Resources/Data/Foods.", MessageType.Warning);
            }
            else
            {
                int cols = 3;
                for (int i = 0; i < _foodPalette.Count; i += cols)
                {
                    EditorGUILayout.BeginHorizontal();
                    for (int j = 0; j < cols && (i + j) < _foodPalette.Count; j++)
                    {
                        var food = _foodPalette[i + j];
                        bool isSelected = !_isEraserMode && _selectedFoodId == food.foodId;
                        GUI.backgroundColor = isSelected ? new Color(0.45f, 0.95f, 0.55f) : Color.white;

                        Rect btnRect = GUILayoutUtility.GetRect(85f, 64f, GUILayout.ExpandWidth(true));
                        if (GUI.Button(btnRect, GUIContent.none))
                        {
                            _selectedFoodId = food.foodId;
                            _isEraserMode = false;
                        }

                        if (food.icon != null)
                        {
                            Rect iconRect = new Rect(btnRect.x + (btnRect.width - 36f) * 0.5f, btnRect.y + 4f, 36f, 36f);
                            DrawSprite(iconRect, food.icon, Color.white);
                        }

                        GUIStyle nameStyle = new GUIStyle(EditorStyles.miniLabel)
                        {
                            alignment = TextAnchor.LowerCenter,
                            fontStyle = isSelected ? FontStyle.Bold : FontStyle.Normal
                        };
                        GUI.Label(new Rect(btnRect.x, btnRect.y, btnRect.width, btnRect.height - 3f), food.foodId, nameStyle);
                    }
                    GUI.backgroundColor = Color.white;
                    EditorGUILayout.EndHorizontal();
                }
            }

            EditorGUILayout.Space(10);
            GUILayout.Label("3. Sinh màn ngẫu nhiên nhanh", EditorStyles.boldLabel);
            EditorGUILayout.BeginVertical("box");
            _genMaxLayers = EditorGUILayout.IntSlider("Số tầng tối đa (Layers)", _genMaxLayers, 1, 6);
            int maxPossibleSets = (_genMaxLayers * TOTAL_PLATES * SLOTS_PER_PLATE) / 3;
            _genTripleSets = EditorGUILayout.IntSlider("Số bộ 3 món", Mathf.Min(_genTripleSets, maxPossibleSets), 1, maxPossibleSets);
            _genDistinctFoods = EditorGUILayout.IntSlider("Số loại món khác nhau", _genDistinctFoods, 1, Mathf.Max(1, _foodPalette.Count));

            if (GUILayout.Button($"Tạo bố cục ngẫu nhiên ({_genMaxLayers} tầng - Chuẩn bộ 3)", GUILayout.Height(28)))
            {
                GenerateRandomValidLevel();
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(10);
            GUILayout.Label("4. Kiểm tra cân bằng (Validator)", EditorStyles.boldLabel);
            DrawLevelValidation();
        }

        private void DrawLevelValidation()
        {
            var itemsProp = _serializedLevel.FindProperty(_itemsPropertyName);
            var foodCounts = new Dictionary<string, int>();
            var layerCounts = new Dictionary<int, int>();
            var plateLayerFoods = new Dictionary<(int plate, int layer, string foodId), int>();
            var plateOccupiedLayers = new Dictionary<int, HashSet<int>>();

            for (int i = 0; i < itemsProp.arraySize; i++)
            {
                var el = itemsProp.GetArrayElementAtIndex(i);
                string fId = GetStringField(el, "foodId", "FoodId");
                int plate = GetIntField(el, "plateIndex", "PlateIndex");
                int layer = GetIntField(el, "layer", "Layer");

                if (string.IsNullOrEmpty(fId)) continue;
                foodCounts[fId] = foodCounts.TryGetValue(fId, out int c) ? c + 1 : 1;
                layerCounts[layer] = layerCounts.TryGetValue(layer, out int lc) ? lc + 1 : 1;

                var key = (plate, layer, fId);
                plateLayerFoods[key] = plateLayerFoods.TryGetValue(key, out int pc) ? pc + 1 : 1;

                if (!plateOccupiedLayers.TryGetValue(plate, out var set))
                {
                    set = new HashSet<int>();
                    plateOccupiedLayers[plate] = set;
                }
                set.Add(layer);
            }

            EditorGUILayout.BeginVertical("box");
            GUILayout.Label($"Tổng: {itemsProp.arraySize} món ({itemsProp.arraySize / 3} bộ 3) — Phân bổ theo tầng:", EditorStyles.boldLabel);

            if (layerCounts.Count > 0)
            {
                string layerSummary = string.Join(" | ", layerCounts.OrderBy(k => k.Key).Select(k => $"L{k.Key}: {k.Value} món"));
                GUILayout.Label(layerSummary, EditorStyles.miniLabel);
            }

            EditorGUILayout.Space(4);

            bool hasError = false;
            foreach (var kv in foodCounts.OrderBy(k => k.Key))
            {
                bool valid = kv.Value % 3 == 0;
                if (!valid) hasError = true;

                GUI.contentColor = valid ? new Color(0.25f, 0.85f, 0.35f) : new Color(1f, 0.35f, 0.35f);
                string status = valid ? $"OK ({kv.Value / 3} bộ)" : $"LẺ ({kv.Value} món - cần thêm {3 - (kv.Value % 3)})";
                GUILayout.Label($"• {kv.Key}: {status}");
            }
            GUI.contentColor = Color.white;

            List<int> gappedPlates = new List<int>();
            foreach (var kv in plateOccupiedLayers.OrderBy(k => k.Key))
            {
                int maxL = kv.Value.Max();
                for (int checkL = 0; checkL < maxL; checkL++)
                {
                    if (!kv.Value.Contains(checkL))
                    {
                        gappedPlates.Add(kv.Key);
                        break;
                    }
                }
            }

            if (gappedPlates.Count > 0)
            {
                hasError = true;
                string plateList = string.Join(", ", gappedPlates.Select(p => $"#{p}"));
                EditorGUILayout.HelpBox($"Phát hiện đĩa ({plateList}) có món ở tầng sau nhưng tầng trước đang trống! Bấm 'Dồn tầng trống lên trước' hoặc 'Lưu Level'.", MessageType.Warning);
            }

            foreach (var kv in plateLayerFoods)
            {
                if (kv.Value >= 3)
                {
                    hasError = true;
                    EditorGUILayout.HelpBox($"Cảnh báo: Đĩa #{kv.Key.plate} (Tầng L{kv.Key.layer}) đang có sẵn 3 món '{kv.Key.foodId}' — sẽ tự nổ ngay khi tầng này hiện ra!", MessageType.Warning);
                }
            }

            if (itemsProp.arraySize > 0 && !hasError)
            {
                EditorGUILayout.HelpBox("Màn chơi hợp lệ 100%, không hổng tầng và không kẹt bộ 3!", MessageType.Info);
            }
            EditorGUILayout.EndVertical();
        }

        private int NormalizePlateLayers(SerializedProperty itemsProp)
        {
            var plateGroups = new Dictionary<int, List<int>>();
            for (int i = 0; i < itemsProp.arraySize; i++)
            {
                int plate = GetIntField(itemsProp.GetArrayElementAtIndex(i), "plateIndex", "PlateIndex");
                if (!plateGroups.TryGetValue(plate, out var list))
                {
                    list = new List<int>();
                    plateGroups[plate] = list;
                }
                list.Add(i);
            }

            int shiftedItemsCount = 0;

            foreach (var kv in plateGroups)
            {
                var indices = kv.Value;
                var distinctSortedLayers = indices
                    .Select(idx => GetIntField(itemsProp.GetArrayElementAtIndex(idx), "layer", "Layer"))
                    .Distinct()
                    .OrderBy(l => l)
                    .ToList();

                Dictionary<int, int> layerRemap = new Dictionary<int, int>();
                for (int newLayer = 0; newLayer < distinctSortedLayers.Count; newLayer++)
                {
                    layerRemap[distinctSortedLayers[newLayer]] = newLayer;
                }

                foreach (int idx in indices)
                {
                    var el = itemsProp.GetArrayElementAtIndex(idx);
                    int oldLayer = GetIntField(el, "layer", "Layer");
                    int targetLayer = layerRemap[oldLayer];
                    if (targetLayer != oldLayer)
                    {
                        SetIntField(el, targetLayer, "layer", "Layer");
                        shiftedItemsCount++;
                    }
                }
            }

            return shiftedItemsCount;
        }

        private void GenerateRandomValidLevel()
        {
            if (_foodPalette.Count == 0) return;

            var itemsProp = _serializedLevel.FindProperty(_itemsPropertyName);
            itemsProp.ClearArray();

            var chosenFoods = _foodPalette
                .OrderBy(_ => UnityEngine.Random.value)
                .Take(Mathf.Min(_genDistinctFoods, _foodPalette.Count))
                .Select(f => f.foodId)
                .ToList();

            List<string> pool = new List<string>();
            for (int s = 0; s < _genTripleSets; s++)
            {
                string foodId = chosenFoods[s % chosenFoods.Count];
                pool.Add(foodId);
                pool.Add(foodId);
                pool.Add(foodId);
            }

            for (int i = pool.Count - 1; i > 0; i--)
            {
                int r = UnityEngine.Random.Range(0, i + 1);
                (pool[i], pool[r]) = (pool[r], pool[i]);
            }

            List<(int plate, int slot, int layer)> allSlots = new List<(int, int, int)>();
            for (int l = 0; l < _genMaxLayers; l++)
            {
                for (int p = 0; p < TOTAL_PLATES; p++)
                {
                    for (int s = 0; s < SLOTS_PER_PLATE; s++)
                    {
                        allSlots.Add((p, s, l));
                    }
                }
            }

            for (int i = allSlots.Count - 1; i > 0; i--)
            {
                int r = UnityEngine.Random.Range(0, i + 1);
                (allSlots[i], allSlots[r]) = (allSlots[r], allSlots[i]);
            }

            int placeCount = Mathf.Min(pool.Count, allSlots.Count);
            var plateLayerCount = new Dictionary<(int plate, int layer, string food), int>();

            for (int i = 0; i < placeCount; i++)
            {
                string food = pool[i];
                var targetSlot = allSlots[i];

                if (plateLayerCount.TryGetValue((targetSlot.plate, targetSlot.layer, food), out int cnt) && cnt >= 2)
                {
                    for (int swapIdx = i + 1; swapIdx < allSlots.Count; swapIdx++)
                    {
                        var candidate = allSlots[swapIdx];
                        if (!plateLayerCount.TryGetValue((candidate.plate, candidate.layer, food), out int c2) || c2 < 2)
                        {
                            allSlots[i] = candidate;
                            allSlots[swapIdx] = targetSlot;
                            targetSlot = candidate;
                            break;
                        }
                    }
                }

                var key = (targetSlot.plate, targetSlot.layer, food);
                plateLayerCount[key] = plateLayerCount.TryGetValue(key, out int c) ? c + 1 : 1;

                AddItemToArray(itemsProp, food, targetSlot.plate, targetSlot.slot, targetSlot.layer);
            }

            NormalizePlateLayers(itemsProp);
            RecalculateMaxLayer();
            _activeLayer = Mathf.Clamp(_activeLayer, 0, _maxLayerInLevel);
        }

        private void ShuffleSingleLayer(SerializedProperty itemsProp, int targetLayer)
        {
            List<int> layerIndices = new List<int>();
            List<(int plate, int slot)> positions = new List<(int plate, int slot)>();

            for (int i = 0; i < itemsProp.arraySize; i++)
            {
                var el = itemsProp.GetArrayElementAtIndex(i);
                if (GetIntField(el, "layer", "Layer") == targetLayer)
                {
                    layerIndices.Add(i);
                    positions.Add((
                        GetIntField(el, "plateIndex", "PlateIndex"),
                        GetIntField(el, "slotIndex", "SlotIndex")
                    ));
                }
            }

            if (layerIndices.Count < 2)
            {
                ShowNotification(new GUIContent($"Tầng L{targetLayer} cần ít nhất 2 món để đảo vị trí!"));
                return;
            }

            for (int i = positions.Count - 1; i > 0; i--)
            {
                int r = UnityEngine.Random.Range(0, i + 1);
                (positions[i], positions[r]) = (positions[r], positions[i]);
            }

            for (int k = 0; k < layerIndices.Count; k++)
            {
                var el = itemsProp.GetArrayElementAtIndex(layerIndices[k]);
                SetIntField(el, positions[k].plate, "plateIndex", "PlateIndex");
                SetIntField(el, positions[k].slot, "slotIndex", "SlotIndex");
            }

            // Tránh vô tình tạo 3 món giống nhau trên cùng 1 đĩa trong tầng này
            for (int pass = 0; pass < 3; pass++)
            {
                bool swappedAny = false;
                var plateFoods = new Dictionary<int, List<int>>();
                foreach (int idx in layerIndices)
                {
                    int p = GetIntField(itemsProp.GetArrayElementAtIndex(idx), "plateIndex", "PlateIndex");
                    if (!plateFoods.TryGetValue(p, out var list))
                    {
                        list = new List<int>();
                        plateFoods[p] = list;
                    }
                    list.Add(idx);
                }

                foreach (var kv in plateFoods)
                {
                    if (kv.Value.Count < 3) continue;
                    string f0 = GetStringField(itemsProp.GetArrayElementAtIndex(kv.Value[0]), "foodId", "FoodId");
                    string f1 = GetStringField(itemsProp.GetArrayElementAtIndex(kv.Value[1]), "foodId", "FoodId");
                    string f2 = GetStringField(itemsProp.GetArrayElementAtIndex(kv.Value[2]), "foodId", "FoodId");

                    if (f0 == f1 && f1 == f2)
                    {
                        int targetIdx = kv.Value[2];
                        int swapIdx = -1;
                        foreach (int otherIdx in layerIndices)
                        {
                            var otherEl = itemsProp.GetArrayElementAtIndex(otherIdx);
                            if (GetIntField(otherEl, "plateIndex", "PlateIndex") != kv.Key &&
                                GetStringField(otherEl, "foodId", "FoodId") != f0)
                            {
                                swapIdx = otherIdx;
                                break;
                            }
                        }

                        if (swapIdx != -1)
                        {
                            var elA = itemsProp.GetArrayElementAtIndex(targetIdx);
                            var elB = itemsProp.GetArrayElementAtIndex(swapIdx);
                            int pA = GetIntField(elA, "plateIndex", "PlateIndex");
                            int sA = GetIntField(elA, "slotIndex", "SlotIndex");
                            SetIntField(elA, GetIntField(elB, "plateIndex", "PlateIndex"), "plateIndex", "PlateIndex");
                            SetIntField(elA, GetIntField(elB, "slotIndex", "SlotIndex"), "slotIndex", "SlotIndex");
                            SetIntField(elB, pA, "plateIndex", "PlateIndex");
                            SetIntField(elB, sA, "slotIndex", "SlotIndex");
                            swappedAny = true;
                        }
                    }
                }
                if (!swappedAny) break;
            }

            ShowNotification(new GUIContent($"Đã đảo ngẫu nhiên {layerIndices.Count} món trong tầng L{targetLayer}!"));
        }

        private void ShuffleExistingItems(SerializedProperty itemsProp)
        {
            if (itemsProp.arraySize < 2) return;

            List<(int plate, int slot, int layer)> positions = new List<(int, int, int)>();
            for (int i = 0; i < itemsProp.arraySize; i++)
            {
                var el = itemsProp.GetArrayElementAtIndex(i);
                positions.Add((
                    GetIntField(el, "plateIndex", "PlateIndex"),
                    GetIntField(el, "slotIndex", "SlotIndex"),
                    GetIntField(el, "layer", "Layer")
                ));
            }

            for (int i = positions.Count - 1; i > 0; i--)
            {
                int r = UnityEngine.Random.Range(0, i + 1);
                (positions[i], positions[r]) = (positions[r], positions[i]);
            }

            for (int i = 0; i < itemsProp.arraySize; i++)
            {
                var el = itemsProp.GetArrayElementAtIndex(i);
                SetIntField(el, positions[i].plate, "plateIndex", "PlateIndex");
                SetIntField(el, positions[i].slot, "slotIndex", "SlotIndex");
                SetIntField(el, positions[i].layer, "layer", "Layer");
            }
        }

        private void ClearPlate(SerializedProperty itemsProp, int plateIndex)
        {
            for (int i = itemsProp.arraySize - 1; i >= 0; i--)
            {
                var el = itemsProp.GetArrayElementAtIndex(i);
                if (GetIntField(el, "plateIndex", "PlateIndex") == plateIndex)
                {
                    itemsProp.DeleteArrayElementAtIndex(i);
                }
            }
        }

        private void AddItemToArray(SerializedProperty itemsProp, string foodId, int plateIndex, int slotIndex, int layer)
        {
            int idx = itemsProp.arraySize;
            itemsProp.InsertArrayElementAtIndex(idx);
            var el = itemsProp.GetArrayElementAtIndex(idx);

            SetStringField(el, Guid.NewGuid().ToString(), "instanceId", "InstanceId");
            SetStringField(el, foodId, "foodId", "FoodId");
            SetIntField(el, plateIndex, "plateIndex", "PlateIndex");
            SetIntField(el, slotIndex, "slotIndex", "SlotIndex");
            SetIntField(el, layer, "layer", "Layer");

            var blockers = el.FindPropertyRelative("blockerInstanceIds") ?? el.FindPropertyRelative("BlockerInstanceIds");
            if (blockers != null && blockers.isArray)
                blockers.ClearArray();
        }

        private void CreateNewLevelAsset()
        {
            Type levelDataType = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Array.Empty<Type>(); } })
                .FirstOrDefault(t => typeof(ScriptableObject).IsAssignableFrom(t) && t.Name == "LevelData");

            if (levelDataType == null)
            {
                EditorUtility.DisplayDialog("Lỗi", "Không tìm thấy class LevelData trong dự án.", "OK");
                return;
            }

            if (!AssetDatabase.IsValidFolder(LEVELS_FOLDER))
            {
                Directory.CreateDirectory(LEVELS_FOLDER);
                AssetDatabase.Refresh();
            }

            int nextNum = 1;
            while (File.Exists($"{LEVELS_FOLDER}/Level_{nextNum}.asset"))
                nextNum++;

            string assetPath = $"{LEVELS_FOLDER}/Level_{nextNum}.asset";
            var newAsset = ScriptableObject.CreateInstance(levelDataType);

            var tempSo = new SerializedObject(newAsset);
            SetNumericField(tempSo, nextNum, "levelNumber", "LevelNumber", "levelIndex", "LevelIndex", "level", "Level");
            SetNumericField(tempSo, 120f, "startTimeSeconds", "StartTimeSeconds");
            SetNumericField(tempSo, 100f, "coinReward", "CoinReward");
            var starProp = tempSo.FindProperty("starTimeThresholds") ?? tempSo.FindProperty("StarTimeThresholds");
            if (starProp != null && starProp.propertyType == SerializedPropertyType.Vector2)
                starProp.vector2Value = new Vector2(80f, 40f);
            tempSo.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.CreateAsset(newAsset, assetPath);
            AssetDatabase.SaveAssets();
            RefreshAssets();

            _selectedLevelIndex = _levelAssets.FindIndex(l => l == newAsset);
            if (_selectedLevelIndex < 0) _selectedLevelIndex = _levelAssets.Count - 1;
            BindSelectedLevel();
        }

        private static bool AutoFixLevelNumber(SerializedObject so, string assetName)
        {
            int num = ExtractTrailingNumber(assetName);
            if (num == int.MaxValue || num <= 0) return false;

            string[] candidateFields = { "levelNumber", "LevelNumber", "levelIndex", "LevelIndex", "level", "Level" };
            foreach (string f in candidateFields)
            {
                var p = so.FindProperty(f);
                if (p != null && p.propertyType == SerializedPropertyType.Integer)
                {
                    if (p.intValue <= 0)
                    {
                        p.intValue = num;
                        return true;
                    }
                    return false;
                }
            }
            return false;
        }

        private static Color GetLayerAccentColor(int layer)
        {
            return layer switch
            {
                0 => new Color(0.4f, 0.85f, 1f),
                1 => new Color(1f, 0.78f, 0.35f),
                2 => new Color(0.75f, 0.55f, 1f),
                3 => new Color(0.45f, 0.92f, 0.65f),
                _ => new Color(1f, 0.55f, 0.75f)
            };
        }

        private void DrawPropertyIfExists(string propName, string label)
        {
            var prop = _serializedLevel.FindProperty(propName)
                    ?? _serializedLevel.FindProperty(char.ToUpper(propName[0]) + propName.Substring(1));
            if (prop != null)
                EditorGUILayout.PropertyField(prop, new GUIContent(label), true);
        }

        private static string DetectItemsArrayPropertyName(SerializedObject so)
        {
            var iter = so.GetIterator();
            bool enterChildren = true;
            while (iter.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (iter.isArray && iter.propertyType == SerializedPropertyType.Generic)
                {
                    bool addedTemp = false;
                    if (iter.arraySize == 0)
                    {
                        iter.InsertArrayElementAtIndex(0);
                        addedTemp = true;
                    }

                    var first = iter.GetArrayElementAtIndex(0);
                    bool match = (first.FindPropertyRelative("foodId") != null || first.FindPropertyRelative("FoodId") != null)
                              && (first.FindPropertyRelative("plateIndex") != null || first.FindPropertyRelative("PlateIndex") != null);

                    if (addedTemp)
                        iter.DeleteArrayElementAtIndex(0);

                    if (match)
                        return iter.name;
                }
            }
            return null;
        }

        private static void DrawSprite(Rect position, Sprite sprite, Color tint)
        {
            if (sprite == null || sprite.texture == null) return;
            Texture tex = sprite.texture;
            Rect texCoords = new Rect(
                sprite.textureRect.x / tex.width,
                sprite.textureRect.y / tex.height,
                sprite.textureRect.width / tex.width,
                sprite.textureRect.height / tex.height
            );

            Color prev = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(position, tex, texCoords);
            GUI.color = prev;
        }

        private static string ReadStringProp(SerializedObject so, params string[] names)
        {
            foreach (string n in names)
            {
                var p = so.FindProperty(n);
                if (p != null && p.propertyType == SerializedPropertyType.String)
                    return p.stringValue;
            }
            return null;
        }

        private static Sprite ReadSpriteProp(SerializedObject so, params string[] names)
        {
            foreach (string n in names)
            {
                var p = so.FindProperty(n);
                if (p != null && p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue is Sprite sp)
                    return sp;
            }
            return null;
        }

        private static int GetIntField(SerializedProperty parent, params string[] names)
        {
            foreach (string n in names)
            {
                var p = parent.FindPropertyRelative(n);
                if (p != null && p.propertyType == SerializedPropertyType.Integer)
                    return p.intValue;
            }
            return 0;
        }

        private static void SetIntField(SerializedProperty parent, int value, params string[] names)
        {
            foreach (string n in names)
            {
                var p = parent.FindPropertyRelative(n);
                if (p != null && p.propertyType == SerializedPropertyType.Integer)
                {
                    p.intValue = value;
                    return;
                }
            }
        }

        private static void SetNumericField(SerializedObject so, float value, params string[] names)
        {
            foreach (string n in names)
            {
                var p = so.FindProperty(n);
                if (p == null) continue;
                if (p.propertyType == SerializedPropertyType.Float)
                {
                    p.floatValue = value;
                    return;
                }
                if (p.propertyType == SerializedPropertyType.Integer)
                {
                    p.intValue = Mathf.RoundToInt(value);
                    return;
                }
            }
        }

        private static string GetStringField(SerializedProperty parent, params string[] names)
        {
            foreach (string n in names)
            {
                var p = parent.FindPropertyRelative(n);
                if (p != null && p.propertyType == SerializedPropertyType.String)
                    return p.stringValue;
            }
            return string.Empty;
        }

        private static void SetStringField(SerializedProperty parent, string value, params string[] names)
        {
            foreach (string n in names)
            {
                var p = parent.FindPropertyRelative(n);
                if (p != null && p.propertyType == SerializedPropertyType.String)
                {
                    p.stringValue = value;
                    return;
                }
            }
        }

        private static int ExtractTrailingNumber(string text)
        {
            int idx = text.Length - 1;
            while (idx >= 0 && char.IsDigit(text[idx])) idx--;
            if (idx < text.Length - 1 && int.TryParse(text.Substring(idx + 1), out int num))
                return num;
            return int.MaxValue;
        }
    }
}