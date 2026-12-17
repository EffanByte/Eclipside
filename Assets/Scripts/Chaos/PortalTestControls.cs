#if UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class PortalTestControls : MonoBehaviour
{
    private GameDirector director;
    private WaveManager waves;
    private RectTransform panel;
    private Button clearButton;
    private TextMeshProUGUI biomeLabel;
    private TextMeshProUGUI waveLabel;

    internal static void Create(GameDirector director, WaveManager waves)
    {
        UINavigationUtility.EnsureEventSystem();
        GameObject root = new GameObject("PortalTestControls", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root.AddComponent<PortalTestControls>().Build(director, waves);
    }

    private void Build(GameDirector runDirector, WaveManager waveManager)
    {
        director = runDirector;
        waves = waveManager;
        panel = new GameObject("WaveControls", typeof(RectTransform)).GetComponent<RectTransform>();
        panel.SetParent(transform, false);
        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
        panel.anchoredPosition = new Vector2(-24f, -24f);
        panel.sizeDelta = new Vector2(218f, 78f);

        biomeLabel = CreateLabel(panel, "BiomeProgress", 18f);
        biomeLabel.rectTransform.anchorMin = new Vector2(0f, 0.7f);
        biomeLabel.rectTransform.anchorMax = Vector2.one;

        GameObject buttonObject = new GameObject("ClearWaveButton", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.SetParent(panel, false);
        buttonRect.anchorMin = Vector2.zero;
        buttonRect.anchorMax = new Vector2(1f, 0.62f);
        buttonRect.sizeDelta = Vector2.zero;
        buttonRect.anchoredPosition = Vector2.zero;

        buttonObject.GetComponent<Image>().color = new Color32(91, 45, 29, 255);
        clearButton = buttonObject.GetComponent<Button>();
        clearButton.navigation = new Navigation { mode = Navigation.Mode.None };
        clearButton.onClick.AddListener(waves.ClearWaveForPortalTest);
        waveLabel = CreateLabel(buttonRect, "Label", 20f);
        Update();
    }

    private void Update()
    {
        bool visible = director != null && !director.IsRunFinished && Time.timeScale > 0f;
        if (panel.gameObject.activeSelf != visible) panel.gameObject.SetActive(visible);
        if (!visible) return;

        biomeLabel.SetText("Biome {0}/{1}", director.CurrentBiomeIndex + 1, director.RunBiomeCount);
        bool hasWave = waves.CurrentWave <= waves.MaxWaves && waves.ActiveBoss == null;
        if (clearButton.gameObject.activeSelf != hasWave) clearButton.gameObject.SetActive(hasWave);
        if (!hasWave) return;

        clearButton.interactable = waves.CanClearWaveForPortalTest;
        waveLabel.SetText("Clear Wave {0}/{1}", waves.CurrentWave, waves.MaxWaves);
    }

    private static TextMeshProUGUI CreateLabel(Transform parent, string name, float size)
    {
        TextMeshProUGUI label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.sizeDelta = Vector2.zero;
        label.rectTransform.anchoredPosition = Vector2.zero;
        label.font = LocalizedFontResolver.ResolveTmpFont();
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color32(246, 219, 165, 255);
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }
}
#endif
