using UnityEngine;

/// <summary>Billboards photographic cloud textures toward the active camera and tints them for the current lighting.</summary>
public sealed class TajMahalPhotoClouds : MonoBehaviour
{
    public Transform[] cloudCards;
    public Material[] cloudMaterials;
    static readonly int TintId = Shader.PropertyToID("_Tint");

    void LateUpdate()
    {
        Camera cameraToFace = Camera.main;
        if (cameraToFace)
        {
            foreach (Transform card in cloudCards)
            {
                if (card) card.rotation = Quaternion.LookRotation(cameraToFace.transform.position - card.position, Vector3.up);
            }
        }

        TajMahalLighting lighting = FindFirstObjectByType<TajMahalLighting>();
        Color tint = Color.white;
        if (lighting)
        {
            switch (lighting.activePreset)
            {
                case DayPreset.Dawn: tint = new Color(1f, .77f, .65f, .82f); break;
                case DayPreset.Sunset: tint = new Color(1f, .66f, .49f, .82f); break;
                case DayPreset.Night: tint = new Color(.34f, .43f, .62f, .68f); break;
                default: tint = new Color(.94f, .97f, 1f, .84f); break;
            }
        }
        if (cloudMaterials == null) return;
        foreach (Material material in cloudMaterials)
            if (material && material.HasProperty(TintId)) material.SetColor(TintId, tint);
    }
}
