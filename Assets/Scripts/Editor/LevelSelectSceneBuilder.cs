using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections.Generic;
using YummySort.UI;
using UnityEngine.SceneManagement;

namespace YummySort.Editor
{
    public class LevelSelectSceneBuilder : EditorWindow
    {
        private const string SCENE_PATH = "Assets/Scenes/LevelSelect.unity";
        private const string PREFAB_PATH = "Assets/Prefabs/LevelMapNode.prefab";

        [MenuItem("YummySort/Build LevelSelect Scene")]
        public static void BuildScene()
        {
            // 1. Create Prefab first
            GameObject nodePrefab = CreateNodePrefab();

            // 2. Create Scene
            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            
            // Remove Main Camera and Directional Light if needed (DefaultGameObjects adds them)
            // But we can keep them and adjust.

            // Canvas
            GameObject canvasGo = new GameObject("Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // Background
            GameObject bgGo = new GameObject("Background");
            bgGo.transform.SetParent(canvasGo.transform, false);
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/Meadow clearings and hedgerows.png");
            if (bgImg.sprite == null) bgImg.color = new Color(0.2f, 0.6f, 0.2f);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.sizeDelta = Vector2.zero;

            // Scroll View
            GameObject scrollGo = new GameObject("MapScrollRect");
            scrollGo.transform.SetParent(canvasGo.transform, false);
            RectTransform scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.sizeDelta = Vector2.zero;
            ScrollRect sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Elastic;

            // Viewport
            GameObject viewGo = new GameObject("Viewport");
            viewGo.transform.SetParent(scrollGo.transform, false);
            RectTransform viewRt = viewGo.AddComponent<RectTransform>();
            viewRt.anchorMin = Vector2.zero;
            viewRt.anchorMax = Vector2.one;
            viewRt.sizeDelta = Vector2.zero;
            viewGo.AddComponent<RectMask2D>();
            sr.viewport = viewRt;

            // Content
            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewGo.transform, false);
            RectTransform contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0, 1);
            contentRt.anchorMax = new Vector2(1, 1);
            contentRt.pivot = new Vector2(0.5f, 1);
            contentRt.sizeDelta = new Vector2(0, 5000);
            sr.content = contentRt;

            // Winding Road (Placeholder Image)
            GameObject roadGo = new GameObject("Road");
            roadGo.transform.SetParent(contentGo.transform, false);
            Image roadImg = roadGo.AddComponent<Image>();
            roadImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/Winding biscuit trail 1.png");
            roadImg.type = Image.Type.Tiled;
            RectTransform roadRt = roadGo.GetComponent<RectTransform>();
            roadRt.anchorMin = new Vector2(0.5f, 0);
            roadRt.anchorMax = new Vector2(0.5f, 1);
            roadRt.sizeDelta = new Vector2(300, 0);

            // Top Bar
            GameObject topBarGo = new GameObject("TopBar");
            topBarGo.transform.SetParent(canvasGo.transform, false);
            RectTransform topBarRt = topBarGo.AddComponent<RectTransform>();
            topBarRt.anchorMin = new Vector2(0, 1);
            topBarRt.anchorMax = new Vector2(1, 1);
            topBarRt.pivot = new Vector2(0.5f, 1);
            topBarRt.sizeDelta = new Vector2(0, 300);
            topBarGo.AddComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/SettingFrame.png");

            // Coin Pill
            GameObject coinGo = CreatePill("CoinPill", topBarGo.transform, new Vector2(-200, -100), "Assets/Resources/Art/coin.png", "100");
            // Heart Pill
            GameObject heartGo = CreatePill("HeartPill", topBarGo.transform, new Vector2(200, -100), "Assets/Resources/Art/heart.png", "5");
            // Home Button
            GameObject homeGo = new GameObject("HomeBtn");
            homeGo.transform.SetParent(topBarGo.transform, false);
            RectTransform homeRt = homeGo.AddComponent<RectTransform>();
            homeRt.anchoredPosition = new Vector2(100, -100);
            homeRt.sizeDelta = new Vector2(100, 100);
            homeGo.AddComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/HomeBNT.png");
            Button homeBtn = homeGo.AddComponent<Button>();

