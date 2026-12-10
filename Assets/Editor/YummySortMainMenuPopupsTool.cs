using UnityEngine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using YummySort.UI;

namespace YummySort.Editor
{
    public class YummySortMainMenuPopupsTool : EditorWindow
    {
        [MenuItem("YummySort/Setup MainMenu Popups")]
        public static void SetupPopups()
        {
            var menuController = FindFirstObjectByType<MainMenuController>();
            if (menuController == null)
            {
                Debug.LogError("MainMenuController not found in scene. Please open the MainMenu scene.");
                return;
            }

            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("Canvas not found in scene.");
                return;
            }

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            Transform canvasTransform = canvas.transform;
            Undo.RecordObject(menuController, "Setup MainMenu Popups");

            GameObject heartFrame = GameObject.Find("HeartFrame");
            if (heartFrame == null)
            {
                heartFrame = CreateUIObject("HeartFrame", canvasTransform);
                var hImg = heartFrame.AddComponent<Image>();
                hImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/HeartFrame.png");
                var rt = heartFrame.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.45f, 0.92f);
                rt.anchorMax = new Vector2(0.45f, 0.92f);
                rt.sizeDelta = new Vector2(250, 80);
                rt.anchoredPosition = Vector2.zero;

                GameObject heartTextGo = CreateUIObject("HeartText", heartFrame.transform);
                var hText = heartTextGo.AddComponent<TextMeshProUGUI>();
                hText.text = "5";
                hText.alignment = TextAlignmentOptions.Left;
                hText.fontSize = 36;
                var htrt = heartTextGo.GetComponent<RectTransform>();
                htrt.anchorMin = Vector2.zero;
                htrt.anchorMax = Vector2.one;
                htrt.offsetMin = new Vector2(80, 0);
                htrt.offsetMax = new Vector2(-10, 0);
            }

            var heartBtn = heartFrame.GetComponent<Button>() ?? heartFrame.AddComponent<Button>();

            var so = new SerializedObject(menuController);
            var heartRefillProp = so.FindProperty("heartRefillButton");
            if (heartRefillProp != null) heartRefillProp.objectReferenceValue = heartBtn;

            var heartTextProp = so.FindProperty("heartText");
            if (heartTextProp != null) heartTextProp.objectReferenceValue = heartFrame.GetComponentInChildren<TextMeshProUGUI>();

            DestroyImmediateIfExists(canvasTransform, "ShopPanel");
            DestroyImmediateIfExists(canvasTransform, "RefillHeartPanel");

            GameObject shopPanel = CreatePopupPanel("ShopPanel", canvasTransform, "Assets/Resources/Art/DailytaskFrame.png");
            GameObject refillPanel = CreatePopupPanel("RefillHeartPanel", canvasTransform, "Assets/Resources/Art/Rectangle 24.png");

            var shopPanelProp = so.FindProperty("shopPanel");
            if (shopPanelProp != null) shopPanelProp.objectReferenceValue = shopPanel;

            var refillPanelProp = so.FindProperty("refillHeartPanel");
            if (refillPanelProp != null) refillPanelProp.objectReferenceValue = refillPanel;

            var shopPopup = shopPanel.AddComponent<ShopPopup>();
            GameObject buyHeartsBtn = CreateButton("BuyHearts", shopPanel.transform.GetChild(0), "Assets/Resources/Art/claimBnt.png", new Vector2(0, 100), new Vector2(400, 80));
            buyHeartsBtn.GetComponentInChildren<TextMeshProUGUI>().text = "REFILL HEARTS (100)";
            UnityEventTools.AddPersistentListener(buyHeartsBtn.GetComponent<Button>().onClick, shopPopup.BuyFullHearts);

            GameObject buyBoostersBtn = CreateButton("BuyBoosters", shopPanel.transform.GetChild(0), "Assets/Resources/Art/claimBnt.png", new Vector2(0, 0), new Vector2(400, 80));
            buyBoostersBtn.GetComponentInChildren<TextMeshProUGUI>().text = "BOOSTER BUNDLE (150)";
            UnityEventTools.AddPersistentListener(buyBoostersBtn.GetComponent<Button>().onClick, shopPopup.BuyBoosterBundle);

            GameObject freeCoinsBtn = CreateButton("FreeCoins", shopPanel.transform.GetChild(0), "Assets/Resources/Art/claimBnt.png", new Vector2(0, -100), new Vector2(400, 80));
            freeCoinsBtn.GetComponentInChildren<TextMeshProUGUI>().text = "FREE 50 COINS";
            UnityEventTools.AddPersistentListener(freeCoinsBtn.GetComponent<Button>().onClick, shopPopup.ClaimFreeCoins);

            GameObject quickBuyBtn = CreateButton("QuickBuyHearts", refillPanel.transform.GetChild(0), "Assets/Resources/Art/claimBnt.png", new Vector2(0, -50), new Vector2(350, 90));
            quickBuyBtn.GetComponentInChildren<TextMeshProUGUI>().text = "BUY 5 HEARTS (100)";
            var quickBuyProp = so.FindProperty("buyHeartsQuickButton");
            if (quickBuyProp != null) quickBuyProp.objectReferenceValue = quickBuyBtn.GetComponent<Button>();

            Transform closeRefillTransform = refillPanel.transform.GetChild(0).Find("CloseButton");
            var closeRefillProp = so.FindProperty("closeRefillHeartButton");
            if (closeRefillTransform != null && closeRefillProp != null)
            {
                closeRefillProp.objectReferenceValue = closeRefillTransform.GetComponent<Button>();
            }

            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(menuController.gameObject.scene);
            Debug.Log("MainMenu Popups Setup Complete!");
        }

        private static void DestroyImmediateIfExists(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null) DestroyImmediate(existing.gameObject);
        }

        private static GameObject CreatePopupPanel(string name, Transform parent, string bgPath)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.8f);
            SetFullScreen(panel.GetComponent<RectTransform>());

            GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(panel.transform, false);
            var cardImg = card.GetComponent<Image>();
            cardImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(bgPath);
            cardImg.type = Image.Type.Sliced;
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(650, 900);

            GameObject closeBtn = CreateButton("CloseButton", card.transform, "Assets/Resources/Art/CloseBNT.png", new Vector2(280, 410), new Vector2(70, 70));
            UnityEventTools.AddBoolPersistentListener(closeBtn.GetComponent<Button>().onClick, panel.SetActive, false);

            panel.SetActive(false);
            return panel;
        }

        private static GameObject CreateButton(string name, Transform parent, string spritePath, Vector2 pos, Vector2 size)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(parent, false);
            btnGo.GetComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            var rt = btnGo.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(btnGo.transform, false);
            var text = textGo.GetComponent<TextMeshProUGUI>();
            text.text = name;
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 24;
            text.color = Color.white;
            SetFullScreen(textGo.GetComponent<RectTransform>());

            return btnGo;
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
    }
}