using UnityEngine;
using System.Collections;

public class TextToSpeechManager : MonoBehaviour
{
    public static TextToSpeechManager Instance;

    private bool isSpeaking = false; // Always defined, no warning

#if UNITY_ANDROID
    private AndroidJavaObject ttsObject;
#endif

    // Public property to check if TTS is speaking
    public bool IsSpeaking => isSpeaking;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeTTS();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void InitializeTTS()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                ttsObject = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, null);

                // Set language to US English
                AndroidJavaClass localeClass = new AndroidJavaClass("java.util.Locale");
                AndroidJavaObject locale = localeClass.GetStatic<AndroidJavaObject>("US");
                int result = ttsObject.Call<int>("setLanguage", locale);

                if (result == -1 || result == -2)
                    Debug.LogWarning("TTS language not supported.");

                ttsObject.Call("setPitch", 1.0f);
                ttsObject.Call("setSpeechRate", 1.0f);

                Debug.Log("TTS initialized.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError("Failed to initialize TTS: " + e.Message);
        }
#else
        Debug.Log("TTS initialized in Editor (simulated).");
#endif
    }

    public void Speak(string text)
    {
        if (string.IsNullOrEmpty(text)) return;

        StopSpeaking();
        isSpeaking = true;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (ttsObject != null)
        {
            using (var bundle = new AndroidJavaObject("android.os.Bundle"))
            {
                bundle.Call("putString", "streamType", "STREAM_MUSIC");
                bundle.Call("putInt", "KEY_PARAM_VOLUME", 1);
                ttsObject.Call<int>("speak", text, 0, bundle, "tts_utterance");
            }
        }

        float estimatedDuration = Mathf.Max(2f, text.Length / 10f);
        Invoke(nameof(ResetSpeakingState), estimatedDuration);
#else
        // Simulate speaking in Editor
        Debug.Log("TTS (Editor) says: " + text);
        StartCoroutine(SimulateSpeaking(text.Length));
#endif
    }

    public void StopSpeaking()
    {
        if (!isSpeaking) return;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (ttsObject != null)
        {
            ttsObject.Call("stop");
            CancelInvoke(nameof(ResetSpeakingState));
        }
#else
        StopAllCoroutines();
#endif
        isSpeaking = false;
    }

#if !UNITY_ANDROID || UNITY_EDITOR
    private IEnumerator SimulateSpeaking(int textLength)
    {
        float duration = Mathf.Max(1f, textLength / 10f);
        yield return new WaitForSeconds(duration);
        isSpeaking = false;
    }
#endif

    private void ResetSpeakingState()
    {
        isSpeaking = false;
    }

    void OnDestroy()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (ttsObject != null)
        {
            ttsObject.Call("shutdown");
            ttsObject.Dispose();
            ttsObject = null;
        }
#endif
    }
}
