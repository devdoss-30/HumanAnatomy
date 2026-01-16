using UnityEngine;
using UnityEngine.EventSystems; // ? Important for detecting UI clicks

public class SelectionManager : MonoBehaviour
{
    public static SelectionManager Instance { get; private set; }

    [Header("Highlight Settings")]
    [Tooltip("Assign one shared highlight material here.")]
    public Material sharedHighlightMaterial;

    private PartClick current;
    private Camera mainCam;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        mainCam = Camera.main;
    }

    void Update()
    {
        // ? Don't raycast if user clicked on a UI element (like your speaker button)
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCam.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                var part = hit.collider.GetComponentInParent<PartClick>();
                if (part != null)
                {
                    SelectPart(part);
                    part.OnPartClicked();
                }
            }
            else
            {
                ClearSelection();
                AnatomyUI.Instance?.ClearInfo();
            }
        }
    }

    public void SelectPart(PartClick part)
    {
        if (current == part) return;

        // Unhighlight old
        if (current != null)
            current.SetHighlighted(false);

        // Highlight new
        current = part;
        if (current != null)
        {
            current.highlightMaterial = sharedHighlightMaterial;
            current.SetHighlighted(true);
        }
    }

    public void ClearSelection()
    {
        if (current != null)
            current.SetHighlighted(false);
        current = null;
    }
}
