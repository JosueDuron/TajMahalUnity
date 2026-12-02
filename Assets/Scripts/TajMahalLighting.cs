using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public enum DayPreset { Dawn, Noon, Sunset, Night }

[Serializable]
public struct TajPreset
{
    public string label;
    public Color sunColor;
    public float sunIntensity;
    public Vector3 sunEuler;
    public Color sky, equator, ground, fog;
    public float exposure, bloom;
    public float lamps; // 0 = lamparas apagadas, 1 = encendidas
}

public sealed class TajMahalLighting : MonoBehaviour
{
    public Light sun;
    public Volume postVolume;
    public Material daytimeSkybox, nightSkybox;
    public DayPreset activePreset;
    public TajMahalRain rain;
    public bool animateTransitions = true;
    public Light[] ignoredLights; // luces que NO se controlan (opcional)
    Light[] lampList; float[] lampBase; float lampLevel, fromLamps, toLamps;
    float transitionStart;
    float transitionDuration = 1.2f;
    Color fromColor, toColor;
    float fromIntensity, toIntensity;
    Vector3 fromEuler, toEuler;
    Color fromSky, toSky;
    Color fromEquator, toEquator;
    Color fromGround, toGround;
    Color fromFog, toFog;
    float fromExposure, toExposure;

    public readonly TajPreset[] presets = {
        new TajPreset { label="Amanecer", sunColor=new Color(1f,.62f,.45f), sunIntensity=.85f, sunEuler=new Vector3(14,-32,0), sky=new Color(.40f,.30f,.33f), equator=new Color(.42f,.33f,.30f), ground=new Color(.18f,.13f,.11f), fog=new Color(.72f,.45f,.36f), exposure=-.4f, bloom=.10f, lamps=1f },
        new TajPreset { label="Mediodía", sunColor=new Color(1f,.97f,.91f), sunIntensity=.95f, sunEuler=new Vector3(52,-30,0), sky=new Color(.27f,.45f,.66f), equator=new Color(.45f,.49f,.47f), ground=new Color(.22f,.21f,.18f), fog=new Color(.56f,.65f,.73f), exposure=-.45f, bloom=.08f, lamps=0f },
        new TajPreset { label="Atardecer", sunColor=new Color(1f,.48f,.28f), sunIntensity=.95f, sunEuler=new Vector3(8,150,0), sky=new Color(.46f,.25f,.23f), equator=new Color(.44f,.28f,.23f), ground=new Color(.18f,.12f,.10f), fog=new Color(.70f,.38f,.27f), exposure=-.45f, bloom=.14f, lamps=1f },
        new TajPreset { label="Noche", sunColor=new Color(.54f,.65f,1f), sunIntensity=.18f, sunEuler=new Vector3(42,-110,0), sky=new Color(.025f,.045f,.12f), equator=new Color(.055f,.075f,.13f), ground=new Color(.018f,.022f,.05f), fog=new Color(.035f,.06f,.16f), exposure=-.65f, bloom=.2f, lamps=1f }
    };

    public string CurrentLabel => presets[(int)activePreset].label;
    public Color RainTint
    {
        get
        {
            Color lightColor = sun ? sun.color : RenderSettings.ambientSkyColor;
            float lightAmount = sun ? Mathf.InverseLerp(.15f, .95f, sun.intensity) : .5f;
            Color rainColor = Color.Lerp(new Color(.36f, .46f, .58f), lightColor, .48f);
            rainColor.a = Mathf.Lerp(.32f, .82f, lightAmount);
            return rainColor;
        }
    }
    void Start()
    {
        if (sun) RenderSettings.sun = sun;
        CollectLamps();
        Apply(activePreset, false);
        TajMahalCloudLayer.CreateIfMissing();
        TajMahalBirdLayer.CreateIfMissing();
    }
    public void Apply(DayPreset preset, bool smooth = true)
    {
        activePreset = preset;
        if (sun) RenderSettings.sun = sun;
        if (nightSkybox && daytimeSkybox) RenderSettings.skybox = preset == DayPreset.Night ? nightSkybox : daytimeSkybox;
        TajPreset p = presets[(int)preset];
        fromColor = sun ? sun.color : Color.white; fromIntensity = sun ? sun.intensity : 1; fromEuler = sun ? sun.transform.eulerAngles : p.sunEuler;
        fromSky = RenderSettings.ambientSkyColor; fromEquator = RenderSettings.ambientEquatorColor; fromGround = RenderSettings.ambientGroundColor; fromFog = RenderSettings.fogColor;
        fromExposure = ReadExposure();
        toColor = p.sunColor; toIntensity = p.sunIntensity; toEuler = p.sunEuler; toSky = p.sky; toEquator = p.equator; toGround = p.ground; toFog = p.fog; toExposure = p.exposure;
        fromLamps = lampLevel; toLamps = p.lamps;
        transitionStart = Time.unscaledTime;
        if (!smooth || !animateTransitions) ApplyBlend(1);
    }
    // Busca todas las luces de la escena (menos el sol y las de ignoredLights) y guarda su intensidad original.
    void CollectLamps()
    {
        var found = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var list = new List<Light>(); var bases = new List<float>();
        foreach (var l in found)
        {
            if (!l || l == sun || l.type == LightType.Directional) continue;
            if (ignoredLights != null && Array.IndexOf(ignoredLights, l) >= 0) continue;
            list.Add(l); bases.Add(l.intensity);
        }
        lampList = list.ToArray(); lampBase = bases.ToArray();
    }
    // level 0 = apagadas, 1 = encendidas con su intensidad original
    void SetLamps(float level)
    {
        lampLevel = level;
        if (lampList == null) return;
        for (int i = 0; i < lampList.Length; i++)
        {
            if (!lampList[i]) continue;
            lampList[i].intensity = lampBase[i] * level;
            lampList[i].enabled = level > .001f;
        }
    }
    float ReadExposure() { if (postVolume && postVolume.profile && postVolume.profile.TryGet(out ColorAdjustments c) && c) return c.postExposure.value; return 0; }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) Apply(DayPreset.Dawn);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Apply(DayPreset.Noon);
        if (Input.GetKeyDown(KeyCode.Alpha3)) Apply(DayPreset.Sunset);
        if (Input.GetKeyDown(KeyCode.Alpha4)) Apply(DayPreset.Night);
        float t = Mathf.Clamp01((Time.unscaledTime - transitionStart) / transitionDuration);
        if (t < 1) ApplyBlend(Mathf.SmoothStep(0, 1, t));
    }
    void ApplyBlend(float t)
    {
        if (sun) { sun.color = Color.Lerp(fromColor, toColor, t); sun.intensity = Mathf.Lerp(fromIntensity, toIntensity, t); sun.transform.rotation = Quaternion.Slerp(Quaternion.Euler(fromEuler), Quaternion.Euler(toEuler), t); }
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.Lerp(fromSky, toSky, t); RenderSettings.ambientEquatorColor = Color.Lerp(fromEquator, toEquator, t); RenderSettings.ambientGroundColor = Color.Lerp(fromGround, toGround, t);
        RenderSettings.fogColor = Color.Lerp(fromFog, toFog, t);
        SetLamps(Mathf.Lerp(fromLamps, toLamps, t));
        if (postVolume && postVolume.profile)
        {
            if (postVolume.profile.TryGet(out ColorAdjustments ca) && ca) ca.postExposure.value = Mathf.Lerp(fromExposure, toExposure, t);
        }
    }
}