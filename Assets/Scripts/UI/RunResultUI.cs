using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class RunResultUI
{
    public static void Show(bool victory, int biomesCleared, int biomeCount, int enemiesDefeated,
        int residueOffered, float elapsedSeconds, int gold)
    {
        GameObject root = new GameObject("RunResult", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.84f);

        GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.SetParent(root.transform, false);
        cardRect.sizeDelta = new Vector2(600f, 390f);
        card.GetComponent<Image>().color = new Color32(30, 20, 16, 255);
        VerticalLayoutGroup layout = card.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(32, 32, 24, 24);
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        CreateText(card.transform, "Title", victory ? L("run.victory", "Demo Cleared") : L("run.defeat", "Run Ended"), 36, 58);
        int totalSeconds = Mathf.FloorToInt(elapsedSeconds);
        string time = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        CreateText(card.transform, "Summary", L("run.summary",
            "Biomes cleared  {0}/{1}\nEnemies defeated  {2}\nChaos Residue offered  {3}\nRun time  {4}\nGold earned  {5}",
            biomesCleared, biomeCount, enemiesDefeated + biomesCleared, residueOffered, time, gold), 22, 138);

        if (!victory)
        {
            AddButton(card.transform, "RetryButton", L("pause.retry", "Retry Run"), RunSceneTransitionState.RestartCurrentScene);
        }

        AddButton(card.transform, "MainMenuButton", L("pause.main_menu", "Return to Main Menu"),
            RunSceneTransitionState.ReturnToMainMenu);
        UINavigationUtility.FocusFirstSelectable(card.transform);
    }

    private static void AddButton(Transform parent, string name, string label, Action onClick)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        buttonObject.transform.SetParent(parent, false);
        buttonObject.GetComponent<LayoutElement>().preferredHeight = 48;
        buttonObject.GetComponent<Image>().color = new Color32(112, 52, 33, 255);
        buttonObject.GetComponent<Button>().onClick.AddListener(() => onClick());
        buttonObject.AddComponent<SelectableFocusOutline>();
        TextMeshProUGUI text = CreateText(buttonObject.transform, "Label", label, 21, 48);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.sizeDelta = Vector2.zero;
    }

    private static TextMeshProUGUI CreateText(Transform parent, string name, string value, float size, float height)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        textObject.transform.SetParent(parent, false);
        textObject.GetComponent<LayoutElement>().preferredHeight = height;
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        text.font = LocalizedFontResolver.ResolveTmpFont();
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color32(246, 219, 165, 255);
        text.text = value;
        return text;
    }

    private static string L(string key, string fallback, params object[] args)
    {
        return LocalizationManager.GetString(LocalizationManager.DefaultTable, key, fallback, args);
    }
}
