using UnityEngine;
using System.Collections;
using System.Linq;
using System.Runtime.InteropServices;
public class Duel : MonoBehaviour {
 [DllImport("__Internal")] static extern void DefenseEvent(string json);
 public class Fighter {
  public Transform t; public Animation anim; public DefenseGame.Unit data;
  public int team,slot; public float hp=150,shield,until; public float[] cd=new float[5];
  public Vector3 pos=>t.position;
  public void Play(string n){if(anim[n]!=null&&!anim.IsPlaying(n))anim.CrossFade(n,.1f);}
 }
 Fighter[] all; float end,send;
 Camera cam;
 public void Init(Fighter[] fighters){
  StopAllCoroutines();all=fighters;end=Time.time+91.5f;foreach(var f in all)f.until=Time.time+1.5f;
  if(!cam){
   foreach(var c in Camera.allCameras)c.enabled=false;
   cam=new GameObject("Match").AddComponent<Camera>();
   cam.orthographic=true;cam.transform.position=new Vector3(0,16,-18);
   cam.transform.LookAt(Vector3.zero);
   RenderSettings.fog=false;
   RenderSettings.ambientLight=Color.gray;
   var l=cam.gameObject.AddComponent<Light>();l.type=LightType.Directional;l.intensity=.85f;
  }
 }
 [DllImport("__Internal")] static extern void MarkUnit(int i,float x,float y,float hp);
 void LateUpdate(){
  if(all==null||!cam)return;
  for(int i=0;i<all.Length;i++){
   var f=all[i];
   var p=cam.WorldToViewportPoint(f.pos+Vector3.up*2.55f);
   MarkUnit(i,p.x,1-p.y,f.hp);
  }
 }
 void Update(){
  if(all==null)return;
  cam.orthographicSize=Mathf.Max(6.3f,Mathf.Max(6,all.Max(x=>Mathf.Abs(x.pos.x))+2)/cam.aspect);
  foreach(var f in all){
   if(f.hp<=0||f.until>Time.time)continue;
   var v=all.Where(x=>x.hp>0&&x.team!=f.team).OrderBy(x=>(f.slot<2?x.data.atkScale:x.data.defScale)*(f.slot%2==0?-1:1)).ThenBy(x=>(x.pos-f.pos).sqrMagnitude).FirstOrDefault();
   if(v==null)break;
   var d=v.pos-f.pos;
   if(d.magnitude>.01f)f.t.rotation=Quaternion.LookRotation(d);
   int k=Enumerable.Range(1,4).FirstOrDefault(i=>f.cd[i]<=Time.time);
   var s=f.data.skills.First(x=>x.skillIndex==k);
   float range=s.range_pvp>0?s.range_pvp:s.range;
   if(d.magnitude>Mathf.Max(1.65f,range>0?range:4)){
    f.t.position+=d.normalized*Mathf.Min(4*Time.deltaTime,d.magnitude);
    f.Play(f.anim["run"]!=null?"run":"walk");continue;
   }
   f.cd[k]=Time.time+Mathf.Max(4,s.coolTime);
   StartCoroutine(Cast(f,v,s));
  }
  if(Time.time<send)return;
  send=Time.time+.08f;
  float a=all.Take(3).Sum(x=>x.hp),b=all.Skip(3).Sum(x=>x.hp);
  bool done=a*b==0||Time.time>=end;
  string bars=string.Join(",",all.Select(x=>Mathf.CeilToInt(x.hp)));
  DefenseEvent("{\"hp\":["+bars+"],\"time\":"+Mathf.Clamp(Mathf.CeilToInt(end-Time.time),0,90)+",\"result\":"+(done?(a>b?1:a<b?2:3):0)+"}");
  if(done){StopAllCoroutines();all=null;}
 }
 IEnumerator Cast(Fighter f,Fighter v,DefenseGame.Skill first){
  f.until=float.PositiveInfinity;
  foreach(var s in f.data.skills.SkipWhile(x=>x!=first).TakeWhile(x=>x==first||x.skillIndex<0)){
   if(f.hp<=0||v.hp<=0)break;
   var state=f.anim[s.aniName];
   float length=state==null?.8f:Mathf.Clamp(state.length,.35f,3);
   if(state!=null){state.time=0;state.wrapMode=WrapMode.Once;f.anim.CrossFade(s.aniName,.08f);}
   yield return new WaitForSeconds(length*.42f);
   if(f.hp<=0)yield break;
   float r=s.multiTargetRange_pvp>0?s.multiTargetRange_pvp:s.multiTargetRange;
   float power=Mathf.Clamp(s.damageMul*2,3,24)*f.data.atkScale/13;
   if(s.damageMul<=0)f.shield=12;
   else if(r>1)StartCoroutine(Field(f.team,v.pos,Mathf.Min(r,5),power));
   else Hit(v,power);
   yield return new WaitForSeconds(length*.58f);
  }
  f.until=Time.time+.12f;
 }
 void Hit(Fighter v,float p){
  if(v.hp<=0)return; p*=360/(v.data.hpScale*v.data.defScale);
  v.hp=Mathf.Max(0,v.hp-Mathf.Max(0,p-v.shield));v.shield=Mathf.Max(0,v.shield-p);
  if(v.hp==0){v.anim.Stop();v.Play("die");}
 }
 IEnumerator Field(int team,Vector3 center,float radius,float power){
  var ring=new GameObject("Field").AddComponent<LineRenderer>();
  ring.loop=true;ring.positionCount=64;ring.widthMultiplier=.075f;
  ring.sharedMaterial=new Material(Shader.Find("Sprites/Default"));
  ring.startColor=ring.endColor=team==0?Color.cyan:new Color(1,.25f,.1f);
  for(int i=0;i<64;i++)ring.SetPosition(i,center+Vector3.up*.08f+Quaternion.Euler(0,i*5.625f,0)*Vector3.forward*radius);
  Destroy(ring.sharedMaterial,1.5f);Destroy(ring.gameObject,1.5f);
  for(int i=0;i<3;i++){
   foreach(var v in all)if(v.team!=team&&Vector3.Distance(center,v.pos)<=radius)Hit(v,power/3);
   yield return new WaitForSeconds(.5f);
  }
 }
}
