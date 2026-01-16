using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DescriptionPanelAnimator : MonoBehaviour
{
    [Header("UI References")]
    public RectTransform infoPanel;
    public RectTransform buttonsContainer;
    public TMP_Text titleText;
    public TMP_Text descriptionText;
    public CanvasGroup infoCanvasGroup;

    [Header("Animation Settings")]
    public float animationDuration = 0.35f;
    public float panelHeight = 250f;
    public float buttonMoveUp = 200f;
    public AnimationCurve animationCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    public bool IsPanelVisible => panelVisible;

    private bool panelVisible = false;
    private bool initialized = false;

    private Vector2 panelHiddenPos;
    private Vector2 panelShownPos;
    private Vector2 buttonsHiddenPos;
    private Vector2 buttonsShownPos;

    private Coroutine panelCoroutine;

    void Awake()
    {
        if (infoPanel != null && infoCanvasGroup == null)
        {
            infoCanvasGroup = infoPanel.GetComponent<CanvasGroup>();
            if (infoCanvasGroup == null)
                infoCanvasGroup = infoPanel.gameObject.AddComponent<CanvasGroup>();
        }
    }

    IEnumerator Start()
    {
        yield return null; // Wait one frame

        if (infoPanel != null)
        {
            panelShownPos = infoPanel.anchoredPosition;
            panelHiddenPos = new Vector2(panelShownPos.x, panelShownPos.y - panelHeight);
            infoPanel.anchoredPosition = panelHiddenPos;

            if (infoCanvasGroup != null)
            {
                infoCanvasGroup.alpha = 0f;
                infoCanvasGroup.interactable = false;
                infoCanvasGroup.blocksRaycasts = false;
            }
        }

        if (buttonsContainer != null)
        {
            buttonsHiddenPos = buttonsContainer.anchoredPosition;
            buttonsShownPos = buttonsHiddenPos + new Vector2(0, buttonMoveUp);
        }

        initialized = true;
    }

    public void UpdateDescription(string title, string desc)
    {
        if (titleText != null)
            titleText.text = string.IsNullOrEmpty(title) ? "No Title" : title;

        if (descriptionText != null)
            descriptionText.text = string.IsNullOrEmpty(desc) ? "No Description" : desc;

        // Show panel only if there's content
        if (!string.IsNullOrEmpty(title) || !string.IsNullOrEmpty(desc))
            TogglePanel(true);
        else
            TogglePanel(false);
    }

    public void TogglePanel(bool show)
    {
        if (!initialized || panelVisible == show)
            return;

        panelVisible = show;

        if (panelCoroutine != null)
            StopCoroutine(panelCoroutine);

        panelCoroutine = StartCoroutine(AnimatePanel(show));
    }

    private IEnumerator AnimatePanel(bool show)
    {
        if (infoPanel == null || infoCanvasGroup == null)
            yield break;

        float elapsed = 0f;
        Vector2 startPanel = infoPanel.anchoredPosition;
        Vector2 endPanel = show ? panelShownPos : panelHiddenPos;

        Vector2 startButtons = buttonsContainer != null ? buttonsContainer.anchoredPosition : Vector2.zero;
        Vector2 endButtons = show ? buttonsShownPos : buttonsHiddenPos;

        float startAlpha = infoCanvasGroup.alpha;
        float endAlpha = show ? 1f : 0f;

        if (show)
        {
            infoCanvasGroup.interactable = true;
            infoCanvasGroup.blocksRaycasts = true;
            infoPanel.SetAsLastSibling();
        }

        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / animationDuration);
            if (animationCurve != null)
                t = animationCurve.Evaluate(t);

            infoPanel.anchoredPosition = Vector2.Lerp(startPanel, endPanel, t);
            if (buttonsContainer != null)
                buttonsContainer.anchoredPosition = Vector2.Lerp(startButtons, endButtons, t);
            infoCanvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, t);

            yield return null;
        }

        infoPanel.anchoredPosition = endPanel;
        if (buttonsContainer != null)
            buttonsContainer.anchoredPosition = endButtons;
        infoCanvasGroup.alpha = endAlpha;

        if (!show)
        {
            infoCanvasGroup.interactable = false;
            infoCanvasGroup.blocksRaycasts = false;
        }
    }
}
