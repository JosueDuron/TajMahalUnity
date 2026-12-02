using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class TajMahalAssetSetup
{
    const string GrassSource = "Assets/Shaded Spectrum/Free Realistic Outdoor Materials/Materials/ShortGrass.mat";
    const string WaterSource = "Assets/IgniteCoders/Simple Water Shader/Resources/Water_mat_02.mat";
    const string CloudFolder = "Assets/TrueClouds/ExampleScenes/Prefabs/";
    const string BirdPrefab = "Assets/Zacxophone/Birds/URP/Prefabs/03BirdsPrefab.prefab";
    const string MaterialFolder = "Assets/Materials";

    [MenuItem("Taj Mahal/Aplicar assets importados")]
    public static void ApplyImportedAssets()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Detén Play antes de aplicar o guardar los cambios de escena.");
            return;
        }
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError("Abre TajMahal.unity antes de aplicar los assets.");
            return;
        }

        Material grass = CreateGrassMaterial();
        Material[] clouds = { CreateCloudMaterial(false), CreateCloudMaterial(true) };
        Material water = CreateCanalWaterMaterial();
        Material bird = CreateBirdMaterial();
        ApplyReferenceGround();
        ApplyGrass(grass, AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/TajReferenceGround_URP.mat"));
        UpdateExistingNatureGrass(grass);
        ApplyWater(water);
        ApplyCanalTrees(scene);
        AlignExistingCypressTrees();
        ApplyGardenPathGrid(scene, CreateGardenPathMaterial());
        CreateClouds(scene, clouds);
        CreateBirds(scene, bird);
        ApplyLightingPreview();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Escena ajustada: jardines visibles y texturizados, piedra exterior, agua azul, cipreses y nubes realistas.");
    }

    static void ApplyLightingPreview()
    {
        TajMahalLighting lighting = Object.FindFirstObjectByType<TajMahalLighting>();
        if (!lighting || lighting.presets == null || lighting.presets.Length <= (int)lighting.activePreset) return;
        TajPreset preset = lighting.presets[(int)lighting.activePreset];
        if (lighting.sun)
        {
            lighting.sun.color = preset.sunColor;
            lighting.sun.intensity = preset.sunIntensity;
            lighting.sun.transform.rotation = Quaternion.Euler(preset.sunEuler);
        }
        if (lighting.activePreset != DayPreset.Night)
        {
            Material skybox = CreateRealisticDaySkybox();
            if (skybox) lighting.daytimeSkybox = skybox;
            if (lighting.daytimeSkybox) RenderSettings.skybox = lighting.daytimeSkybox;
        }
        if (lighting.nightSkybox && lighting.activePreset == DayPreset.Night) RenderSettings.skybox = lighting.nightSkybox;
        Camera mainCamera = Camera.main;
        if (mainCamera) mainCamera.clearFlags = CameraClearFlags.Skybox;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = preset.sky;
        RenderSettings.ambientEquatorColor = preset.equator;
        RenderSettings.ambientGroundColor = preset.ground;
        RenderSettings.fogColor = preset.fog;
        EditorUtility.SetDirty(lighting);
    }

    static Material CreateRealisticDaySkybox()
    {
        const string output = MaterialFolder + "/TajRealisticDaySkybox.mat";
        Shader shader = Shader.Find("TajMahal/DaySkybox");
        if (!shader) return AssetDatabase.LoadAssetAtPath<Material>(output);
        Material skybox = AssetDatabase.LoadAssetAtPath<Material>(output);
        if (!skybox)
        {
            skybox = new Material(shader) { name = "TajRealisticDaySkybox" };
            AssetDatabase.CreateAsset(skybox, output);
        }
        skybox.shader = shader;
        skybox.SetColor("_HorizonColor", new Color(.72f, .85f, .94f, 1f));
        skybox.SetColor("_ZenithColor", new Color(.28f, .55f, .84f, 1f));
        skybox.SetColor("_GroundColor", new Color(.53f, .67f, .80f, 1f));
        EditorUtility.SetDirty(skybox);
        return skybox;
    }

    static Material CreateGrassMaterial()
    {
        const string output = MaterialFolder + "/TajGrass_4K_URP.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(output);
        Material source = AssetDatabase.LoadAssetAtPath<Material>(GrassSource);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!source || !shader) { Debug.LogError("No se encontró el césped o el shader URP/Lit."); return existing; }
        var result = existing ? existing : new Material(shader) { name = "TajGrass_4K_URP" };
        Texture albedo = source.GetTexture("_MainTex");
        Texture normal = source.GetTexture("_BumpMap");
        Texture ao = source.GetTexture("_OcclusionMap");
        if (albedo) result.SetTexture("_BaseMap", albedo);
        if (normal) { result.SetTexture("_BumpMap", normal); result.EnableKeyword("_NORMALMAP"); }
        if (ao) result.SetTexture("_OcclusionMap", ao);
        result.SetColor("_BaseColor", new Color(.76f, .88f, .68f, 1f));
        result.SetFloat("_Metallic", 0f);
        result.SetFloat("_Smoothness", .18f);
        if (albedo) result.SetTextureScale("_BaseMap", new Vector2(18, 18));
        if (!existing) AssetDatabase.CreateAsset(result, output);
        else EditorUtility.SetDirty(result);
        return result;
    }

    static Material CreateCloudMaterial(bool alternate)
    {
        string output = MaterialFolder + (alternate ? "/TajPhotographicCloud_B.mat" : "/TajPhotographicCloud_A.mat");
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(output);
        Shader shader = Shader.Find("TajMahal/PhotographicCloud");
        if (!shader) { Debug.LogError("No se encontró el shader para nubes fotográficas."); return existing; }
        Texture texture = AssetDatabase.LoadAssetAtPath<Texture>(alternate ? "Assets/Textures/TajCloud_CumulusB.png" : "Assets/Textures/TajCloud_CumulusA.png");
        if (!existing)
        {
            existing = new Material(shader) { name = alternate ? "TajPhotographicCloud_B" : "TajPhotographicCloud_A" };
            AssetDatabase.CreateAsset(existing, output);
        }
        existing.shader = shader;
        if (texture) existing.SetTexture("_BaseMap", texture);
        existing.SetColor("_Tint", new Color(1f, 1f, 1f, .84f));
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static Material CreateBlueWaterMaterial()
    {
        const string output = MaterialFolder + "/TajWater_AssetBlue.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(output);
        Material source = AssetDatabase.LoadAssetAtPath<Material>(WaterSource);
        if (!source) return null;
        if (!existing)
        {
            existing = new Material(source) { name = "TajWater_AssetBlue" };
            AssetDatabase.CreateAsset(existing, output);
        }
        // The package's default shallow tint is teal-green. Keep both graph colors blue.
        if (existing.HasProperty("Color_36218622185947c6a5ae36366d8e21d8"))
            existing.SetColor("Color_36218622185947c6a5ae36366d8e21d8", new Color(0f, .025f, 1f, .96f));
        if (existing.HasProperty("Color_93e06cd551a5449091bcde90b46765a0"))
            existing.SetColor("Color_93e06cd551a5449091bcde90b46765a0", new Color(0f, .08f, 1f, .28f));
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static Material CreateCanalWaterMaterial()
    {
        const string output = MaterialFolder + "/TajCanalBlueWater.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(output);
        Shader shader = Shader.Find("TajMahal/CanalBlueWater");
        if (!shader) { Debug.LogError("No se encontró el shader de agua azul."); return existing; }
        Texture pattern = AssetDatabase.LoadAssetAtPath<Texture>("Assets/IgniteCoders/Simple Water Shader/Resources/WaterSurface_single.tif");
        if (!existing)
        {
            existing = new Material(shader) { name = "TajCanalBlueWater" };
            AssetDatabase.CreateAsset(existing, output);
        }
        existing.shader = shader;
        existing.SetColor("_DeepColor", new Color(.005f, .055f, .62f, 1f));
        existing.SetColor("_ShallowColor", new Color(.015f, .24f, .96f, 1f));
        if (pattern) existing.SetTexture("_WaterPattern", pattern);
        existing.SetFloat("_PatternTiling", 5f);
        existing.SetFloat("_WaveSpeed", .04f);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static Material CreateBirdMaterial()
    {
        const string output = MaterialFolder + "/TajBird_Silhouette.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(output);
        if (existing) return existing;
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) return null;
        var result = new Material(shader) { name = "TajBird_Silhouette" };
        result.SetColor("_BaseColor", new Color(.12f, .115f, .105f, 1f));
        if (result.HasProperty("_Color")) result.SetColor("_Color", new Color(.12f, .115f, .105f, 1f));
        AssetDatabase.CreateAsset(result, output);
        return result;
    }

    static void ApplyGrass(Material grass, Material stone)
    {
        if (!grass) return;
        foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (renderer && (renderer.name == "Garden | poolside lawn" || renderer.name == "Garden | poolside lawn.001")) renderer.sharedMaterial = grass;
    }

    static void ApplyReferenceGround()
    {
        const string sourcePath = "Assets/Shaded Spectrum/Free Realistic Outdoor Materials/Materials/RoughStone.mat";
        const string outputPath = MaterialFolder + "/TajReferenceGround_URP.mat";
        Material source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!source || !shader) { Debug.LogWarning("No se encontró la textura RoughStone para el piso exterior."); return; }
        Material ground = AssetDatabase.LoadAssetAtPath<Material>(outputPath);
        if (!ground)
        {
            ground = new Material(shader) { name = "TajReferenceGround_URP" };
            AssetDatabase.CreateAsset(ground, outputPath);
        }
        Texture albedo = source.GetTexture("_MainTex");
        Texture normal = source.GetTexture("_BumpMap");
        Texture ao = source.GetTexture("_OcclusionMap");
        if (albedo) ground.SetTexture("_BaseMap", albedo);
        if (normal) { ground.SetTexture("_BumpMap", normal); ground.EnableKeyword("_NORMALMAP"); }
        if (ao) ground.SetTexture("_OcclusionMap", ao);
        ground.SetColor("_BaseColor", new Color(.90f, .72f, .57f, 1f));
        ground.SetFloat("_Metallic", 0f);
        ground.SetFloat("_Smoothness", .12f);
        if (albedo) ground.SetTextureScale("_BaseMap", new Vector2(28, 12));
        EditorUtility.SetDirty(ground);

        GameObject previousGround = GameObject.Find("Taj Reference Ground | tiled stone");
        if (previousGround) Object.DestroyImmediate(previousGround);
        Bounds estate = GetEstateBounds();
        float groundY = estate.min.y + .02f;
        foreach (string lawnName in new[] { "Garden | poolside lawn", "Garden | poolside lawn.001" })
        {
            GameObject lawn = GameObject.Find(lawnName);
            Renderer lawnRenderer = lawn ? lawn.GetComponent<Renderer>() : null;
            if (lawnRenderer) { groundY = lawnRenderer.bounds.min.y - .05f; break; }
        }
        GameObject underlay = GameObject.CreatePrimitive(PrimitiveType.Plane);
        underlay.name = "Taj Reference Ground | tiled stone";
        underlay.transform.position = new Vector3(estate.center.x, groundY, estate.center.z);
        underlay.transform.localScale = new Vector3((estate.size.x + 36f) / 10f, 1f, (estate.size.z + 36f) / 10f);
        Collider groundCollider = underlay.GetComponent<Collider>();
        if (groundCollider) Object.DestroyImmediate(groundCollider);
        Renderer underlayRenderer = underlay.GetComponent<Renderer>();
        underlayRenderer.sharedMaterial = ground;
        underlayRenderer.shadowCastingMode = ShadowCastingMode.Off;
        underlayRenderer.receiveShadows = false;
        GameObjectUtility.SetStaticEditorFlags(underlay, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);

        foreach (string name in new[] { "Nature | north lawn", "Nature | south lawn", "Nature | east lawn", "Nature | west lawn" })
        {
            GameObject apron = GameObject.Find(name);
            if (apron) Object.DestroyImmediate(apron);
        }

        int applied = 0;
        foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!renderer || renderer.name != "Taj Mahal | component 01") continue;
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = ground;
            renderer.sharedMaterials = materials;
            applied++;
        }
        if (applied == 0) Debug.LogWarning("No se encontró la superficie exterior principal para aplicar piedra.");
    }

    static void UpdateExistingNatureGrass(Material grass)
    {
        if (!grass) return;
        Material existing = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/TajNatureGrass.mat");
        if (!existing) return;
        Texture albedo = grass.GetTexture("_BaseMap");
        Texture normal = grass.GetTexture("_BumpMap");
        Texture ao = grass.GetTexture("_OcclusionMap");
        if (albedo) { existing.SetTexture("_BaseMap", albedo); existing.SetTextureScale("_BaseMap", new Vector2(12, 12)); }
        if (normal) { existing.SetTexture("_BumpMap", normal); existing.EnableKeyword("_NORMALMAP"); }
        if (ao) existing.SetTexture("_OcclusionMap", ao);
        existing.SetFloat("_Metallic", 0f);
        existing.SetFloat("_Smoothness", .18f);
        EditorUtility.SetDirty(existing);
    }

    static void ApplyWater(Material water)
    {
        if (!water) { Debug.LogError("No se encontró Water_mat_01 del paquete Simple Water Shader."); return; }
        TajPlanarReflection reflection = Object.FindFirstObjectByType<TajPlanarReflection>();
        if (!reflection || !reflection.waterRenderer)
        {
            Debug.LogError("No se encontró la malla de agua central de la escena.");
            return;
        }
        reflection.waterRenderer.sharedMaterial = water;
        // The original reflection component swaps the material shader at runtime; the imported
        // Shader Graph water supplies its own surface animation and must stay assigned.
        reflection.enabled = false;

        int squarePools = 0;
        foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!renderer || (renderer.name != "Garden | square pool water" && renderer.name != "Garden | square pool water.001")) continue;
            renderer.sharedMaterial = water;
            squarePools++;
        }
        if (squarePools != 2) Debug.LogWarning("Se encontraron " + squarePools + " de las dos superficies cuadradas de agua.");
    }

    static void ApplyCanalTrees(Scene scene)
    {
        const string prefabPath = "Assets/Prefabs/Cypress_LOD.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Renderer canal = null;
        foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (renderer && renderer.name == "Pool | reflective water plane") { canal = renderer; break; }
        if (!prefab || !canal)
        {
            Debug.LogWarning("No se encontró el ciprés del proyecto o el canal central para alinear los árboles.");
            return;
        }

        GameObject previous = GameObject.Find("Canal Cypress Rows");
        if (previous) Object.DestroyImmediate(previous);
        var root = new GameObject("Canal Cypress Rows");
        SceneManager.MoveGameObjectToScene(root, scene);

        Bounds waterBounds = canal.bounds;
        float groundY = waterBounds.min.y - .04f;
        foreach (string lawnName in new[] { "Garden | poolside lawn", "Garden | poolside lawn.001" })
        {
            GameObject lawn = GameObject.Find(lawnName);
            Renderer lawnRenderer = lawn ? lawn.GetComponent<Renderer>() : null;
            if (lawnRenderer) { groundY = lawnRenderer.bounds.max.y + .02f; break; }
        }

        const int treesPerSide = 12;
        float firstZ = waterBounds.min.z + 8f;
        float lastZ = waterBounds.max.z - 8f;
        float sideOffset = waterBounds.extents.x + 7f;
        int index = 0;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < treesPerSide; i++)
            {
                float t = treesPerSide == 1 ? .5f : i / (float)(treesPerSide - 1);
                Vector3 position = new Vector3(waterBounds.center.x + side * sideOffset, groundY, Mathf.Lerp(firstZ, lastZ, t));
                GameObject tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                tree.name = $"Cypress | canal {(side < 0 ? "left" : "right")} {i + 1:00}";
                tree.transform.SetParent(root.transform, true);
                tree.transform.position = position;
                tree.transform.localScale = Vector3.one * (1.35f + (index++ % 3) * .10f);
                AlignTreeBottomToGround(tree, groundY - .08f);
                GameObjectUtility.SetStaticEditorFlags(tree, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
            }
        }
    }

    static void AlignTreeBottomToGround(GameObject tree, float groundY)
    {
        if (!tree) return;
        Renderer[] renderers = tree.GetComponentsInChildren<Renderer>(true);
        bool found = false;
        Bounds bounds = new Bounds();
        foreach (Renderer renderer in renderers)
        {
            if (!renderer || !renderer.enabled) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        if (found) tree.transform.position += Vector3.up * (groundY - bounds.min.y);
        foreach (Renderer renderer in renderers)
        {
            if (!renderer || !renderer.enabled) continue;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows = true;
        }
    }

    static void AlignExistingCypressTrees()
    {
        float groundY = float.NaN;
        foreach (string lawnName in new[] { "Garden | poolside lawn", "Garden | poolside lawn.001" })
        {
            GameObject lawn = GameObject.Find(lawnName);
            Renderer lawnRenderer = lawn ? lawn.GetComponent<Renderer>() : null;
            if (lawnRenderer) { groundY = lawnRenderer.bounds.max.y + .035f; break; }
        }
        if (float.IsNaN(groundY)) return;
        int aligned = 0;
        foreach (Transform item in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (!item || !item.name.StartsWith("Cypress | perimeter")) continue;
            AlignTreeBottomToGround(item.gameObject, groundY - .08f);
            aligned++;
        }
        if (aligned > 0) Debug.Log("Cipreses perimetrales asentados al nivel del césped: " + aligned + ".");
    }

    static void ApplyGardenPathGrid(Scene scene, Material stone)
    {
        GameObject previous = GameObject.Find("Garden Paths | reference grid");
        if (previous) Object.DestroyImmediate(previous);
        if (!stone) return;
        var root = new GameObject("Garden Paths | reference grid");
        SceneManager.MoveGameObjectToScene(root, scene);
        string[] lawnNames = { "Garden | poolside lawn", "Garden | poolside lawn.001" };
        int gardenCount = 0;
        foreach (string lawnName in lawnNames)
        {
            GameObject lawn = GameObject.Find(lawnName);
            Renderer lawnRenderer = lawn ? lawn.GetComponent<Renderer>() : null;
            if (!lawnRenderer) continue;
            Bounds b = lawnRenderer.bounds;
            float pathWidth = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) * .055f, 2.5f, 4.2f);
            float y = b.max.y + .035f;
            for (int column = 1; column <= 2; column++)
            {
                float x = b.min.x + b.size.x * column / 3f;
                AddGardenPath(root.transform, $"{lawnName} | longitudinal {column}", new Vector3(pathWidth, 0, b.size.z), new Vector3(x, y, b.center.z), stone);
            }
            for (int row = 1; row <= 3; row++)
            {
                float z = b.min.z + b.size.z * row / 4f;
                AddGardenPath(root.transform, $"{lawnName} | cross path {row}", new Vector3(b.size.x, 0, pathWidth), new Vector3(b.center.x, y, z), stone);
            }
            gardenCount++;
        }
        if (gardenCount != 2) Debug.LogWarning("Se aplicó la cuadrícula a " + gardenCount + " de los dos jardines laterales.");
    }

    static void AddGardenPath(Transform root, string name, Vector3 size, Vector3 position, Material stone)
    {
        GameObject path = GameObject.CreatePrimitive(PrimitiveType.Plane);
        path.name = name;
        path.transform.SetParent(root, true);
        path.transform.position = position;
        path.transform.localScale = new Vector3(size.x / 10f, 1f, size.z / 10f);
        Collider pathCollider = path.GetComponent<Collider>();
        if (pathCollider) Object.DestroyImmediate(pathCollider);
        Renderer renderer = path.GetComponent<Renderer>();
        renderer.sharedMaterial = stone;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        GameObjectUtility.SetStaticEditorFlags(path, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
    }

    static Material CreateGardenPathMaterial()
    {
        const string sourcePath = "Assets/Shaded Spectrum/Free Realistic Outdoor Materials/Materials/SmoothStone.mat";
        const string outputPath = MaterialFolder + "/TajGardenPath_URP.mat";
        Material source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!source || !shader) { Debug.LogWarning("No se encontró la piedra lisa para los caminos del jardín."); return AssetDatabase.LoadAssetAtPath<Material>(outputPath); }
        Material path = AssetDatabase.LoadAssetAtPath<Material>(outputPath);
        if (!path) { path = new Material(shader) { name = "TajGardenPath_URP" }; AssetDatabase.CreateAsset(path, outputPath); }
        Texture albedo = source.GetTexture("_MainTex");
        Texture normal = source.GetTexture("_BumpMap");
        Texture ao = source.GetTexture("_OcclusionMap");
        if (albedo) path.SetTexture("_BaseMap", albedo);
        if (normal) { path.SetTexture("_BumpMap", normal); path.EnableKeyword("_NORMALMAP"); }
        if (ao) path.SetTexture("_OcclusionMap", ao);
        path.SetColor("_BaseColor", new Color(.88f, .62f, .49f, 1f));
        path.SetFloat("_Metallic", 0f);
        path.SetFloat("_Smoothness", .18f);
        if (albedo) path.SetTextureScale("_BaseMap", new Vector2(12, 12));
        EditorUtility.SetDirty(path);
        return path;
    }

    static Bounds GetEstateBounds()
    {
        Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        bool found = false;
        Bounds bounds = new Bounds();
        foreach (Renderer renderer in renderers)
        {
            if (!renderer || renderer.transform.root.name == "Imported Asset Clouds" ||
                renderer.transform.root.name == "Imported Asset Birds") continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        return bounds;
    }

    static void CreateClouds(Scene scene, Material[] materials)
    {
        foreach (string oldName in new[] { "Imported Asset Clouds", "Procedural Cloud Layer", "Photoreal Cloud Banks" })
        {
            GameObject previous = GameObject.Find(oldName);
            if (previous) Object.DestroyImmediate(previous);
        }
        if (materials == null || materials.Length < 2 || !materials[0] || !materials[1]) return;
        Bounds estate = GetEstateBounds();
        var root = new GameObject("Photoreal Cloud Banks");
        SceneManager.MoveGameObjectToScene(root, scene);
        Vector2[] positions = { new(-.58f,-.38f), new(-.30f,.62f), new(.48f,-.50f), new(.62f,.40f), new(-.66f,.18f), new(.14f,.68f) };
        float cloudY = estate.max.y + Mathf.Max(26f, estate.size.y * .15f);
        var cards = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Quad);
            item.name = "Cumulus Cloud " + (i + 1);
            SceneManager.MoveGameObjectToScene(item, scene);
            item.transform.SetParent(root.transform, true);
            float width = Mathf.Clamp(Mathf.Max(estate.size.x, estate.size.z) * (.115f + .012f * (i % 3)), 42f, 78f);
            item.transform.localScale = new Vector3(width, width * (.56f + .05f * (i % 2)), 1f);
            item.transform.position = new Vector3(estate.center.x + positions[i].x * estate.extents.x,
                cloudY + (i % 3) * 5.5f, estate.center.z + positions[i].y * estate.extents.z);
            Camera mainCamera = Camera.main;
            item.transform.rotation = Quaternion.LookRotation((mainCamera ? mainCamera.transform.position : estate.center) - item.transform.position, Vector3.up);
            Collider collider = item.GetComponent<Collider>();
            if (collider) Object.DestroyImmediate(collider);
            Renderer renderer = item.GetComponent<Renderer>();
            renderer.sharedMaterial = materials[i % materials.Length];
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            cards[i] = item.transform;
        }
        var controller = root.AddComponent<TajMahalPhotoClouds>();
        controller.cloudCards = cards;
        controller.cloudMaterials = materials;
    }

    static void CreateBirds(Scene scene, Material birdMaterial)
    {
        GameObject previous = GameObject.Find("Imported Asset Birds");
        if (previous) Object.DestroyImmediate(previous);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BirdPrefab);
        if (!prefab) { Debug.LogError("No se encontró el prefab URP de aves."); return; }
        Bounds estate = GetEstateBounds();
        var root = new GameObject("Imported Asset Birds");
        SceneManager.MoveGameObjectToScene(root, scene);
        float altitude = Mathf.Max(estate.center.y + estate.extents.y * .55f, estate.max.y + 7f);
        for (int i = 0; i < 3; i++)
        {
            GameObject flock = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            flock.name = "Bird flock " + (i + 1) + " | Bird asset";
            flock.transform.SetParent(root.transform, true);
            Renderer[] renderers = flock.GetComponentsInChildren<Renderer>(true);
            Bounds b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(flock.transform.position, Vector3.one);
            foreach (Renderer r in renderers) if (r)
            {
                b.Encapsulate(r.bounds);
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (birdMaterial)
                {
                    var materials = new Material[r.sharedMaterials.Length];
                    for (int m = 0; m < materials.Length; m++) materials[m] = birdMaterial;
                    r.sharedMaterials = materials;
                }
            }
            float scale = b.size.x > .01f ? 18f / b.size.x : 8f;
            flock.transform.localScale = Vector3.one * scale;
            var flight = flock.AddComponent<TajMahalImportedBirdFlight>();
            flight.center = estate.center;
            flight.radiusX = estate.extents.x * (.34f + i * .035f);
            flight.radiusZ = estate.extents.z * (.30f + i * .04f);
            flight.altitude = altitude + i * 3f;
            flight.phase = i * 2.1f;
            flight.speed = .045f + i * .009f;
            Animator animator = flock.GetComponentInChildren<Animator>();
            if (animator) animator.applyRootMotion = false;
        }
    }
}
