using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class TajMahalTreeRealism
{
    const string PrefabPath = "Assets/Prefabs/Cypress_LOD.prefab";
    const string MaterialFolder = "Assets/Materials";
    static readonly Vector2[] CanopyProfile =
    {
        new(0.00f, .26f), new(.07f, .55f), new(.12f, .52f), new(.18f, .67f),
        new(.24f, .59f), new(.32f, .68f), new(.38f, .56f), new(.47f, .63f),
        new(.53f, .49f), new(.62f, .52f), new(.68f, .39f), new(.77f, .42f),
        new(.84f, .29f), new(.92f, .17f), new(.97f, .08f), new(1.00f, .008f)
    };
    static readonly Vector2[] TrunkProfile =
    {
        new(0f, .90f), new(.08f, 1f), new(.24f, .87f), new(.52f, .72f), new(.82f, .60f), new(1f, .54f)
    };

    [MenuItem("Taj Mahal/Mejorar árboles con los assets 4K")]
    public static void Improve()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Detén Play antes de mejorar los árboles.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abre TajMahal.unity antes de mejorar los árboles.");
            return;
        }

        Material leaves = ApplyAssetMaps(
            MaterialFolder + "/CypressLeaves.mat",
            "Assets/Shaded Spectrum/Free Realistic Outdoor Materials/Materials/WildGrass.mat",
            new Color(.95f, .98f, .86f, 1f), new Vector2(2.5f, 2.5f), .16f);
        Material bark = ApplyAssetMaps(
            MaterialFolder + "/CypressBark.mat",
            "Assets/Shaded Spectrum/Free Realistic Outdoor Materials/Materials/WoodBark.mat",
            new Color(.53f, .46f, .37f, 1f), new Vector2(1f, 1f), .32f);

        Mesh trunk = UpdateMesh("Assets/Meshes/CypressTrunk.asset", "CypressTrunk", 16, 4.3f, .19f, TrunkProfile, 2);
        Mesh high = UpdateMesh("Assets/Meshes/CypressCrownHigh.asset", "CypressCrownHigh", 32, 7.3f, 1.42f, CanopyProfile, 4);
        Mesh middle = UpdateMesh("Assets/Meshes/CypressCrownMid.asset", "CypressCrownMid", 24, 5.8f, 1.20f, CanopyProfile, 8);
        Mesh low = UpdateMesh("Assets/Meshes/CypressCrownLow.asset", "CypressCrownLow", 20, 4.1f, .94f, CanopyProfile, 12);
        Mesh distant = UpdateMesh("Assets/Meshes/CypressCrownLOD1.asset", "CypressCrownLOD1", 12, 7.3f, 1.42f, CanopyProfile, 16);
        if (!trunk || !high || !middle || !low || !distant)
        {
            Debug.LogError("No se encontraron los meshes de ciprés generados por el proyecto.");
            return;
        }

        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        if (!prefabRoot)
        {
            Debug.LogError("No se encontró el prefab Cypress_LOD.");
            return;
        }

        SetMesh(prefabRoot.transform, "Trunk", trunk, Vector3.zero);
        SetMesh(prefabRoot.transform, "Crown high", high, Vector3.up * 1.35f);
        SetMesh(prefabRoot.transform, "Crown middle", middle, Vector3.up * 1.25f);
        SetMesh(prefabRoot.transform, "Crown upper", low, Vector3.up * 1.20f);
        SetMesh(prefabRoot.transform, "Crown | simplified LOD", distant, Vector3.up * 1.35f);

        foreach (Renderer renderer in prefabRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer) continue;
            if (renderer.gameObject.name.Contains("Crown") && leaves) renderer.sharedMaterial = leaves;
            if (renderer.gameObject.name == "Trunk" && bark) renderer.sharedMaterial = bark;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            // Avoid stacking the dense asset AO map with deep real-time shade on leaves.
            renderer.receiveShadows = !renderer.gameObject.name.Contains("Crown");
        }
        LODGroup lod = prefabRoot.GetComponent<LODGroup>();
        if (lod) lod.RecalculateBounds();
        PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
        PrefabUtility.UnloadPrefabContents(prefabRoot);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Cipreses actualizados: siluetas ramificadas en sus niveles de detalle, con mapas de albedo, normales y oclusión del asset 4K Outdoor Materials.");
    }

    static Material ApplyAssetMaps(string targetPath, string sourcePath, Color tint, Vector2 tiling, float bumpScale)
    {
        Material target = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
        Material source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        if (!target || !source) return target;
        Texture albedo = source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : source.GetTexture("_BaseMap");
        Texture normal = source.HasProperty("_BumpMap") ? source.GetTexture("_BumpMap") : null;
        Texture ao = source.HasProperty("_OcclusionMap") ? source.GetTexture("_OcclusionMap") : null;
        if (albedo)
        {
            target.SetTexture("_BaseMap", albedo);
            target.SetTextureScale("_BaseMap", tiling);
        }
        if (normal)
        {
            target.SetTexture("_BumpMap", normal);
            target.EnableKeyword("_NORMALMAP");
            target.SetFloat("_BumpScale", bumpScale);
        }
        if (ao)
        {
            target.SetTexture("_OcclusionMap", ao);
            target.EnableKeyword("_OCCLUSIONMAP");
            target.SetFloat("_OcclusionStrength", .28f);
        }
        target.SetColor("_BaseColor", tint);
        target.SetFloat("_Metallic", 0f);
        target.SetFloat("_Smoothness", .16f);
        EditorUtility.SetDirty(target);
        return target;
    }

    static Mesh UpdateMesh(string path, string name, int segments, float height, float radius, Vector2[] profile, int seed)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh) return null;
        int rings = profile.Length;
        var vertices = new Vector3[rings * segments + 2];
        var uvs = new Vector2[vertices.Length];
        var triangles = new int[(rings - 1) * segments * 6 + segments * 6];
        for (int ring = 0; ring < rings; ring++)
        {
            float y = profile[ring].x * height;
            float ringRadius = profile[ring].y * radius;
            for (int side = 0; side < segments; side++)
            {
                float angle = Mathf.PI * 2f * side / segments;
                float organic = 1f + .035f * Mathf.Sin(angle * 3f + seed) + .018f * Mathf.Sin(angle * 7f + seed * .7f);
                vertices[ring * segments + side] = new Vector3(Mathf.Cos(angle) * ringRadius * organic, y,
                    Mathf.Sin(angle) * ringRadius * organic);
                // Wrap the supplied 4K surface map around the trunk/canopy instead of
                // leaving the procedural mesh with Unity's default (empty) UV channel.
                uvs[ring * segments + side] = new Vector2((float)side / segments * 4f, profile[ring].x);
            }
        }

        int bottomCenter = rings * segments;
        int topCenter = bottomCenter + 1;
        vertices[bottomCenter] = Vector3.zero;
        vertices[topCenter] = Vector3.up * height;
        uvs[bottomCenter] = new Vector2(.5f, 0f);
        uvs[topCenter] = new Vector2(.5f, 1f);
        int t = 0;
        for (int ring = 0; ring < rings - 1; ring++)
        {
            int lower = ring * segments;
            int upper = (ring + 1) * segments;
            for (int side = 0; side < segments; side++)
            {
                int next = (side + 1) % segments;
                // Winding must face outward. The previous order pointed normals inward,
                // so back-face culling made the asset foliage look like black wedges.
                triangles[t++] = lower + side; triangles[t++] = upper + side; triangles[t++] = lower + next;
                triangles[t++] = lower + next; triangles[t++] = upper + side; triangles[t++] = upper + next;
            }
        }
        int last = (rings - 1) * segments;
        for (int side = 0; side < segments; side++)
        {
            int next = (side + 1) % segments;
            triangles[t++] = bottomCenter; triangles[t++] = side; triangles[t++] = next;
            triangles[t++] = topCenter; triangles[t++] = last + next; triangles[t++] = last + side;
        }

        mesh.Clear();
        mesh.name = name;
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        EditorUtility.SetDirty(mesh);
        return mesh;
    }

    static void SetMesh(Transform root, string childName, Mesh mesh, Vector3 position)
    {
        Transform child = root.Find(childName);
        if (!child) return;
        MeshFilter filter = child.GetComponent<MeshFilter>();
        if (filter) filter.sharedMesh = mesh;
        child.localPosition = position;
        EditorUtility.SetDirty(child.gameObject);
    }
}
