using UnityEngine;
using TMPro;

public class WelcomeMessage : MonoBehaviour
{
    public TMP_Text nameText;

    void Start()
    {
        if (nameText == null)
        {
            Debug.LogError("❌ nameText is not assigned in the Inspector!");
            return;
        }

        string firstName = PlayerPrefs.GetString("first_name", "");
        string lastName = PlayerPrefs.GetString("last_name", "");

        if (!string.IsNullOrEmpty(firstName))
        {
            nameText.text = "Welcome, " + firstName + "!";
        }
        else
        {
            nameText.text = "Welcome, Guest!";
        }
    }
}
