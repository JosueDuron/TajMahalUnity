using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public static class TajMahalProjectSetup
{
    const string ModelPath="Assets/Models/Taj_Mahal_Garden.fbx";
    const string ScenePath="Assets/Scenes/TajMahal.unity";
    const string MarblePath="Assets/Materials/TajMarble.mat";
    const string WaterPath="Assets/Materials/TajWater.mat";
    const string RainPath="Assets/Materials/TajRain.mat";
    const string VolumePath="Assets/Settings/TajMahalVolume.asset";

    [MenuItem("Taj Mahal/Build or rebuild scene")]
    public static void BuildScene()
    {
        Directory.CreateDirectory("Assets/Materials");
        Directory.CreateDirectory("Assets/Textures");
        Directory.CreateDirectory("Assets/Scenes");
        AssetDatabase.Refresh();
        ConfigurePlayer();
        var importer=AssetImporter.GetAtPath(ModelPath) as ModelImporter;
        if(importer!=null && (!importer.isReadable || importer.meshCompression!=ModelImporterMeshCompression.Medium || !importer.generateSecondaryUV || importer.importLights))
        { importer.isReadable=true; importer.meshCompression=ModelImporterMeshCompression.Medium; importer.generateSecondaryUV=true; importer.importLights=false; importer.SaveAndReimport(); }
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if(!model){ Debug.LogError("Taj Mahal model is missing: "+ModelPath); return; }

        Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        GameObject site=PrefabUtility.InstantiatePrefab(model) as GameObject;
        site.name="Taj Mahal and Charbagh | static environment";
        site.transform.position=Vector3.zero;
        // The FBX carries Blender presentation cameras. Disable them so they
        // cannot override the active gameplay camera in the Game view.
        foreach(var importedCamera in site.GetComponentsInChildren<Camera>(true)) importedCamera.enabled=false;
        foreach(var importedListener in site.GetComponentsInChildren<AudioListener>(true)) importedListener.enabled=false;
        Renderer[] renderers=site.GetComponentsInChildren<Renderer>(true);
        Bounds initial=CombinedBounds(renderers);
        site.transform.position+=new Vector3(-initial.center.x,-initial.min.y,-initial.center.z);
        renderers=site.GetComponentsInChildren<Renderer>(true);
        Bounds bounds=CombinedBounds(renderers);
        float ground=bounds.min.y;
        float groundSurfaceY=FindGroundSurface(renderers,bounds,ground+6.3f);
        CreateMarbleMaterial();
        CreateWaterMaterial();
        ApplyMaterialsAndStaticFlags(site,renderers,bounds);
        Bounds environmentBounds=CreateNaturalPerimeter(bounds,groundSurfaceY);
        CreateWalkableGroundCollider(environmentBounds,groundSurfaceY);
        CreatePerimeterCypressTrees(bounds,groundSurfaceY);

        GameObject sunObject=new GameObject("Sun | four time-of-day presets");
        Light sun=sunObject.AddComponent<Light>(); sun.type=LightType.Directional; sun.lightmapBakeType=LightmapBakeType.Mixed; sun.shadows=LightShadows.Soft; sun.shadowStrength=.82f; sun.shadowResolution=LightShadowResolution.VeryHigh; sun.intensity=.95f; sun.color=new Color(1f,.62f,.45f); sunObject.transform.rotation=Quaternion.Euler(14,-32,0);
        RenderSettings.ambientMode=AmbientMode.Trilight; RenderSettings.ambientSkyColor=new Color(.40f,.30f,.33f); RenderSettings.ambientEquatorColor=new Color(.42f,.33f,.30f); RenderSettings.ambientGroundColor=new Color(.18f,.13f,.11f);
        RenderSettings.fog=true; RenderSettings.fogMode=FogMode.ExponentialSquared; RenderSettings.fogDensity=.00035f; RenderSettings.fogColor=new Color(.8f,.45f,.32f);
        Material sky=CreateSkyMaterial("Assets/Materials/TajDaySky.mat","Taj Mahal | procedural day sky","Skybox/Procedural");
        sky.SetFloat("_Exposure",.95f); sky.SetFloat("_AtmosphereThickness",1.1f); RenderSettings.skybox=sky;
        Material nightSky=CreateSkyMaterial("Assets/Materials/TajNightSky.mat","Taj Mahal | starry night sky","TajMahal/StarfieldSky");

        Volume volume=CreatePostProcessing();
        GameObject focus=new GameObject("Orbit focus | Taj Mahal"); focus.transform.position=new Vector3(0,ground+bounds.size.y*.45f,0);
        GameObject camGO=new GameObject("Main Camera | orbit and FPS"); camGO.tag="MainCamera"; Camera cam=camGO.AddComponent<Camera>(); cam.nearClipPlane=.1f; cam.farClipPlane=1600; cam.fieldOfView=54; camGO.AddComponent<AudioListener>();
        float viewDistance=Mathf.Max(environmentBounds.size.x,environmentBounds.size.z)*.74f;
        cam.fieldOfView=48;
        // Start centered on the Taj's central axis so the paired gardens read as aligned.
        camGO.transform.position=focus.transform.position+new Vector3(0,viewDistance*.62f,-viewDistance*.90f); camGO.transform.LookAt(focus.transform);
        var cameraControl=camGO.AddComponent<TajMahalCameraController>(); cameraControl.viewCamera=cam; cameraControl.orbitTarget=focus.transform; cameraControl.orbitDistance=Vector3.Distance(camGO.transform.position,focus.transform.position); cameraControl.orbitMax=Mathf.Max(520,environmentBounds.size.magnitude); cameraControl.walkableGroundY=groundSurfaceY; cameraControl.firstPersonSpawnOffset=bounds.size.z*.42f;
        TajMahalLighting lighting=sunObject.AddComponent<TajMahalLighting>(); lighting.sun=sun; lighting.postVolume=volume; lighting.daytimeSkybox=sky; lighting.nightSkybox=nightSky; lighting.activePreset=DayPreset.Noon;
        TajMahalRain rain=CreateRainSystem(cam,lighting,cameraControl,environmentBounds);
        lighting.rain=rain;
        TajMahalHud hud=camGO.AddComponent<TajMahalHud>(); hud.lighting=lighting; hud.rain=rain; hud.cameraController=cameraControl; hud.showHelp=false;

        Renderer waterRenderer=FindWater(site);
        if(!waterRenderer)
        {
            GameObject pool=GameObject.CreatePrimitive(PrimitiveType.Plane); pool.name="Reflective water | axial pool";
            float width=bounds.size.x*.055f, length=bounds.size.z*.40f;
            pool.transform.position=new Vector3(bounds.center.x,ground+3.45f,bounds.center.z-bounds.size.z*.19f);
            pool.transform.localScale=new Vector3(width/10f,1,length/10f);
            waterRenderer=pool.GetComponent<Renderer>();
            var col=pool.GetComponent<Collider>(); if(col) Object.DestroyImmediate(col);
        }
        waterRenderer.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(WaterPath);
        // Use the actual axial pool bounds to find the monument-facing approach.
        // This stays correct even when the imported model's origin or axes differ.
        Bounds poolBounds=waterRenderer.bounds;
        bool poolRunsAlongZ=poolBounds.size.z>=poolBounds.size.x;
        Vector3 poolAxis=poolRunsAlongZ?Vector3.forward:Vector3.right;
        Vector3 toMonument=new Vector3(bounds.center.x-poolBounds.center.x,0,bounds.center.z-poolBounds.center.z);
        if(toMonument.sqrMagnitude<.01f) toMonument=poolRunsAlongZ?Vector3.forward:Vector3.right;
        toMonument.Normalize();
        if(Vector3.Dot(toMonument,poolAxis)<0) poolAxis=-poolAxis;
        float halfLength=poolRunsAlongZ?poolBounds.extents.z:poolBounds.extents.x;
        float halfWidth=poolRunsAlongZ?poolBounds.extents.x:poolBounds.extents.z;
        Vector3 side=Vector3.Cross(Vector3.up,poolAxis).normalized;
        // Start farther down the axial promenade so the full entrance is in front of the camera.
        cameraControl.firstPersonSpawnPosition=poolBounds.center+poolAxis*Mathf.Max(0,halfLength-55f)+side*(halfWidth+4f);
        cameraControl.firstPersonSpawnPosition.y=groundSurfaceY+.12f;
        if(TryGetEntranceStairsBounds(site,out Bounds stairBounds) && TryGetEntranceStepBounds(site,1,out Bounds firstStepBounds) && TryGetEntranceStepBounds(site,2,out Bounds secondStepBounds))
        {
            Vector3 stairDirection=secondStepBounds.center-firstStepBounds.center; stairDirection.y=0;
            if(stairDirection.sqrMagnitude<.001f) stairDirection=Vector3.forward;
            stairDirection.Normalize();
            Vector3 start=firstStepBounds.center-stairDirection*2.5f;
            cameraControl.firstPersonSpawnPosition=new Vector3(start.x,groundSurfaceY+.12f,start.z);
            cameraControl.firstPersonSpawnYaw=Vector3.SignedAngle(Vector3.forward,stairDirection,Vector3.up);
            cameraControl.firstPersonSpawnPosition.y=groundSurfaceY+.12f;
            Debug.Log($"First-person start at garden level, facing the west-side stair. Stair bounds: {stairBounds}; start: {cameraControl.firstPersonSpawnPosition}; direction: {stairDirection}.");
        }
        else
        {
            Vector3 face=bounds.center-cameraControl.firstPersonSpawnPosition; face.y=0;
            cameraControl.firstPersonSpawnYaw=Vector3.SignedAngle(Vector3.forward,face.normalized,Vector3.up);
        }
        cameraControl.useFirstPersonSpawnPosition=true;
        var reflection=waterRenderer.GetComponent<TajPlanarReflection>(); if(!reflection) reflection=waterRenderer.gameObject.AddComponent<TajPlanarReflection>(); reflection.sourceCamera=cam; reflection.waterRenderer=waterRenderer; reflection.textureSize=1024;
        CreateFountainParticles(waterRenderer.bounds,ground);
        CreateSquareBasinJets(scene);

        GameObject guide=new GameObject("Project guide | controls shown on launch"); guide.hideFlags=HideFlags.None;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene,ScenePath);
        AssetDatabase.SaveAssets();
        var settings=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        if(settings){ settings.supportsHDR=true; settings.mainLightShadowmapResolution=2048; settings.supportsCameraDepthTexture=true; settings.supportsCameraOpaqueTexture=true; EditorUtility.SetDirty(settings); }
        EditorSceneManager.SaveScene(scene,ScenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.companyName="Proyecto de Computación Gráfica"; PlayerSettings.productName="Taj Mahal 3D"; PlayerSettings.defaultScreenWidth=1920; PlayerSettings.defaultScreenHeight=1080; PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        QualitySettings.shadowDistance=260; QualitySettings.vSyncCount=0; QualitySettings.antiAliasing=4;
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64);
        Debug.Log($"Scene ready. Model bounds: {bounds.size}. Renderers: {renderers.Length}. Water: {waterRenderer.name}.");
    }

    static void ConfigurePlayer(){ PlayerSettings.runInBackground=true; PlayerSettings.MTRendering=true; }
    static Bounds CombinedBounds(Renderer[] list){ if(list.Length==0)return new Bounds(Vector3.zero,Vector3.one); Bounds b=list[0].bounds; for(int i=1;i<list.Length;i++)b.Encapsulate(list[i].bounds); return b; }
    static float FindGroundSurface(Renderer[] renderers,Bounds bounds,float fallback)
    {
        float pathTop=float.NegativeInfinity;
        foreach(var r in renderers)
        {
            string n=r.gameObject.name.ToLowerInvariant();
            if(n.Contains("lawn quadrant") || n.Contains("poolside lawn") || n.Contains("central sandstone promenade"))
                pathTop=Mathf.Max(pathTop,r.bounds.max.y);
        }
        if(!float.IsNegativeInfinity(pathTop)) return pathTop;
        Renderer best=null; float bestArea=0;
        foreach(var r in renderers)
        {
            Bounds b=r.bounds; string n=r.gameObject.name.ToLowerInvariant();
            if(b.size.y>20f || n.Contains("water") || n.Contains("pool") || n.Contains("fountain") || n.Contains("coping") || n.Contains("tree") || n.Contains("cypress") || n.Contains("hedge")) continue;
            float area=b.size.x*b.size.z;
            bool namedGround=n.Contains("site") || n.Contains("plinth") || n.Contains("ground") || n.Contains("lawn");
            if(area>bestArea && (namedGround || area>bounds.size.x*bounds.size.z*.10f)){ best=r; bestArea=area; }
        }
        float level=best?best.bounds.max.y:fallback;
        Debug.Log($"Taj Mahal walk surface: {(best?best.name:"fallback")}, y={level:0.###}");
        return level;
    }
    static bool TryGetEntranceStairsBounds(GameObject root,out Bounds bounds)
    {
        bool found=false; bounds=new Bounds(Vector3.zero,Vector3.zero);
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))
        {
            string n=r.gameObject.name.ToLowerInvariant();
            if(!n.Contains("entrance") || !n.Contains("step")) continue;
            if(!found){ bounds=r.bounds; found=true; } else bounds.Encapsulate(r.bounds);
        }
        return found;
    }
    static bool TryGetEntranceStepBounds(GameObject root,int stepNumber,out Bounds bounds)
    {
        string stepText=$"step {stepNumber:00}";
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))
        {
            string n=r.gameObject.name.ToLowerInvariant();
            if(n.Contains("entrance") && n.Contains(stepText)){ bounds=r.bounds; return true; }
        }
        bounds=new Bounds(Vector3.zero,Vector3.zero); return false;
    }
    static Renderer FindWater(GameObject root)
    {
        Renderer best=null; float bestArea=0f;
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))
        {
            string n=r.gameObject.name.ToLowerInvariant().Replace('_',' ').Replace('|',' ');
            if(!n.Contains("water")) continue;
            if(n.Contains("reflective water plane")) return r;
            if(n.Contains("pool"))
            {
                float area=r.bounds.size.x*r.bounds.size.z;
                if(area>bestArea){best=r;bestArea=area;}
            }
        }
        return best;
    }
    static void ApplyMaterialsAndStaticFlags(GameObject root,Renderer[] renderers,Bounds bounds)
    {
        Material marble=AssetDatabase.LoadAssetAtPath<Material>(MarblePath);
        foreach(var r in renderers)
        {
            string n=r.gameObject.name.ToLowerInvariant().Replace('_',' ');
            float relative=(r.bounds.center.y-bounds.min.y)/Mathf.Max(bounds.size.y,.01f);
            bool garden=n.Contains("garden")||n.Contains("hedge")||n.Contains("cypress")||n.Contains("lawn")||n.Contains("ground")||n.Contains("pool")||n.Contains("fountain")||n.Contains("water")||n.Contains("coping")||n.Contains("promenade")||n.Contains("path");
            if(n.Contains("inner fountain"))
            {
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows=false;
            }
            if(!garden && relative>.23f)
            {
                var mats=r.sharedMaterials;
                for(int i=0;i<mats.Length;i++) mats[i]=marble;
                r.sharedMaterials=mats;
            }
            GameObjectUtility.SetStaticEditorFlags(r.gameObject,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic|StaticEditorFlags.OccluderStatic|StaticEditorFlags.ContributeGI);
            if(!garden && r.GetComponent<MeshCollider>()==null)
            {
                var mf=r.GetComponent<MeshFilter>(); if(mf && mf.sharedMesh){ var mc=r.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh=mf.sharedMesh; }
            }
        }
        GameObjectUtility.SetStaticEditorFlags(root,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic|StaticEditorFlags.OccluderStatic|StaticEditorFlags.ContributeGI);
    }
    static void CreateWalkableGroundCollider(Bounds bounds,float surfaceY)
    {
        var floor=new GameObject("Walkable ground collision | garden");
        floor.transform.position=new Vector3(bounds.center.x,surfaceY-.5f,bounds.center.z);
        var collider=floor.AddComponent<BoxCollider>();
        collider.size=new Vector3(bounds.size.x,1f,bounds.size.z);
    }
    static Bounds CreateNaturalPerimeter(Bounds siteBounds,float groundY)
    {
        float marginX=Mathf.Max(42f,siteBounds.size.x*.18f);
        float marginZ=Mathf.Max(42f,siteBounds.size.z*.18f);
        Bounds environment=new Bounds(siteBounds.center,new Vector3(siteBounds.size.x+marginX*2f,siteBounds.size.y,siteBounds.size.z+marginZ*2f));
        Material grass=CreateNatureGrassMaterial();
        // A green apron surrounds the imported site while leaving its paving,
        // buildings, gardens and axial pool untouched.
        AddGrassPlane("Nature | north lawn",new Vector3(siteBounds.size.x+marginX*2f,0,marginZ),new Vector3(siteBounds.center.x,groundY+.025f,siteBounds.max.z+marginZ*.5f),grass);
        AddGrassPlane("Nature | south lawn",new Vector3(siteBounds.size.x+marginX*2f,0,marginZ),new Vector3(siteBounds.center.x,groundY+.025f,siteBounds.min.z-marginZ*.5f),grass);
        AddGrassPlane("Nature | west lawn",new Vector3(marginX,0,siteBounds.size.z),new Vector3(siteBounds.min.x-marginX*.5f,groundY+.025f,siteBounds.center.z),grass);
        AddGrassPlane("Nature | east lawn",new Vector3(marginX,0,siteBounds.size.z),new Vector3(siteBounds.max.x+marginX*.5f,groundY+.025f,siteBounds.center.z),grass);
        return environment;
    }
    static void AddGrassPlane(string name,Vector3 size,Vector3 position,Material material)
    {
        GameObject go=GameObject.CreatePrimitive(PrimitiveType.Plane); go.name=name; go.transform.position=position;
        go.transform.localScale=new Vector3(size.x/10f,1f,size.z/10f);
        var collider=go.GetComponent<Collider>(); if(collider)Object.DestroyImmediate(collider);
        var renderer=go.GetComponent<Renderer>(); renderer.sharedMaterial=material; renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows=true;
        GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic|StaticEditorFlags.ContributeGI);
    }
    static Material CreateNatureGrassMaterial()
    {
        const string materialPath="Assets/Materials/TajNatureGrass.mat", texturePath="Assets/Textures/NatureGrassRich.asset";
        var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if(!texture)
        {
            const int size=128; texture=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Nature grass | fine variation",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float broad=Mathf.PerlinNoise(x*.035f,y*.035f),fine=Mathf.PerlinNoise(x*.19f+37f,y*.19f+11f);
                float blade=Mathf.PerlinNoise(x*.45f+5f,y*.11f+23f);
                float v=Mathf.Clamp01(.40f+broad*.30f+fine*.18f+blade*.12f);
                pixels[y*size+x]=Color.Lerp(new Color(.12f,.27f,.075f),new Color(.34f,.50f,.15f),v);
            }
            texture.SetPixels(pixels); texture.Apply(); AssetDatabase.CreateAsset(texture,texturePath);
        }
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath); Shader shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!material){material=new Material(shader){name="Nature | varied grass"};AssetDatabase.CreateAsset(material,materialPath);}else material.shader=shader;
        material.SetTexture("_BaseMap",texture); material.SetTextureScale("_BaseMap",new Vector2(90f,90f));
        material.SetColor("_BaseColor",Color.white); material.SetFloat("_Smoothness",.12f); EditorUtility.SetDirty(material);
        return material;
    }
    static void CreateMarbleMaterial()
    {
        AssetDatabase.DeleteAsset("Assets/Textures/Marble_Albedo.asset");
        Shader shader=Shader.Find("TajMahal/ProceduralMarble"); if(!shader) shader=Shader.Find("Universal Render Pipeline/Lit");
        var mat=AssetDatabase.LoadAssetAtPath<Material>(MarblePath); if(!mat){ mat=new Material(shader){name="Marble | polished ivory with veins"}; AssetDatabase.CreateAsset(mat,MarblePath); }
        else mat.shader=shader;
        Texture2D albedo=MakeTexture("Assets/Textures/Marble_Albedo_sRGB.asset",false);
        Texture2D normal=MakeTexture("Assets/Textures/Marble_Normal.asset",true);
        mat.SetTexture("_BaseMap",albedo); mat.SetTexture("_BumpMap",normal); mat.SetColor("_BaseColor",new Color(.91f,.88f,.82f)); mat.SetFloat("_BumpScale",.22f); mat.SetFloat("_Smoothness",.43f);
        EditorUtility.SetDirty(mat); AssetDatabase.SaveAssets();
    }
    static Texture2D MakeTexture(string path,bool normalMap)
    {
        var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(path); if(existing)return existing;
        const int size=512; var t=new Texture2D(size,size,TextureFormat.RGBA32,true,normalMap){name=Path.GetFileNameWithoutExtension(path),wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
        var px=new Color[size*size]; float[,] field=new float[size,size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            float u=(float)x/size,v=(float)y/size;
            float warped=u+.055f*Mathf.Sin(v*15f)+.018f*Mathf.Sin(v*43f+u*6f);
            float vein=Mathf.Pow(Mathf.Clamp01(1f-Mathf.Abs(Mathf.Sin(warped*47f+Mathf.Sin(v*8f)*.7f))),7f);
            float grain=.018f*Mathf.Sin(u*131f+v*87f)*Mathf.Sin(v*119f);
            field[x,y]=vein;
            Color c=Color.Lerp(new Color(.89f,.86f,.78f),new Color(.40f,.28f,.20f),vein*.66f); c*=1f+grain;
            px[y*size+x]=new Color(c.r,c.g,c.b,1);
        }
        if(normalMap)
        {
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float dx=(field[(x+1)%size,y]-field[(x+size-1)%size,y])*2.2f; float dy=(field[x,(y+1)%size]-field[x,(y+size-1)%size])*2.2f;
                Vector3 n=new Vector3(-dx,-dy,1).normalized; px[y*size+x]=new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f,1);
            }
        }
        t.SetPixels(px); t.Apply(true,true); AssetDatabase.CreateAsset(t,path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static void CreateWaterMaterial()
    {
        var mat=AssetDatabase.LoadAssetAtPath<Material>(WaterPath); var shader=Shader.Find("TajMahal/ReflectiveWater");
        if(!mat){ mat=new Material(shader){name="Water | planar reflection and animated ripples"}; AssetDatabase.CreateAsset(mat,WaterPath); } else mat.shader=shader;
        if(mat.HasProperty("_WaterTint"))mat.SetColor("_WaterTint",new Color(.035f,.18f,.23f));
        if(mat.HasProperty("_WaveScale"))mat.SetFloat("_WaveScale",45); if(mat.HasProperty("_WaveStrength"))mat.SetFloat("_WaveStrength",.008f); if(mat.HasProperty("_Opacity"))mat.SetFloat("_Opacity",.82f);
        EditorUtility.SetDirty(mat);
    }
    static Material CreateSkyMaterial(string path,string name,string shaderName)
    {
        var shader=Shader.Find(shaderName); var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material){ material=new Material(shader){name=name}; AssetDatabase.CreateAsset(material,path); } else material.shader=shader;
        return material;
    }
    static void CreatePerimeterCypressTrees(Bounds bounds,float ground)
    {
        const string prefabPath="Assets/Prefabs/Cypress_LOD.prefab";
        Directory.CreateDirectory("Assets/Prefabs"); Directory.CreateDirectory("Assets/Meshes");
        GameObject prefab=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if(!prefab)
        {
            Mesh trunk=CreateConeMesh("CypressTrunk",10,.24f,.18f,3.0f);
            Mesh crownHigh=CreateConeMesh("CypressCrownHigh",12,1.25f,.04f,4.6f);
            Mesh crownMid=CreateConeMesh("CypressCrownMid",10,.95f,.03f,3.6f);
            Mesh crownLow=CreateConeMesh("CypressCrownLow",8,.67f,.02f,2.6f);
            Mesh farTree=CreateConeMesh("CypressCrownLOD1",7,1.25f,.02f,7.7f);
            AssetDatabase.CreateAsset(trunk,"Assets/Meshes/CypressTrunk.asset"); AssetDatabase.CreateAsset(crownHigh,"Assets/Meshes/CypressCrownHigh.asset"); AssetDatabase.CreateAsset(crownMid,"Assets/Meshes/CypressCrownMid.asset"); AssetDatabase.CreateAsset(crownLow,"Assets/Meshes/CypressCrownLow.asset"); AssetDatabase.CreateAsset(farTree,"Assets/Meshes/CypressCrownLOD1.asset");
            Material bark=MakeGardenMaterial("Assets/Materials/CypressBark.mat","Cypress bark",new Color(.18f,.09f,.045f));
            Material leaves=MakeGardenMaterial("Assets/Materials/CypressLeaves.mat","Cypress leaves",new Color(.035f,.18f,.08f)); bark.enableInstancing=true; leaves.enableInstancing=true;
            var root=new GameObject("Cypress | three distance levels");
            var hi=new System.Collections.Generic.List<Renderer>();
            AddTreeMesh(root.transform,"Trunk",trunk,bark,Vector3.up*1.5f,hi);
            AddTreeMesh(root.transform,"Crown high",crownHigh,leaves,Vector3.up*4.7f,hi);
            AddTreeMesh(root.transform,"Crown middle",crownMid,leaves,Vector3.up*3.8f,hi);
            AddTreeMesh(root.transform,"Crown upper",crownLow,leaves,Vector3.up*5.2f,hi);
            var lod1=new GameObject("Crown | simplified LOD"); lod1.transform.SetParent(root.transform,false); var mf=lod1.AddComponent<MeshFilter>(); mf.sharedMesh=farTree; var mr=lod1.AddComponent<MeshRenderer>(); mr.sharedMaterial=leaves; mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On; mr.receiveShadows=true; lod1.transform.localPosition=Vector3.up*3.85f;
            var group=root.AddComponent<LODGroup>(); group.SetLODs(new[]{new LOD(.35f,hi.ToArray()),new LOD(.035f,new Renderer[]{mr})}); group.RecalculateBounds();
            prefab=PrefabUtility.SaveAsPrefabAsset(root,prefabPath); Object.DestroyImmediate(root); AssetDatabase.SaveAssets();
        }
        int index=0;
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<7;i++)
            {
                float t=(i+.5f)/7f;
                float x=Mathf.Lerp(bounds.min.x*.78f,bounds.max.x*.78f,t);
                // Keep the central axis clear for the long reflecting pool.
                if(Mathf.Abs(x-bounds.center.x)<28f) continue;
                PlacePerimeterCypress(prefab,new Vector3(x,ground,bounds.center.z+side*(bounds.extents.z+22f)),index++);
            }
            for(int i=0;i<5;i++)
            {
                float t=(i+.5f)/5f;
                float z=Mathf.Lerp(bounds.min.z*.78f,bounds.max.z*.78f,t);
                PlacePerimeterCypress(prefab,new Vector3(bounds.center.x+side*(bounds.extents.x+22f),ground,z),index++);
            }
        }
    }
    static void PlacePerimeterCypress(GameObject prefab,Vector3 position,int index)
    {
        var tree=PrefabUtility.InstantiatePrefab(prefab) as GameObject; tree.name=$"Cypress | perimeter {index+1:00}";
        tree.transform.position=position; tree.transform.localScale=Vector3.one*(.9f+(index%3)*.12f);
        AlignTreeBottomToGround(tree,position.y-.08f);
        GameObjectUtility.SetStaticEditorFlags(tree,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic|StaticEditorFlags.OccluderStatic);
    }
    static void AlignTreeBottomToGround(GameObject tree,float groundY)
    {
        if(!tree)return;
        Renderer[] renderers=tree.GetComponentsInChildren<Renderer>(true); bool found=false; Bounds bounds=new Bounds();
        foreach(Renderer renderer in renderers)
        {
            if(!renderer||!renderer.enabled)continue;
            if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);
        }
        if(found)tree.transform.position+=Vector3.up*(groundY-bounds.min.y);
        foreach(Renderer renderer in renderers)
        {
            if(!renderer||!renderer.enabled)continue;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
            renderer.receiveShadows=true;
        }
    }
    static Mesh CreateConeMesh(string name,int segments,float bottomRadius,float topRadius,float height)
    {
        var verts=new Vector3[segments*2+2]; var tris=new int[segments*6+segments*3];
        for(int i=0;i<segments;i++)
        { float a=2*Mathf.PI*i/segments; float x=Mathf.Cos(a),z=Mathf.Sin(a); verts[i]=new Vector3(x*bottomRadius,0,z*bottomRadius); verts[i+segments]=new Vector3(x*topRadius,height,z*topRadius); }
        int bottom=segments*2,top=bottom+1; verts[bottom]=Vector3.zero; verts[top]=Vector3.up*height; int k=0;
        for(int i=0;i<segments;i++){int n=(i+1)%segments; tris[k++]=i;tris[k++]=n;tris[k++]=i+segments;tris[k++]=n;tris[k++]=n+segments;tris[k++]=i+segments; tris[k++]=bottom;tris[k++]=n;tris[k++]=i;}
        var mesh=new Mesh{name=name}; mesh.vertices=verts; mesh.triangles=tris; mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
    }
    static Material MakeGardenMaterial(string path,string name,Color color)
    {
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path); if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};AssetDatabase.CreateAsset(mat,path);} mat.color=color; return mat;
    }
    static void AddTreeMesh(Transform parent,string name,Mesh mesh,Material material,Vector3 position,System.Collections.Generic.List<Renderer> renderers)
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;var mf=go.AddComponent<MeshFilter>();mf.sharedMesh=mesh;var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=material;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;mr.receiveShadows=true;renderers.Add(mr);
    }
    static Volume CreatePostProcessing()
    {
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
        if(!profile){ profile=ScriptableObject.CreateInstance<VolumeProfile>(); profile.name="Taj Mahal | HDR, bloom and cinematic tone"; AssetDatabase.CreateAsset(profile,VolumePath); }
        profile.components.RemoveAll(c=>!c);
        var bloom=GetOrCreateOverride<Bloom>(profile); bloom.intensity.Override(.08f); bloom.threshold.Override(1.2f); bloom.scatter.Override(.5f);
        var tone=GetOrCreateOverride<Tonemapping>(profile); tone.mode.Override(TonemappingMode.ACES);
        var ca=GetOrCreateOverride<ColorAdjustments>(profile); ca.postExposure.Override(-.45f); ca.contrast.Override(5); ca.saturation.Override(3);
        var vignette=GetOrCreateOverride<Vignette>(profile); vignette.intensity.Override(.12f); vignette.smoothness.Override(.6f);
        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        GameObject go=new GameObject("Post processing | HDR Bloom Tone Mapping"); var volume=go.AddComponent<Volume>(); volume.isGlobal=true; volume.priority=1; volume.sharedProfile=profile; return volume;
    }
    static T GetOrCreateOverride<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if(profile.TryGet<T>(out var existing) && existing) return existing;
        var component=ScriptableObject.CreateInstance<T>(); component.name=typeof(T).Name;
        component.hideFlags=HideFlags.HideInHierarchy|HideFlags.HideInInspector;
        component.SetAllOverridesTo(true); profile.components.Add(component); AssetDatabase.AddObjectToAsset(component,profile);
        EditorUtility.SetDirty(component); EditorUtility.SetDirty(profile); return component;
    }
    static void CreateFountainParticles(Bounds water,float ground)
    {
        bool longZ=water.size.z>water.size.x;
        for(int i=-1;i<=1;i+=2)
        {
            Vector3 p=water.center+(longZ?new Vector3(i*water.extents.x*.82f,0,0):new Vector3(0,0,i*water.extents.z*.82f)); p.y=ground+4.0f;
            GameObject go=new GameObject("Fountain | spray particles"); go.transform.position=p;
            ParticleSystem ps=go.AddComponent<ParticleSystem>(); var main=ps.main; main.loop=true; main.startLifetime=1.25f; main.startSpeed=5.8f; main.startSize=.12f; main.startColor=new Color(.62f,.86f,1f,.72f); main.maxParticles=80; main.simulationSpace=ParticleSystemSimulationSpace.World;
            var emission=ps.emission; emission.rateOverTime=18; var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Cone; shape.angle=8; shape.radius=.16f; var col=ps.colorOverLifetime; col.enabled=true; var grad=new Gradient(); grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.3f,.75f,1f),1)},new[]{new GradientAlphaKey(.8f,0),new GradientAlphaKey(0,1)}); col.color=new ParticleSystem.MinMaxGradient(grad);
        }
    }

    [MenuItem("Taj Mahal/Agregar surtidores a las fuentes cuadradas")]
    static void AddSquareBasinJetsToOpenScene()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Detén Play antes de agregar los surtidores.");
            return;
        }
        Scene scene=SceneManager.GetActiveScene();
        if(!scene.IsValid()||!scene.isLoaded)
        {
            Debug.LogError("Abre TajMahal.unity antes de agregar los surtidores.");
            return;
        }
        int count=CreateSquareBasinJets(scene);
        if(count>0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
    }

    static int CreateSquareBasinJets(Scene scene)
    {
        const string rootName="Fountains | square basin jets";
        GameObject oldRoot=GameObject.Find(rootName);
        if(oldRoot) Object.DestroyImmediate(oldRoot);

        var basins=new System.Collections.Generic.List<Renderer>();
        foreach(Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if(renderer&&(renderer.name=="Garden | square pool water"||renderer.name=="Garden | square pool water.001")) basins.Add(renderer);
        if(basins.Count!=2)
        {
            Debug.LogError($"Se esperaban las dos superficies cuadradas de agua; se encontraron {basins.Count}. No se agregaron los surtidores.");
            return 0;
        }

        Material streamMaterial=GetFountainStreamMaterial();
        Material dropletsMaterial=GetFountainDropletsMaterial();
        if(!streamMaterial||!dropletsMaterial) return 0;

        const string arcsMeshPath="Assets/Meshes/TajSquareFountainArcsNatural.asset";
        Mesh arcsMesh=AssetDatabase.LoadAssetAtPath<Mesh>(arcsMeshPath);
        if(!arcsMesh)
        {
            arcsMesh=CreateFountainArcsMesh();
            AssetDatabase.CreateAsset(arcsMesh,arcsMeshPath);
        }

        GameObject root=new GameObject(rootName);
        SceneManager.MoveGameObjectToScene(root,scene);
        root.transform.position=Vector3.zero;

        for(int i=0;i<basins.Count;i++)
        {
            Bounds water=basins[i].bounds;
            float poolWidth=Mathf.Min(water.size.x,water.size.z);
            float jetHeight=Mathf.Clamp(poolWidth*.72f,1.05f,3.2f);
            float arcRadius=Mathf.Max(.1f,Mathf.Min(water.size.x,water.size.z)*.43f);
            Vector3 surface=new Vector3(water.center.x,water.max.y+.008f,water.center.z);
            GameObject jet=new GameObject($"Fountain | center jet {i+1}");
            jet.transform.SetParent(root.transform,false);
            jet.transform.position=surface;

            GameObject arcs=new GameObject("Water arcs | center to pool rim");
            arcs.transform.SetParent(jet.transform,false);
            arcs.transform.localScale=new Vector3(arcRadius,jetHeight,arcRadius);
            MeshFilter arcsFilter=arcs.AddComponent<MeshFilter>(); arcsFilter.sharedMesh=arcsMesh;
            MeshRenderer arcsRenderer=arcs.AddComponent<MeshRenderer>(); arcsRenderer.sharedMaterial=streamMaterial;
            arcsRenderer.shadowCastingMode=ShadowCastingMode.Off; arcsRenderer.receiveShadows=false;
            arcs.AddComponent<TajFountainWaterMotion>();

            GameObject plumeObject=new GameObject("Water plume | vertical spray");
            plumeObject.transform.SetParent(jet.transform,false);
            plumeObject.transform.localRotation=Quaternion.FromToRotation(Vector3.forward,Vector3.up);
            ParticleSystem droplets=plumeObject.AddComponent<ParticleSystem>();
            ConfigureFountainJet(droplets,dropletsMaterial,jetHeight);
            GameObject splashObject=new GameObject("Water splash | basin center");
            splashObject.transform.SetParent(jet.transform,false);
            ParticleSystem splash=splashObject.AddComponent<ParticleSystem>();
            ConfigureFountainSplash(splash,dropletsMaterial,poolWidth);

            for(int j=0;j<12;j++)
            {
                float angle=j*Mathf.PI*2f/12f+Mathf.Sin(j*1.618f)*.035f;
                float reach=.93f+.05f*Mathf.Sin(j*2.31f);
                GameObject impactObject=new GameObject($"Water impact | {j+1:00}");
                impactObject.transform.SetParent(jet.transform,false);
                impactObject.transform.localPosition=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*arcRadius*reach;
                impactObject.transform.localRotation=Quaternion.FromToRotation(Vector3.forward,Vector3.up);
                ParticleSystem impact=impactObject.AddComponent<ParticleSystem>();
                ConfigureFountainImpact(impact,dropletsMaterial);
            }
        }
        Debug.Log("Se aplicaron surtidores con arcos variados, plume central y salpicaduras en los impactos.");
        return basins.Count;
    }

    static Mesh CreateTaperedJetMesh()
    {
        const int segments=16;
        Mesh mesh=new Mesh{name="Taj square fountain jet stream"};
        var vertices=new Vector3[segments*2];
        var uv=new Vector2[vertices.Length];
        var triangles=new int[segments*6];
        for(int i=0;i<segments;i++)
        {
            float angle=i*Mathf.PI*2f/segments;
            float x=Mathf.Cos(angle),z=Mathf.Sin(angle);
            vertices[i]=new Vector3(x*.05f,0,z*.05f);
            vertices[i+segments]=new Vector3(x*.024f,1,z*.024f);
            uv[i]=new Vector2(i/(float)segments,0); uv[i+segments]=new Vector2(i/(float)segments,1);
            int next=(i+1)%segments, t=i*6;
            triangles[t]=i; triangles[t+1]=i+segments; triangles[t+2]=next;
            triangles[t+3]=next; triangles[t+4]=i+segments; triangles[t+5]=next+segments;
        }
        mesh.vertices=vertices; mesh.uv=uv; mesh.triangles=triangles; mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh CreateFountainArcsMesh()
    {
        const int jets=12, steps=28, sides=8;
        var vertices=new System.Collections.Generic.List<Vector3>();
        var uv=new System.Collections.Generic.List<Vector2>();
        var arcUv=new System.Collections.Generic.List<Vector2>();
        var triangles=new System.Collections.Generic.List<int>();
        for(int j=0;j<jets;j++)
        {
            float angle=j*Mathf.PI*2f/jets+Mathf.Sin(j*1.618f)*.035f;
            float reach=.93f+.05f*Mathf.Sin(j*2.31f);
            float peak=.50f+.09f*(.5f+.5f*Mathf.Sin(j*1.13f));
            float width=.90f+.12f*(.5f+.5f*Mathf.Sin(j*2.77f));
            Vector3 radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            Vector3 tangent=new Vector3(-radial.z,0,radial.x);
            int first=vertices.Count;
            for(int s=0;s<=steps;s++)
            {
                float t=s/(float)steps;
                float distance=Mathf.Lerp(.012f,reach,t);
                float y=.003f+peak*4f*t*(1f-t);
                Vector3 center=radial*distance+Vector3.up*y;
                Vector3 forward=(radial+Vector3.up*(peak*4f*(1f-2f*t))).normalized;
                Vector3 side=Vector3.Cross(forward,tangent).normalized;
                float tubeRadius=Mathf.Lerp(.015f,.0065f,t)*width;
                for(int k=0;k<sides;k++)
                {
                    float a=k*Mathf.PI*2f/sides;
                    vertices.Add(center+tubeRadius*(side*Mathf.Cos(a)+tangent*Mathf.Sin(a)));
                    uv.Add(new Vector2(t,k/(float)sides));
                    arcUv.Add(new Vector2(j,0));
                }
            }
            for(int s=0;s<steps;s++)
                for(int k=0;k<sides;k++)
                {
                    int a=first+s*sides+k, b=first+s*sides+(k+1)%sides;
                    int c=first+(s+1)*sides+k, d=first+(s+1)*sides+(k+1)%sides;
                    triangles.Add(a); triangles.Add(c); triangles.Add(b);
                    triangles.Add(b); triangles.Add(c); triangles.Add(d);
                }
        }
        Mesh mesh=new Mesh{name="Taj square fountain arcing streams"};
        mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetUVs(1,arcUv); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        return mesh;
    }

    static Material GetFountainStreamMaterial()
    {
        const string path="Assets/Materials/TajFountainStream.mat";
        Material material=AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader=Shader.Find("Universal Render Pipeline/Lit");
        if(!shader) return null;
        if(!material){ material=new Material(shader){name="TajFountainStream"}; AssetDatabase.CreateAsset(material,path); }
        material.shader=shader;
        material.SetColor("_BaseColor",new Color(.9f,.97f,1f,.68f));
        material.SetFloat("_Surface",1f); material.SetFloat("_Blend",0f);
        material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite",0f); material.SetFloat("_Cull",(float)CullMode.Off);
        material.SetFloat("_Smoothness",.98f); material.SetColor("_EmissionColor",new Color(.08f,.15f,.2f,1f));
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); material.SetOverrideTag("RenderType","Transparent"); material.renderQueue=(int)RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    static Material GetFountainDropletsMaterial()
    {
        const string path="Assets/Materials/TajFountainDroplets.mat";
        Material material=AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if(!shader) shader=Shader.Find("Universal Render Pipeline/Unlit");
        if(!shader) shader=Shader.Find("Sprites/Default");
        if(!shader) return null;
        if(!material){ material=new Material(shader){name="TajFountainDroplets"}; AssetDatabase.CreateAsset(material,path); }
        else material.shader=shader;
        material.SetColor("_BaseColor",Color.white); material.SetColor("_Color",Color.white);
        material.SetFloat("_Surface",1f); material.SetFloat("_Blend",0f);
        material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha); material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        material.SetFloat("_ZWrite",0f); material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.SetOverrideTag("RenderType","Transparent"); material.renderQueue=(int)RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    static void ConfigureFountainJet(ParticleSystem ps,Material material,float height)
    {
        var main=ps.main; main.loop=true; main.playOnAwake=true; main.startLifetime=new ParticleSystem.MinMaxCurve(.72f,1.2f);
        float gravity=1.1f; main.gravityModifier=gravity;
        main.startSpeed=Mathf.Sqrt(2f*9.81f*gravity*height);
        main.startSize=new ParticleSystem.MinMaxCurve(.075f,.14f);
        main.startColor=new ParticleSystem.MinMaxGradient(new Color(1f,1f,1f,.96f),new Color(.62f,.88f,1f,.9f));
        main.maxParticles=650; main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=ps.emission; emission.rateOverTime=520f;
        var shape=ps.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Cone; shape.rotation=Vector3.zero; shape.angle=5.5f; shape.radius=.025f; shape.length=.02f;
        var noise=ps.noise; noise.enabled=true; noise.strength=.34f; noise.frequency=.62f; noise.scrollSpeed=.45f; noise.damping=true;
        var color=ps.colorOverLifetime; color.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(new Color(.48f,.78f,1f),1f)},new[]{new GradientAlphaKey(.82f,0f),new GradientAlphaKey(.02f,1f)});
        color.color=new ParticleSystem.MinMaxGradient(gradient);
        var renderer=ps.GetComponent<ParticleSystemRenderer>(); renderer.material=material;
        renderer.renderMode=ParticleSystemRenderMode.Billboard; renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
    }

    static void ConfigureFountainSplash(ParticleSystem ps,Material material,float poolWidth)
    {
        var main=ps.main; main.loop=true; main.playOnAwake=true; main.startLifetime=new ParticleSystem.MinMaxCurve(.2f,.48f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.35f,1.1f); main.startSize=new ParticleSystem.MinMaxCurve(.018f,.048f);
        main.startColor=new Color(.84f,.94f,1f,.8f); main.gravityModifier=.8f; main.maxParticles=90; main.simulationSpace=ParticleSystemSimulationSpace.Local;
        var emission=ps.emission; emission.rateOverTime=34f;
        var shape=ps.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Hemisphere; shape.radius=Mathf.Clamp(poolWidth*.016f,.035f,.09f);
        var color=ps.colorOverLifetime; color.enabled=true;
        var gradient=new Gradient(); gradient.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(new Color(.35f,.72f,1f),1f)},new[]{new GradientAlphaKey(.72f,0f),new GradientAlphaKey(0f,1f)});
        color.color=new ParticleSystem.MinMaxGradient(gradient);
        var renderer=ps.GetComponent<ParticleSystemRenderer>(); renderer.material=material;
        renderer.renderMode=ParticleSystemRenderMode.Billboard; renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
    }

    static void ConfigureFountainImpact(ParticleSystem ps,Material material)
    {
        var main=ps.main; main.loop=true; main.playOnAwake=true;
        main.startLifetime=new ParticleSystem.MinMaxCurve(.16f,.38f);
        main.startSpeed=new ParticleSystem.MinMaxCurve(.22f,.72f);
        main.startSize=new ParticleSystem.MinMaxCurve(.05f,.095f);
        main.startColor=new ParticleSystem.MinMaxGradient(new Color(1f,1f,1f,.88f),new Color(.58f,.82f,1f,.72f));
        main.gravityModifier=.9f; main.maxParticles=30; main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=ps.emission; emission.rateOverTime=8f;
        var shape=ps.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Cone; shape.rotation=Vector3.zero; shape.angle=48f; shape.radius=.018f; shape.length=.01f;
        var color=ps.colorOverLifetime; color.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(new Color(.58f,.82f,1f),1f)},new[]{new GradientAlphaKey(.82f,0f),new GradientAlphaKey(0f,1f)});
        color.color=new ParticleSystem.MinMaxGradient(gradient);
        var renderer=ps.GetComponent<ParticleSystemRenderer>(); renderer.material=material;
        renderer.renderMode=ParticleSystemRenderMode.Billboard; renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
    }
    static TajMahalRain CreateRainSystem(Camera camera,TajMahalLighting lighting,TajMahalCameraController cameraControl,Bounds siteBounds)
    {
        GameObject go=new GameObject("Weather | rain (key 5)");
        go.transform.position=new Vector3(siteBounds.center.x,siteBounds.max.y+22f,siteBounds.center.z);
        var ps=go.AddComponent<ParticleSystem>();
        var main=ps.main; main.loop=true; main.playOnAwake=false; main.duration=5f;
        main.startLifetime=3.2f; main.startSpeed=0f; main.startSize=.055f;
        main.startColor=lighting.RainTint; main.maxParticles=40000;
        main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.scalingMode=ParticleSystemScalingMode.Hierarchy;
        var emission=ps.emission; emission.enabled=true; emission.rateOverTime=12000f;
        var shape=ps.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Box;
        shape.scale=new Vector3(Mathf.Max(70f,siteBounds.size.x),.1f,Mathf.Max(70f,siteBounds.size.z));
        shape.position=Vector3.zero;
        var velocity=ps.velocityOverLifetime; velocity.enabled=true;
        velocity.space=ParticleSystemSimulationSpace.World;
        // All three axes must use the same curve mode in Unity's particle module.
        velocity.x=new ParticleSystem.MinMaxCurve(-1.5f,1.5f);
        velocity.y=new ParticleSystem.MinMaxCurve(-35f,-32f);
        velocity.z=new ParticleSystem.MinMaxCurve(-1.5f,1.5f);
        var color=ps.colorOverLifetime; color.enabled=true;
        var gradient=new Gradient();
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0f),new GradientColorKey(Color.white,1f)},
            new[]{new GradientAlphaKey(.82f,0f),new GradientAlphaKey(.08f,1f)});
        color.color=new ParticleSystem.MinMaxGradient(gradient);
        var renderer=ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode=ParticleSystemRenderMode.Stretch;
        renderer.lengthScale=2.2f; renderer.velocityScale=.12f;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        Shader shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if(!shader) shader=Shader.Find("Universal Render Pipeline/Unlit");
        if(!shader) shader=Shader.Find("Sprites/Default");
        if(shader)
        {
            var material=AssetDatabase.LoadAssetAtPath<Material>(RainPath);
            if(!material){material=new Material(shader){name="Rain | lighting-aware drops"};AssetDatabase.CreateAsset(material,RainPath);}
            else material.shader=shader;
            if(material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",Color.white);
            if(material.HasProperty("_Color")) material.SetColor("_Color",Color.white);
            material.renderQueue=(int)RenderQueue.Transparent;
            renderer.sharedMaterial=material;
        }
        var rain=go.AddComponent<TajMahalRain>();
        rain.particles=ps; rain.lighting=lighting; rain.cameraController=cameraControl;
        rain.viewCamera=camera; rain.siteBounds=siteBounds;
        return rain;
    }
}