            // Chapter Info
            GameObject chapterGo = new GameObject("ChapterInfo");
            chapterGo.transform.SetParent(topBarGo.transform, false);
            RectTransform chapRt = chapterGo.AddComponent<RectTransform>();
            chapRt.anchoredPosition = new Vector2(0, -200);
            chapRt.sizeDelta = new Vector2(600, 150);
            
            GameObject chapTitleGo = new GameObject("Title");
            chapTitleGo.transform.SetParent(chapterGo.transform, false);
            TextMeshProUGUI chapTitle = chapTitleGo.AddComponent<TextMeshProUGUI>();
            chapTitle.text = "Bakery Village";
            chapTitle.fontSize = 48;
            chapTitle.alignment = TextAlignmentOptions.Center;
            chapTitle.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/LilitaOne-Regular SDF.asset");

            GameObject progGo = new GameObject("ProgressText");
            progGo.transform.SetParent(chapterGo.transform, false);
            TextMeshProUGUI progText = progGo.AddComponent<TextMeshProUGUI>();
            progText.text = "0 / 10";
            progText.fontSize = 32;
            progText.alignment = TextAlignmentOptions.Center;
            progText.rectTransform.anchoredPosition = new Vector2(0, -50);

            // Progress Bar
            GameObject barGo = new GameObject("ProgressBar");
            barGo.transform.SetParent(chapterGo.transform, false);
            RectTransform barRt = barGo.AddComponent<RectTransform>();
            barRt.anchoredPosition = new Vector2(0, -100);
            barRt.sizeDelta = new Vector2(400, 30);
            barGo.AddComponent<Image>().color = Color.gray;
            
            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(barGo.transform, false);
            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.color = Color.green;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.sizeDelta = Vector2.zero;

            // Controller
            GameObject controllerGo = new GameObject("LevelSelectController");
            LevelSelectController controller = controllerGo.AddComponent<LevelSelectController>();
            
            // Wire Controller
            var serializedController = new SerializedObject(controller);
            serializedController.FindProperty("coinText").objectReferenceValue = coinGo.GetComponentInChildren<TextMeshProUGUI>();
            serializedController.FindProperty("heartText").objectReferenceValue = heartGo.GetComponentInChildren<TextMeshProUGUI>();
            serializedController.FindProperty("progressText").objectReferenceValue = progText;
            serializedController.FindProperty("progressBarFill").objectReferenceValue = fillImg;
            serializedController.FindProperty("homeButton").objectReferenceValue = homeBtn;
            serializedController.FindProperty("scrollRect").objectReferenceValue = sr;
            serializedController.FindProperty("content").objectReferenceValue = contentRt;
            serializedController.FindProperty("nodePrefab").objectReferenceValue = nodePrefab;
            serializedController.ApplyModifiedProperties();

            // Save Scene
            EditorSceneManager.SaveScene(newScene, SCENE_PATH);
            
            // Add to Build Settings
            AddSceneToBuildSettings(SCENE_PATH);
            
            Debug.Log("LevelSelect scene built successfully!");
        }

        private static GameObject CreatePill(string name, Transform parent, Vector2 pos, string iconPath, string defaultText)
        {
            GameObject pillGo = new GameObject(name);
            pillGo.transform.SetParent(parent, false);
            RectTransform rt = pillGo.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(250, 80);
            pillGo.AddComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/PillF.png");

            GameObject iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(pillGo.transform, false);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
            iconImg.preserveAspect = true;
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0, 0.5f);
            iconRt.anchorMax = new Vector2(0, 0.5f);
            iconRt.anchoredPosition = new Vector2(40, 0);
            iconRt.sizeDelta = new Vector2(60, 60);

