using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class TajMarbleAssetAssignment
{
    const string BuildingTexturePath = "Assets/Aquaset/Marble Materials/Default_marble_tile_1 (1).png";
    const string CourtyardTexturePath = "Assets/Aquaset/Marble Materials/Default_marble_tile_2.png";
    const string BuildingMaterialPath = "Assets/Materials/TajBuildingMarble_Asset.mat";
    const string CourtyardMaterialPath = "Assets/Materials/TajCourtyardMarble_Asset.mat";

    [MenuItem("Taj Mahal/Aplicar mármol Marble Design Materials")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Detén Play antes de aplicar los mármoles.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abre TajMahal.unity antes de aplicar los mármoles.");
            return;
        }

        Texture2D buildingTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(BuildingTexturePath);
        Texture2D courtyardTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(CourtyardTexturePath);
        if (!buildingTexture || !courtyardTexture)
        {
            Debug.LogError("No se encontraron las dos texturas importadas de Marble Design Materials.");
            return;
        }

        Material buildingMaterial = CreateUrpMaterial(BuildingMaterialPath, "TajBuildingMarble_Asset", buildingTexture, new Vector2(1.5f, 1.5f), .24f);
        Material courtyardMaterial = CreateUrpMaterial(CourtyardMaterialPath, "TajCourtyardMarble_Asset", courtyardTexture, new Vector2(2f, 2f), .22f);
        if (!buildingMaterial || !courtyardMaterial) return;

        // The imported Taj Mahal shell has no interior wall faces. Render the
        // marble shell from both sides so it does not disappear when explored.
        buildingMaterial.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        buildingMaterial.doubleSidedGI = true;
        EditorUtility.SetDirty(buildingMaterial);

        GameObject modelRoot = GameObject.Find("Taj Mahal and Charbagh | static environment");
        if (!modelRoot)
        {
            Debug.LogError("No se encontró el modelo Taj Mahal en la escena activa.");
            return;
        }

        Renderer[] modelRenderers = modelRoot.GetComponentsInChildren<Renderer>(true);
        Bounds modelBounds = modelRenderers.Length > 0 ? modelRenderers[0].bounds : new Bounds();
        foreach (Renderer renderer in modelRenderers)
            if (renderer) modelBounds.Encapsulate(renderer.bounds);

        int buildingCount = 0;
        int courtyardCount = 0;
        foreach (Renderer renderer in modelRenderers)
        {
            if (!renderer) continue;
            string name = renderer.gameObject.name.ToLowerInvariant().Replace('_', ' ');
            bool landscapeOrWater = name.Contains("garden") || name.Contains("hedge") || name.Contains("cypress") ||
                name.Contains("lawn") || name.Contains("ground") || name.Contains("pool") || name.Contains("fountain") ||
                name.Contains("water") || name.Contains("coping") || name.Contains("promenade") || name.Contains("path");

            if (renderer.gameObject.name == "Taj Mahal | component 01")
            {
                SetAllMaterials(renderer, courtyardMaterial);
                courtyardCount++;
                continue;
            }

            float relativeHeight = (renderer.bounds.center.y - modelBounds.min.y) / Mathf.Max(modelBounds.size.y, .01f);
            if (!landscapeOrWater && relativeHeight > .23f)
            {
                SetAllMaterials(renderer, buildingMaterial);
                buildingCount++;
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Mármoles aplicados desde Marble Design Materials: edificio={buildingCount} superficies, patio={courtyardCount} superficies.");
    }

    [MenuItem("Taj Mahal/Aplicar mármol claro al piso blanco")]
    public static void ApplyLightMarbleToWhiteFloor()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Detén Play antes de cambiar el piso.");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        GameObject modelRoot = GameObject.Find("Taj Mahal and Charbagh | static environment");
        if (!scene.IsValid() || !scene.isLoaded || !modelRoot)
        {
            Debug.LogError("Abre TajMahal.unity para aplicar el mármol al piso.");
            return;
        }

        // This is the exterior courtyard slab; leave the building, pool, and water alone.
        Renderer floor = null;
        foreach (Renderer renderer in modelRoot.GetComponentsInChildren<Renderer>(true))
            if (renderer && renderer.gameObject.name == "Taj Mahal | component 01")
            { floor = renderer; break; }

        Texture2D courtyardTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(CourtyardTexturePath);
        Shader floorShader = Shader.Find("Universal Render Pipeline/Lit");
        if (!floor || !courtyardTexture || !floorShader)
        {
            Debug.LogError("No se encontró el piso exterior o el shader de mármol claro.");
            return;
        }

        const string path = "Assets/Materials/TajFloorLightMarble.mat";
        Material lightMarble = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!lightMarble)
        {
            lightMarble = new Material(floorShader) { name = "TajFloorLightMarble" };
            AssetDatabase.CreateAsset(lightMarble, path);
        }
        lightMarble.shader = floorShader;
        lightMarble.SetTexture("_BaseMap", courtyardTexture);
        lightMarble.SetTextureScale("_BaseMap", Vector2.one);
        lightMarble.SetColor("_BaseColor", Color.white);
        lightMarble.SetFloat("_Metallic", 0f);
        lightMarble.SetFloat("_Smoothness", .24f);
        EditorUtility.SetDirty(lightMarble);

        // This imported slab has unreliable UV scale; generate a planar UV set from its
        // world position so the marble asset cannot collapse into a flat white color.
        MeshFilter meshFilter = floor.GetComponent<MeshFilter>();
        if (!meshFilter || !meshFilter.sharedMesh)
        {
            Debug.LogError("No se encontró la malla del piso para mapear el mármol.");
            return;
        }
        ApplyPlanarMarbleUV(meshFilter, "TajCourtyardFloor_MarbleUV");
        SetAllMaterials(floor, lightMarble);
        int courtyardPieces = 0;
        foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!renderer || !renderer.gameObject.name.StartsWith("Garden | paved courtyard")) continue;
            MeshFilter pavedMesh = renderer.GetComponent<MeshFilter>();
            if (pavedMesh) ApplyPlanarMarbleUV(pavedMesh, "CourtyardMarbleUV_" + renderer.gameObject.GetInstanceID());
            SetAllMaterials(renderer, lightMarble);
            courtyardPieces++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Mármol claro aplicado al piso exterior y a {courtyardPieces} tramos de pavimento; Taj Mahal y piscinas sin cambios.");
    }

    static Material CreateUrpMaterial(string path, string name, Texture2D texture, Vector2 tiling, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader)
        {
            Debug.LogError("No se encontró el shader URP/Lit para crear el mármol.");
            return null;
        }

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(material, path);
        }
        material.shader = shader;
        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", smoothness);
        material.SetTextureScale("_BaseMap", tiling);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void SetAllMaterials(Renderer renderer, Material material)
    {
        Material[] materials = renderer.sharedMaterials;
        for (int i = 0; i < materials.Length; i++) materials[i] = material;
        renderer.sharedMaterials = materials;
        EditorUtility.SetDirty(renderer);
    }

    static void ApplyPlanarMarbleUV(MeshFilter meshFilter, string meshName)
    {
        Mesh source = meshFilter.sharedMesh;
        if (!source) return;
        Mesh mappedMesh = Object.Instantiate(source);
        mappedMesh.name = meshName;
        Vector3[] vertices = mappedMesh.vertices;
        Vector2[] uv = new Vector2[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 world = meshFilter.transform.TransformPoint(vertices[i]);
            uv[i] = new Vector2(world.x * .1f, world.z * .1f);
        }
        mappedMesh.uv = uv;
        string safeName = meshName.Replace('|', '_').Replace('/', '_').Replace(' ', '_');
        string path = "Assets/Meshes/" + safeName + ".asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing)
        {
            EditorUtility.CopySerialized(mappedMesh, existing);
            Object.DestroyImmediate(mappedMesh);
            meshFilter.sharedMesh = existing;
        }
        else
        {
            AssetDatabase.CreateAsset(mappedMesh, path);
            meshFilter.sharedMesh = mappedMesh;
        }
        EditorUtility.SetDirty(meshFilter);
    }
}
