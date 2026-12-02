using UnityEngine;

public class TajGardenButterflyFlight : MonoBehaviour
{
    public Vector3 center;
    public float radiusX = 8f;
    public float radiusZ = 10f;
    public float phase;
    public float speed = .2f;
    Quaternion assetOrientation;

    void Awake() { assetOrientation = transform.rotation; }
    void Update()
    {
        float t = Time.time * speed + phase;
        transform.position = center + new Vector3(Mathf.Sin(t) * radiusX, Mathf.Sin(t * 2.1f) * .32f, Mathf.Cos(t) * radiusZ);
        Vector3 tangent = new Vector3(Mathf.Cos(t) * radiusX, 0f, -Mathf.Sin(t) * radiusZ);
        if (tangent.sqrMagnitude > .001f)
        {
            // Keep the FBX asset's Z-up correction while turning its flight path.
            Quaternion heading = Quaternion.LookRotation(tangent.normalized, Vector3.up);
            transform.rotation = heading * assetOrientation;
        }
    }
}
