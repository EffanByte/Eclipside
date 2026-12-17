using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed class RunModeSelectionUI : MonoBehaviour
{
    private static RunModeSelectionUI instance;

    private Action<RunMode> onSelected;
    private GameObject previousFocus;

    internal static void Show(Action<RunMode> onSelected)
    {
        if (instance != null) return;

        var root = new GameObject("RunModeSelection", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(Image));
        instance = root.AddComponent<RunModeSelectionUI>();
        instance.onSelected = onSelected;
        instance.Build(root);
    }

    private void Build(GameObject root)
    {
        UINavigationUtility.EnsureEventSystem();
        EventSystem eventSystem = EventSystem.current;
        previousFocus = eventSystem != null ? eventSystem.currentSelectedGameObject : null;

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.83f);

        var card = CreateRect("Card", transform, Vector2.zero, new Vector2(600f, 270f));
        card.gameObject.AddComponent<Image>().color = new Color32(31, 19, 15, 255);
        var outline = card.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color32(160, 106, 57, 255);
        outline.effectDistance = new Vector2(2f, -2f);

        CreateLabel("Title", card, L("run.mode.title", "Choose Run Length"), 32f,
            new Vector2(0f, 88f), new Vector2(540f, 48f));

        Button quick = CreateButton("QuickRunButton", card, L("run.mode.quick", "Quick\n3 biomes"),
            new Vector2(-133f, 3f), new Vector2(244f, 92f), () => Select(RunMode.Quick));
        Button normal = CreateButton("NormalRunButton", card, L("run.mode.normal", "Normal\n6 biomes"),
            new Vector2(133f, 3f), new Vector2(244f, 92f), () => Select(RunMode.Normal));
        Button back = CreateButton("BackButton", card, L("run.mode.back", "Back"),
            new Vector2(0f, -86f), new Vector2(148f, 43f), Cancel);

        quick.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = normal, selectOnDown = back };
        normal.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = quick, selectOnDown = back };
        back.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = normal };
        eventSystem?.SetSelectedGameObject(normal.gameObject);
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Cancel();
    }

    private void Select(RunMode mode)
    {
        if (Close()) onSelected?.Invoke(mode);
    }

    private void Cancel()
    {
        if (Close() && previousFocus != null && previousFocus.activeInHierarchy)
        {
            EventSystem.current?.SetSelectedGameObject(previousFocus);
        }
    }

    private bool Close()
    {
        if (instance != this) return false;
        instance = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private static Button CreateButton(string name, RectTransform parent, string text, Vector2 position,
        Vector2 size, Action clicked)
    {
        RectTransform rect = CreateRect(name, parent, position, size);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color32(92, 46, 33, 255);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color32(255, 216, 162, 255);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color32(186, 145, 103, 255);
        button.colors = colors;
        button.onClick.AddListener(() => clicked());
        rect.gameObject.AddComponent<SelectableFocusOutline>();

        CreateLabel("Label", rect, text, 23f, Vector2.zero, size - new Vector2(12f, 4f));
        return button;
    }

    private static void CreateLabel(string name, RectTransform parent, string text, float fontSize,
        Vector2 position, Vector2 size)
    {
        var label = CreateRect(name, parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = LocalizedFontResolver.ResolveTmpFont();
        label.text = text;
        label.enableAutoSizing = true;
        label.fontSizeMin = 15f;
        label.fontSizeMax = fontSize;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color32(248, 220, 165, 255);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static string L(string key, string fallback) =>
        LocalizationManager.GetString(LocalizationManager.DefaultTable, key, fallback);
}
