using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChaosResidueHudMeter : MonoBehaviour
{
    private const float MeterHeight = 49f;
    private const float OverflowHeight = 18f;

    private static ChaosResidueHudMeter instance;
    private ChaosResidueManager boundManager;

    private RectTransform panel;
    private RectTransform fill;
    private TextMeshProUGUI title;
    private TextMeshProUGUI value;
    private TextMeshProUGUI overflow;

    internal static void RefreshForBiome(ChaosResidueManager manager)
    {
        if (instance == null)
        {
            var hearts = FindFirstObjectByType<HeartsHealthUI>();
            Canvas canvas = hearts != null ? hearts.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return;

            var root = CreateElement("ChaosResidueHudMeter", canvas.transform);
            instance = root.gameObject.AddComponent<ChaosResidueHudMeter>();
            instance.BuildUi(root);
            instance.boundManager = manager;
            manager.OnCrChanged += instance.UpdateDisplay;
            LocalizationManager.LanguageChanged += instance.RefreshLanguage;
        }

        instance.RefreshLanguage();
    }

    private void BuildUi(RectTransform root)
    {
        panel = root;
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0f, 1f);
        panel.anchoredPosition = new Vector2(300f, -22f);
        panel.sizeDelta = new Vector2(220f, MeterHeight);
        AddImage(panel, new Color32(27, 14, 20, 245));

        var outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color32(116, 47, 62, 255);
        outline.effectDistance = new Vector2(1f, -1f);

        title = CreateText("Label", root, TextAlignmentOptions.MidlineLeft, new Color32(248, 226, 216, 255));
        SetRow(title.rectTransform, 6f, 20f, 10f, -76f);

        value = CreateText("Value", root, TextAlignmentOptions.MidlineRight, new Color32(255, 187, 190, 255));
        SetRow(value.rectTransform, 6f, 20f, 150f, -10f);

        RectTransform track = CreateElement("Bar", root);
        SetRow(track, 31f, 10f, 10f, -10f);
        AddImage(track, new Color32(78, 34, 45, 255));

        RectTransform well = CreateElement("Well", track);
        well.offsetMin = Vector2.one;
        well.offsetMax = -Vector2.one;
        fill = CreateElement("Fill", well);
        AddImage(fill, new Color32(213, 49, 75, 255));

        overflow = CreateText("Overflow", root, TextAlignmentOptions.MidlineLeft, new Color32(255, 179, 182, 255));
        SetRow(overflow.rectTransform, 46f, 16f, 10f, -10f);
    }

    private void RefreshLanguage()
    {
        TMP_FontAsset font = LocalizedFontResolver.ResolveTmpFont();
        title.font = value.font = overflow.font = font;
        title.text = LocalizationManager.GetString(
            LocalizationManager.DefaultTable, "hud.chaos_residue", "Chaos Residue");
        UpdateDisplay(boundManager.CurrentCr, boundManager.OverflowDebt);
    }

    private void UpdateDisplay(int currentCr, int overflowDebt)
    {
        int softCap = boundManager.CurrentSoftCap;
        value.text = $"{currentCr} / {softCap}";
        float fraction = softCap > 0 ? Mathf.Clamp01((float)currentCr / softCap) : 0f;
        fill.anchorMax = new Vector2(fraction, 1f);
        fill.gameObject.SetActive(fraction > 0f);

        bool hasOverflow = overflowDebt > 0;
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, MeterHeight + (hasOverflow ? OverflowHeight : 0f));
        overflow.gameObject.SetActive(hasOverflow);
        if (hasOverflow)
        {
            overflow.text = LocalizationManager.GetString(
                LocalizationManager.DefaultTable, "hud.chaos_overflow", "+{0} Guardian Only", overflowDebt);
        }
    }

    private void OnDestroy()
    {
        if (boundManager != null) boundManager.OnCrChanged -= UpdateDisplay;
        LocalizationManager.LanguageChanged -= RefreshLanguage;
        if (instance == this) instance = null;
    }

    private static RectTransform CreateElement(string name, Transform parent)
    {
        var element = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
        var rect = (RectTransform)element.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, TextAlignmentOptions alignment, Color color)
    {
        var text = CreateElement(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.enableAutoSizing = true;
        text.fontSizeMin = 12f;
        text.fontSizeMax = 17f;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.fontStyle = FontStyles.Bold;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static void SetRow(RectTransform rect, float top, float height, float left = 0f, float right = 0f)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(right, -top);
    }

    private static void AddImage(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }
}

