using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;

public class LayersManager : MonoBehaviour
{
   public void OpenSkeletal()
    {
        SceneManager.LoadScene("SkeletalLayerScene");
    }
    public void OpenDigestive()
    {
        SceneManager.LoadScene("DigestiveLayerScene");
    }
    public void OpenMuscular()
    {
        SceneManager.LoadScene("MuscularLayerScene");
    }
    public void OpenCircularoty()
    {
        SceneManager.LoadScene("CirculatoryLayerScene");
    }
    public void OpenRespiratory()
    {
        SceneManager.LoadScene("RespiratoryLayerScene");
    }
    public void OpenReproMale()
    {
        SceneManager.LoadScene("ReproMaleLayerScene");
    }
    public void OpenReproFemale()
    {
        SceneManager.LoadScene("ReproFemaleLayerScene");
    }
}
