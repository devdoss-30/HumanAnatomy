using UnityEngine;

public class KeyboardAdjuster : MonoBehaviour
{
    private RectTransform panelRect;
    private Vector2 originalPos;

    void Start()
    {
        panelRect = GetComponent<RectTransform>();
        originalPos = panelRect.anchoredPosition;
    }

    void Update()
    {
#if UNITY_ANDROID || UNITY_IOS
        if (TouchScreenKeyboard.visible)
        {
            // Estimate keyboard height (usually ~40% of screen height)
            float keyboardHeight = Screen.height * 0.4f;

            // Move panel up
            panelRect.anchoredPosition = new Vector2(
                originalPos.x,
                originalPos.y + (keyboardHeight / 2f)   // half height so it's centered above
            );
        }
        else
        {
            // Reset when keyboard closes
            panelRect.anchoredPosition = originalPos;
        }
#endif
    }
}
