using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

// Optional three-car sprint. Rivals share the player's chassis and tire solver.
[RequireComponent(typeof(R33Race))]
public class R33Pack:MonoBehaviour{
 public bool opponents;
 public GameObject rivalPrefab;
 R33Race race;
 R33Drive[] grid=new R33Drive[4];
 int[] last=new int[4],score=new int[4];
 float[] stuck=new float[4];
 int place=1;
 bool running;
 void Start(){race=GetComponent<R33Race>();grid[0]=race.car;if(opponents)Spawn();}
 void Spawn(){
  for(int j=1;j<=3;j++){
   var clone=Instantiate(rivalPrefab);clone.name="Rival "+j;
   foreach(var source in clone.GetComponents<AudioSource>())source.enabled=false;
   var driver=grid[j]=clone.GetComponent<R33Drive>();driver.ai=true;
   foreach(var light in clone.GetComponentsInChildren<Light>())light.enabled=false;
   driver.rivalPaint=null;
   var garage=clone.GetComponent<R33Garage>();if(garage)garage.enabled=false;
   var color=new[]{Color.white,new Color(.95f,.26f,.1f),new Color(.12f,.51f,.9f),new Color(.86f,.83f,.78f)}[j];
   Material m=null;
   foreach(var r in clone.GetComponentsInChildren<MeshRenderer>()){
    if(!r.sharedMaterial || !(r.sharedMaterial.name.StartsWith("MidnightPearl") || r.sharedMaterial.name.StartsWith("CarPaint_Body")))continue;
    if(!m){m=new Material(r.sharedMaterial);m.color=color;m.SetColor("_EmissionColor",color.linear*.18f);}
    r.sharedMaterial=m;driver.rivalPaint=m;
   }
   driver.power=.88f+.045f*j;
  }
  ResetGrid();
 }
 void ResetGrid(){
  running=false;place=4;
  for(int j=0;j<=3;j++){
   var c=grid[j];int i=j==0?0:j<3?2:4;
   c.Respawn(i);c.rb.position+=c.rb.rotation*Vector3.right*(j==1?-2.15f:j==2?2.15f:0);
   last[j]=score[j]=i;stuck[j]=0;
  }
 }
 void Update(){
  var k=Keyboard.current;
  if(k!=null&&k.oKey.wasPressedThisFrame&&race.clockSeconds<.1f&&grid[0].speed<4){
   opponents=!opponents;
   if(opponents)Spawn();else for(int j=1;j<=3;j++)Destroy(grid[j].gameObject);
  }
  if(!opponents||race.complete)return;
  if(k!=null&&k.enterKey.wasPressedThisFrame)ResetGrid();
  if(grid[0].throttle>.1f)running=true;
  int n=race.car.route.Center.Length;place=1;
  for(int j=0;j<4;j++){
   var c=grid[j];var p=c.route.Center;int i=c.route.Nearest(c.transform.position);
   int delta=i-last[j];if(delta>n/2)delta-=n;if(delta< -n/2)delta+=n;
   score[j]+=delta;last[j]=i;
   if(j==0)continue;
   if(score[j]>score[0])place++;
   if(!running||race.complete){c.AIInput(0,c.speed>5?-1:0);continue;}
   float v=c.speed/3.6f;
   int a=(i+Clamp(RoundToInt(1.6f+v*.076f),2,8))%n;
   Vector3 f=(p[(a+1)%n]-p[a]).normalized,right=Vector3.Cross(Vector3.up,f).normalized;
   float lane=(j-2)*1.62f;
   float target=Min(52,race.LimitAt((i+2)%n)*(.81f+j*.04f));
   foreach(var other in grid){
    if(other==c)continue;
    Vector3 d=c.transform.InverseTransformPoint(other.transform.position);
    if(d.z>0&&d.z<24&&Abs(d.x)<2.15f){
     lane=d.x>=0?-2.6f:2.6f;if(d.z<9)target=Min(target,other.speed/3.6f*.85f);
    }
   }
   Vector3 local=c.transform.InverseTransformPoint(p[a]+right*lane);
   float steer=Clamp(Atan2(local.x,local.z)*Rad2Deg/(30/(1+c.speed*c.speed*.000164f)),-1,1);
   c.AIInput(steer,Clamp((target-v)*.52f,-1,1));
   stuck[j]=v<1||local.z<0?stuck[j]+Time.deltaTime:0;
   if(stuck[j]>3){c.Respawn(i);stuck[j]=0;}
  }
 }
}
