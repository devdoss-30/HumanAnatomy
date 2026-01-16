using UnityEngine;

[RequireComponent(typeof(Collider))]
public class PartClick : MonoBehaviour
{
    [Header("Info")]
    public string partName;
    [TextArea]
    public string description;

    [Header("Highlight")]
    public Material highlightMaterial;

    private Renderer[] rends;
    private Material[][] originalMaterials;

    void Awake()
    {
        rends = GetComponentsInChildren<Renderer>(true);
        originalMaterials = new Material[rends.Length][];
        for (int i = 0; i < rends.Length; i++)
            originalMaterials[i] = rends[i].materials;
    }

    // ? Called by SelectionManager when actually selected
    public void OnPartClicked()
    {
        if (AnatomyUI.Instance != null)
        {
            Debug.Log($"Showing info panel for {partName}");
            AnatomyUI.Instance.ShowInfo(partName, description);
        }
        else
        {
            Debug.LogWarning("AnatomyUI.Instance is null — UI not yet ready.");
        }
    }

    public void SetHighlighted(bool on)
    {
        if (rends == null || rends.Length == 0) return;

        for (int i = 0; i < rends.Length; i++)
        {
            if (on && highlightMaterial != null)
            {
                var mats = new Material[originalMaterials[i].Length];
                for (int m = 0; m < mats.Length; m++)
                    mats[m] = highlightMaterial;
                rends[i].materials = mats;
            }
            else
            {
                rends[i].materials = originalMaterials[i];
            }
        }
    }
}
