using UnityEngine;
using UnityEngine.SceneManagement;

public class NavBar : MonoBehaviour
{
    public void OpenScanner()
    {
        
        SceneManager.LoadScene("Ar");
    }

    public void OpenUser()
    {

        SceneManager.LoadScene("UserSettings");
    }
    public void OpenSettings()
    {

        SceneManager.LoadScene("SettingsScene");
    }
    public void OpenHelp()
    {

        SceneManager.LoadScene("HelpScene");
    }

    public void OpenModule()
    {

        SceneManager.LoadScene("ModuleScene");
    }
    public void OpenQuiz()
    {

        SceneManager.LoadScene("QuizMenuScene");
    }
    public void OpenLayers()
    {

        SceneManager.LoadScene("LayersMenuScene");
    }
}

