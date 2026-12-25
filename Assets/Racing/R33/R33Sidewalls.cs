using UnityEngine;

// Two offset patches of sidewall ink make rotation legible even on a five-spoke rim.
public sealed class R33Sidewalls
{
    readonly Mesh marks;
    readonly Material ink;

    public R33Sidewalls(R33Drive car)
    {
        var rubber = System.Array.Find(car.spins[0].GetComponentsInChildren<MeshRenderer>(),
            r => r.name.StartsWith("Tire_"));
        if (!rubber || rubber.sharedMaterial.name.StartsWith("Tire_Rubber")) return;
        ink = new Material(rubber.sharedMaterial) { color = new Color(.47f,.46f,.43f) };
        ink.SetColor("_EmissionColor", new Color(.026f,.024f,.021f));

        const int segments = 8;
        var vertices = new Vector3[3*(segments+1)*2];
        var triangles = new int[3*segments*6];
        int v=0, index=0;
        void Arc(float start, float end, float width)
        {
            for (int j=0;j<=segments;j++)
            {
                float a = Mathf.Lerp(start,end,j/(float)segments)*Mathf.Deg2Rad;
                var radial = new Vector3(0,Mathf.Cos(a),Mathf.Sin(a));
                if (j<segments)
                {
                    triangles[index++]=v;
                    triangles[index++]=v+1;
                    triangles[index++]=v+2;
                    triangles[index++]=v+2;
                    triangles[index++]=v+1;
                    triangles[index++]=v+3;
                }
                vertices[v++]=Vector3.right*.123f+radial*(.264f-width);
                vertices[v++]=Vector3.right*.123f+radial*(.264f+width);
            }
        }
        Arc(-14,8,.008f);
        Arc(11,15,.008f);
        Arc(160,193,.003f);
        marks = new Mesh { name="R33 sidewall ink", vertices=vertices, triangles=triangles };
        marks.RecalculateNormals();
        foreach (var spin in car.spins)
        {
            var obj = new GameObject("Sidewall ink",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(spin,false);
            if (spin.parent.localPosition.x<0) obj.transform.localRotation=Quaternion.Euler(0,180,0);
            obj.GetComponent<MeshFilter>().sharedMesh=marks;
            var renderer=obj.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=ink;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    public void Dispose()
    {
        if (marks) Object.Destroy(marks);
        if (ink) Object.Destroy(ink);
    }
}
