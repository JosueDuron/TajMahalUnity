using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

static class PillarLevelDiagnostics
{
    [MenuItem("Taj Mahal/Diagnosticar soportes altos")]
    static void Run()
    {
        var root=GameObject.Find("Taj Mahal and Charbagh | static environment");
        if(!root){ Debug.LogError("No se encontró la raíz del Taj Mahal."); return; }
        var renderers=root.GetComponentsInChildren<Renderer>(true);
        var candidates=renderers
            .Where(r=>r&&r.bounds.size.y>3f&&Mathf.Abs(r.bounds.center.x)<45f&&Mathf.Abs(r.bounds.center.z)<45f)
            .OrderByDescending(r=>r.bounds.size.y)
            .Take(100);
        var sb=new StringBuilder("PI L L A R  C A N D I D A T E S\n");
        foreach(var r in candidates)
        {
            var b=r.bounds;
            sb.AppendLine($"{r.name} | center=({b.center.x:F2},{b.center.y:F2},{b.center.z:F2}) bottom={b.min.y:F2} size=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2})");
        }
        var horizontal=renderers.Where(r=>r&&r.bounds.size.y<.5f&&r.bounds.size.x>12f&&r.bounds.size.z>12f)
            .OrderByDescending(r=>r.bounds.size.x*r.bounds.size.z).Take(25);
        sb.AppendLine("FLOOR CANDIDATES");
        foreach(var r in horizontal)
        {
            var b=r.bounds;
            sb.AppendLine($"{r.name} | center=({b.center.x:F2},{b.center.y:F2},{b.center.z:F2}) top={b.max.y:F2} size=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2})");
        }
        Debug.Log(sb.ToString());
    }
}
