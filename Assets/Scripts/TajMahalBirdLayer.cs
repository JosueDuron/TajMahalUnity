using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Small flock of silhouetted birds circling above the grounds with a gentle wing flap.</summary>
public sealed class TajMahalBirdLayer : MonoBehaviour
{
    const string RootName = "Procedural Birds";
    const int BirdCount = 10;

    sealed class Bird
    {
        public Transform body;
        public Transform leftWing;
        public Transform rightWing;
        public float phase;
        public float speed;
        public float radiusX;
        public float radiusZ;
        public float altitude;
        public float scale;
    }

    readonly List<Bird> birds = new List<Bird>();
    Vector3 center;
    Material birdMaterial;

    public static void CreateIfMissing()
    {
        if (GameObject.Find("Imported Asset Birds")) return;
        if (GameObject.Find(RootName)) return;
        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        bool hasBounds = false;
        Bounds estate = new Bounds();
        foreach (Renderer r in renderers)
        {
            if (!r || r.transform.root.name == "Procedural Cloud Layer" || r.transform.root.name == RootName) continue;
            if (!hasBounds) { estate = r.bounds; hasBounds = true; }
            else estate.Encapsulate(r.bounds);
        }
        if (!hasBounds) return;
        var root = new GameObject(RootName);
        root.AddComponent<TajMahalBirdLayer>().Build(estate);
    }

    void Build(Bounds estate)
    {
        center = estate.center;
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Unlit/Color");
        if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) { Debug.LogWarning("Birds skipped: no compatible shader found."); return; }
        birdMaterial = new Material(shader) { name = "Bird Silhouette" };
        Color color = new Color(.16f,.18f,.20f,1f);
        if (birdMaterial.HasProperty("_BaseColor")) birdMaterial.SetColor("_BaseColor", color);
        if (birdMaterial.HasProperty("_Color")) birdMaterial.SetColor("_Color", color);
        // The wings are thin silhouette meshes, so render both sides.
        if (birdMaterial.HasProperty("_Cull")) birdMaterial.SetFloat("_Cull", 0);

        TajMahalCameraController cameraController = FindFirstObjectByType<TajMahalCameraController>();
        float groundY = cameraController ? cameraController.walkableGroundY : 0f;
        // Keep the flock within the normal play view instead of high above the camera's field of view.
        float baseAltitude = groundY + 20f;
        var random = new System.Random(48137);
        Mesh wingMesh = CreateWingMesh();
        for (int i = 0; i < BirdCount; i++)
        {
            var birdRoot = new GameObject("Bird " + (i + 1));
            birdRoot.transform.SetParent(transform, false);
            float scale = 2.5f + (float)random.NextDouble() * .8f;
            birdRoot.transform.localScale = Vector3.one * scale;

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            body.transform.SetParent(birdRoot.transform, false);
            body.transform.localScale = new Vector3(.20f,.13f,.44f);
            SetSilhouette(body.GetComponent<Renderer>());
            Object.Destroy(body.GetComponent<Collider>());

            Transform left = CreateWing(birdRoot.transform, wingMesh, "Left Wing", -1f);
            Transform right = CreateWing(birdRoot.transform, wingMesh, "Right Wing", 1f);
            birds.Add(new Bird {
                body = birdRoot.transform, leftWing = left, rightWing = right,
                phase = (float)random.NextDouble() * Mathf.PI * 2f,
                speed = .045f + (float)random.NextDouble() * .025f,
                radiusX = Mathf.Max(14f, estate.extents.x * (.13f + (float)random.NextDouble() * .06f)),
                radiusZ = Mathf.Max(12f, estate.extents.z * (.15f + (float)random.NextDouble() * .07f)),
                altitude = baseAltitude + (float)random.NextDouble() * 7f,
                scale = scale
            });
        }
        UpdateFlight(0);
        Debug.Log("Bird layer ready: 10 birds in the play area.");
    }

    Transform CreateWing(Transform parent, Mesh mesh, string name, float side)
    {
        var wing = new GameObject(name);
        wing.transform.SetParent(parent, false);
        wing.transform.localPosition = new Vector3(.09f * side, 0, -.01f);
        wing.transform.localScale = new Vector3(side, 1, 1);
        var filter = wing.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        var renderer = wing.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = birdMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return wing.transform;
    }

    void SetSilhouette(Renderer renderer)
    {
        renderer.sharedMaterial = birdMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void Update()
    {
        UpdateFlight(Time.time);
    }

    void UpdateFlight(float time)
    {
        foreach (Bird bird in birds)
        {
            float angle = bird.phase + time * bird.speed;
            Vector3 position = center + new Vector3(Mathf.Cos(angle) * bird.radiusX,
                bird.altitude + Mathf.Sin(angle * 1.7f) * 1.2f,
                Mathf.Sin(angle) * bird.radiusZ);
            bird.body.position = position;
            bird.body.rotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(angle) * bird.radiusX, .015f, Mathf.Cos(angle) * bird.radiusZ).normalized, Vector3.up);
            float flap = Mathf.Sin(time * 7f + bird.phase) * 38f;
            bird.leftWing.localRotation = Quaternion.Euler(0, 0, -flap);
            bird.rightWing.localRotation = Quaternion.Euler(0, 0, flap);
        }
    }

    static Mesh CreateWingMesh()
    {
        // An elongated, tapered wing silhouette with a slight swept-back trailing edge.
        var mesh = new Mesh { name = "Bird Wing Silhouette" };
        mesh.vertices = new[] {
            Vector3.zero,
            new Vector3(.36f, .012f, -.12f),
            new Vector3(.76f, .018f, -.22f),
            new Vector3(1.16f, .01f, -.16f),
            new Vector3(1.42f, 0, .02f),
            new Vector3(1.08f, -.008f, .10f),
            new Vector3(.63f, -.012f, .06f)
        };
        mesh.triangles = new[] { 0,1,6, 1,2,6, 2,5,6, 2,3,5, 3,4,5 };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }
}
