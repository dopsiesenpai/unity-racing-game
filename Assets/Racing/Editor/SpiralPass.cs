using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;
public static class SpiralPass {
public static string Build(){
var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if(scene.isDirty)return "dirty";
EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
System.IO.File.Copy("Temp/BeforeSpiral.unity","Assets/Scenes/R33Ridge.unity",true);
for(int g=1;g<10;g++)System.IO.File.Copy("Temp/Grove"+g+".unity","Assets/Racing/RidgeBase/Grove"+g+".unity",true);
AssetDatabase.Refresh();scene=EditorSceneManager.OpenScene("Assets/Scenes/R33Ridge.unity");
var route=Object.FindAnyObjectByType<R33Drive>().route;
var old=route.Center.ToArray();
var next=old.ToArray();var flat=Object.Instantiate(route);for(int k=0;k<2000;k++)flat.Center[k].y=0;
var center=new Vector3(-270,0,625);
Vector3 Radial(float angle)=>new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
float start=-165*Mathf.Deg2Rad;
float sweep=2.5f*Mathf.PI;
Vector3 Loop(float t,float offset){
 float radius=530-335*t+offset;
 return center+radius*Radial(start-sweep*t);
}
void Curve(int first,int last,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
 for(int i=first;i<=last;i++){
 float t=(i-first)/(float)(last-first);
 float s=1-t;
 next[i]=a*s*s*s+3*b*s*s*t+3*c*s*t*t+d*t*t*t;
 }
}
Curve(210,300,old[210],old[210]+(old[211]-old[210]).normalized*92,Loop(0,0)-(Loop(.001f,0)-Loop(0,0)).normalized*78,Loop(0,0));
for(int i=300;i<=950;i++)next[i]=Loop((i-300)/650f,0);
var radial=Radial(start-sweep);
var summit=center+radial*128;
for(int i=950;i<=1010;i++){
 float a=(i-950)*Mathf.PI/60;
 next[i]=summit+67*(radial*Mathf.Cos(a)+Vector3.Cross(Vector3.up,radial)*Mathf.Sin(a));
}
for(int i=1010;i<=1440;i++)next[i]=Loop((1440-i)/430f,-134);
Curve(1440,1520,next[1440],next[1440]+(next[1440]-next[1439]).normalized*114,new Vector3(-491,0,395),new Vector3(-365,0,395));
Curve(1520,1610,next[1520],new Vector3(-190,0,395),old[1610]-(old[1611]-old[1610]).normalized*145,old[1610]);
var dist=new float[2001];
for(int i=0;i<2000;i++){
 next[i].y=0;
 dist[i+1]=dist[i]+Vector3.ProjectOnPlane(next[(i+1)%2000]-next[i],Vector3.up).magnitude;
}
float Rise(float x,float span){
 float d=Mathf.Clamp(x,0,span);
 float ease=135;
 float value=d<ease?d*d/(2*ease):d>span-ease?span-ease-(span-d)*(span-d)/(2*ease):d-ease*.5f;
 return value/(span-ease);
}
float Width(int i){
 float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(262,304,i))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1010,949,i));
 return Mathf.Lerp(4.5f+1.5f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(i*Mathf.PI/500)),6),3.8f,blend);
}
var before=new Vector3[2000];
var right=new Vector3[2000];
for(int i=0;i<2000;i++){
 next[i].y=235*(Rise(dist[i]-dist[300],dist[965]-dist[300])-Rise(dist[i]-dist[995],dist[1560]-dist[995]));
 int a=(i+1999)%2000,b=(i+1)%2000;
 before[i]=Vector3.Cross(Vector3.up,old[b]-old[a]).normalized;
 right[i]=Vector3.Cross(Vector3.up,next[b]-next[a]).normalized;
}
Vector3 Warp(Vector3 p,int fixedIndex=-1){
 int i=fixedIndex>=0?fixedIndex:flat.Nearest(new Vector3(p.x,0,p.z));
 int j=(i+1)%2000;
 if(Vector3.Dot(p-old[i],old[j]-old[i])<0){j=i;i=(i+1999)%2000;}
 var ab=Vector3.ProjectOnPlane(old[j]-old[i],Vector3.up);
 float t=fixedIndex>=0?(fixedIndex==i?0:1):Mathf.Clamp01(Vector3.Dot(p-old[i],ab)/ab.sqrMagnitude);
 var offset=p-Vector3.Lerp(old[i],old[j],t);
 float lateral=Vector3.Dot(offset,Vector3.Lerp(before[i],before[j],t).normalized);
 float width=Mathf.Lerp(Width(i),Width(j),t);
 float oldWidth=4.5f+1.5f*Mathf.Pow(Mathf.Max(0,Mathf.Cos((i+t)*Mathf.PI/500)),6);
 float d=Mathf.Abs(lateral)-oldWidth;
 float rise=offset.y;
 if(i>=205&&i<=1620){
 float fade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(205,275,i))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1620,1570,i));
 float shape=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,34,d));
 float sign=i<980?1:-1;
 rise+=fade*shape*(sign*Mathf.Sign(lateral)*32-offset.y*.8f);
 }
 return Vector3.Lerp(next[i],next[j],t)+Vector3.Lerp(right[i],right[j],t).normalized*Mathf.Sign(lateral)*(width+d)+Vector3.up*rise;
}

