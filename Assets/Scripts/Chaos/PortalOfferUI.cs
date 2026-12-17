using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PortalOfferUI : MonoBehaviour
{
    private static PortalOfferUI activeInstance;

    private Action<OfferPercent> confirmCallback;
    private Action cancelCallback;
    private float previousTimeScale;
    private bool pausedGameplay;

    private Image[] offerButtonImages;
    private TextMeshProUGUI[] offerButtonPctLabels;
    private readonly OfferPercent[] offerPercents = { OfferPercent.P25, OfferPercent.P60, OfferPercent.P100 };
    private readonly string[] offerNames =
    {
        "portal.offer.name_25",
        "portal.offer.name_60",
        "portal.offer.name_100"
    };
    private readonly string[] offerNameFallbacks = { "Cautious", "Standard", "Bold" };
    private OfferPercent selectedOffer = OfferPercent.P60;

    public static void Show(Action<OfferPercent> onConfirm, Action onCancel)
    {
        if (activeInstance != null)
        {
            return;
        }

        GameObject uiObject = new GameObject("PortalOfferUI", typeof(RectTransform),
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        try
        {
            Canvas canvas = uiObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            CanvasScaler scaler = uiObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            activeInstance = uiObject.AddComponent<PortalOfferUI>();
            activeInstance.Open(onConfirm, onCancel);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, uiObject);
            activeInstance?.ReleasePause();
            uiObject.SetActive(false);
            Destroy(uiObject);
            onCancel?.Invoke();
        }
    }

    // ---------------------------------------------------------
    // OPEN / CLOSE
    // ---------------------------------------------------------

    private void Open(Action<OfferPercent> onConfirm, Action onCancel)
    {
        confirmCallback = onConfirm;
        cancelCallback = onCancel;

        BuildUi();
        SelectOffer(OfferPercent.P60);
        UINavigationUtility.FocusFirstSelectable(transform);

        previousTimeScale = Time.timeScale;
        pausedGameplay = true;
        Time.timeScale = 0f;
    }

    private void LateUpdate()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Cancel();
    }

    private void ConfirmSelected()
    {
        if (Close()) confirmCallback?.Invoke(selectedOffer);
    }

    private void Cancel()
    {
        if (Close()) cancelCallback?.Invoke();
    }

    private bool Close()
    {
        if (!ReleasePause()) return false;

        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }

    private void OnDisable()
    {
        if (ReleasePause()) cancelCallback?.Invoke();
    }

    private bool ReleasePause()
    {
        if (activeInstance != this) return false;

        activeInstance = null;
        if (pausedGameplay && Time.timeScale == 0f) Time.timeScale = previousTimeScale;
        pausedGameplay = false;
        return true;
    }

    // ---------------------------------------------------------
    // OFFER SELECTION
    // ---------------------------------------------------------

    private void HandleOfferClicked(OfferPercent offerPercent)
    {
        if (selectedOffer == offerPercent)
        {
            ConfirmSelected();
            return;
        }

        SelectOffer(offerPercent);
    }

    private void SelectOffer(OfferPercent offerPercent)
    {
        selectedOffer = offerPercent;

        for (int i = 0; i < offerPercents.Length; i++)
        {
            bool selected = offerPercents[i] == selectedOffer;
            offerButtonImages[i].color = selected
                ? new Color32(42, 13, 16, 255)
                : new Color32(48, 30, 20, 250);
            offerButtonPctLabels[i].color = selected
                ? new Color(0.88f, 0.26f, 0.26f, 1f)
                : new Color(1f, 0.84f, 0.5f, 1f);
        }
    }

    // ---------------------------------------------------------
    // UI BUILD
    // ---------------------------------------------------------

    private void BuildUi()
    {
        Image overlay = gameObject.AddComponent<Image>();
        overlay.color = new Color(0f, 0f, 0f, 0.82f);

        GameObject cardObject = CreateUiObject("Card", transform);
        Image cardImage = cardObject.AddComponent<Image>();
        cardImage.color = new Color32(16, 8, 5, 242);
        Outline cardOutline = cardObject.AddComponent<Outline>();
        cardOutline.effectColor = new Color(0.88f, 0.55f, 0.18f, 0.72f);
        cardOutline.effectDistance = new Vector2(2f, -2f);
        RectTransform cardRect = cardObject.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(880f, 342f);
        cardRect.anchoredPosition = Vector2.zero;

        BuildHeader(cardObject.transform);
        BuildCrRow(cardObject.transform);
        BuildOfferButtons(cardObject.transform);
        BuildActionButtons(cardObject.transform);
    }

    private void BuildHeader(Transform parent)
    {
        GameObject headerObject = CreateUiObject("Header", parent);
        Image headerImage = headerObject.AddComponent<Image>();
        headerImage.color = new Color(0.23f, 0.14f, 0.12f, 1f);
        RectTransform headerRect = headerObject.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.offsetMin = new Vector2(20f, -78f);
        headerRect.offsetMax = new Vector2(-20f, -20f);

        TextMeshProUGUI titleText = CreateText("Title", headerObject.transform, 26f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(1f, 0.83f, 0.48f, 1f));
        RectTransform titleRect = titleText.rectTransform;
        titleRect.anchorMin = new Vector2(0f, 0f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.offsetMin = new Vector2(18f, 0f);
        titleRect.offsetMax = new Vector2(-18f, 0f);
        titleText.text = L("portal.offer.title", "The Portal Hungers");
    }

    private void BuildCrRow(Transform parent)
    {
        TextMeshProUGUI crLabel = CreateText("CrLabel", parent, 13f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Color(0.6f, 0.53f, 0.45f, 1f));
        RectTransform crLabelRect = crLabel.rectTransform;
        crLabelRect.anchorMin = new Vector2(0f, 1f);
        crLabelRect.anchorMax = new Vector2(0f, 1f);
        crLabelRect.pivot = new Vector2(0f, 1f);
        crLabelRect.anchoredPosition = new Vector2(28f, -92f);
        crLabelRect.sizeDelta = new Vector2(400f, 20f);
        crLabel.text = L("portal.offer.total_cr", "YOUR CHAOS RESIDUE");

        TextMeshProUGUI totalCrText = CreateText("TotalCr", parent, 20f, FontStyles.Bold, TextAlignmentOptions.MidlineRight, new Color(0.92f, 0.35f, 0.35f, 1f));
        RectTransform totalRect = totalCrText.rectTransform;
        totalRect.anchorMin = new Vector2(1f, 1f);
        totalRect.anchorMax = new Vector2(1f, 1f);
        totalRect.pivot = new Vector2(1f, 1f);
        totalRect.anchoredPosition = new Vector2(-28f, -89f);
        totalRect.sizeDelta = new Vector2(220f, 26f);
        totalCrText.text = $"{ChaosResidueManager.Instance.CurrentCr} / 100";
    }

    private void BuildOfferButtons(Transform parent)
    {
        RectTransform rowRect = CreateUiObject("OfferRow", parent).GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0f, 1f);
        rowRect.anchorMax = new Vector2(0f, 1f);
        rowRect.pivot = new Vector2(0f, 1f);
        rowRect.anchoredPosition = new Vector2(20f, -134f);
        rowRect.sizeDelta = new Vector2(840f, 114f);

        offerButtonImages = new Image[offerPercents.Length];
        offerButtonPctLabels = new TextMeshProUGUI[offerPercents.Length];

        for (int i = 0; i < offerPercents.Length; i++)
        {
            OfferPercent percent = offerPercents[i];
            GameObject buttonObject = CreateUiObject($"Offer{(int)percent}", rowRect);

            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0f, 1f);
            buttonRect.anchorMax = new Vector2(0f, 1f);
            buttonRect.pivot = new Vector2(0f, 1f);
            buttonRect.anchoredPosition = new Vector2(i * 290f, 0f);
            buttonRect.sizeDelta = new Vector2(260f, 114f);

            offerButtonImages[i] = buttonObject.AddComponent<Image>();
            offerButtonImages[i].color = new Color32(48, 30, 20, 250);

            Button button = buttonObject.AddComponent<Button>();
            buttonObject.AddComponent<SelectableFocusOutline>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.35f, 0.2f, 0.1f, 1f);
            colors.pressedColor = new Color(0.25f, 0.13f, 0.08f, 1f);
            button.colors = colors;
            OfferPercent captured = percent;
            button.onClick.AddListener(() => HandleOfferClicked(captured));

            offerButtonPctLabels[i] = CreateText("Pct", buttonObject.transform, 30f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.84f, 0.5f, 1f));
            RectTransform pctRect = offerButtonPctLabels[i].rectTransform;
            pctRect.anchorMin = new Vector2(0f, 1f);
            pctRect.anchorMax = new Vector2(1f, 1f);
            pctRect.pivot = new Vector2(0.5f, 1f);
            pctRect.sizeDelta = new Vector2(0f, 56f);
            pctRect.anchoredPosition = new Vector2(0f, -16f);
            offerButtonPctLabels[i].text = $"{(int)percent}%";

            TextMeshProUGUI nameLabel = CreateText("Name", buttonObject.transform, 12f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.6f, 0.54f, 0.44f, 1f));
            RectTransform nameRect = nameLabel.rectTransform;
            nameRect.anchorMin = new Vector2(0f, 0f);
            nameRect.anchorMax = new Vector2(1f, 0f);
            nameRect.pivot = new Vector2(0.5f, 0f);
            nameRect.anchoredPosition = new Vector2(0f, 14f);
            nameRect.sizeDelta = new Vector2(0f, 20f);
            nameLabel.text = L(offerNames[i], offerNameFallbacks[i]);

            if (percent == OfferPercent.P100)
            {
                TextMeshProUGUI allInTag = CreateText("AllIn", buttonObject.transform, 11f, FontStyles.Bold, TextAlignmentOptions.TopRight, new Color(0.88f, 0.26f, 0.26f, 1f));
                RectTransform allInRect = allInTag.rectTransform;
                allInRect.anchorMin = new Vector2(1f, 1f);
                allInRect.anchorMax = new Vector2(1f, 1f);
                allInRect.pivot = new Vector2(1f, 1f);
                allInRect.anchoredPosition = new Vector2(-10f, -8f);
                allInRect.sizeDelta = new Vector2(90f, 18f);
                allInTag.text = L("portal.offer.all_in", "ALL-IN");
            }
        }
    }

    private void BuildActionButtons(Transform parent)
    {
        GameObject cancelButtonObject = CreateUiObject("CancelButton", parent);
        RectTransform cancelRect = cancelButtonObject.GetComponent<RectTransform>();
        cancelRect.anchorMin = new Vector2(1f, 0f);
        cancelRect.anchorMax = new Vector2(1f, 0f);
        cancelRect.pivot = new Vector2(1f, 0f);
        cancelRect.anchoredPosition = new Vector2(-24f, 22f);
        cancelRect.sizeDelta = new Vector2(170f, 54f);

        Image cancelImage = cancelButtonObject.AddComponent<Image>();
        cancelImage.color = new Color32(36, 24, 17, 255);
        Button cancelButton = cancelButtonObject.AddComponent<Button>();
        ColorBlock cancelColors = cancelButton.colors;
        cancelColors.highlightedColor = new Color(0.3f, 0.2f, 0.12f, 1f);
        cancelButton.colors = cancelColors;
        cancelButton.onClick.AddListener(Cancel);
        cancelButtonObject.AddComponent<SelectableFocusOutline>();

        TextMeshProUGUI cancelLabel = CreateText("Label", cancelButtonObject.transform, 14f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(0.85f, 0.75f, 0.58f, 1f));
        Stretch(cancelLabel.rectTransform);
        cancelLabel.text = L("portal.offer.cancel", "Not Yet");

        GameObject confirmButtonObject = CreateUiObject("ConfirmButton", parent);
        RectTransform confirmRect = confirmButtonObject.GetComponent<RectTransform>();
        confirmRect.anchorMin = new Vector2(1f, 0f);
        confirmRect.anchorMax = new Vector2(1f, 0f);
        confirmRect.pivot = new Vector2(1f, 0f);
        confirmRect.anchoredPosition = new Vector2(-210f, 22f);
        confirmRect.sizeDelta = new Vector2(250f, 54f);

        Image confirmImage = confirmButtonObject.AddComponent<Image>();
        confirmImage.color = new Color32(143, 31, 38, 255);
        Button confirmButton = confirmButtonObject.AddComponent<Button>();
        ColorBlock confirmColors = confirmButton.colors;
        confirmColors.highlightedColor = new Color(0.64f, 0.15f, 0.18f, 1f);
        confirmColors.pressedColor = new Color(0.45f, 0.1f, 0.13f, 1f);
        confirmButton.colors = confirmColors;
        confirmButton.onClick.AddListener(ConfirmSelected);
        confirmButtonObject.AddComponent<SelectableFocusOutline>();

        TextMeshProUGUI confirmLabel = CreateText("Label", confirmButtonObject.transform, 15f, FontStyles.Bold, TextAlignmentOptions.Center, new Color(1f, 0.84f, 0.8f, 1f));
        Stretch(confirmLabel.rectTransform);
        confirmLabel.text = L("portal.offer.confirm", "Challenge the Guardian");
    }

    // ---------------------------------------------------------
    // HELPERS
    // ---------------------------------------------------------

    private GameObject CreateUiObject(string objectName, Transform parent)
    {
        GameObject created = new GameObject(objectName, typeof(RectTransform));
        created.transform.SetParent(parent, false);
        return created;
    }

    private TextMeshProUGUI CreateText(string objectName, Transform parent, float fontSize, FontStyles style, TextAlignmentOptions alignment, Color color)
    {
        GameObject textObject = CreateUiObject(objectName, parent);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        text.font = LocalizedFontResolver.ResolveTmpFont();
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = color;
        text.enableWordWrapping = true;
        return text;
    }

    private void Stretch(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private string L(string key, string fallback, params object[] args)
    {
        return LocalizationManager.GetString(LocalizationManager.DefaultTable, key, fallback, args);
    }
}
