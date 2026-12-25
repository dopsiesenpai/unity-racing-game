using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Replace each streamed pair of crossed pine cards with one tree at its original base.
public sealed class RidgeForest : MonoBehaviour
{
    RidgeVerge.Patch trunk, crown;
    Mesh cards;

    void Awake()
    {
        var patches = FindObjectsByType<RidgeVerge>().SelectMany(v => v.patches).Where(p => p.mesh).ToArray();
        trunk = patches.First(p => p.mesh.name == "Trunk");
        crown = patches.First(p => p.mesh.name == "Crown");
        cards = new Mesh { name = "Distant pine silhouette" };
        cards.vertices = new[] {
            new Vector3(-.5f,0,0),new Vector3(.5f,0,0),new Vector3(.5f,1,0),new Vector3(-.5f,1,0),
            new Vector3(0,0,-.5f),new Vector3(0,0,.5f),new Vector3(0,1,.5f),new Vector3(0,1,-.5f)
        };
        cards.uv = new[]{ Vector2.zero,Vector2.right,Vector2.one,Vector2.up,
                           Vector2.zero,Vector2.right,Vector2.one,Vector2.up };
        cards.triangles = new[]{0,1,2,0,2,3,4,5,6,4,6,7};
        cards.RecalculateNormals();
        SceneManager.sceneLoaded += ConvertSector;
        for(int i=0;i<SceneManager.sceneCount;i++)
            ConvertSector(SceneManager.GetSceneAt(i),LoadSceneMode.Additive);
    }

    void ConvertSector(Scene scene, LoadSceneMode mode)
    {
        if(!scene.isLoaded)return;
        foreach(var root in scene.GetRootGameObjects())
        {
            string name = root.name;
            if(!(name.StartsWith("Tall") || name.StartsWith("Young")))continue;
            if(!int.TryParse(name.Substring(name.StartsWith("Tall")?4:5),out _))continue;
            if(!root.TryGetComponent<MeshFilter>(out var filter) || root.GetComponent<RidgeVerge>())continue;
            var renderer = root.GetComponent<MeshRenderer>();
            var mesh = filter.sharedMesh;
            if(!renderer || !mesh || !mesh.isReadable || mesh.vertexCount%8!=0)continue;
            var vertices = mesh.vertices;
            int count = vertices.Length/8;
            var bases = new Vector3[count];
            var rotations = new Quaternion[count];
            var scales = new Vector3[count];
            var cardScales = new Vector3[count];
            for(int i=0;i<count;i++)
            {
                int j=i*8;
                Vector3 a=root.transform.TransformPoint(vertices[j]);
                Vector3 b=root.transform.TransformPoint(vertices[j+1]);
                float height=Vector3.Distance(b,root.transform.TransformPoint(vertices[j+2]));
                float width=Vector3.Distance(a,b);
                bases[i]=(a+b)*.5f;
                rotations[i]=Quaternion.LookRotation(Vector3.Cross(b-a,Vector3.up));
                float spread=width/crown.mesh.bounds.size.x;
                scales[i]=new Vector3(spread,height/crown.mesh.bounds.max.y,spread);
                cardScales[i]=new Vector3(width,height,width);
            }
            RidgeVerge.Patch Trees(Mesh shape,Material surface,bool distant=false) => new RidgeVerge.Patch {
                mesh=shape, material=surface,positions=bases,rotations=rotations,
                scales=distant?cardScales:scales,
                minimumRange=distant?RidgeVerge.TreeDistance:0,
                range=distant?1000:RidgeVerge.TreeDistance
            };
            var forest=root.AddComponent<RidgeVerge>();
            forest.bounds=renderer.bounds;
            forest.bounds.Expand(10);
            forest.patches=new[]{Trees(trunk.mesh,trunk.material),Trees(crown.mesh,crown.material),
                Trees(cards,renderer.sharedMaterial,true)};
            renderer.enabled=false;
        }
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= ConvertSector;
        if(cards)Destroy(cards);
    }
}
