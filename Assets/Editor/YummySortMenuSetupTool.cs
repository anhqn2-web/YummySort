using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using YummySort.UI;
using System.Collections.Generic;
using System.IO;

namespace YummySort.Editor
{
    public class YummySortMenuSetupTool : EditorWindow
    {
        private const float CANVAS_WIDTH = 1080f;
        private const float CANVAS_HEIGHT = 1920f;

        [MenuItem("YummySort/Create Loading & MainMenu Scenes")]
        public static void CreateScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            CreateLoadingScene();
            CreateMainMenuScene();
            UpdateBuildSettings();

            Debug.Log("YummySort Scenes created and Build Settings updated successfully!");
        }

        private static void CreateLoadingScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            
            // Cleanup default objects if any (usually camera and light are kept)
            
            // Create Canvas
            GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(CANVAS_WIDTH, CANVAS_HEIGHT);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Background
            GameObject bgGo = CreateUIObject("Background", canvasGo.transform);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/LoadingBackGround.png");
            SetFullScreen(bgGo.GetComponent<RectTransform>());

            // Logo
            GameObject logoGo = CreateUIObject("Logo", canvasGo.transform);
            var logoImg = logoGo.AddComponent<Image>();
            logoImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/chefBearLoadingScreen.png");
            logoImg.preserveAspect = true;
            SetRect(logoGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.6f), new Vector2(500, 300));

            // Loading Bar (Slider)
            GameObject sliderGo = new GameObject("LoadingBar", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(canvasGo.transform, false);
            var slider = sliderGo.GetComponent<Slider>();
            var sliderRect = sliderGo.GetComponent<RectTransform>();
            SetRect(sliderRect, new Vector2(0.5f, 0.2f), new Vector2(700, 45));

            // Slider Background
            GameObject sliderBgGo = CreateUIObject("Background", sliderGo.transform);
            var sliderBgImg = sliderBgGo.AddComponent<Image>();
            sliderBgImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/loadingFrame.png");
            sliderBgImg.type = Image.Type.Sliced;
            SetFullScreen(sliderBgGo.GetComponent<RectTransform>());

            // Slider Fill Area
            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            SetFullScreen(fillArea.GetComponent<RectTransform>());

            GameObject fillGo = CreateUIObject("Fill", fillArea.transform);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/BreadLoadingProcessing.png");
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            var fillRect = fillGo.GetComponent<RectTransform>();
            SetFullScreen(fillRect);
            
            slider.fillRect = fillRect;
            slider.targetGraphic = fillImg;
            slider.minValue = 0;
            slider.maxValue = 1;
            slider.value = 0;

            // Progress Text
            GameObject textGo = CreateUIObject("ProgressText", canvasGo.transform);
            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.text = "0%";
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 40;
            text.color = Color.white;
            SetRect(textGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.15f), new Vector2(200, 50));

            // Controller
            GameObject controllerGo = new GameObject("LoadingController", typeof(LoadingController));
            var controller = controllerGo.GetComponent<LoadingController>();
            
            // Wire references
            var serializedObj = new SerializedObject(controller);
            serializedObj.FindProperty("progressBar").objectReferenceValue = slider;
            serializedObj.FindProperty("progressText").objectReferenceValue = text;
            serializedObj.ApplyModifiedProperties();

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/LoadingScreen.unity");
        }

        private static void CreateMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Create Canvas
            GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(CANVAS_WIDTH, CANVAS_HEIGHT);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Background
            GameObject bgGo = CreateUIObject("Background", canvasGo.transform);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/MainMenuBackG.png");
            SetFullScreen(bgGo.GetComponent<RectTransform>());

            // Top Bar: CoinFrame
            GameObject coinFrameGo = CreateUIObject("CoinFrame", canvasGo.transform);
            var coinFrameImg = coinFrameGo.AddComponent<Image>();
            coinFrameImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/coinFrame.png");
            var coinFrameRect = coinFrameGo.GetComponent<RectTransform>();
            SetRect(coinFrameRect, new Vector2(0.2f, 0.92f), new Vector2(250, 80));

            GameObject coinTextGo = CreateUIObject("CoinText", coinFrameGo.transform);
            var coinText = coinTextGo.AddComponent<TextMeshProUGUI>();
            coinText.text = "100";
            coinText.alignment = TextAlignmentOptions.Left;
            coinText.fontSize = 36;
            coinText.color = Color.white;
            var coinTextRect = coinTextGo.GetComponent<RectTransform>();
            coinTextRect.anchorMin = Vector2.zero;
            coinTextRect.anchorMax = Vector2.one;
            coinTextRect.offsetMin = new Vector2(80, 0);
            coinTextRect.offsetMax = new Vector2(-10, 0);

            // Top Bar: Settings Button
            GameObject settingsBntGo = CreateUIObject("SettingBNT", canvasGo.transform);
            var settingsBtn = settingsBntGo.AddComponent<Button>();
            var settingsImg = settingsBntGo.AddComponent<Image>();
            settingsImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/pauseBTN.png"); // Using pause as settings placeholder if not found
            SetRect(settingsBntGo.GetComponent<RectTransform>(), new Vector2(0.9f, 0.92f), new Vector2(100, 100));

            // Logo
            GameObject logoGo = CreateUIObject("Logo", canvasGo.transform);
            var logoImg = logoGo.AddComponent<Image>();
            logoImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/chefBearLoadingScreen.png");
            logoImg.preserveAspect = true;
            SetRect(logoGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.75f), new Vector2(600, 400));

            // ChefBear Mascot
            GameObject mascotGo = CreateUIObject("ChefBear", canvasGo.transform);
            var mascotImg = mascotGo.AddComponent<Image>();
            mascotImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/chefBearMainMenu.png");
            mascotImg.preserveAspect = true;
            SetRect(mascotGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.45f), new Vector2(520, 520));

            // Side Buttons
            GameObject dailyGo = CreateUIObject("DailyBNT", canvasGo.transform);
            var dailyBtn = dailyGo.AddComponent<Button>();
            var dailyImg = dailyGo.AddComponent<Image>();
            dailyImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/DailyBnt.png");
            SetRect(dailyGo.GetComponent<RectTransform>(), new Vector2(0.15f, 0.45f), new Vector2(150, 150));

            GameObject shopGo = CreateUIObject("ShopBNT", canvasGo.transform);
            var shopBtn = shopGo.AddComponent<Button>();
            var shopImg = shopGo.AddComponent<Image>();
            shopImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/boosterIcon.png"); // Placeholder for shop
            SetRect(shopGo.GetComponent<RectTransform>(), new Vector2(0.85f, 0.45f), new Vector2(150, 150));

            // Play Button
            GameObject playGo = CreateUIObject("PlayButton", canvasGo.transform);
            var playBtn = playGo.AddComponent<Button>();
            var playImg = playGo.AddComponent<Image>();
            playImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/PlayAgainBNT.png");
            SetRect(playGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.15f), new Vector2(420, 140));

            GameObject levelTextGo = CreateUIObject("PlayLevelText", playGo.transform);
            var levelText = levelTextGo.AddComponent<TextMeshProUGUI>();
            levelText.text = "LEVEL 1";
            levelText.alignment = TextAlignmentOptions.Center;
            levelText.fontSize = 40;
            levelText.color = Color.white;
            SetFullScreen(levelTextGo.GetComponent<RectTransform>());

            // Settings Panel
            GameObject settingsPanelGo = CreateUIObject("SettingsPanel", canvasGo.transform);
            var panelImg = settingsPanelGo.AddComponent<Image>();
            panelImg.color = new Color(0, 0, 0, 0.7f);
            SetFullScreen(settingsPanelGo.GetComponent<RectTransform>());
            settingsPanelGo.SetActive(false);

            GameObject cardGo = CreateUIObject("Card", settingsPanelGo.transform);
            var cardImg = cardGo.AddComponent<Image>();
            cardImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/Rectangle 24.png"); // Placeholder
            SetRect(cardGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(600, 800));

            GameObject closeGo = CreateUIObject("CloseBNT", cardGo.transform);
            var closeBtn = closeGo.AddComponent<Button>();
            var closeImg = closeGo.AddComponent<Image>();
            closeImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/CloseBNT.png");
            SetRect(closeGo.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(80, 80));

            // Controller
            GameObject controllerGo = new GameObject("MainMenuController", typeof(MainMenuController));
            var controller = controllerGo.GetComponent<MainMenuController>();

            // Wire references
            var so = new SerializedObject(controller);
            so.FindProperty("playButton").objectReferenceValue = playBtn;
            so.FindProperty("playLevelText").objectReferenceValue = levelText;
            so.FindProperty("coinText").objectReferenceValue = coinText;
            so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            so.FindProperty("closeSettingsButton").objectReferenceValue = closeBtn;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanelGo;
            so.FindProperty("dailyButton").objectReferenceValue = dailyBtn;
            so.FindProperty("shopButton").objectReferenceValue = shopBtn;
            so.ApplyModifiedProperties();

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        private static void UpdateBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            
            string loadingPath = "Assets/Scenes/LoadingScreen.unity";
            string mainMenuPath = "Assets/Scenes/MainMenu.unity";
            string playScreenPath = "Assets/Scenes/PlayScreen.unity";

            if (File.Exists(loadingPath)) scenes.Add(new EditorBuildSettingsScene(loadingPath, true));
            if (File.Exists(mainMenuPath)) scenes.Add(new EditorBuildSettingsScene(mainMenuPath, true));
            if (File.Exists(playScreenPath)) scenes.Add(new EditorBuildSettingsScene(playScreenPath, true));

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void SetFullScreen(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetRect(RectTransform rt, Vector2 centerAnchor, Vector2 size)
        {
            rt.anchorMin = centerAnchor;
            rt.anchorMax = centerAnchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
        }
    }
}
