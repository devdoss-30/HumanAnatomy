using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class BackButtonHandler : MonoBehaviour
{
    [Header("UI Button Reference")]
    public Button backButton;

    [Header("Scene Settings")]
    [Tooltip("The name of the scene to load when going back.")]
    public string previousSceneName = "MainMenuScene";

    private void Start()
    {
        if (backButton != null)
            backButton.onClick.AddListener(OnBackButtonClicked);
        else
            Debug.LogWarning("?? Back button not assigned in Inspector.");
    }

    public void LogoutButton()
    {
        Debug.Log("?? Logging out...");


   
        // Delay load slightly to ensure cleanup completes
        StartCoroutine(LoadLoginSceneAfterDelay());
    }

    private IEnumerator LoadLoginSceneAfterDelay()
    {
        yield return new WaitForEndOfFrame();
        SceneManager.LoadScene("LoginScene");
    }

    public void backMenu()
    {
        Debug.Log("?? Returning to Main Menu...");
        PlayerPrefs.DeleteKey("selected_quiz_id");
        PlayerPrefs.DeleteKey("selected_quiz_title");
        PlayerPrefs.Save();
        SceneManager.LoadScene("MainMenuScene");
    }

    private void OnBackButtonClicked()
    {
        Debug.Log("?? Back button clicked.");
        SceneManager.LoadScene(previousSceneName);
        Debug.Log($"Returning to '{previousSceneName}'.");
    }
}
