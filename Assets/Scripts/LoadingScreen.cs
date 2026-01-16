using UnityEngine;
using UnityEngine.UI;

public class LoadingScreen : MonoBehaviour
{
    public Slider progressBar;
    public Text progressText;

    public void SetProgress(float value)
    {
        if (progressBar)
            progressBar.value = value;

        if (progressText)
            progressText.text = Mathf.RoundToInt(value * 100f) + "%";
    }
}
