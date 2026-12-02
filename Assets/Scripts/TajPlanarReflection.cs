using UnityEngine;

public sealed class TajPlanarReflection : MonoBehaviour
{
    public Camera sourceCamera;
    public Renderer waterRenderer;
    public int textureSize=1024;
    public float clipOffset=.08f;
    Camera reflectionCamera;
    RenderTexture reflectionTexture;
    Material waterMaterial;
    static readonly int ReflectionId=Shader.PropertyToID("_ReflectionTex");
    void OnEnable()
    {
        if(!waterRenderer) waterRenderer=GetComponent<Renderer>();
        if(!sourceCamera) sourceCamera=Camera.main;
        if(waterRenderer && waterRenderer.sharedMaterial) waterMaterial=waterRenderer.material;
        // Keep the imported URP water shader when it is already assigned. The custom reflective
        // shader remains the fallback for the original TajWater material.
        if(waterMaterial && waterMaterial.name.StartsWith("TajWater") && Shader.Find("TajMahal/ReflectiveWater")) waterMaterial.shader=Shader.Find("TajMahal/ReflectiveWater");
        if(reflectionTexture==null){ reflectionTexture=new RenderTexture(textureSize,textureSize,16,RenderTextureFormat.ARGB32){name="Taj Mahal planar reflection",useMipMap=true,autoGenerateMips=true}; reflectionTexture.Create(); }
        if(waterMaterial) waterMaterial.SetTexture(ReflectionId,reflectionTexture);
    }
    void LateUpdate()
    {
        if(!sourceCamera) sourceCamera=Camera.main;
        if(!sourceCamera || !waterRenderer || !waterMaterial)return;
        if(!reflectionCamera){ var go=new GameObject("Reflection Camera | hidden"); go.hideFlags=HideFlags.HideAndDontSave; reflectionCamera=go.AddComponent<Camera>(); reflectionCamera.enabled=false; }
        reflectionCamera.CopyFrom(sourceCamera); reflectionCamera.enabled=false; reflectionCamera.targetTexture=reflectionTexture; reflectionCamera.cullingMask=sourceCamera.cullingMask & ~(1<<waterRenderer.gameObject.layer); reflectionCamera.useOcclusionCulling=false;
        float planeY=waterRenderer.bounds.center.y;
        Vector3 pos=sourceCamera.transform.position; pos.y=2*planeY-pos.y; reflectionCamera.transform.position=pos;
        Vector3 forward=sourceCamera.transform.forward; forward.y=-forward.y; Vector3 up=sourceCamera.transform.up; up.y=-up.y;
        reflectionCamera.transform.rotation=Quaternion.LookRotation(forward,up);
        reflectionCamera.projectionMatrix=sourceCamera.projectionMatrix;
        Vector4 clipPlane=new Vector4(0,1,0,-planeY-clipOffset);
        reflectionCamera.projectionMatrix=reflectionCamera.CalculateObliqueMatrix(clipPlane);
        GL.invertCulling=true; reflectionCamera.Render(); GL.invertCulling=false;
        waterMaterial.SetTexture(ReflectionId,reflectionTexture);
    }
    void OnDisable(){ if(reflectionCamera)DestroyImmediate(reflectionCamera.gameObject); if(reflectionTexture){reflectionTexture.Release();DestroyImmediate(reflectionTexture);} if(waterMaterial)DestroyImmediate(waterMaterial); }
}
