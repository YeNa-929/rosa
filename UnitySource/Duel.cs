using UnityEngine;
using System.Collections;
using System.Linq;
using System.Runtime.InteropServices;
public partial class Duel : MonoBehaviour {
 [DllImport("__Internal")] static extern void DuelAudio(int index,string motion,int phase,int skill,float duration);
 [DllImport("__Internal")] static extern void DefenseEvent(string json);
 public class Fighter {
  public readonly System.Collections.Generic.Dictionary<string,GameObject> visuals=new System.Collections.Generic.Dictionary<string,GameObject>();
  public Transform t; public Animation anim; public DefenseGame.Unit data;
  public int team,slot,index,active,nextSkill=1;
  public float retreat,approach,attack,defense,life;
  public System.Collections.Generic.Dictionary<string,(float end,float value,bool good)> states=new System.Collections.Generic.Dictionary<string,(float,float,bool)>();
  public float Mod(string k)=>states.TryGetValue(k,out var a)&&a.end>Time.time?a.value:0;
  public Fighter threat;
  public float turn,nextTick;
  public Vector3 flee;
  public bool gray;
  public bool Rooted=>Mod("root")+Mod("imprison")>0;
  public bool Panic=>Mod("fright")+Mod("confusion")>0;
  public bool Still=>Mod("stun")+Mod("pause")+Mod("charm")+Mod("stone")>0;
  public float Atk=>(1-Mod("all_panic"))*attack*(1+Mod("atk"))/(1+Mod("weak"));
  public float Def=>Mathf.Max(.05f,(1-Mod("confusion"))*(1-Mod("charm"))*(1-Mod("imprison"))*(Mod("all_panic")>0?.7f:1))*defense*(1+Mod("def"))/(1+Mod("break"));
  public float hp=150,shield,until; public float[] cd=new float[5];
  public Vector3 pos=>t.position;
  public float hitEnd;
  public void React(){
   if(gray||hp<=0||Time.time<hitEnd||anim["hit"]==null)return;
   if(float.IsInfinity(until)&&Mod("stun")>0&&Mod("pause")+Mod("charm")==0)return;
   var hit=anim["hit"];hit.speed=1;hit.time=0;hit.wrapMode=WrapMode.Once;
   hitEnd=Time.time+Mathf.Max(.08f,hit.length-.06f);
   anim.CrossFade("hit",.045f);
  }
  public void Play(string n){
   if(anim[n]==null)return;
   if(n=="idle"||n=="walk"||n=="run"||n=="wait")anim[n].wrapMode=WrapMode.Loop;
   if(!anim.IsPlaying(n))anim.CrossFade(n,.08f);
  }
 }
 public static bool Round;
 public static float FloorY=>Round ? -3.7845564f : 0f;
 public static Vector3 Inside(Vector3 p){
  if(Round){
   p.y=0;
   p=Vector3.ClampMagnitude(p,5.35f);
   p.y=FloorY;
   return p;
  }
  p.x=Mathf.Clamp(p.x,-6.65f,6.65f);
  p.z=Mathf.Clamp(p.z,-5.4f,5.4f);
  float bevel=Mathf.Max(0,Mathf.Abs(p.x)+Mathf.Abs(p.z)-11.1f)*.5f;
  p.x-=Mathf.Sign(p.x)*bevel;
  p.z-=Mathf.Sign(p.z)*bevel;
  p.y=FloorY;
  return p;
 }
 Fighter[] all; float end,send;
 Camera cam;
 public void Init(Fighter[] fighters){
  StopAllCoroutines();all=fighters;end=Time.time+91.5f;for(int i=0;i<6;i++){
   var f=all[i];f.index=i;f.until=Time.time+1.5f+(i%3)*.28f;
   f.attack=.76f*Mathf.Lerp(13,f.data.atkScale,.65f);
   f.defense=1.18f*Mathf.Lerp(18,f.data.defScale,.6f);
   f.life=2.65f*Mathf.Lerp(20,f.data.hpScale,.6f);
  }
  if(!cam){
   foreach(var c in Camera.allCameras)c.enabled=false;
   cam=new GameObject("Match").AddComponent<Camera>();
   cam.orthographic=true;

   RenderSettings.fog=false;
   RenderSettings.ambientLight=Color.gray;
   var l=cam.gameObject.AddComponent<Light>();l.type=LightType.Directional;l.intensity=.85f;
  }
  var center=new Vector3(0,FloorY+1.04f,0);
  cam.transform.position=center+new Vector3(0,16,-18);
  cam.transform.LookAt(center);
 }
 [DllImport("__Internal")] static extern void MarkUnit(int i,float x,float y,float hp);
 void LateUpdate(){
  if(all==null||!cam)return;
  for(int i=0;i<all.Length;i++){
   var f=all[i];
   var p=cam.WorldToViewportPoint(f.pos+Vector3.up*2.72f);
   MarkUnit(i,p.x,1-p.y,f.hp);
  }
 }
 static float Reach(DefenseGame.Skill s){
  if(HasHeal(s)||(s.range<=0&&s.damageMul<=0))return float.PositiveInfinity;
  return Mathf.Max(2.4f,s.range>0?s.range:s.range_pvp);
 }
 int NextSkill(Fighter f){
  if(f.Mod("silence")+f.Mod("all_panic")>0)return 0;
  for(int offset=0;offset<4;offset++){
   int n=(f.nextSkill-1+offset)%4+1;
   if(f.cd[n]>Time.time)continue;
   var candidate=f.data.skills.First(x=>x.skillIndex==n);
   if(HasHeal(candidate)&&!all.Any(x=>x.team==f.team&&x.hp>0&&x.hp<149.99f))continue;
   return n;
  }
  return 0;
 }
 void Update(){
  if(all==null)return;
  // Separate nearby models even during long attacks. Keep rooted units fixed.
  for(int i=0;i<6;i++)for(int j=i+1;j<6;j++){
   var unita=all[i];var unitb=all[j];
   if(unita.hp<=0||unitb.hp<=0)continue;
   var delta=unita.pos-unitb.pos;delta.y=0;
   var screenDelta=delta;screenDelta.z*=.77f;
   float gap=screenDelta.magnitude;
   float spacing=unita.team==unitb.team?2.85f:1.8f;
   // Yield space to a blocked attacker instead of cancelling its movement.
   if(unita.approach>.52f||unitb.approach>.52f)
    spacing=unita.team==unitb.team?1.6f:1.48f;
   if(gap>=spacing)continue;
   var push=(gap>.001f?delta/gap:Vector3.forward)*Mathf.Min(8f*Time.deltaTime,(spacing-gap)*.5f);
   if(!unita.Rooted&&!unita.Still)unita.t.position+=push;
   if(!unitb.Rooted&&!unitb.Still)unitb.t.position-=push;
  }
  foreach(var unit in all){
   unit.t.position=Inside(unit.pos);
  }
  float span=0;
  foreach(var unit in all)if(unit.hp>0)span=Mathf.Max(span,Mathf.Abs(unit.pos.x));
  float zoom=Mathf.Max(Round?5.35f:6.1f,(Mathf.Max(Round?3.65f:4.1f,span)+1.15f)/cam.aspect);
  cam.orthographicSize=zoom>=cam.orthographicSize||Time.time<end-90f?zoom:Mathf.Lerp(cam.orthographicSize,zoom,1-Mathf.Exp(-2*Time.deltaTime));
  foreach(var f in all){
   if(f.hp<=0||Control(f)||f.until>Time.time)continue;
   var v=all.Where(x=>x.hp>0&&x.team!=f.team)
    .OrderByDescending(x=>x.Mod("taunt")-x.Mod("hide"))
    .ThenBy(x=>(f.slot<2?x.Atk:x.Def)*(f.slot%2==0?-1:1)).ThenBy(x=>x.index).FirstOrDefault();
   if(v==null)break;
   var d=v.pos-f.pos;
   if(d.magnitude>.01f)f.t.rotation=Quaternion.LookRotation(d);
   int k=NextSkill(f);
   var s=f.data.skills.First(x=>x.skillIndex==k);
   float reach=Reach(s);
   float lane=f.index%3==0?0:f.index%3==1?1:-1;
   bool ranged=reach>=5f&&!float.IsInfinity(reach);
   // Briefly recover firing distance without endlessly kiting melee opponents.
   if(ranged&&!f.data.skills.SkipWhile(x=>x!=s).TakeWhile(x=>x==s||x.skillIndex<0).Any(x=>x.moveSpeed!=0||x.moveToTarget>0)&&f.retreat<.3f&&f.approach==0&&!f.Rooted&&d.magnitude<Mathf.Min(6f,reach*.77f)){
    float side=f.team==0?-1:1;
    var away=d.sqrMagnitude>.01f?-d.normalized:Vector3.right*side;
    var back=away+Vector3.forward*(lane*4.25f-f.pos.z)*.18f;
    var next=f.pos+back.normalized*(4.6f*Time.deltaTime/(1+f.Mod("slow")));
    next=Inside(next);
    f.retreat+=Time.deltaTime;
    if((next-v.pos).sqrMagnitude>d.sqrMagnitude+.00001f){
     f.t.position=next;
     f.Play(f.anim["run"]!=null?"run":"walk");continue;
    }
   }
   if(d.magnitude>reach){
    f.approach+=Time.deltaTime;
    if((f.approach>=.55f||f.Rooted) && v.Mod("taunt")<=0){
     Fighter front=null;float best=reach;
     foreach(var other in all){
      if(other.team==f.team||other.hp<=0||other.Mod("hide")>0)continue;
      float distance=Vector3.Distance(f.pos,other.pos);
      if(distance<=best){best=distance;front=other;}
     }
     if(front!=null){
      v=front;d=v.pos-f.pos;
      if(d.magnitude>.01f)f.t.rotation=Quaternion.LookRotation(d);
     }
    }
   }
   if(d.magnitude>reach){
    if(k!=0&&(f.approach>=.55f||f.Rooted)){
     var basic=f.data.skills.First(x=>x.skillIndex==0);
     if(d.magnitude<=Reach(basic)){s=basic;k=0;reach=Reach(basic);}
    }
   }
   if(d.magnitude>reach){
    if(f.Rooted){f.Play("idle");continue;}
    float z=Mathf.Clamp(v.pos.z+lane*2f,-5.35f,5.35f)-v.pos.z;
    Vector3 offset=new Vector3((f.team==0?-1:1)*(lane==0?1.95f:.78f),0,z);
    if(ranged){
     float dz=Mathf.Clamp(lane*4.35f-v.pos.z,-reach*.72f,reach*.72f);
     float dx=Mathf.Sqrt(reach*reach*.88f-dz*dz);
     offset=new Vector3((d.x>=0?-1:1)*dx,0,dz);
    }
    var goal=v.pos+offset;
    goal=Inside(goal);
    if(f.approach>.52f||Vector3.Dot(goal-f.pos,d)<=0)goal=v.pos;
    f.t.position=Vector3.MoveTowards(f.pos,goal,4.6f*Time.deltaTime/(1+f.Mod("slow")));
    f.Play(f.anim["run"]!=null?"run":"walk");continue;
   }
   f.approach=0;f.retreat=0;
   f.cd[k]=Time.time+Mathf.Max(4,s.coolTime);
   if(k>0)f.nextSkill=k%4+1;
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
 static float MotionStep(DefenseGame.Skill s,float fps,float from,float to){
  float start=s.moveStartFrame/fps,stop=s.moveEndFrame/fps;
  float overlap=Mathf.Max(0f,Mathf.Min(stop,to)-Mathf.Max(start,from));
  return Mathf.Abs(s.moveSpeed)*overlap;
 }
 IEnumerator SkillMotion(Fighter f,Fighter target,DefenseGame.Skill s,float fps,float duration,float speed){
  Vector3 dir=f.pos-target.pos;dir.y=0;
  dir=dir.sqrMagnitude>.001f?dir.normalized:-f.t.forward;
  float elapsed=0;
  float begin=s.moveStartFrame/fps;
  Vector3 start=f.pos;
  Vector3 right=Vector3.Cross(Vector3.up,-dir);
  bool shifted=false;
  while(elapsed<duration){
   yield return null;
   if(f.hp<=0||f.Panic||f.Mod("stone")>0||f.Mod("pause")>0||f.Mod("charm")>0)yield break;
   float next=Mathf.Min(duration,elapsed+Time.deltaTime*speed);
   float step=s.moveEndFrame>0?MotionStep(s,fps,elapsed,next):Mathf.Abs(s.moveSpeed)*(next-elapsed);
   elapsed=next;
   if(elapsed<=begin||f.Rooted)continue;
   var point=f.pos;
   if(s.moveToTarget>0){
    if(target.hp<=0)yield break;
    if(!shifted){start=f.pos;shifted=true;}
    float stop=s.moveToTargetPivotZ;
    if(stop==0&&s.moveToTargetPivotX==0)stop=1.9f;
    var goal=target.pos+dir*stop+right*s.moveToTargetPivotX;
    point=Vector3.Lerp(start,goal,(elapsed-begin)/Mathf.Max(.001f,duration-begin));
   }else if(s.moveSpeed<0)point+=dir*step;
   else{
    float room=Mathf.Max(0f,Vector3.Dot(f.pos-target.pos,dir)-1.9f);
    point-=dir*Mathf.Min(room,step);
   }
   point=Inside(point);
   f.t.position=point;
   if(s.moveToTarget>0&&(target.pos-point).sqrMagnitude>.001f)
    f.t.rotation=Quaternion.LookRotation(target.pos-point);
  }
 }
 IEnumerator Cast(Fighter f,Fighter v,DefenseGame.Skill first){
  f.until=float.PositiveInfinity;
  foreach(var s in f.data.skills.SkipWhile(x=>x!=first).TakeWhile(x=>x==first||x.skillIndex<0)){
   if(f.hp<=0||f.Panic||f.Mod("stone")>0||f.Mod("pause")>0||f.Mod("charm")>0||(v.hp<=0&&!HasHeal(s)))break;
   var state=f.anim[s.aniName];
   float speed=first.skillIndex==0?1.28f:1.18f;
   float clipLength=state==null?.8f:Mathf.Clamp(state.length,.35f,3);
   float length=clipLength/speed;
   if(state!=null){state.speed=speed;state.time=0;state.wrapMode=WrapMode.Once;f.anim.CrossFade(s.aniName,.08f);}
   if(s.moveSpeed!=0||s.moveToTarget>0){
    float fps=state!=null&&state.clip.frameRate>0?state.clip.frameRate:30f;
    float stop=s.moveEndFrame>s.moveStartFrame?Mathf.Min(clipLength,s.moveEndFrame/fps):clipLength;
    StartCoroutine(SkillMotion(f,v,s,fps,stop,speed));
   }
   DuelAudio(f.index,s.aniName,0,(int)s.skillIndex,length);
   PlayOriginal(f,v,s,false,length*.42f);
   yield return new WaitForSeconds(length*.42f);
   if(f.hp<=0)yield break; if(f.Panic||f.Mod("stone")>0||f.Mod("pause")>0||f.Mod("charm")>0)break;
   float r=s.multiTargetRange_pvp>0?s.multiTargetRange_pvp:s.multiTargetRange;
   float power=Mathf.Clamp(s.damageMul*2,3,24)*f.Atk/13;
   DuelAudio(f.index,s.aniName,1,(int)s.skillIndex,length);
   PlayOriginal(f,v,s,true,0); Effects(f,v,s,r);
   if(s.damageMul<=0){yield return new WaitForSeconds(length*.58f);continue;}
   else if(r>1)StartCoroutine(Field(f,v.pos,Mathf.Min(r,5),power));
   else Hit(f,v,power);
   yield return new WaitForSeconds(length*.58f);
  }
  f.active=0;f.until=Time.time+.06f;
 }
 void Hit(Fighter f,Fighter v,float p){
  if(v.Mod("shield")==0)v.shield=0; if(v.hp<=0||v.Mod("immune")>0&&f.Mod("pierce")==0)return;
  if(f.Mod("fear")>0&&Random.value<f.Mod("fear"))return;
  p*=360/(v.life*v.Def);
  Hurt(v,p);
 }
 void Hurt(Fighter v,float p){
  p*=1+v.Mod("imprison")+v.Mod("pause")+(v.Mod("fear")>0?.25f:0); 
  if(p>v.shield&&v.Still&&!v.Panic&&v.Mod("stone")==0)v.React();
  v.hp=Mathf.Max(0,v.hp-Mathf.Max(0,p-v.shield));v.shield=Mathf.Max(0,v.shield-p);
  if(v.hp==0){Stone(v,false);ClearVisuals(v);DuelAudio(v.index,"die",2,0,0);v.anim.Stop();v.Play("die");}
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
   float lifetime=fx.role==1?travel:impact ? .58f:Mathf.Clamp(travel+.36f,.64f,1.18f);
   var block=new MaterialPropertyBlock();
   foreach(var renderer in go.GetComponentsInChildren<Renderer>(true)){
    renderer.GetPropertyBlock(block);
    block.SetFloat("_FxBirth",Time.timeSinceLevelLoad);
    block.SetFloat("_FxLife",lifetime);
    renderer.SetPropertyBlock(block);
   }
   go.SetActive(true);
   foreach(var clip in go.GetComponentsInChildren<Animation>())
    if(clip.clip!=null&&!clip.isPlaying)clip.Play();
   foreach(var particle in go.GetComponentsInChildren<ParticleSystem>())particle.Play(false);
   if(fx.role==1)StartCoroutine(Fly(go.transform,origin,target,travel));
   Destroy(go,lifetime);
  }
 }
 IEnumerator Fly(Transform obj,Vector3 start,Fighter target,float duration){
  for(float t=0;t<duration&&obj;t+=Time.deltaTime){
   obj.position=Vector3.Lerp(start,target.pos+Vector3.up,t/duration);
   yield return null;
  }
 }
}
