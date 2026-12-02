using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ExportDeliverablePreviews
{
    static readonly (string path, string name)[] Items =
    {
        ("Assets/Prefabs/Cypress_LOD.prefab", "cipres"),
        ("Assets/Butterfly (Animated)/Prefab/Butterfly.prefab", "mariposa"),
        ("Assets/Zacxophone/Birds/URP/Prefabs/03BirdsPrefab.prefab", "aves"),
        ("Assets/LowPoly_Foliage/Models/Flowers/Flower_a_01.fbx", "flor"),
        ("Assets/LowPoly_Foliage/Models/Grass/Grass_a_01.fbx", "cesped"),
        ("Assets/TrueClouds/ExampleScenes/Prefabs/cloud_01.prefab", "nube"),
    };

    static int frame;
    static readonly Dictionary<string, Texture2D> Previews = new();

    [MenuItem("Taj Mahal/Exportar vistas para informe")]
    static void StartExport()
    {
        frame = 0;
        Previews.Clear();
        EditorApplication.update -= ExportTick;
        EditorApplication.update += ExportTick;
        Debug.Log("Preparando vistas de assets para los documentos.");
    }

    static void ExportTick()
    {
        frame++;
        foreach (var item in Items)
        {
            if (Previews.ContainsKey(item.name)) continue;
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(item.path);
            if (!asset) continue;
            var preview = AssetPreview.GetAssetPreview(asset);
            if (preview && !AssetPreview.IsLoadingAssetPreviews()) Previews[item.name] = preview;
        }

        if (Previews.Count < Items.Length && frame < 600) return;

        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Entregables_Taj_Mahal/imagenes"));
        Directory.CreateDirectory(output);
        foreach (var item in Items)
        {
            Texture2D tex;
            if (!Previews.TryGetValue(item.name, out tex))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(item.path);
                tex = asset ? AssetPreview.GetMiniThumbnail(asset) as Texture2D : null;
            }
            if (!tex) continue;
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(tex, rt);
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var readable = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
            readable.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(output, item.name + ".png"), readable.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(readable);
        }
        EditorApplication.update -= ExportTick;
        Debug.Log($"Vistas exportadas a {output}: {Previews.Count}/{Items.Length} previews listos.");
    }
}
