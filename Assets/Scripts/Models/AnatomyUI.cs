using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AnatomyUI : MonoBehaviour
{
    public static AnatomyUI Instance;

    [Header("UI References")]
    public TMP_Text partNameText;
    public TMP_Text descriptionText;
    public DescriptionPanelAnimator panelAnimator;

    [Header("Speak Button")]
    public Button speakButton;
    public Image speakButtonImage;
    public Sprite speakIcon;
    public Sprite stopIcon;

    private bool isSpeaking = false;
    private Coroutine speakingCoroutine;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);

        if (speakButton != null)
        {
            speakButton.onClick.RemoveAllListeners();
            speakButton.onClick.AddListener(ToggleSpeak);
        }
    }

    public void ShowInfo(string partName, string desc)
    {
        bool hasTitle = !string.IsNullOrEmpty(partName);
        bool hasDesc = !string.IsNullOrEmpty(desc);

        if (partNameText != null) partNameText.text = hasTitle ? partName : "";
        if (descriptionText != null) descriptionText.text = hasDesc ? desc : "";

        // Update panel only if there is content
        if (panelAnimator != null)
            panelAnimator.UpdateDescription(partName, desc);

        // Enable/disable speak button based on content
        if (speakButton != null)
        {
            speakButton.interactable = hasTitle || hasDesc;
            speakButton.gameObject.SetActive(hasTitle || hasDesc);
        }

        SetSpeakingState(false);
    }

    private void ToggleSpeak()
    {
        if (!isSpeaking)
        {
            if (!string.IsNullOrEmpty(partNameText.text) || !string.IsNullOrEmpty(descriptionText.text))
            {
                StopSpeechCompletely();
                speakingCoroutine = StartCoroutine(SpeakSequentially(partNameText.text, descriptionText.text));
                SetSpeakingState(true);
            }
        }
        else
        {
            StopSpeechCompletely();
        }
    }

    private IEnumerator SpeakSequentially(string title, string desc)
    {
        var tts = TextToSpeechManager.Instance;
        if (tts == null) yield break;

        if (!string.IsNullOrEmpty(title))
        {
            tts.Speak(title);
            yield return new WaitUntil(() => !tts.IsSpeaking);
        }

        if (!string.IsNullOrEmpty(desc))
        {
            tts.Speak(desc);
            yield return new WaitUntil(() => !tts.IsSpeaking);
        }

        SetSpeakingState(false);
    }

    private void StopSpeechCompletely()
    {
        if (speakingCoroutine != null)
        {
            StopCoroutine(speakingCoroutine);
            speakingCoroutine = null;
        }

        if (TextToSpeechManager.Instance != null)
            TextToSpeechManager.Instance.StopSpeaking();

        SetSpeakingState(false);
    }
    public void ClearInfo()
    {
        ShowInfo("", "");
    }
    private void SetSpeakingState(bool speaking)
    {
        isSpeaking = speaking;

        if (speakButtonImage != null)
            speakButtonImage.sprite = speaking ? stopIcon : speakIcon;

        if (speakButton != null)
        {
            // Only enable if there's text
            bool hasText = !string.IsNullOrEmpty(partNameText.text) || !string.IsNullOrEmpty(descriptionText.text);
            speakButton.interactable = hasText;
            speakButton.gameObject.SetActive(hasText);
        }
    }

    void Update()
    {
        if (isSpeaking && TextToSpeechManager.Instance != null && !TextToSpeechManager.Instance.IsSpeaking)
            SetSpeakingState(false);
    }
}
