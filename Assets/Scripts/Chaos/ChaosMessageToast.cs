using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ChaosMessageToast : MonoBehaviour
{
    private const float HoldSeconds = 1.8f;
    private const float FadeSeconds = 0.7f;

    private Image backgroundImage;
    private TextMeshProUGUI messageText;

    public static void Show(string message)
    {
        Canvas canvas = FindOverlayCanvas();
        if (canvas == null)
        {
            Debug.Log($"[Toast] {message}");
            return;
        }

        GameObject toastObject = new GameObject("ChaosMessageToast", typeof(RectTransform));
        toastObject.transform.SetParent(canvas.transform, false);
        toastObject.transform.SetAsLastSibling();

        ChaosMessageToast toast = toastObject.AddComponent<ChaosMessageToast>();
        toast.Build(message);
    }

    private void Build(string message)
    {
        RectTransform root = (RectTransform)transform;
        root.anchorMin = new Vector2(0.5f, 1f);
        root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = new Vector2(0f, -96f);
        root.sizeDelta = new Vector2(760f, 48f);

        backgroundImage = gameObject.AddComponent<Image>();
        backgroundImage.color = new Color(0.08f, 0.04f, 0.03f, 0.92f);

        GameObject textObject = new GameObject("Message", typeof(RectTransform));
        textObject.transform.SetParent(transform, false);
        messageText = textObject.AddComponent<TextMeshProUGUI>();
        messageText.font = LocalizedFontResolver.ResolveTmpFont();
        messageText.fontSize = 15f;
        messageText.fontStyle = FontStyles.Bold;
        messageText.alignment = TextAlignmentOptions.Center;
        messageText.color = new Color(0.92f, 0.72f, 0.45f, 1f);
        messageText.enableWordWrapping = true;
        messageText.text = message;

        RectTransform textRect = messageText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 4f);
        textRect.offsetMax = new Vector2(-12f, -4f);

        StartCoroutine(LifetimeRoutine());
    }

    private IEnumerator LifetimeRoutine()
    {
        yield return new WaitForSeconds(HoldSeconds);

        float elapsed = 0f;
        while (elapsed < FadeSeconds)
        {
            elapsed += Time.deltaTime;
            float alpha = 1f - (elapsed / FadeSeconds);

            if (backgroundImage != null)
            {
                Color background = backgroundImage.color;
                background.a = 0.92f * alpha;
                backgroundImage.color = background;
            }

            if (messageText != null)
            {
                Color text = messageText.color;
                text.a = alpha;
                messageText.color = text;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    private static Canvas FindOverlayCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        Canvas best = null;
        int bestOrder = int.MinValue;

        foreach (Canvas canvas in canvases)
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                continue;
            }

            if (canvas.sortingOrder > bestOrder)
            {
                best = canvas;
                bestOrder = canvas.sortingOrder;
            }
        }

        return best;
    }
}
