using UnityEngine;

/// <summary>Moves an imported animated bird flock around the grounds.</summary>
public sealed class TajMahalImportedBirdFlight : MonoBehaviour
{
    public Vector3 center;
    public float radiusX = 70f;
    public float radiusZ = 55f;
    public float altitude = 35f;
    public float phase;
    public float speed = .055f;

    void Update()
    {
        float angle = phase + Time.time * speed;
        transform.position = center + new Vector3(Mathf.Cos(angle) * radiusX,
            altitude + Mathf.Sin(angle * 1.6f) * 2f, Mathf.Sin(angle) * radiusZ);
        Vector3 direction = new Vector3(-Mathf.Sin(angle) * radiusX, .02f,
            Mathf.Cos(angle) * radiusZ).normalized;
        if (direction.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }
}
