using UnityEngine;

public class PanelToggle : MonoBehaviour
{
    public GameObject panel; // assign your panel in the Inspector

    // Set the panel visible
    public void ShowPanel()
    {
        panel.SetActive(true);
    }

    // Hide the panel
    public void HidePanel()
    {
        panel.SetActive(false);
    }

    // Toggle panel visibility
    public void TogglePanel()
    {
        panel.SetActive(!panel.activeSelf);
    }
}
