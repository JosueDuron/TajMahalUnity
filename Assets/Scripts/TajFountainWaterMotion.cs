using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter))]
public sealed class TajFountainWaterMotion : MonoBehaviour
{
    Mesh waterMesh;
    Vector3[] restVertices;
    Vector3[] movingVertices;
    Vector2[] alongArc;
    Vector2[] arcIds;

    void Awake()
    {
        MeshFilter filter=GetComponent<MeshFilter>();
        waterMesh=filter.mesh;
        restVertices=waterMesh.vertices;
        movingVertices=new Vector3[restVertices.Length];
        alongArc=waterMesh.uv;
        arcIds=waterMesh.uv2;
    }

    void LateUpdate()
    {
        if(waterMesh==null||alongArc.Length!=restVertices.Length) return;
        float time=Time.time;
        for(int i=0;i<restVertices.Length;i++)
        {
            float u=alongArc[i].x;
            float phase=(arcIds.Length==restVertices.Length?arcIds[i].x:0f)*2.399f;
            float envelope=Mathf.Sin(Mathf.PI*u);
            Vector3 p=restVertices[i];
            p.x+=envelope*.012f*Mathf.Sin(time*2.3f+u*5f+phase);
            p.z+=envelope*.012f*Mathf.Sin(time*1.9f+u*4.2f+phase*1.37f);
            p.y+=envelope*.006f*Mathf.Sin(time*2.8f+u*7f+phase*.83f);
            movingVertices[i]=p;
        }
        waterMesh.vertices=movingVertices;
        waterMesh.RecalculateNormals();
    }

    void OnDestroy()
    {
        if(waterMesh!=null) Destroy(waterMesh);
    }
}
