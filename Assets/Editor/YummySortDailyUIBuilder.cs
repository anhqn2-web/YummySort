using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using TMPro;
using YummySort.UI;
using System.Collections.Generic;
using UnityEditor.Events;

namespace YummySort.Editor
{
    public class YummySortDailyUIBuilder : EditorWindow
    {
        [MenuItem("YummySort/Build Daily Login & Tasks UI")]
        public static void BuildUI()
        {
            var menuController = FindFirstObjectByType<MainMenuController>();
            if (menuController == null)
            {
                Debug.LogError("MainMenuController not found.");
                return;
            }

            GameObject canvasGo = menuController.GetComponentInParent<Canvas>().gameObject;
            Transform canvasTransform = canvasGo.transform;

            // Find or Create DailyPanel
            GameObject dailyPanel = GameObject.Find("DailyPanel");
            if (dailyPanel == null)
            {
                dailyPanel = new GameObject("DailyPanel", typeof(RectTransform), typeof(Image));
                dailyPanel.transform.SetParent(canvasTransform, false);
                dailyPanel.GetComponent<Image>().color = new Color(0, 0, 0, 0.85f);
                SetFullScreen(dailyPanel.GetComponent<RectTransform>());
            }

            // Clear children
            for (int i = dailyPanel.transform.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(dailyPanel.transform.GetChild(i).gameObject);
            }

            DailyLoginPopup popup = dailyPanel.GetComponent<DailyLoginPopup>() ?? dailyPanel.AddComponent<DailyLoginPopup>();
            SerializedObject so = new SerializedObject(popup);

            // 1. Daily Login Card (Top)
            GameObject loginCard = CreateUIObject("DailyLoginCard", dailyPanel.transform);
            var loginImg = loginCard.AddComponent<Image>();
            loginImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/DailyLoginFrame.png");
            loginImg.type = Image.Type.Sliced;
            var loginRT = loginCard.GetComponent<RectTransform>();
            loginRT.sizeDelta = new Vector2(640, 470);
            loginRT.anchoredPosition = new Vector2(0, 145);

            GameObject loginHeader = CreateText("Header", loginCard.transform, "Daily Login", 36, Color.white, true);
            loginHeader.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 200);

            GameObject closeBtn = CreateButton("CloseButton", loginCard.transform, "Assets/Resources/Art/CloseBNT.png", new Vector2(280, 200), new Vector2(70, 70));
            UnityEventTools.AddPersistentListener(closeBtn.GetComponent<Button>().onClick, () => dailyPanel.SetActive(false));

            // Day Grid
            List<Button> dayButtons = new List<Button>();
            List<Image> dayImages = new List<Image>();
            List<GameObject> dayOverlays = new List<GameObject>();

            float startX = -210;
            float startY = 80;
            float spacingX = 140;
            float spacingY = 170;

            for (int i = 0; i < 7; i++)
            {
                int row = i / 4;
                int col = i % 4;
                if (row == 1) // Row 2 starts from Day 5
                {
                    col = i - 4;
                }

                GameObject dayGo = CreateUIObject($"Day_{i + 1}", loginCard.transform);
                var dayRT = dayGo.GetComponent<RectTransform>();
                dayRT.sizeDelta = new Vector2(125, 145);
                dayRT.anchoredPosition = new Vector2(startX + col * spacingX, startY - row * spacingY);

                var dayImg = dayGo.AddComponent<Image>();
                dayImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/DailyLoginFrame-1.png"); // Small card frame
                dayImages.Add(dayImg);

                var dayBtn = dayGo.AddComponent<Button>();
                dayButtons.Add(dayBtn);

                int dayIndex = i;
                UnityEventTools.AddPersistentListener(dayBtn.onClick, () => popup.ClaimDay(dayIndex));

                CreateText("DayLabel", dayGo.transform, $"Day {i + 1}", 20, Color.white, false).GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 50);
                
                GameObject coinIcon = CreateUIObject("Icon", dayGo.transform);
                coinIcon.AddComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/coin.png");
                coinIcon.GetComponent<RectTransform>().sizeDelta = new Vector2(50, 50);

                CreateText("ValueLabel", dayGo.transform, i == 6 ? "x100" : "x50", 20, Color.yellow, true).GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -50);

