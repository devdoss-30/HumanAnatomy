using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Camera))]
public class OrbitCamera : MonoBehaviour
{
    [Header("Model / Target (top parent)")]
    public Transform targetRoot;

    [Header("Orbit / Zoom / Pan")]
    public float distance = 5f;
    public float minDistance = 1.5f;
    public float maxDistance = 20f;
    public float fitPadding = 1.15f;
    public float xSpeed = 120f;
    public float ySpeed = 120f;
    public float panSpeed = 0.005f;
    public float pinchZoomSpeed = 0.5f;

    [Header("Smoothing")]
    public float rotationSmoothTime = 10f;
    public float zoomSmoothTime = 10f;
    public float moveSmoothTime = 10f;
    public float focusTransitionSpeed = 5f;

    [Header("Limits")]
    public float yMinLimit = -20f;
    public float yMaxLimit = 80f;

    [Header("Reset Button (optional)")]
    public Button resetButton;

    [Header("Initial Angles")]
    public float startYaw = 0f;
    public float startPitch = 20f;

    private Camera cam;
    private Vector3 orbitCenter;
    private Vector3 targetOrbitCenter;
    private float radius;

    private float x, y;
    private float targetX, targetY;
    private float distanceSmooth, targetDistance;
    private float defaultDistance;
    private Vector3 defaultCenter;

    void Awake()
    {
        cam = GetComponent<Camera>();
        x = targetX = startYaw;
        y = targetY = startPitch;
    }

    void Start()
    {
        if (targetRoot == null)
        {
            Debug.LogError("OrbitCamera: assign Target Root.");
            enabled = false;
            return;
        }

        // Compute model bounds
        var renderers = targetRoot.GetComponentsInChildren<Renderer>();
        if (renderers == null || renderers.Length == 0)
        {
            orbitCenter = targetRoot.position;
            radius = 1f;
        }
        else
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);

            orbitCenter = b.center;
            radius = b.extents.magnitude;
        }

        defaultCenter = orbitCenter;
        targetOrbitCenter = orbitCenter;

        defaultDistance = Mathf.Clamp(ComputeFitDistance(radius) * fitPadding, minDistance, maxDistance);
        distance = targetDistance = distanceSmooth = defaultDistance;

        if (resetButton != null)
            resetButton.onClick.AddListener(ResetView);

        UpdateCameraTransform(true);
    }

    void LateUpdate()
    {
        if (targetRoot == null) return;

        HandleTouchInput();

        // Smooth transitions
        x = Mathf.Lerp(x, targetX, Time.deltaTime * rotationSmoothTime);
        y = Mathf.Lerp(y, targetY, Time.deltaTime * rotationSmoothTime);
        distance = Mathf.Lerp(distance, targetDistance, Time.deltaTime * zoomSmoothTime);
        orbitCenter = Vector3.Lerp(orbitCenter, targetOrbitCenter, Time.deltaTime * moveSmoothTime);

        UpdateCameraTransform();
    }

    void HandleTouchInput()
    {
        // --- One-finger drag (rotate) ---
        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Moved)
            {
                targetX += t.deltaPosition.x * xSpeed * Time.deltaTime * 0.1f;
                targetY -= t.deltaPosition.y * ySpeed * Time.deltaTime * 0.1f;
                targetY = ClampAngle(targetY, yMinLimit, yMaxLimit);
            }
        }
        // --- Two-finger (pinch zoom only) ---
        else if (Input.touchCount == 2)
        {
            Touch t1 = Input.GetTouch(0);
            Touch t2 = Input.GetTouch(1);

            Vector2 prevPos1 = t1.position - t1.deltaPosition;
            Vector2 prevPos2 = t2.position - t2.deltaPosition;
            float prevDist = (prevPos1 - prevPos2).magnitude;
            float currDist = (t1.position - t2.position).magnitude;
            float delta = prevDist - currDist;

            targetDistance += delta * pinchZoomSpeed * Time.deltaTime;
            targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);
        }
        // --- Three-finger pan (smoothed) ---
        else if (Input.touchCount == 3)
        {
            Vector2 avgDelta = Vector2.zero;
            for (int i = 0; i < 3; i++)
                avgDelta += Input.GetTouch(i).deltaPosition;
            avgDelta /= 3f;

            // Apply a damping factor to avoid lag/jitter
            Vector3 moveTarget = targetOrbitCenter;
            moveTarget -= cam.transform.right * avgDelta.x * panSpeed;
            moveTarget -= cam.transform.up * avgDelta.y * panSpeed;

            // Smooth the transition (prevents lag)
            targetOrbitCenter = Vector3.Lerp(targetOrbitCenter, moveTarget, Time.deltaTime * 15f);
        }
    }

    void UpdateCameraTransform(bool instant = false)
    {
        Quaternion rot = Quaternion.Euler(y, x, 0f);
        Vector3 offset = rot * new Vector3(0f, 0f, -distance);
        cam.transform.rotation = rot;
        cam.transform.position = orbitCenter + offset;
    }

    float ComputeFitDistance(float r)
    {
        float vfovRad = cam.fieldOfView * Mathf.Deg2Rad;
        float aspect = (Screen.height > 0) ? (float)Screen.width / Screen.height : 1f;
        float hfovRad = 2f * Mathf.Atan(Mathf.Tan(vfovRad * 0.5f) * aspect);
        float dV = r / Mathf.Sin(vfovRad * 0.5f);
        float dH = r / Mathf.Sin(hfovRad * 0.5f);
        return Mathf.Max(dV, dH);
    }

    public void ResetView()
    {
        StopAllCoroutines();
        StartCoroutine(SmoothTransition(defaultCenter, defaultDistance, startYaw, startPitch));
    }

    public void FocusOnPart(Transform part, float partPadding = 1.15f)
    {
        if (part == null) return;

        var renderers = part.GetComponentsInChildren<Renderer>();
        Vector3 newCenter;
        float newRadius;

        if (renderers == null || renderers.Length == 0)
        {
            newCenter = part.position;
            newRadius = 0.5f;
        }
        else
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            newCenter = b.center;
            newRadius = b.extents.magnitude;
        }

        float newDist = Mathf.Clamp(ComputeFitDistance(newRadius) * partPadding, minDistance, maxDistance);
        StopAllCoroutines();
        StartCoroutine(SmoothTransition(newCenter, newDist, targetX, targetY));
    }

    System.Collections.IEnumerator SmoothTransition(Vector3 newCenter, float newDistance, float newYaw, float newPitch)
    {
        float t = 0f;
        Vector3 startCenter = orbitCenter;
        float startDist = distance;
        float startYaw = x;
        float startPitch = y;

        while (t < 1f)
        {
            t += Time.deltaTime * focusTransitionSpeed;

            orbitCenter = Vector3.Lerp(startCenter, newCenter, t);
            targetOrbitCenter = orbitCenter;

            distance = Mathf.Lerp(startDist, newDistance, t);
            targetDistance = distance;

            x = Mathf.Lerp(startYaw, newYaw, t);
            y = Mathf.Lerp(startPitch, newPitch, t);

            UpdateCameraTransform();
            yield return null;
        }
    }

    float ClampAngle(float a, float min, float max)
    {
        if (a < -360f) a += 360f;
        if (a > 360f) a -= 360f;
        return Mathf.Clamp(a, min, max);
    }
}
