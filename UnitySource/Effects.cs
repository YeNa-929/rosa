using UnityEngine;
using System.Linq;
using System.Runtime.InteropServices;
public partial class Duel {
 [System.Serializable] class Status {
  public string motion; public float phase; public int active; public bool stone,walking; public string visual; public float x,z; public int[] cd;public string flags;
  public Status(Fighter f){
   if(!f.gray)foreach(AnimationState a in f.anim)if(a.enabled&&a.weight>.5f){motion=a.name;phase=a.normalizedTime;break;}
   x=f.pos.x;z=f.pos.z;stone=f.gray;walking=f.anim.enabled&&(f.anim.IsPlaying("walk")||f.anim.IsPlaying("run"));
   visual=string.Join(",",f.visuals.Where(v=>v.Value&&v.Value.activeInHierarchy).Select(v=>v.Key));
   active=f.hp>0?f.active:0;
   cd=f.cd.Skip(1).Select(t=>Mathf.Max(0,Mathf.CeilToInt(t-Time.time))).ToArray();
   flags=string.Join(",",f.states.Keys.Where(k=>f.Mod(k)>0));
  }
 }
 static bool IsHeal(string kind)=>kind=="Heal"||kind=="Cure"||kind=="regeneration"||kind=="heal4";
 static bool HasHeal(DefenseGame.Skill skill)=>skill.effects!=null&&skill.effects.Any(e=>IsHeal(e.kind));
 System.Collections.IEnumerator HealTeam(int team, DefenseGame.Effect e){
  float interval=e.kind=="heal4" ? .5f : 1f;
  int ticks=Mathf.Max(1,Mathf.RoundToInt(e.seconds/interval));
  float step=150f*Mathf.Clamp01(e.amount/100f)/ticks;
  for(int i=0;i<ticks;i++){
   if(i>0)yield return new WaitForSeconds(interval);
   foreach(var t in all){
    if(t.team!=team||t.hp<=0||t.hp>=150f)continue;
    t.hp=Mathf.Min(150f,t.hp+step*(t.Mod("fear")>0?.65f:1));
    t.states["healing"]=(Time.time+.48f,1f,true);
   }
  }
 }
 void Stone(Fighter f,bool on){
  if(f.gray==on)return;
  f.gray=on;
  var block=new MaterialPropertyBlock();
  foreach(var r in f.t.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
   r.GetPropertyBlock(block);block.SetFloat("_Stone",on?1:0);r.SetPropertyBlock(block);
  }
  f.anim.enabled=!on;
 }
 bool Control(Fighter f){
  Stone(f,f.Mod("stone")>0);
  if(f.Mod("pause")>0&&Time.time>=f.nextTick){
   f.nextTick+=1;
   Hurt(f,150f*(f.Mod("pause")>.3f?.06f:.05f));
   if(f.hp<=0)return true;
  }
  if(f.gray)return true;
  if(f.Still||f.Panic&&f.Rooted){
   if(Time.time<f.hitEnd&&f.anim.IsPlaying("hit"))return true;
   if(!float.IsInfinity(f.until)||!f.anim.isPlaying||f.Mod("pause")+f.Mod("charm")>0)
    f.Play(f.anim["idle"]!=null?"idle":"wait");
   return true;
  }
  if(!f.Panic)return false;
  if(Time.time>=f.turn){
   var away=f.threat!=null?f.pos-f.threat.pos:f.t.forward;
   away.y=0;
   if(away.sqrMagnitude<.01f)away=f.t.forward;
   f.flee=Quaternion.Euler(0,Random.Range(-70f,70f),0)*away.normalized;
   f.turn=Time.time+Random.Range(.42f,.92f);
  }
  float step=Time.deltaTime*3.4f/(1+f.Mod("slow"));
  var next=Inside(f.pos+f.flee*step);
  if((next-f.pos).sqrMagnitude<step*step*.16f){
   f.flee=Quaternion.Euler(0,Random.value<.5f?110:-110,0)*f.flee;
   next=Inside(f.pos+f.flee*step);
  }
  if((next-f.pos).sqrMagnitude>.000001f)f.t.rotation=Quaternion.LookRotation(next-f.pos);
  f.t.position=next;
  f.Play(f.anim["run"]!=null?"run":"walk");
  return true;
 }
 void StatusVisual(Fighter t,string name,float seconds){
  var prefab=Resources.Load<GameObject>("Effects/1 project/prefab09/common_buff/debuff_"+name);
  if(!prefab)return;
  if(t.visuals.TryGetValue(name,out var old)&&old)Destroy(old);

  var go=Instantiate(prefab,t.pos,Quaternion.identity);
  go.transform.SetParent(t.t,true);
  t.visuals[name]=go;
  float duration=Mathf.Max(.5f,seconds);
  var block=new MaterialPropertyBlock();
  foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
   r.GetPropertyBlock(block);
   block.SetFloat("_FxBirth",Time.timeSinceLevelLoad);
   block.SetFloat("_FxLife",duration);
   r.SetPropertyBlock(block);
  }
  go.SetActive(true);
  foreach(var a in go.GetComponentsInChildren<Animation>())if(a.clip&&!a.isPlaying)a.Play();
  foreach(var ps in go.GetComponentsInChildren<ParticleSystem>())ps.Play(false);
  Destroy(go,duration);
 }
 static void ClearVisuals(Fighter t){
  foreach(var go in t.visuals.Values)if(go)Destroy(go);
  t.visuals.Clear();
 }
 void Effects(Fighter f,Fighter v,DefenseGame.Skill s,float radius){
  if(s.effects==null)return;
  foreach(var e in s.effects){
   string k=e.kind;
   if(IsHeal(k)){StartCoroutine(HealTeam(f.team,e));continue;}
   bool good=k.StartsWith("Buff_")||new[]{"Invincible","Melee_Invincible","Shield","Barrier","Cancel_Debuff","Super_Cleanse","Cleanse","DamageReduce","Penetration","Ignore_Invincible","AggroOff","Taunt","ScaleUp","Immune_P"}.Contains(k);
   var anchor=good?f:v;
   foreach(var t in all.Where(x=>x.hp>0&&x.team==anchor.team&&(x==anchor||(good?(s.useTeamBuff>0||s.usePartyPlayTeambuff>0):Vector3.Distance(x.pos,v.pos)<=radius)))){
    float amount=Mathf.Clamp(Mathf.Abs(e.amount),.1f,1);
    void Set(string key){t.states[key]=(Time.time+Mathf.Max(.5f,e.seconds),amount,good);}
    switch(k){
     case "Imprison":case "pause":
      StatusVisual(t,k.ToLowerInvariant(),e.seconds);break;
    }
    switch(k){
     case "Cancel":case "Cancel2":case "Cancel3":case "Cancel_Debuff":case "Cleanse":case "Super_Cleanse":
      foreach(var key in t.states.Where(pair=>pair.Value.good!=good).Select(pair=>pair.Key).ToArray())t.states.Remove(key);
      if(good)ClearVisuals(t);else t.shield=0;break;
     case "Buff_All":case "ScaleUp":Set("atk");Set("def");break;
     case "Debuff_All":case "ScaleDown":Set("weak");Set("break");break;
     case "Buff_Atk":case "Buff_Atk_AtkSpeed":case "Buff_Damage":Set("atk");break;
     case "Buff_Def":case "DamageReduce":Set("def");break;
     case "Debuff_Def":Set("break");break;
     case "Debuff_Atk":case "DeBuff_Damage":case "Blind":Set("weak");break;
     case "Fright":case "Confusion":
      t.threat=f;t.turn=0;Set(k.ToLowerInvariant());
      break;
     case "Petrification":Set("stone");Stone(t,true);break;
     case "Charm":t.states["charm"]=(Time.time+e.seconds,.5f,false);StatusVisual(t,"chram",e.seconds);break;
     case "pause":t.nextTick=Time.time+1;Set(k);break;
     case "Stun":case "Fear":case "All_Panic":case "Imprison":Set(k.ToLowerInvariant());break;
     case "Snare":Set("root");break;
     case "Debuff_MoveSpeed":case "lazy":Set("slow");break;
     case "Silence":Set("silence");break;
     case "Taunt":Set("taunt");break;
     case "AggroOff":Set("hide");break;
     case "Invincible":case "Melee_Invincible":Set("immune");break;
     case "Penetration":case "Ignore_Invincible":Set("pierce");break;
     case "Shield":case "Barrier":t.shield=15*amount;Set("shield");break;
     default:continue;
    }
    if(k=="Stun"||k=="Charm"||k=="pause")t.React();
   }
  }
 }
}
