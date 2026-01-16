using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class ButtonSFXManager : MonoBehaviour
{
    [Header("Click Sound Effect")]
    public AudioClip clickClip;

    private readonly List<Button> registered = new List<Button>();

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        AttachToAllButtons();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        registered.Clear();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AttachToAllButtons();
    }

    public void AttachToAllButtons()
    {
        Button[] allButtons = FindObjectsOfType<Button>(true);

        foreach (Button btn in allButtons)
        {
            if (registered.Contains(btn)) continue;

            Button localBtn = btn;
            localBtn.onClick.AddListener(() =>
            {
                if (AudioManager.Instance != null && clickClip != null)
                    AudioManager.Instance.PlaySFX(clickClip);
            });

            registered.Add(localBtn);
        }
    }

    // ? For buttons created at runtime
    public void RegisterButton(Button b)
    {
        if (b == null || registered.Contains(b)) return;

        b.onClick.AddListener(() =>
        {
            if (AudioManager.Instance != null && clickClip != null)
                AudioManager.Instance.PlaySFX(clickClip);
        });

        registered.Add(b);
    }
}