var meshes=new Dictionary<Mesh,Mesh>();
string dir="Assets/Racing/SpiralRidge/";
Mesh Adapt(Mesh m){
 if(meshes.TryGetValue(m,out var cached))return cached;
 var copy=Object.Instantiate(m);
 copy.vertices=m.vertices.Select((p,n)=>Warp(p,m.vertexCount==80000?n%40000/20:-1)).ToArray();
 copy.RecalculateBounds();
 if(!m.name.StartsWith("Tall")&&!m.name.StartsWith("Young"))copy.RecalculateNormals();
 AssetDatabase.CreateAsset(copy,dir+"Section"+meshes.Count+".asset");
 meshes.Add(m,copy);
 return copy;
}
if(AssetDatabase.IsValidFolder("Assets/Racing/SpiralRidge"))return "existing";
AssetDatabase.CreateFolder("Assets/Racing","SpiralRidge");
var newRoute=Object.Instantiate(route);
var data=new SerializedObject(newRoute);
for(int i=0;i<2000;i++)data.FindProperty("center").GetArrayElementAtIndex(i).vector3Value=next[i];
data.FindProperty("length").floatValue=Enumerable.Range(0,2000).Sum(i=>Vector3.Distance(next[i],next[(i+1)%2000]));
data.ApplyModifiedPropertiesWithoutUndo();
AssetDatabase.CreateAsset(newRoute,dir+"Summit.asset");
var railRoot=GameObject.Find("W beam barriers").transform;
var steel=railRoot.GetComponentInChildren<MeshRenderer>().sharedMaterial;
var smooth=new PhysicsMaterial("Smooth steel"){dynamicFriction=0,staticFriction=0,frictionCombine=PhysicsMaterialCombine.Minimum};
AssetDatabase.CreateAsset(smooth,dir+"Steel.physicMaterial");
foreach(Transform child in railRoot)child.gameObject.SetActive(false);
for(int side=-1;side<=1;side+=2){
 var points=new List<Vector3>();
 var uv=new List<Vector2>();
 var indices=new List<int>();
 var walls=new List<Vector3>();
 var triangles=new List<int>();
 void Strip(List<int> list,int a,int b,bool reverse){
 if(reverse)list.AddRange(new[]{a,a+1,b,b,a+1,b+1});
 else list.AddRange(new[]{a,b,a+1,b,b+1,a+1});
 }
 for(int i=0;i<2000;i++){
 var edge=next[i]+right[i]*side*(Width(i)+1.03f)-Vector3.up*.06f;
 var outward=right[i]*side;
 var along=Vector3.Cross(right[i],Vector3.up);
 walls.Add(edge-Vector3.up*.42f);
 walls.Add(edge+Vector3.up*1.18f);
 Strip(triangles,i*2,(i+1)%2000*2,side<0);
 int first=points.Count;
 foreach(var section in new[]{new Vector2(.14f,.43f),new Vector2(0,.48f),new Vector2(.08f,.59f),new Vector2(0,.71f),new Vector2(.13f,.81f),new Vector2(.23f,.81f)}){
 points.Add(edge+outward*section.x+Vector3.up*section.y);
 uv.Add(new Vector2(dist[i],section.y));
 }
 for(int k=0;k<5;k++)Strip(indices,first+k,((i+1)%2000)*14+k,side<0);
 var post=edge+outward*.19f;
 for(int k=0;k<4;k++){
 var corner=post+outward*(k<2?.075f:-.075f)+along*(k==0||k==3?.07f:-.07f);
 points.Add(corner-Vector3.up*.27f);
 points.Add(corner+Vector3.up*.77f);
 uv.Add(Vector2.zero);uv.Add(Vector2.one);
 Strip(indices,first+6+k*2,first+6+(k+1)%4*2,side<0);
 }
 }
 var obj=new GameObject("Continuous guard "+side);
 obj.transform.SetParent(railRoot);
 var panel=new Mesh();
 panel.SetVertices(points);panel.SetUVs(0,uv);panel.SetTriangles(indices,0);panel.RecalculateNormals();
 AssetDatabase.CreateAsset(panel,dir+"Ribbon"+side+".asset");
 obj.AddComponent<MeshFilter>().sharedMesh=panel;
 obj.AddComponent<MeshRenderer>().sharedMaterial=steel;
 var wall=new Mesh();
 wall.SetVertices(walls);wall.SetTriangles(triangles,0);wall.RecalculateNormals();
 if(Vector3.Dot(wall.normals[0],right[0]*side)>0){
 triangles.Reverse();wall.SetTriangles(triangles,0);wall.RecalculateNormals();
 }
 AssetDatabase.CreateAsset(wall,dir+"Wall"+side+".asset");
 var collider=obj.AddComponent<MeshCollider>();
 collider.sharedMesh=wall;
 collider.sharedMaterial=smooth;
}


