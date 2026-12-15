using UnityEngine;

public class ContinuousSpin : MonoBehaviour
{
    [Header("Spin Settings")]
    public Vector3 rotationAxis = Vector3.up;
    public float degreesPerSecond = 180f;
    public Space relativeTo = Space.Self;
    public bool active = true;

    void Update()
    {
        if (!active) return;

        Vector3 axis = rotationAxis.sqrMagnitude > 0.0001f ? rotationAxis.normalized : Vector3.up;
        transform.Rotate(axis, degreesPerSecond * Time.deltaTime, relativeTo);
    }
}