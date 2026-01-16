using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

public class AnatomyLayerController : MonoBehaviour
{
    public ObjectSpawner objectSpawner;
    

    [Header("Body Layer Prefabs")]
    public GameObject musclePrefab;
    public GameObject circulatoryPrefab;
    public GameObject digestivePrefab;
    public GameObject respiratoryPrefab;
    public GameObject femaleReproductivePrefab;
    public GameObject maleReproductivePrefab;

    private GameObject baseSkeleton;

    // Keep references to all spawned layers
    private GameObject muscleLayer;
    private GameObject circulatoryLayer;
    private GameObject digestiveLayer;
    private GameObject respiratoryLayer;
    private GameObject femaleReproductiveLayer;
    private GameObject maleReproductiveLayer;

    void Start()
    {
        objectSpawner.objectSpawned += obj => baseSkeleton = obj;
        foreach (var cam in Camera.allCameras)
        {
            if (cam != Camera.main && cam.gameObject.name != "AR Camera")
                cam.gameObject.SetActive(false);
        }

    }

    // ?? Helper to toggle a specific layer prefab
    private void ToggleLayer(ref GameObject layerInstance, GameObject prefab)
    {
        if (baseSkeleton == null || prefab == null)
            return;

        if (layerInstance == null)
        {
            // Instantiate the layer
            layerInstance = Instantiate(prefab, baseSkeleton.transform);
            layerInstance.transform.localPosition = Vector3.zero;
            layerInstance.transform.localRotation = Quaternion.identity;
        }
        else
        {
            // Toggle visibility
            bool newState = !layerInstance.activeSelf;
            layerInstance.SetActive(newState);
        }
    }

    // ? Toggle functions for each layer

    public void ToggleMuscleLayer()
    {
        ToggleLayer(ref muscleLayer, musclePrefab);
    }

    public void ToggleCirculatoryLayer()
    {
        ToggleLayer(ref circulatoryLayer, circulatoryPrefab);
    }

    public void ToggleDigestiveLayer()
    {
        ToggleLayer(ref digestiveLayer, digestivePrefab);
    }

    public void ToggleRespiratoryLayer()
    {
        ToggleLayer(ref respiratoryLayer, respiratoryPrefab);
    }

    public void ToggleFemaleReproductiveLayer()
    {
        // Turn off male if visible
        if (maleReproductiveLayer != null)
            maleReproductiveLayer.SetActive(false);

        ToggleLayer(ref femaleReproductiveLayer, femaleReproductivePrefab);
    }

    public void ToggleMaleReproductiveLayer()
    {
        // Turn off female if visible
        if (femaleReproductiveLayer != null)
            femaleReproductiveLayer.SetActive(false);

        ToggleLayer(ref maleReproductiveLayer, maleReproductivePrefab);
    }
}
