using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class TajMahalNatureEnhancement
{
    const string RootName = "Garden Nature | Asset flowers and butterflies";
    const string FlowerFolder = "Assets/LowPoly_Foliage/Models/Flowers/";
    const string GrassFolder = "Assets/LowPoly_Foliage/Models/Grass/";
    const string MaterialFolder = "Assets/Materials/NatureAssets";
    static readonly Dictionary<Material, Material> converted = new();

    [MenuItem("Taj Mahal/Mejorar jardines con assets de naturaleza")]
    public static void Apply()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid()) { Debug.LogError("Abre la escena del Taj Mahal antes de aplicar la vegetación."); return; }
        ConfigureButterflyAnimation();
        GameObject old = GameObject.Find(RootName);
        if (old) Object.DestroyImmediate(old);
        converted.Clear();
        EnsureFolder(MaterialFolder);
        ApplyCypressTextures();
        var root = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(root, scene);

        string[] flowerPaths = {
            FlowerFolder + "Flower_a_01.fbx", FlowerFolder + "Flower_c_01.fbx",
            FlowerFolder + "Flower_f_a_01.fbx", FlowerFolder + "Flower_g_a_01.fbx",
            FlowerFolder + "Flower_h_a_01.fbx", FlowerFolder + "Flower_i_a_01.fbx"
        };
        string[] grassPaths = {
            GrassFolder + "Grass_a_01.fbx", GrassFolder + "Grass_c_01.fbx",
            GrassFolder + "Grass_e_01.fbx", GrassFolder + "Grass_g_01.fbx"
        };
        List<GameObject> flowers = LoadModels(flowerPaths);
        List<GameObject> grasses = LoadModels(grassPaths);
        if (flowers.Count == 0 || grasses.Count == 0)
        { Object.DestroyImmediate(root); Debug.LogError("No se encontraron flores o matas del paquete Low Poly: Foliage."); return; }

        Renderer[] pathRenderers = FindPathRenderers();
        int gardens = 0, flowerCount = 0, grassCount = 0, butterflyCount = 0;
        foreach (string lawnName in new[] { "Garden | poolside lawn", "Garden | poolside lawn.001" })
        {
            GameObject lawn = GameObject.Find(lawnName);
            Renderer lawnRenderer = lawn ? lawn.GetComponent<Renderer>() : null;
            if (!lawnRenderer) continue;
            gardens++;
            Bounds b = lawnRenderer.bounds;
            float y = b.max.y + .015f;
            int seed = lawnName.EndsWith(".001") ? 7319 : 2843;
            System.Random random = new System.Random(seed);
            int attempts = 0;
            while (flowerCount < gardens * 14 && attempts++ < 500)
            {
                Vector3 p = RandomPoint(b, random, .12f);
                if (Blocked(p, pathRenderers, 1.35f) || NearTree(p, 3f) || NearWater(p, 2.4f)) continue;
                GameObject plant = InstantiateAsset(flowers[random.Next(flowers.Count)], root.transform,
                    $"Flower | garden {gardens} {flowerCount + 1:00}", p, y, random, .48f, .82f);
                if (plant) flowerCount++;
            }
            int grassInGarden = 0; attempts = 0;
            while (grassInGarden < 10 && attempts++ < 400)
            {
                Vector3 p = RandomPoint(b, random, .08f);
                if (Blocked(p, pathRenderers, 1.0f) || NearTree(p, 2.1f) || NearWater(p, 1.9f)) continue;
                GameObject tuft = InstantiateAsset(grasses[random.Next(grasses.Count)], root.transform,
                    $"Grass tuft | garden {gardens} {grassInGarden + 1:00}", p, y, random, .58f, .95f);
                if (tuft) { grassInGarden++; grassCount++; }
            }

            GameObject butterflyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Butterfly (Animated)/Prefab/Butterfly.prefab");
            if (butterflyPrefab)
            {
                for (int i = 0; i < 2; i++)
                {
                    float fx = Mathf.Lerp(b.min.x + b.size.x * .27f, b.max.x - b.size.x * .27f, i);
                    float fz = b.center.z + (i == 0 ? -b.size.z * .17f : b.size.z * .17f);
                    var butterfly = new GameObject($"Butterfly | garden {gardens} {i + 1:00}");
                    butterfly.transform.SetParent(root.transform, true);
                    butterfly.transform.position = new Vector3(fx, y + 2.2f + i * .25f, fz);
                    GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(butterflyPrefab, scene);
                    if (!model) { Object.DestroyImmediate(butterfly); continue; }
                    Quaternion assetRotation = model.transform.localRotation;
                    model.name = "Butterfly | animated asset model";
                    model.transform.SetParent(butterfly.transform, false);
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = assetRotation;
                    SetScaleToWidth(model, .58f);
                    CenterAssetOnFlightRoot(model, butterfly.transform.position);
                    Animation animation = model.GetComponent<Animation>();
                    if (animation)
                    {
                        animation.wrapMode = WrapMode.Loop;
                        animation.playAutomatically = true;
                        foreach (AnimationState state in animation) state.wrapMode = WrapMode.Loop;
                    }
                    var flight = butterfly.AddComponent<TajGardenButterflyFlight>();
                    flight.center = new Vector3(b.center.x, y + 2.2f, b.center.z);
                    flight.radiusX = Mathf.Min(b.extents.x * .48f, 12f);
                    flight.radiusZ = Mathf.Min(b.extents.z * .42f, 16f);
                    flight.phase = i * 2.8f + gardens * 1.1f;
                    flight.speed = .20f + i * .035f;
                    foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                    { r.sharedMaterials = ConvertMaterials(r.sharedMaterials); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
                    butterflyCount++;
                }
            }
        }
        if (gardens != 2) Debug.LogWarning($"Solo se encontraron {gardens} superficies de jardín.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log($"Naturaleza aplicada con assets: {flowerCount} flores, {grassCount} matas y {butterflyCount} mariposas, sobre los dos jardines sin cubrir caminos ni agua.");
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        string name = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    static void ConfigureButterflyAnimation()
    {
        const string modelPath = "Assets/Butterfly (Animated)/FBX/butterfly.FBX";
        ModelImporter importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (importer == null) return;
        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0) clips = importer.defaultClipAnimations;
        bool changed = false;
        foreach (ModelImporterClipAnimation clip in clips)
        {
            if (clip.loopTime && clip.wrapMode == WrapMode.Loop) continue;
            clip.loopTime = true;
            clip.wrapMode = WrapMode.Loop;
            changed = true;
        }
        if (!changed) return;
        importer.clipAnimations = clips;
        importer.SaveAndReimport();
        AssetDatabase.Refresh();
    }

    static List<GameObject> LoadModels(string[] paths)
    {
        var result = new List<GameObject>();
        foreach (string path in paths)
        { var model = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (model) result.Add(model); }
        return result;
    }

    static void ApplyCypressTextures()
    {
        CopyOutdoorMaps("Assets/Materials/CypressLeaves.mat",
            "Assets/Shaded Spectrum/Free Realistic Outdoor Materials/Materials/WildGrass.mat",
            new Color(.72f, .84f, .61f, 1f), new Vector2(2.5f, 2.5f));
        CopyOutdoorMaps("Assets/Materials/CypressBark.mat",
            "Assets/Shaded Spectrum/Free Realistic Outdoor Materials/Materials/WoodBark.mat",
            new Color(.53f, .46f, .37f, 1f), new Vector2(1f, 1f));
    }

    static void CopyOutdoorMaps(string targetPath, string sourcePath, Color tint, Vector2 tiling)
    {
        Material target = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
        Material source = AssetDatabase.LoadAssetAtPath<Material>(sourcePath);
        if (!target || !source) return;
        Texture albedo = source.HasProperty("_MainTex") ? source.GetTexture("_MainTex") : null;
        Texture normal = source.HasProperty("_BumpMap") ? source.GetTexture("_BumpMap") : null;
        Texture ao = source.HasProperty("_OcclusionMap") ? source.GetTexture("_OcclusionMap") : null;
        if (albedo) { target.SetTexture("_BaseMap", albedo); target.SetTextureScale("_BaseMap", tiling); }
        if (normal) { target.SetTexture("_BumpMap", normal); target.EnableKeyword("_NORMALMAP"); target.SetFloat("_BumpScale", .38f); }
        if (ao) target.SetTexture("_OcclusionMap", ao);
        target.SetColor("_BaseColor", tint);
        target.SetFloat("_Metallic", 0f);
        target.SetFloat("_Smoothness", .18f);
        EditorUtility.SetDirty(target);
    }

    static Vector3 RandomPoint(Bounds b, System.Random random, float margin)
    {
        return new Vector3(Mathf.Lerp(b.min.x + b.size.x * margin, b.max.x - b.size.x * margin, (float)random.NextDouble()),
            b.max.y, Mathf.Lerp(b.min.z + b.size.z * margin, b.max.z - b.size.z * margin, (float)random.NextDouble()));
    }

    static Renderer[] FindPathRenderers()
    {
        var list = new List<Renderer>();
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r && r.transform.root.name.Contains("Garden Paths | reference grid")) list.Add(r);
        return list.ToArray();
    }

    static bool Blocked(Vector3 p, Renderer[] paths, float clearance)
    {
        foreach (Renderer r in paths)
            if (p.x >= r.bounds.min.x - clearance && p.x <= r.bounds.max.x + clearance && p.z >= r.bounds.min.z - clearance && p.z <= r.bounds.max.z + clearance) return true;
        return false;
    }

    static bool NearTree(Vector3 p, float clearance)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t && (t.name.StartsWith("Cypress | canal") || t.name.StartsWith("Cypress | perimeter")))
            { Vector2 a = new Vector2(p.x, p.z), c = new Vector2(t.position.x, t.position.z); if (Vector2.Distance(a, c) < clearance) return true; }
        return false;
    }

    static bool NearWater(Vector3 p, float clearance)
    {
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r && r.name.ToLowerInvariant().Contains("water"))
            { Bounds b = r.bounds; if (p.x >= b.min.x - clearance && p.x <= b.max.x + clearance && p.z >= b.min.z - clearance && p.z <= b.max.z + clearance) return true; }
        return false;
    }

    static GameObject InstantiateAsset(GameObject model, Transform root, string name, Vector3 p, float groundY, System.Random random, float minHeight, float maxHeight)
    {
        GameObject item = (GameObject)PrefabUtility.InstantiatePrefab(model);
        if (!item) return null;
        item.name = name;
        item.transform.SetParent(root, true);
        item.transform.position = p;
        item.transform.rotation = Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0);
        Bounds bounds; if (!GetBounds(item, out bounds)) { Object.DestroyImmediate(item); return null; }
        float targetHeight = Mathf.Lerp(minHeight, maxHeight, (float)random.NextDouble());
        item.transform.localScale = Vector3.one * (targetHeight / Mathf.Max(bounds.size.y, .001f));
        if (!GetBounds(item, out bounds)) return item;
        item.transform.position += Vector3.up * (groundY - bounds.min.y);
        foreach (Renderer r in item.GetComponentsInChildren<Renderer>(true))
        { r.sharedMaterials = ConvertMaterials(r.sharedMaterials); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; }
        foreach (Transform t in item.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
        return item;
    }

    static bool GetBounds(GameObject item, out Bounds b)
    {
        Renderer[] renderers = item.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) { b = new Bounds(); return false; }
        b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        return true;
    }

    static Material[] ConvertMaterials(Material[] source)
    {
        var output = new Material[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            Material original = source[i];
            if (!original) continue;
            if (!converted.TryGetValue(original, out Material convertedMaterial))
            {
                string safeName = original.name.Replace('/', '_').Replace('\\', '_');
                string path = MaterialFolder + "/" + safeName + "_URP.mat";
                convertedMaterial = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!convertedMaterial)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (!shader) shader = Shader.Find("Standard");
                    convertedMaterial = new Material(shader) { name = safeName + "_URP" };
                    Color tint = original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor") : original.HasProperty("_Color") ? original.GetColor("_Color") : Color.white;
                    Texture texture = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") : original.HasProperty("_MainTex") ? original.GetTexture("_MainTex") : null;
                    if (convertedMaterial.HasProperty("_BaseColor")) convertedMaterial.SetColor("_BaseColor", tint);
                    if (texture && convertedMaterial.HasProperty("_BaseMap")) convertedMaterial.SetTexture("_BaseMap", texture);
                    if (convertedMaterial.HasProperty("_Smoothness")) convertedMaterial.SetFloat("_Smoothness", .22f);
                    if (original.HasProperty("_Cutoff") && convertedMaterial.HasProperty("_Cutoff")) convertedMaterial.SetFloat("_Cutoff", original.GetFloat("_Cutoff"));
                    AssetDatabase.CreateAsset(convertedMaterial, path);
                }
                converted[original] = convertedMaterial;
            }
            output[i] = convertedMaterial;
        }
        return output;
    }

    static void SetScaleToWidth(GameObject item, float targetWidth)
    {
        if (!GetBounds(item, out Bounds b)) return;
        item.transform.localScale = Vector3.one * (targetWidth / Mathf.Max(b.size.x, b.size.z, .001f));
    }

    static void CenterAssetOnFlightRoot(GameObject item, Vector3 targetCenter)
    {
        if (!GetBounds(item, out Bounds bounds)) return;
        item.transform.position += targetCenter - bounds.center;
    }
}
