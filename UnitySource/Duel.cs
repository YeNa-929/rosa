using UnityEngine;
using System.Collections;
using System.Linq;
using System.Runtime.InteropServices;
public partial class Duel : MonoBehaviour {
 [DllImport("__Internal")] static extern void DefenseEvent(string json);
 public class Fighter {
  public Transform t; public Animation anim; public DefenseGame.Unit data;
  public int team,slot,index,active;
  public float attack,defense,life;
  public System.Collections.Generic.Dictionary<string,(float end,float value,bool good)> states=new System.Collections.Generic.Dictionary<string,(float,float,bool)>();
  public float Mod(string k)=>states.TryGetValue(k,out var a)&&a.end>Time.time?a.value:0;
  public float Atk=>attack*(1+Mod("atk"))/(1+Mod("weak"));
  public float Def=>defense*(1+Mod("def"))/(1+Mod("break"));
  public float hp=150,shield,until; public float[] cd=new float[5];
  public Vector3 pos=>t.position;
  public void Play(string n){if(anim[n]!=null&&!anim.IsPlaying(n))anim.CrossFade(n,.1f);}
 }
 Fighter[] all; float end,send;
 Camera cam;
 public void Init(Fighter[] fighters){
  StopAllCoroutines();all=fighters;end=Time.time+91.5f;for(int i=0;i<6;i++){
   var f=all[i];f.index=i;f.until=Time.time+1.5f;
   f.attack=.76f*Mathf.Lerp(13,f.data.atkScale,.65f);
   f.defense=1.18f*Mathf.Lerp(18,f.data.defScale,.6f);
   f.life=1.65f*Mathf.Lerp(20,f.data.hpScale,.6f);
  }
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
   if(f.hp<=0||f.until>Time.time||f.Mod("stun")>0)continue;
   var v=all.Where(x=>x.hp>0&&x.team!=f.team)
    .OrderByDescending(x=>x.Mod("taunt")-x.Mod("hide"))
    .ThenBy(x=>(f.slot<2?x.Atk:x.Def)*(f.slot%2==0?-1:1)).ThenBy(x=>x.index).FirstOrDefault();
   if(v==null)break;
   var d=v.pos-f.pos;
   if(d.magnitude>.01f)f.t.rotation=Quaternion.LookRotation(d);
   int k=f.Mod("silence")>0?0:Enumerable.Range(1,4).FirstOrDefault(i=>f.cd[i]<=Time.time);
   var s=f.data.skills.First(x=>x.skillIndex==k);
   float range=s.range_pvp>0?s.range_pvp:s.range;
   if(d.magnitude>Mathf.Max(1.65f,range>0?range:4)){
    if(f.Mod("root")>0)continue;
    Vector3 offset=Vector3.forward*((f.index%3-1)*.85f);
    f.t.position=Vector3.MoveTowards(f.pos,v.pos+offset,4*Time.deltaTime/(1+f.Mod("slow")));
    f.Play(f.anim["run"]!=null?"run":"walk");continue;
   }
   f.cd[k]=Time.time+Mathf.Max(4,s.coolTime);
   f.active=k;StartCoroutine(Cast(f,v,s));
  }
  if(Time.time<send)return;
  send=Time.time+.08f;
  float a=all.Take(3).Sum(x=>x.hp),b=all.Skip(3).Sum(x=>x.hp);
  bool done=a*b==0||Time.time>=end;
  string bars=string.Join(",",all.Select(x=>Mathf.CeilToInt(x.hp)));
  string info=string.Join(",",all.Select(f=>JsonUtility.ToJson(new Status(f))));
  DefenseEvent("{\"units\":["+info+"],\"hp\":["+bars+"],\"time\":"+Mathf.Clamp(Mathf.CeilToInt(end-Time.time),0,90)+",\"result\":"+(done?(a>b?1:a<b?2:3):0)+"}");
  if(done){StopAllCoroutines();all=null;}
 }
 IEnumerator Cast(Fighter f,Fighter v,DefenseGame.Skill first){
  f.until=float.PositiveInfinity;
  foreach(var s in f.data.skills.SkipWhile(x=>x!=first).TakeWhile(x=>x==first||x.skillIndex<0)){
   if(f.hp<=0||v.hp<=0)break;
   var state=f.anim[s.aniName];
   float length=state==null?.8f:Mathf.Clamp(state.length,.35f,3);
   if(state!=null){state.time=0;state.wrapMode=WrapMode.Once;f.anim.CrossFade(s.aniName,.08f);}
   PlayOriginal(f,v,s,false,length*.42f);
   yield return new WaitForSeconds(length*.42f);
   if(f.hp<=0)yield break; if(f.Mod("stun")>0)break;
   float r=s.multiTargetRange_pvp>0?s.multiTargetRange_pvp:s.multiTargetRange;
   float power=Mathf.Clamp(s.damageMul*2,3,24)*f.Atk/13;
   PlayOriginal(f,v,s,true,0); Effects(f,v,s,r);
   if(s.damageMul<=0){yield return new WaitForSeconds(length*.58f);continue;}
   else if(r>1)StartCoroutine(Field(f,v.pos,Mathf.Min(r,5),power));
   else Hit(f,v,power);
   yield return new WaitForSeconds(length*.58f);
  }
  f.active=0;f.until=Time.time+.12f;
 }
 void Hit(Fighter f,Fighter v,float p){
  if(v.Mod("shield")==0)v.shield=0; if(v.hp<=0||v.Mod("immune")>0&&f.Mod("pierce")==0)return;
  p*=360/(v.life*v.Def); 
  v.hp=Mathf.Max(0,v.hp-Mathf.Max(0,p-v.shield));v.shield=Mathf.Max(0,v.shield-p);
  if(v.hp==0){v.anim.Stop();v.Play("die");}
 }
 IEnumerator Field(Fighter f,Vector3 center,float radius,float power){
  int team=f.team;
  for(int i=0;i<3;i++){
   foreach(var v in all)if(v.team!=team&&Vector3.Distance(center,v.pos)<=radius)Hit(f,v,power/3);
   yield return new WaitForSeconds(.5f);
  }
 }
 void PlayOriginal(Fighter source,Fighter target,DefenseGame.Skill skill,bool impact,float travel){
  if(skill.fx==null)return;
  foreach(var fx in skill.fx){
   if((fx.role==2)!=impact)continue;
   var prefab=Resources.Load<GameObject>(fx.path);
   if(!prefab)continue;
   var origin=impact?target.pos+Vector3.up:source.pos+(fx.role==1?Vector3.up:Vector3.zero);
   var go=Instantiate(prefab,origin,source.t.rotation);
   go.SetActive(true);
   foreach(var particle in go.GetComponentsInChildren<ParticleSystem>())particle.Play(false);
   if(fx.role==1)StartCoroutine(Fly(go.transform,origin,target,travel));
   Destroy(go,fx.role==1?travel:2.8f);
  }
 }
 IEnumerator Fly(Transform obj,Vector3 start,Fighter target,float duration){
  for(float t=0;t<duration&&obj;t+=Time.deltaTime){
   obj.position=Vector3.Lerp(start,target.pos+Vector3.up,t/duration);
   yield return null;
  }
 }
}
