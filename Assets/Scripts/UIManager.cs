using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    // Scene loading functions
    public void OpenModules() => LoadScene("Module");
    public void OpenQuizzes() => LoadScene("QuizMenu");
    public void OpenProfile() => LoadScene("User");
    public void OpenScanner() => LoadScene("Ar");
    public void OpenHelp() => LoadScene("Help");
    public void OpenSettings() => LoadScene("Settings");
    public void OpenLayers() => LoadScene("LayersMenu");
    public void OpenSkull() => LoadScene("SkullModule");

    public void OpenAr() => LoadScene("Ar");
    private void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);  // Normal load
        Resources.UnloadUnusedAssets();      // Optional cleanup
        System.GC.Collect();                 // Optional garbage collection
    }

    // Optional: automatic button binding for this scene
    void Start()
    {
        BindButtons();
    }

    void BindButtons()
    {
        Button moduleBtn = GameObject.Find("ModulesButton")?.GetComponent<Button>();
        Button quizBtn = GameObject.Find("QuizButton")?.GetComponent<Button>();
        Button profileBtn = GameObject.Find("ProfileButton")?.GetComponent<Button>();
        Button scannerBtn = GameObject.Find("ScannerButton")?.GetComponent<Button>();
        Button helpBtn = GameObject.Find("HelpButton")?.GetComponent<Button>();
        Button settingsBtn = GameObject.Find("SettingsButton")?.GetComponent<Button>();
        Button layersBtn = GameObject.Find("LayersButton")?.GetComponent<Button>();
        Button sklBtn = GameObject.Find("SkullButton")?.GetComponent<Button>();

        Button ArBtn = GameObject.Find("ArBtton")?.GetComponent<Button>();

        if (moduleBtn) moduleBtn.onClick.AddListener(OpenModules);
        if (quizBtn) quizBtn.onClick.AddListener(OpenQuizzes);
        if (profileBtn) profileBtn.onClick.AddListener(OpenProfile);
        if (scannerBtn) scannerBtn.onClick.AddListener(OpenScanner);
        if (helpBtn) helpBtn.onClick.AddListener(OpenHelp);
        if (settingsBtn) settingsBtn.onClick.AddListener(OpenSettings);
        if (layersBtn) layersBtn.onClick.AddListener(OpenLayers);
        if (sklBtn) sklBtn.onClick.AddListener(OpenSkull);
        if (ArBtn) ArBtn.onClick.AddListener(OpenAr);
    }
}
