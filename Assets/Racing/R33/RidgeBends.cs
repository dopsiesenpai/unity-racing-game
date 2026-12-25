using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Sample by metres so tightly spaced points at hairpins don't crowd the fixtures.
public sealed class RidgeBends : MonoBehaviour
{
    static readonly Color WarningAmber = new(1f, .69f, .045f);
    static readonly Color WarningInk = new(.025f, .023f, .018f);
    static readonly (float metres, string label)[] FinishMarkers =
    {
        (1000f, "1 km"), (750f, "750 m"), (500f, "500 m"), (400f, "400 m"),
        (300f, "300 m"), (200f, "200 m"), (100f, "100 m"), (0f, "FINISH")
    };

    readonly List<Vector3> sockets = new();
    readonly List<Light> pool = new();
    readonly List<Material> materials = new();
    readonly List<Mesh> meshes = new();
    readonly List<CombineInstance> pieces = new();
    Mesh cube;
    [SerializeField, HideInInspector] Transform fixtures;
    Vector3 lastPosition = Vector3.positiveInfinity;

    void Box(Vector3 position, Quaternion rotation, Vector3 size)
    {
        pieces.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(position, rotation, size) });
    }

    void Batch(string label, Color color, bool lit)
    {
        var obj = new GameObject(label, typeof(MeshFilter),typeof(MeshRenderer));
        obj.transform.SetParent(fixtures,false);
        var mesh = new Mesh { name = label, indexFormat = IndexFormat.UInt32 };
        mesh.CombineMeshes(pieces.ToArray());
        meshes.Add(mesh);
        pieces.Clear();
        var material = new Material(Shader.Find(lit ? "Universal Render Pipeline/Lit" : "Universal Render Pipeline/Unlit"));
        material.SetColor("_BaseColor",color);
        materials.Add(material);
        obj.GetComponent<MeshFilter>().sharedMesh = mesh;
        obj.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    public void Build(Vector3[] road, int finishIndex = -1)
    {
        fixtures = new GameObject("Ridge bend lighting").transform;
        cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        int n = road.Length;
        int Step(int start,int direction,float distance)
        {
            int i=start;
            for(int k=0;k<n && distance>0;k++){
                int j=(i+direction+n)%n;
                distance-=Vector3.Distance(road[i],road[j]);
                i=j;
            }
            return i;
        }
        Vector3 Forward(int i) => Vector3.ProjectOnPlane(road[(i+1)%n]-road[(i+n-1)%n],Vector3.up).normalized;
        var signs = new List<(Vector3 pos, Quaternion rot, float side, Warning kind)>();
        var bends = new List<(int entry,float start,float end,float sweep,float peak)>();
        float lastLamp=-100, travelled=0;
        // Accumulate signed heading through a bend, including its easing at both ends.
        int entry=-1;
        float start=0, end=0, sweep=0, peak=0;
        void FinishBend(){
            if(Mathf.Abs(sweep)>=23) bends.Add((entry,start,end,sweep,peak));
            entry=-1;
            sweep=peak=0;
        }
        for(int i=0;i<n;i++){
            if(i>0)travelled+=Vector3.Distance(road[i],road[i-1]);
            float turn=Vector3.SignedAngle(Forward(Step(i,-1,16)),Forward(Step(i,1,16)),Vector3.up);
            float delta=Vector3.SignedAngle(Forward(i),Forward((i+1)%n),Vector3.up);
            if(entry>=0 && (travelled-end>18 || (Mathf.Abs(turn)>7 && turn*sweep<0)))
                FinishBend();
            if(Mathf.Abs(turn)>=7 && delta*turn>0){
                if(entry<0){entry=i;start=travelled;}
                end=travelled;
                sweep+=delta;
                peak=Mathf.Max(peak,Mathf.Abs(turn));
            }
            if(Mathf.Abs(turn)<14)continue;
            float side=Mathf.Sign(turn);
            Vector3 right=Vector3.Cross(Vector3.up,Forward(i));
            if(travelled-lastLamp>=30){
                var foot=road[i]-right*side*6.32f;
                var arm=right*side;
                Box(foot+Vector3.up*3.1f,Quaternion.identity,new Vector3(.12f,6.8f,.12f));
                Box(foot+Vector3.up*6.45f+arm*1.65f,Quaternion.LookRotation(arm),new Vector3(.1f,.12f,3.4f));
                sockets.Add(foot+Vector3.up*6.29f+arm*3.23f);
                lastLamp=travelled;
            }
        }
        FinishBend();
        for(int i=0;i<bends.Count;i++){
            var bend=bends[i];
            float side=Mathf.Sign(bend.sweep);
            Warning kind=Classify(bend.sweep,bend.peak);
            // A short tangent between opposite bends calls for a reverse-curve sign.
            // Never swallow a hairpin into a generic winding-road warning.
            if(kind!=Warning.Hairpin){
                int first=i;
                while(i+1<bends.Count){
                    var next=bends[i+1];
                    if(next.start-bends[i].end>68 || next.sweep*bends[i].sweep>=0 ||
                       Classify(next.sweep,next.peak)==Warning.Hairpin)break;
                    i++;
                }
                if(i>first)kind=i==first+1?Warning.Reverse:Warning.Winding;
            }
            int approach=Step(bend.entry,-1,kind==Warning.Hairpin?88:64);
            var facing=Quaternion.LookRotation(Forward(approach));
            var basePoint=road[approach]+facing*Vector3.right*6.22f;
            signs.Add((basePoint+Vector3.up*2.16f,facing,side,kind));
            Box(basePoint+Vector3.up*.95f,facing,new Vector3(.075f,2.4f,.075f));
        }
        Batch("Steel poles",new Color(.29f,.31f,.34f),true);
        foreach(var p in sockets)Box(p,Quaternion.identity,new Vector3(.54f,.11f,.36f));
        Batch("Lamp lenses",new Color(4,3.4f,2.6f),false);
        foreach(var s in signs)Box(s.pos,s.rot*Quaternion.Euler(0,0,45),new Vector3(1.38f,1.38f,.05f));
        Batch("Amber warnings",WarningAmber,false);
        foreach(var s in signs){
            void Stroke(Vector2 a,Vector2 b){
                Vector2 v=b-a;
                var center=new Vector3(s.side*(a.x+b.x)*.5f,(a.y+b.y)*.5f,-.033f);
                Box(s.pos+s.rot*center,s.rot*Quaternion.Euler(0,0,-s.side*Mathf.Atan2(v.x,v.y)*Mathf.Rad2Deg),new Vector3(.091f,v.magnitude+.035f,.012f));
            }
            var path=Symbol(s.kind);
            for(int j=1;j<path.Length;j++)Stroke(path[j-1],path[j]);
            var tip=path[path.Length-1];
            var direction=(tip-path[path.Length-2]).normalized;
            var across=new Vector2(-direction.y,direction.x);
            foreach(float x in new[]{-.135f,.135f})Stroke(tip,tip-direction*.16f+across*x);
        }
        Batch("Bend symbols",WarningInk,false);
        if (finishIndex >= 0) BuildFinishMarkers(road, finishIndex);
        for(int i=0;i<Mathf.Min(6,sockets.Count);i++){
            var lamp=new GameObject("Road spotlight").AddComponent<Light>();
            lamp.transform.SetParent(fixtures,false);
            lamp.type=LightType.Spot;
            lamp.range=20;
            lamp.spotAngle=112;
            lamp.innerSpotAngle=65;
            lamp.intensity=165;
            lamp.color=new Color(1,.84f,.64f);
            lamp.shadows=LightShadows.None;
            pool.Add(lamp);
        }
        UpdateLights();
    }

    void BuildFinishMarkers(Vector3[] road, int finishIndex)
    {
        var markerRoot = new GameObject("Finish Approach Signs").transform;
        markerRoot.SetParent(fixtures, false);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var roadCollider = GameObject.Find("Road")?.GetComponent<MeshCollider>();
        var poses = new (Vector3 foot, Quaternion facing)[FinishMarkers.Length];
        for (int i = 0; i < FinishMarkers.Length; i++)
        {
            var (position, forward) = BeforeFinish(road, finishIndex, FinishMarkers[i].metres);
            var facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, Vector3.up));
            var right = facing * Vector3.right;
            float sideOffset = 6.22f;
            if (roadCollider)
            {
                float edge = 5.5f;
                while (edge < 10f &&
                       roadCollider.Raycast(new Ray(position + right * edge + Vector3.up * 5f, Vector3.down),
                           out _, 10f))
                    edge += .25f;
                // Use the inner shoulder so the guardrail and pine branches stay behind the sign.
                sideOffset = edge - 1.4f;
            }

            Vector3 foot = position + right * sideOffset;
            poses[i] = (foot, facing);
            Box(foot + Vector3.up * 1.1f, facing, new Vector3(.09f, 2.9f, .09f));
        }
        Batch("Finish sign posts", new Color(.29f, .31f, .34f), true);

        for (int i = 0; i < poses.Length; i++)
        {
            var (foot, facing) = poses[i];
            bool finish = FinishMarkers[i].metres == 0f;
            var center = foot + Vector3.up * (finish ? 2.8f : 2.55f);
            float plate = finish ? 2.08f : 1.72f;
            Box(center, facing * Quaternion.Euler(0, 0, 45f), new Vector3(plate, plate, .05f));

            var board = new GameObject(FinishMarkers[i].label, typeof(TextMesh));
            board.transform.SetParent(markerRoot, false);
            board.transform.SetPositionAndRotation(center - facing * Vector3.forward * .032f, facing);
            var text = board.GetComponent<TextMesh>();
            text.font = font;
            text.fontSize = 96;
            text.fontStyle = FontStyle.Bold;
            text.color = WarningInk;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.text = FinishMarkers[i].label;
            var renderer = board.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Vector3 size = renderer.localBounds.size;
            float glyphHeight = finish ? .63f : .54f;
            float glyphWidth = finish ? 2.12f : 1.71f;
            board.transform.localScale = Vector3.one *
                Mathf.Min(glyphWidth / Mathf.Max(.001f, size.x), glyphHeight / Mathf.Max(.001f, size.y));
        }
        Batch("Amber finish boards", WarningAmber, false);
    }

    static (Vector3 position, Vector3 forward) BeforeFinish(Vector3[] road, int finishIndex, float metres)
    {
        int next = (finishIndex + 1) % road.Length;
        if (metres == 0f)
            return (road[finishIndex], road[next] - road[finishIndex]);

        int end = finishIndex;
        for (int steps = 0; steps < road.Length; steps++)
        {
            int start = (end + road.Length - 1) % road.Length;
            Vector3 span = road[end] - road[start];
            float length = span.magnitude;
            if (length > 0f && metres <= length)
                return (road[end] - span * (metres / length), span);
            metres -= length;
            end = start;
        }
        return (road[finishIndex], road[next] - road[finishIndex]);
    }

    enum Warning { Curve, SharpTurn, Hairpin, Reverse, Winding }

    static Warning Classify(float sweep,float peak)
    {
        if(Mathf.Abs(sweep)>=138)return Warning.Hairpin;
        if(Mathf.Abs(sweep)>=72 || peak>=34)return Warning.SharpTurn;
        return Warning.Curve;
    }

    // Each symbol starts at the bottom and bends right first. Stroke mirrors left bends.
    static Vector2[] Symbol(Warning kind) => kind switch
    {
        Warning.Hairpin => new Vector2[]{new(-.23f,-.46f),new(-.23f,.18f),new(-.16f,.32f),new(0,.38f),new(.16f,.32f),new(.23f,.18f),new(.23f,-.21f)},
        Warning.SharpTurn => new Vector2[]{new(-.21f,-.46f),new(-.21f,.12f),new(-.17f,.18f),new(.43f,.18f)},
        Warning.Reverse => new Vector2[]{new(-.22f,-.51f),new(-.22f,-.32f),new(.19f,-.11f),new(.19f,.06f),new(-.14f,.25f),new(-.14f,.51f)},
        Warning.Winding => new Vector2[]{new(-.13f,-.57f),new(-.13f,-.43f),new(.17f,-.26f),new(.17f,-.17f),new(-.17f,0),new(-.17f,.11f),new(.1f,.27f),new(.1f,.54f)},
        _ => new Vector2[]{new(-.19f,-.48f),new(-.19f,-.2f),new(-.15f,-.02f),new(-.05f,.13f),new(.1f,.25f),new(.35f,.36f)}
    };

    void LateUpdate()
    {
        // A Play Mode script reload clears the runtime lists without rerunning Start.
        if(pool.Count == 0 || !fixtures || !pool[0])
        {
            var race = GetComponent<R33Race>();
            if(!race || !race.car || !race.car.route || race.car.route.Center.Length < 2) return;
            ReleaseFixtures();
            lastPosition = Vector3.positiveInfinity;
            Build(race.car.route.Center, race.FinishBoardIndex);
            return;
        }
        UpdateLights();
    }

    void UpdateLights()
    {
        if((transform.position-lastPosition).sqrMagnitude<16)return;
        lastPosition=transform.position;
        var focus=lastPosition+transform.forward*32;
        sockets.Sort((a,b)=>(a-focus).sqrMagnitude.CompareTo((b-focus).sqrMagnitude));
        for(int i=0;i<pool.Count;i++){
            var p=sockets[i];
            pool[i].enabled=(p-lastPosition).sqrMagnitude<145*145;
            pool[i].transform.SetPositionAndRotation(p,Quaternion.LookRotation(Vector3.down*6.3f+Vector3.ProjectOnPlane(p-lastPosition,Vector3.up).normalized*.3f,Vector3.forward));
        }
    }

    void OnDestroy() => ReleaseFixtures();

    void ReleaseFixtures()
    {
        if(fixtures){
            fixtures.gameObject.SetActive(false);
            Destroy(fixtures.gameObject);
        }
        sockets.Clear();
        pool.Clear();
        pieces.Clear();
        foreach(var mesh in meshes)Destroy(mesh);
        foreach(var material in materials)Destroy(material);
        meshes.Clear();
        materials.Clear();
    }
}
