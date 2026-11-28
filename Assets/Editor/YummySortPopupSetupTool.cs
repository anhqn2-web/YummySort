using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using YummySort.UI;
using UnityEngine.EventSystems;

namespace YummySort.Editor
{
    public class YummySortPopupSetupTool : EditorWindow
    {
        [MenuItem("YummySort/Setup Win-Lose-Pause Popups")]
        public static void SetupPopups()
        {
            // 1. Find or create Canvas
            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                
                // Add EventSystem
                if (FindFirstObjectByType<EventSystem>() == null)
                {
                    new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                }
            }

            // 2. Find or create Popups root
            RectTransform popupsRoot = canvas.transform.Find("Popups") as RectTransform;
            if (popupsRoot == null)
            {
                GameObject rootGo = new GameObject("Popups", typeof(RectTransform));
                popupsRoot = rootGo.GetComponent<RectTransform>();
                popupsRoot.SetParent(canvas.transform, false);
                popupsRoot.anchorMin = Vector2.zero;
                popupsRoot.anchorMax = Vector2.one;
                popupsRoot.sizeDelta = Vector2.zero;
            }

            // 3. Find or create GameSystems and PopupManager
            GameObject gameSystems = GameObject.Find("GameSystems");
            if (gameSystems == null) gameSystems = new GameObject("GameSystems");
            
            PopupManager popupManager = gameSystems.GetComponent<PopupManager>();
            if (popupManager == null) popupManager = gameSystems.AddComponent<PopupManager>();

            // 4. Create Panels
            popupManager.pausePanel = CreatePanel(popupsRoot, "PausePanel", "PAUSED", new string[] { "Resume", "Restart", "Home" }, popupManager);
            popupManager.winPanel = CreatePanel(popupsRoot, "WinPanel", "LEVEL COMPLETE!", new string[] { "Next Level", "Replay" }, popupManager);
            popupManager.losePanel = CreatePanel(popupsRoot, "LosePanel", "TIME'S UP!", new string[] { "Retry", "Home" }, popupManager);

            // 5. Special Text References
            popupManager.winTimeText = popupManager.winPanel.GetComponentInChildren<TextMeshProUGUI>(true); // Should find first one, but we need a second for time bonus
            // Let's add a second text for win bonus
            GameObject winBonusGo = new GameObject("TimeBonusText", typeof(TextMeshProUGUI));
            winBonusGo.transform.SetParent(popupManager.winPanel.transform.GetChild(0), false);
            TextMeshProUGUI winBonusText = winBonusGo.GetComponent<TextMeshProUGUI>();
            winBonusText.text = "Time Bonus: 0s";
            winBonusText.alignment = TextAlignmentOptions.Center;
            winBonusText.fontSize = 24;
            winBonusText.rectTransform.anchoredPosition = new Vector2(0, 50);
            popupManager.winTimeText = winBonusText;

            // 6. Wire Pause Button in Scene
            Button pauseBtn = GameObject.Find("Canvas/PauseBNT")?.GetComponent<Button>();
            if (pauseBtn != null)
            {
                while (pauseBtn.onClick.GetPersistentEventCount() > 0)
                {
                    UnityEditor.Events.UnityEventTools.RemovePersistentListener(pauseBtn.onClick, 0);
                }   
                UnityEditor.Events.UnityEventTools.AddPersistentListener(pauseBtn.onClick, popupManager.OpenPause);
            }

            EditorUtility.SetDirty(popupManager);
            Debug.Log("YummySort: Win/Lose/Pause Popups Setup Complete!");
        }

        private static GameObject CreatePanel(Transform root, string name, string title, string[] buttons, PopupManager manager)
        {
            // Overlay
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform panelRt = panel.GetComponent<RectTransform>();
            panelRt.SetParent(root, false);
            panelRt.anchorMin = Vector2.zero;
            panelRt.anchorMax = Vector2.one;
            panelRt.sizeDelta = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.7f);

            // Card
            GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            RectTransform cardRt = card.GetComponent<RectTransform>();
            cardRt.SetParent(panel.transform, false);
            cardRt.sizeDelta = new Vector2(400, 500);
            card.GetComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 1f);

            // Title
            GameObject titleGo = new GameObject("Title", typeof(TextMeshProUGUI));
            titleGo.transform.SetParent(card.transform, false);
            TextMeshProUGUI titleTxt = titleGo.GetComponent<TextMeshProUGUI>();
            titleTxt.text = title;
            titleTxt.alignment = TextAlignmentOptions.Center;
            titleTxt.fontSize = 36;
            titleTxt.fontStyle = FontStyles.Bold;
            titleTxt.rectTransform.anchoredPosition = new Vector2(0, 200);

            // Buttons Vertical Layout
            GameObject btnRoot = new GameObject("Buttons", typeof(RectTransform), typeof(VerticalLayoutGroup));
            RectTransform btnRootRt = btnRoot.GetComponent<RectTransform>();
            btnRootRt.SetParent(card.transform, false);
            btnRootRt.anchoredPosition = new Vector2(0, -50);
            btnRootRt.sizeDelta = new Vector2(300, 300);
            
            VerticalLayoutGroup vlg = btnRoot.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlHeight = true;
            vlg.childControlWidth = true;

            foreach (var btnName in buttons)
            {
                GameObject bGo = new GameObject(btnName, typeof(RectTransform), typeof(Image), typeof(Button));
                bGo.transform.SetParent(btnRoot.transform, false);
                bGo.GetComponent<Image>().color = new Color(0.4f, 0.4f, 0.4f, 1f);
                
                GameObject tGo = new GameObject("Text", typeof(TextMeshProUGUI));
                tGo.transform.SetParent(bGo.transform, false);
                TextMeshProUGUI tTxt = tGo.GetComponent<TextMeshProUGUI>();
                tTxt.text = btnName;
                tTxt.alignment = TextAlignmentOptions.Center;
                tTxt.color = Color.white;
                tTxt.fontSize = 24;

                Button b = bGo.GetComponent<Button>();
                WireButton(b, btnName, manager);
            }

            panel.SetActive(false);
            return panel;
        }

        private static void WireButton(Button b, string action, PopupManager manager)
        {
            while (b.onClick.GetPersistentEventCount() > 0)
                {
                    UnityEditor.Events.UnityEventTools.RemovePersistentListener(b.onClick, 0);
                }
            switch (action)
            {
                case "Resume":
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, manager.ResumeGame);
                    break;
                case "Restart":
                case "Replay":
                case "Retry":
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, manager.RestartLevel);
                    break;
                case "Home":
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, manager.GoToMainMenu);
                    break;
                case "Next Level":
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, manager.NextLevel);
                    break;
            }
        }
    }
}
