using UnityEngine;

public class ARPinchScaler : MonoBehaviour
{
    [Header("Scale Settings")]
    public float minScale = 0.2f;
    public float maxScale = 3f;

    private float initialDistance;
    private Vector3 initialScale;
    private bool isScaling;

    void Update()
    {
        if (Input.touchCount == 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            // Skip if any finger just ended
            if (t0.phase == TouchPhase.Ended || t1.phase == TouchPhase.Ended)
            {
                isScaling = false;
                return;
            }

            float currentDistance = Vector2.Distance(t0.position, t1.position);

            if (!isScaling)
            {
                initialDistance = currentDistance;
                initialScale = transform.localScale;
                isScaling = true;
            }

            if (Mathf.Approximately(initialDistance, 0))
                return;

            float scaleFactor = currentDistance / initialDistance;
            Vector3 targetScale = initialScale * scaleFactor;

            float clampedX = Mathf.Clamp(targetScale.x, minScale, maxScale);
            float clampedY = Mathf.Clamp(targetScale.y, minScale, maxScale);
            float clampedZ = Mathf.Clamp(targetScale.z, minScale, maxScale);

            transform.localScale = new Vector3(clampedX, clampedY, clampedZ);
        }
        else
        {
            isScaling = false;
        }
    }
}