            GameObject textGo = new GameObject("Text");
            textGo.transform.SetParent(pillGo.transform, false);
            TextMeshProUGUI text = textGo.AddComponent<TextMeshProUGUI>();
            text.text = defaultText;
            text.fontSize = 32;
            text.alignment = TextAlignmentOptions.Left;
            RectTransform textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = new Vector2(0, 0);
            textRt.anchorMax = new Vector2(1, 1);
            textRt.offsetMin = new Vector2(80, 0);
            textRt.offsetMax = Vector2.zero;

            return pillGo;
        }

        private static GameObject CreateNodePrefab()
        {
            GameObject root = new GameObject("LevelMapNode");
            RectTransform rootRt = root.AddComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(200, 200);
            
            LevelMapNode node = root.AddComponent<LevelMapNode>();
            Button btn = root.AddComponent<Button>();

            // States
            GameObject completed = CreateState(root.transform, "Completed", "Assets/Resources/Art/BTN.png", Color.green);
            GameObject current = CreateState(root.transform, "Current", "Assets/Resources/Art/BTN.png", new Color(1, 0.7f, 0));
            GameObject locked = CreateState(root.transform, "Locked", "Assets/Resources/Art/BTN.png", Color.gray);

            // Level Text
            GameObject txtGo = new GameObject("LevelText");
            txtGo.transform.SetParent(root.transform, false);
            TextMeshProUGUI txt = txtGo.AddComponent<TextMeshProUGUI>();
            txt.text = "1";
            txt.fontSize = 64;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = Color.white;
            txt.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Fonts/LilitaOne-Regular SDF.asset");

            // Stars
            GameObject starsRoot = new GameObject("Stars");
            starsRoot.transform.SetParent(root.transform, false);
            starsRoot.AddComponent<RectTransform>().anchoredPosition = new Vector2(0, -100);
            GameObject[] stars = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                GameObject s = new GameObject("Star_" + i);
                s.transform.SetParent(starsRoot.transform, false);
                s.AddComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/3StarsWin.png");
                s.GetComponent<RectTransform>().anchoredPosition = new Vector2((i - 1) * 40, 0);
                s.GetComponent<RectTransform>().sizeDelta = new Vector2(40, 40);
                stars[i] = s;
            }

            // Wire Prefab
            var serializedNode = new SerializedObject(node);
            serializedNode.FindProperty("completedState").objectReferenceValue = completed;
            serializedNode.FindProperty("currentState").objectReferenceValue = current;
            serializedNode.FindProperty("lockedState").objectReferenceValue = locked;
            serializedNode.FindProperty("levelNumberText").objectReferenceValue = txt;
            serializedNode.FindProperty("nodeButton").objectReferenceValue = btn;
            
            var starsProp = serializedNode.FindProperty("stars");
            starsProp.arraySize = 3;
            for (int i = 0; i < 3; i++) starsProp.GetArrayElementAtIndex(i).objectReferenceValue = stars[i];
            
            serializedNode.ApplyModifiedProperties();

            // Save Prefab
            Directory.CreateDirectory("Assets/Prefabs");
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject CreateState(Transform parent, string name, string spritePath, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            img.color = color;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            return go;
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            
            // Remove if already exists to re-order
            scenes.RemoveAll(s => s.path == scenePath);
            
            // Desired order: LoadingScreen, MainMenu, LevelSelect, PlayScreen
            // This is a bit complex to insert perfectly, but we can try to find them.
            
            EditorBuildSettingsScene levelSelectScene = new EditorBuildSettingsScene(scenePath, true);
            
            // Simple approach: Add to the end if not found, or maintain a specific list
            // For this task, let's just ensure it's there and maybe try to put it after MainMenu
            
            int mainMenuIdx = scenes.FindIndex(s => s.path.Contains("MainMenu"));
            if (mainMenuIdx != -1)
            {
                scenes.Insert(mainMenuIdx + 1, levelSelectScene);
            }
            else
            {
                scenes.Add(levelSelectScene);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
