using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;
[RequireComponent(typeof(R33Drive))]
internal sealed class SkylineGarage:MonoBehaviour{
 R33Drive drive;Transform blade,wing,hood,boot,left,right;Quaternion stock;
 Material paint,rims;int color,rim;
 bool open,inspect;
 float angle,width=1;
 public Color[] finishes={new(.35f,.16f,.575f),new(.87f,.89f,.91f),new(.08f,.265f,.75f),new(.83f,.065f,.063f),new(.12f,.13f,.16f),new(.48f,.5f,.56f)};
 readonly string[] names={"Midnight purple","Pearl white","Cobalt","Scarlet","Graphite","Silver"};
 void Start(){
  drive=GetComponent<R33Drive>();
  var parts=GetComponentsInChildren<Transform>();
  Transform Part(string key)=>parts.First(t=>t.name==key);
  blade=Part("Blade");wing=Part("Spoiler");hood=Part("Hood");boot=Part("Boot");left=Part("Door_L");right=Part("Door_R");stock=blade.localRotation;
  foreach(var r in GetComponentsInChildren<MeshRenderer>()){
   if(!r.sharedMaterial)continue;
   if(r.sharedMaterial.name=="MidnightPearl" || r.sharedMaterial.name=="CarPaint_Body"){if(!paint)paint=new Material(r.sharedMaterial);r.sharedMaterial=paint;}
   if((r.sharedMaterial.name=="Alloy" || r.sharedMaterial.name=="Rim_Alloy") && drive.spins.Any(spin=>r.transform.IsChildOf(spin))){if(!rims)rims=new Material(r.sharedMaterial);r.sharedMaterial=rims;}
  }
  Load();Apply();
 }
 void Load(){
  string k="R33.tune.";
  color=PlayerPrefs.GetInt(k+"color",0);rim=PlayerPrefs.GetInt(k+"rim",5);
  angle=PlayerPrefs.GetFloat(k+"wing",0);width=PlayerPrefs.GetFloat(k+"width",1);
  drive.rideHeight=PlayerPrefs.GetFloat(k+"ride",drive.rideHeight);drive.camber=PlayerPrefs.GetFloat(k+"camber",drive.camber);
  drive.power=PlayerPrefs.GetFloat(k+"power",drive.power);drive.grip=PlayerPrefs.GetFloat(k+"grip",drive.grip);
  drive.frontShare=PlayerPrefs.GetFloat(k+"awd",drive.frontShare);drive.spring=PlayerPrefs.GetFloat(k+"spring",drive.spring);
  wing.gameObject.SetActive(PlayerPrefs.GetInt(k+"show",1)==1);
 }
 void Save(){
  string k="R33.tune.";PlayerPrefs.SetInt(k+"color",color);PlayerPrefs.SetInt(k+"rim",rim);
  PlayerPrefs.SetFloat(k+"wing",angle);PlayerPrefs.SetFloat(k+"width",width);
  PlayerPrefs.SetFloat(k+"ride",drive.rideHeight);PlayerPrefs.SetFloat(k+"camber",drive.camber);
  PlayerPrefs.SetFloat(k+"power",drive.power);PlayerPrefs.SetFloat(k+"grip",drive.grip);
  PlayerPrefs.SetFloat(k+"awd",drive.frontShare);PlayerPrefs.SetFloat(k+"spring",drive.spring);
  PlayerPrefs.SetInt(k+"show",wing.gameObject.activeSelf?1:0);PlayerPrefs.Save();
 }
 void Apply(){
  void Finish(Material m,int n){if(!m)return;m.color=finishes[n];m.SetColor("_EmissionColor",m.color.linear*.058f);}
  Finish(paint,color);Finish(rims,rim);
  blade.localRotation=stock*Quaternion.Euler(angle,0,0);
  foreach(var spin in drive.spins)spin.localScale=new Vector3(width,1,1);
 }
 void Update(){
  if(Keyboard.current?.gKey.wasPressedThisFrame==true&&drive.speed<4){open=!open;if(!open)Save();}
  if(open&&drive.speed>=4){open=false;Save();}
  if(!open)inspect=false;
  float a=inspect?1:0;
  left.localRotation=Quaternion.Slerp(left.localRotation,Quaternion.Euler(0,0,58*a),Time.deltaTime*6);
  right.localRotation=Quaternion.Slerp(right.localRotation,Quaternion.Euler(0,0,-58*a),Time.deltaTime*6);
  hood.localRotation=Quaternion.Slerp(hood.localRotation,Quaternion.Euler(-40*a,0,0),Time.deltaTime*6);
  boot.localRotation=Quaternion.Slerp(boot.localRotation,Quaternion.Euler(38*a,0,0),Time.deltaTime*6);
 }
 void OnGUI(){
  if(!open)return;
  var old=GUI.matrix;float f=Mathf.Min(Screen.height/720f,Screen.width/1280f);GUI.matrix=Matrix4x4.Scale(new Vector3(f,f,1));
  GUILayout.BeginArea(new Rect(24,120,324,565),GUI.skin.box);
  GUILayout.Label("   BCNR33    /    GARAGE");
  if(GUILayout.Button("Body    •    "+names[color]))color=(color+1)%finishes.Length;
  if(GUILayout.Button("Wheels    •    "+names[rim]))rim=(rim+1)%finishes.Length;
  var on=GUILayout.Toggle(wing.gameObject.activeSelf,"  Rear wing");if(on!=wing.gameObject.activeSelf)wing.gameObject.SetActive(on);
  inspect=GUILayout.Toggle(inspect,"  Inspect hinges");
  float Slider(string n,float v,float min,float max,string fmt="F2"){GUILayout.Label(n+"      "+v.ToString(fmt));return GUILayout.HorizontalSlider(v,min,max);}
  angle=Slider("Blade angle (deg)",angle,-10,20,"F0");
  width=Slider("Wheel width",width,.88f,1.12f);
  drive.rideHeight=Slider("Ride height (m)",drive.rideHeight,-.035f,.055f,"F3");
  drive.camber=Slider("Camber (deg)",drive.camber,0,5,"F1");
  drive.spring=Slider("Spring rate (N/m)",drive.spring,28500,53000,"F0");
  drive.frontShare=Slider("Front torque fraction",drive.frontShare,.1f,.6f);
  drive.power=Slider("Torque multiplier",drive.power,.8f,1.65f);
  drive.grip=Slider("Tire grip",drive.grip,.82f,1.55f);
  if(GUILayout.Button("Restore stock")){drive.power=width=1;drive.grip=1.24f;drive.camber=drive.rideHeight=angle=0;drive.frontShare=.37f;drive.spring=38500;color=0;rim=5;wing.gameObject.SetActive(true);}
  if(GUILayout.Button("Save and close    [G]")){Save();open=false;}
  Apply();
  GUILayout.EndArea();GUI.matrix=old;
 }
 void OnDestroy(){if(paint)Destroy(paint);if(rims)Destroy(rims);}
}




