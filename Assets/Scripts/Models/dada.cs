using UnityEngine;

public class LockCamera : MonoBehaviour
{
    Vector3 startPos;
    Quaternion startRot;

    void Awake()
    {
        startPos = transform.position;
        startRot = transform.rotation;
    }

    void LateUpdate()
    {
        transform.position = startPos;
        transform.rotation = startRot;
    }
}
