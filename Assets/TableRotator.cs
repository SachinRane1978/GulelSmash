using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class TableRotator : MonoBehaviour
{
    public float rotationSpeed = 20f;
    public bool clockwise = true;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void FixedUpdate()
    {
        float direction = clockwise ? 1f : -1f;
        float angleThisStep = rotationSpeed * direction * Time.fixedDeltaTime;
        Quaternion deltaRotation = Quaternion.Euler(0f, angleThisStep, 0f);
        rb.MoveRotation(rb.rotation * deltaRotation);
    }
}