                GameObject overlay = CreateUIObject("ClaimedOverlay", dayGo.transform);
                overlay.AddComponent<Image>().color = new Color(0, 0, 0, 0.5f);
                SetFullScreen(overlay.GetComponent<RectTransform>());
                GameObject check = CreateUIObject("Check", overlay.transform);
                check.AddComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/BreadLoandingDone.png"); // Use a check-like sprite
                check.GetComponent<RectTransform>().sizeDelta = new Vector2(40, 40);
                overlay.SetActive(false);
                dayOverlays.Add(overlay);
            }

            // 2. Daily Tasks Card (Bottom)
            GameObject taskCard = CreateUIObject("DailyTasksCard", dailyPanel.transform);
            var taskImg = taskCard.AddComponent<Image>();
            taskImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/DailytaskFrame.png");
            taskImg.type = Image.Type.Sliced;
            var taskRT = taskCard.GetComponent<RectTransform>();
            taskRT.sizeDelta = new Vector2(640, 240);
            taskRT.anchoredPosition = new Vector2(0, -245);

            GameObject taskHeader = CreateText("Header", taskCard.transform, "Daily Tasks", 32, Color.white, true);
            taskHeader.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 90);

            GameObject taskTitle = CreateText("TaskTitle", taskCard.transform, "Serve 10 sushi plates", 24, Color.white, false);
            taskTitle.GetComponent<RectTransform>().anchoredPosition = new Vector2(-100, 30);

            // Progress Bar
            GameObject progressBgGo = CreateUIObject("ProgressBar", taskCard.transform);
            progressBgGo.AddComponent<Image>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/DailyProcessFrame.png");
            var pRT = progressBgGo.GetComponent<RectTransform>();
            pRT.sizeDelta = new Vector2(350, 40);
            pRT.anchoredPosition = new Vector2(-100, -30);

            GameObject progressFillGo = CreateUIObject("Fill", progressBgGo.transform);
            var fillImg = progressFillGo.AddComponent<Image>();
            fillImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/DailyProcessing.png");
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            SetFullScreen(progressFillGo.GetComponent<RectTransform>());

            // Claim Button
            GameObject claimBtnGo = CreateButton("ClaimButton", taskCard.transform, "Assets/Resources/Art/claimBnt.png", new Vector2(200, -20), new Vector2(145, 65));
            var claimBtn = claimBtnGo.GetComponent<Button>();
            UnityEventTools.AddPersistentListener(claimBtn.onClick, popup.ClaimTaskReward);

            // Wire popup
            SetList(so.FindProperty("dayButtons"), dayButtons);
            SetList(so.FindProperty("dayCardImages"), dayImages);
            SetList(so.FindProperty("claimedOverlays"), dayOverlays);
            so.FindProperty("taskProgressFill").objectReferenceValue = fillImg;
            so.FindProperty("taskTitleText").objectReferenceValue = taskTitle.GetComponent<TextMeshProUGUI>();
            so.FindProperty("taskClaimButton").objectReferenceValue = claimBtn;
            so.FindProperty("taskClaimButtonImage").objectReferenceValue = claimBtnGo.GetComponent<Image>();
            so.FindProperty("claimActiveSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/claimBnt.png");
            so.FindProperty("claimDisabledSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Art/ClaimBNT(when task isn't done).png");

            so.ApplyModifiedProperties();
            
            // Wire MainMenuController
            var menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("dailyPanel").objectReferenceValue = dailyPanel;
            menuSo.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(menuController.gameObject.scene);
            Debug.Log("Daily Login & Tasks UI Built successfully!");
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreateText(string name, Transform parent, string content, int fontSize, Color color, bool bold)
        {
            GameObject go = CreateUIObject(name, parent);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            if (bold) text.fontStyle = FontStyles.Bold;
            return go;
        }

        private static GameObject CreateButton(string name, Transform parent, string spritePath, Vector2 pos, Vector2 size)
        {
            GameObject go = CreateUIObject(name, parent);
            var img = go.AddComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            var btn = go.AddComponent<Button>();
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static void SetFullScreen(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetList<T>(SerializedProperty prop, List<T> list) where T : Object
        {
            prop.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
        }
    }
}
