using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
public static class R33Setup{
 const string dir="Assets/Racing/R33/";
 public static string Build(){
  var sc=SceneManager.GetActiveScene();
  if(sc.path!="Assets/Scenes/MidnightRidgeRails.unity"||EditorApplication.isPlaying)return "Check source scene";
  if(!EditorSceneManager.SaveScene(sc,"Assets/Scenes/R33Ridge.unity",false))return "Save failed";
  var g=GameObject.Find("Test car");g.name="R33 GT-R";var t=g.transform;
  Object.DestroyImmediate(g.GetComponent<CircuitCar>());Object.DestroyImmediate(g.GetComponent<MeshRenderer>());Object.DestroyImmediate(g.GetComponent<MeshFilter>());
  g.layer=2;t.localScale=Vector3.one;t.position=Vector3.up*.13f;
  var rb=g.GetComponent<Rigidbody>();rb.mass=1540;rb.constraints=RigidbodyConstraints.None;rb.useGravity=true;rb.linearDamping=0;rb.angularDamping=.38f;rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
  var bc=g.GetComponent<BoxCollider>();bc.size=new(1.723f,.59f,4.53f);bc.center=new(0,.496f,0);
  var roof=g.AddComponent<BoxCollider>();roof.size=new(1.33f,.53f,1.93f);roof.center=new(0,1.02f,-.253f);roof.sharedMaterial=bc.sharedMaterial;
  foreach(var l in g.GetComponentsInChildren<Light>()){l.transform.localPosition=new(Mathf.Sign(l.transform.localPosition.x)*.61f,.71f,2.32f);}
  var car=g.AddComponent<R33Drive>();car.route=AssetDatabase.LoadAssetAtPath<TokyoRaceRoute>("Assets/Racing/RidgeBase/ForestRoute.asset");
  foreach(var f in typeof(R33Drive).GetFields())if(f.FieldType==typeof(AudioClip))f.SetValue(car,AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Racing/Audio/"+f.Name+".wav"));
  var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(dir+"BCNR33.fbx"),t,false);model.name="Bodywork";
  Transform Find(string s)=>model.GetComponentsInChildren<Transform>().First(x=>x.name==s);
  var dict=new Dictionary<string,Material>();
  Material Save(Material m,string name){
   var path=dir+name+".mat";var old=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(old){EditorUtility.CopySerialized(m,old);m=old;}else AssetDatabase.CreateAsset(m,path);m.name=name;return m;
  }
  foreach(var r in model.GetComponentsInChildren<Renderer>()){
   string n=r.sharedMaterial.name;
   if(!dict.ContainsKey(n)){
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
    Color c=n switch{
     "MidnightPearl"=>new Color(.35f,.16f,.575f),"Obsidian"=>new Color(.042f,.05f,.065f),"Rubber"=>new Color(.105f,.11f,.13f),"Gunmetal"=>new Color(.26f,.27f,.31f),
     "BrakeLens"=>new Color(.9f,.025f,.02f),"Tint"=>new Color(.084f,.151f,.215f),"Alloy"=>new Color(.74f,.76f,.79f),"Brembo"=>new Color(1,.61f,.08f),"Amber"=>new Color(1,.35f,.035f),
     "Alcantara"=>Color.gray,_=>n.StartsWith("Ruby")?new Color(.48f,.02f,.02f):Color.white};
    m.color=c;m.SetFloat("_Smoothness",n=="Rubber"?.24f:.74f);m.SetFloat("_Metallic",n=="Alloy"||n=="Chrome"?.65f:n=="MidnightPearl"?.33f:.12f);m.SetFloat("_Cull",0);
    m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",n=="Projector"?new Color(2,2.4f,3):n=="BrakeLens"?Color.red*.3f:c.linear*(n=="MidnightPearl"?.225f:.095f));
    R33Finish.Configure(m,n);
    dict[n]=Save(m,n);
   }
   r.sharedMaterial=dict[n];
  }
  car.brakeLens=dict["BrakeLens"];car.headlights=dict["Projector"];
  var keys=new[]{"FR","FL","RR","RL"};car.hubs=new Transform[4];car.spins=new Transform[4];
  for(int i=0;i<4;i++){
   var a=Find("Hub_"+keys[i]);var wheel=Find("Spin_"+keys[i]);
   Transform Pivot(string name,Transform par){var p=new GameObject(name).transform;p.SetParent(par,false);p.position=a.position;return p;}
   var h=car.hubs[i]=Pivot(i<2?(i==0?"Front left":"Front right"):(i==2?"Rear left":"Rear right"),t);
   var spin=car.spins[i]=Pivot("Rotation",h);
   wheel.SetParent(spin,true);a.SetParent(h,true);
  }
  g.AddComponent<R33Garage>();var cam=Camera.main;Object.DestroyImmediate(cam.GetComponent<CircuitChaseCamera>());
  if(!cam.GetComponent<AudioListener>())cam.gameObject.AddComponent<AudioListener>();
  var race=cam.gameObject.AddComponent<R33Race>();race.car=car;
  var sprite=Shader.Find("Sprites/Default");
  car.trailMat=Save(new Material(sprite){color=new Color(.02f,.02f,.025f,.65f)},"Skid");
  var tex=new Texture2D(32,32);
  for(int y=0;y<32;y++)for(int x=0;x<32;x++)tex.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-Vector2.Distance(new Vector2(x,y),Vector2.one*15.5f)/16),2)));
  tex.Apply();AssetDatabase.CreateAsset(tex,dir+"Soft.asset");car.smokeMat=Save(new Material(sprite){mainTexture=tex},"Smoke");
  cam.transform.position=t.position-t.forward*5.45f+Vector3.up*2.03f;cam.transform.LookAt(t.position+t.forward*6+Vector3.up*.68f);
  cam.fieldOfView=55;cam.nearClipPlane=.07f;
  PrefabUtility.SaveAsPrefabAsset(g,dir+"R33.prefab");
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(sc);EditorSceneManager.SaveScene(sc);
  Selection.activeGameObject=g;if(SceneView.lastActiveSceneView)SceneView.lastActiveSceneView.FrameSelected();
  return sc.path+" "+car.hubs[0].localPosition+" "+model.GetComponentsInChildren<Renderer>().Length+" parts";
 }
}