for(int k=0;k<10;k++){
 var part=k==0?scene:EditorSceneManager.OpenScene("Assets/Racing/RidgeBase/Grove"+k+".unity",OpenSceneMode.Additive);
 foreach(var obj in part.GetRootGameObjects()){
 if(obj.name=="MidnightRidge"||obj.name=="Ravines and cut banks"||obj.name.StartsWith("Tall")||obj.name.StartsWith("Young")){
 foreach(var mf in obj.GetComponentsInChildren<MeshFilter>())mf.sharedMesh=Adapt(mf.sharedMesh);
 foreach(var mc in obj.GetComponentsInChildren<MeshCollider>().Where(c=>c.enabled))mc.sharedMesh=Adapt(mc.sharedMesh);
 }
 foreach(var chunk in obj.GetComponentsInChildren<RidgeVerge>()){
 var bounds=new Bounds(Warp(chunk.bounds.center),Vector3.one);
 foreach(var patch in chunk.patches){
 patch.positions=patch.positions.Select(p=>Warp(p)).ToArray();
 foreach(var point in patch.positions)bounds.Encapsulate(point);
 }
 bounds.Expand(34);chunk.bounds=bounds;
 }
 foreach(var comp in obj.GetComponentsInChildren<MonoBehaviour>()){
 if(!comp)continue;
 var props=new SerializedObject(comp);
 var field=props.FindProperty("route");
 if(field!=null&&field.propertyType==SerializedPropertyType.ObjectReference&&field.objectReferenceValue==route){
 field.objectReferenceValue=newRoute;
 props.ApplyModifiedPropertiesWithoutUndo();
 }
 }
 }
 EditorSceneManager.MarkSceneDirty(part);
 if(k>0){EditorSceneManager.SaveScene(part);EditorSceneManager.CloseScene(part,true);}
}
return meshes.Count+" "+string.Join(",",new[]{240,320,950,1640,2000}.Select(i=>dist[i]))+" "+EditorSceneManager.SaveScene(scene);

}}
