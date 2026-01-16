using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RawImageClickRaycaster : MonoBehaviour
{
    [Header("References")]
    public Camera modelCamera;
    public RectTransform rawImageRect;
    public Canvas uiCanvas;

    [Header("UI output")]
    public GameObject infoPanel;   // The parent panel for name/desc (set inactive by default)
    public TMP_Text nameText;
    public TMP_Text descText;

    public OrbitCamera orbitController;

    [Header("Highlighting")]
    public Material highlightMaterial;  // Assign a glow/outline material in Inspector
    private Material originalMaterial;
    private Renderer lastRenderer;

    void Start()
    {
        if (infoPanel != null)
            infoPanel.SetActive(false); // Hide panel initially
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 screenPos = Input.mousePosition;
            TryClick(screenPos);
        }

        if (Input.touchCount > 0 && Input.touches[0].phase == TouchPhase.Began)
        {
            TryClick(Input.touches[0].position);
        }
    }

    void TryClick(Vector2 screenPos)
    {
        Camera canvasCamera = (uiCanvas != null && uiCanvas.renderMode == RenderMode.ScreenSpaceCamera)
                                ? uiCanvas.worldCamera : null;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rawImageRect, screenPos, canvasCamera, out Vector2 localPoint))
            return;

        Rect rect = rawImageRect.rect;
        float normX = (localPoint.x - rect.x) / rect.width;
        float normY = (localPoint.y - rect.y) / rect.height;

        if (normX < 0f || normX > 1f || normY < 0f || normY > 1f) return;

        Ray ray = modelCamera.ViewportPointToRay(new Vector3(normX, normY, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            PartClick part = hit.collider.GetComponent<PartClick>();
            if (part != null)
            {
                // Show panel only when a part is clicked
                if (infoPanel != null) infoPanel.SetActive(true);

                // Update UI
                if (nameText != null) nameText.text = string.IsNullOrEmpty(part.partName) ? hit.collider.name : part.partName;
                if (descText != null) descText.text = part.description;

                // Focus camera
                if (orbitController != null) orbitController.FocusOnPart(hit.collider.transform);

                // Handle highlighting
                HighlightPart(hit.collider);
            }
        }
    }

    void HighlightPart(Collider col)
    {
        Renderer rend = col.GetComponent<Renderer>();
        if (rend == null) return;

        // Reset previous highlight
        if (lastRenderer != null)
        {
            lastRenderer.material = originalMaterial;
        }

        // Save original
        originalMaterial = rend.material;
        lastRenderer = rend;

        // Apply highlight
        if (highlightMaterial != null)
            rend.material = highlightMaterial;
    }
}
