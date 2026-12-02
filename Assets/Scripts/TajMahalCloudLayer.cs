using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Creates slow moving, volumetric cloud banks above the Taj Mahal grounds.</summary>
public sealed class TajMahalCloudLayer : MonoBehaviour
{
    const string RootName = "Procedural Cloud Layer";
    static readonly int[][] Tetrahedra = {
        new[]{0,5,1,6}, new[]{0,1,2,6}, new[]{0,2,3,6},
        new[]{0,3,7,6}, new[]{0,7,4,6}, new[]{0,4,5,6}
    };
    static readonly int[,] Edges = {{0,1},{0,2},{0,3},{1,2},{1,3},{2,3}};
    readonly List<Transform> banks = new List<Transform>();
    Vector3 drift = new Vector3(1, 0, .22f);

    public static void CreateIfMissing()
    {
        if (GameObject.Find("Photoreal Cloud Banks")) return;
        if (GameObject.Find("Imported Asset Clouds")) return;
        if (GameObject.Find(RootName)) return;
        Renderer[] renderers = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) if (r) bounds.Encapsulate(r.bounds);
        var root = new GameObject(RootName);
        var layer = root.AddComponent<TajMahalCloudLayer>();
        layer.Build(bounds);
    }

    void Build(Bounds estate)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) shader = Shader.Find("Standard");
        if (!shader) shader = Shader.Find("Diffuse");
        if (!shader) { Debug.LogWarning("Clouds skipped: no compatible lit shader found."); return; }
        var material = new Material(shader) { name = "Soft Cloud Lighting" };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", new Color(.91f,.94f,.98f));
        if (material.HasProperty("_Color")) material.SetColor("_Color", new Color(.91f,.94f,.98f));
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .04f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0);
        var underside = new Material(material) { name = "Cloud Underside" };
        Color shade = new Color(.82f,.85f,.90f);
        if (underside.HasProperty("_BaseColor")) underside.SetColor("_BaseColor", shade);
        if (underside.HasProperty("_Color")) underside.SetColor("_Color", shade);

        int count = 9;
        float altitude = estate.max.y + Mathf.Max(48f, estate.size.y * .48f);
        var random = new System.Random(78123);
        for (int i = 0; i < count; i++)
        {
            float x = (float)(random.NextDouble() * 1.7 - .85) * estate.extents.x;
            float z = (float)(random.NextDouble() * 1.5 - .75) * estate.extents.z;
            Vector3 center = new Vector3(estate.center.x + x,
                altitude + 3.5f * (float)(random.NextDouble() - .5), estate.center.z + z);
            float width = Mathf.Clamp(Mathf.Max(estate.size.x, estate.size.z) * (.085f + .018f * (i % 4)), 32f, 76f);
            var obj = new GameObject("Cloud Bank " + (i + 1));
            obj.transform.SetParent(transform, false);
            obj.transform.position = center;
            obj.transform.rotation = Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0);
            obj.AddComponent<MeshFilter>().sharedMesh = CreateCloudMesh(width, width * .67f, width * .60f, i * 31 + 9);
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { material, underside };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            banks.Add(obj.transform);
        }
        Debug.Log("Cloud layer ready: 9 volumetric banks.");
    }

    void Update()
    {
        float wind = Time.deltaTime * .38f;
        foreach (Transform bank in banks) if (bank) bank.position += drift * wind;
    }

    static Mesh CreateCloudMesh(float width, float depth, float height, int seed)
    {
        // A sampled, overlapping density field produces one continuous, softly lobed cloud volume.
        int nx = 30, ny = 12, nz = 20;
        Vector3 size = new Vector3(width, height, depth);
        Vector3 step = new Vector3(width / nx, height / ny, depth / nz);
        var density = new float[(nx + 1) * (ny + 1) * (nz + 1)];
        int Index(int x, int y, int z) => (y * (nz + 1) + z) * (nx + 1) + x;
        for (int y = 0; y <= ny; y++) for (int z = 0; z <= nz; z++) for (int x = 0; x <= nx; x++)
        {
            float px = x / (float)nx - .5f, py = y / (float)ny, pz = z / (float)nz - .5f;
            float d = Gaussian(px, py, pz, 0, .25f, 0, .37f, .20f, .36f) * .86f;
            // Irregular, overlapping upper lobes; slight deterministic variation avoids repetition.
            for (int l = 0; l < 7; l++)
            {
                float lx = -.32f + l * .107f + Mathf.Sin(seed * 1.7f + l * 2.2f) * .018f;
                float ly = .37f + .08f * Mathf.Sin(seed + l * 1.9f);
                float lz = Mathf.Sin(seed * .7f + l * 2.6f) * .10f;
                float rx = .18f + .018f * Mathf.Sin(l * 3.1f + seed);
                float rz = .29f + .025f * Mathf.Sin(seed + l);
                d += Gaussian(px, py, pz, lx, ly, lz, rx, .30f, rz) * 1.15f;
            }
            // Subtle low frequency waviness on the silhouette.
            float noise = Mathf.Sin((px * 8 + seed) * 1.7f) * Mathf.Sin((pz * 7 - seed) * 1.9f) * .035f;
            density[Index(x,y,z)] = d + noise;
        }

        var vertices = new List<Vector3>(); var top = new List<int>(); var sides = new List<int>();
        var sharedVertices = new Dictionary<Vector3Int, int>();
        Vector3[] p = new Vector3[8]; float[] v = new float[8];
        float iso = .48f;
        for (int y = 0; y < ny; y++) for (int z = 0; z < nz; z++) for (int x = 0; x < nx; x++)
        {
            p[0]=Point(x,y,z); p[1]=Point(x+1,y,z); p[2]=Point(x+1,y,z+1); p[3]=Point(x,y,z+1);
            p[4]=Point(x,y+1,z); p[5]=Point(x+1,y+1,z); p[6]=Point(x+1,y+1,z+1); p[7]=Point(x,y+1,z+1);
            v[0]=density[Index(x,y,z)]; v[1]=density[Index(x+1,y,z)]; v[2]=density[Index(x+1,y,z+1)]; v[3]=density[Index(x,y,z+1)];
            v[4]=density[Index(x,y+1,z)]; v[5]=density[Index(x+1,y+1,z)]; v[6]=density[Index(x+1,y+1,z+1)]; v[7]=density[Index(x,y+1,z+1)];
            for (int ti=0;ti<Tetrahedra.Length;ti++) Polygonize(Tetrahedra[ti],p,v,iso,vertices,sharedVertices,top,sides);
        }
        var mesh = new Mesh { name = "Sculpted Cloud Volume", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices); mesh.subMeshCount=2; mesh.SetTriangles(top,0); mesh.SetTriangles(sides,1);
        mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;

        Vector3 Point(int x,int y,int z) => new Vector3((x/(float)nx-.5f)*size.x, y/(float)ny*size.y, (z/(float)nz-.5f)*size.z);
    }

    static float Gaussian(float x,float y,float z,float cx,float cy,float cz,float rx,float ry,float rz)
    {
        float dx=(x-cx)/rx, dy=(y-cy)/ry, dz=(z-cz)/rz;
        return Mathf.Exp(-2f*(dx*dx+dy*dy+dz*dz));
    }

    static void Polygonize(int[] tet, Vector3[] p, float[] values, float iso, List<Vector3> vertices, Dictionary<Vector3Int,int> sharedVertices, List<int> top, List<int> sides)
    {
        int insideCount=0; Vector3 insideCenter=Vector3.zero,outsideCenter=Vector3.zero;
        for(int i=0;i<4;i++) if(values[tet[i]]>=iso){insideCount++;insideCenter+=p[tet[i]];} else outsideCenter+=p[tet[i]];
        if(insideCount==0||insideCount==4)return;
        insideCenter/=insideCount; outsideCenter/=(4-insideCount);
        Vector3[] intersections=new Vector3[6]; int n=0;
        for(int e=0;e<6;e++)
        {
            int a=tet[Edges[e,0]], b=tet[Edges[e,1]];
            if((values[a]>=iso)==(values[b]>=iso))continue;
            float t=(iso-values[a])/(values[b]-values[a]); intersections[n++]=Vector3.LerpUnclamped(p[a],p[b],t);
        }
        if(n<3)return;
        // Sort intersection polygon around its center, then orient its normal toward the outside.
        Vector3 center=Vector3.zero; for(int i=0;i<n;i++)center+=intersections[i]; center/=n;
        Vector3 normal=(outsideCenter-insideCenter).normalized;
        Vector3 axis=Vector3.Cross(normal,Mathf.Abs(normal.y)<.9f?Vector3.up:Vector3.right).normalized;
        Vector3 axis2=Vector3.Cross(normal,axis).normalized;
        for(int i=0;i<n;i++) for(int j=i+1;j<n;j++)
        {
            float ai=Mathf.Atan2(Vector3.Dot(intersections[i]-center,axis2),Vector3.Dot(intersections[i]-center,axis));
            float aj=Mathf.Atan2(Vector3.Dot(intersections[j]-center,axis2),Vector3.Dot(intersections[j]-center,axis));
            if(aj<ai){Vector3 tmp=intersections[i];intersections[i]=intersections[j];intersections[j]=tmp;}
        }
        List<int> target = normal.y>.20f?top:sides;
        for(int i=1;i<n-1;i++) AddTriangle(intersections[0],intersections[i],intersections[i+1],normal,target,vertices,sharedVertices);
    }

    static void AddTriangle(Vector3 a,Vector3 b,Vector3 c,Vector3 outward,List<int> target,List<Vector3> vertices,Dictionary<Vector3Int,int> sharedVertices)
    {
        if(Vector3.Dot(Vector3.Cross(b-a,c-a),outward)<0){Vector3 t=b;b=c;c=t;}
        target.Add(VertexIndex(a,vertices,sharedVertices));
        target.Add(VertexIndex(b,vertices,sharedVertices));
        target.Add(VertexIndex(c,vertices,sharedVertices));
    }

    static int VertexIndex(Vector3 point,List<Vector3> vertices,Dictionary<Vector3Int,int> sharedVertices)
    {
        const float precision=1000f;
        var key=new Vector3Int(Mathf.RoundToInt(point.x*precision),Mathf.RoundToInt(point.y*precision),Mathf.RoundToInt(point.z*precision));
        if(sharedVertices.TryGetValue(key,out int index)) return index;
        index=vertices.Count;vertices.Add(point);sharedVertices.Add(key,index);return index;
    }
}
